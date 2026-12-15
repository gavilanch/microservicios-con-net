using ContratosIntegracion;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask;
using Microsoft.DurableTask.Client;
using System;
using System.Collections.Generic;
using System.Text;

namespace SagaPedidos.Functions;

public class SagaPedido
{
    [Function(nameof(SagaPedido))]
    public async Task<ResultadoSaga> Ejecutar([OrchestrationTrigger] TaskOrchestrationContext contexto)
    {
        var iniciarSaga = contexto.GetInput<IniciarSagaPedido>()!;
        var pedidoId = iniciarSaga.PedidoId;
        var instanciaId = iniciarSaga.EventoId.ToString();

        var logger = contexto.CreateReplaySafeLogger(nameof(SagaPedido));
        logger.LogInformation("Iniciando saga para pedido {PedidoId}. Evento: {InstanciaId}", pedidoId, instanciaId);

        // Reservar inventario
        await contexto.CallActivityAsync(nameof(ActividadesSagaPedidos.ReservarInventario), 
                                new ReservarInventario(instanciaId, pedidoId));

        bool reservado;

        try
        {
            reservado = await contexto.WaitForExternalEvent<bool>(nameof(ResultadoReservaInventario), 
                timeout: TimeSpan.FromSeconds(15));
        }
        catch (OperationCanceledException)
        {
            var mensaje = "El inventario tardó demasiado tiempo en responder";
            // Nota: Liberar Inventario se tiene que construir de una manera que, podamos
            // liberar inventario incluso si no tenemos total seguridad de que realmente el inventario se encuentra reservado.
            await contexto.CallActivityAsync(nameof(ActividadesSagaPedidos.LiberarInventario), 
                                new LiberarInventario(instanciaId, pedidoId));
            await contexto.CallActivityAsync(nameof(ActividadesSagaPedidos.CambiarEstatusPedido),
                new CambiarEstatusPedido(instanciaId, pedidoId, aprobado: false, mensaje));
            return new(false, mensaje);

        }

        if (!reservado)
        {
            var mensaje = "Inventario insuficiente";
            await contexto.CallActivityAsync(nameof(ActividadesSagaPedidos.CambiarEstatusPedido),
                        new CambiarEstatusPedido(instanciaId, pedidoId, aprobado: false, mensaje));
            return new(false, mensaje);
        }

        // Procesar pago
        await contexto.CallActivityAsync(nameof(ActividadesSagaPedidos.ProcesarPago), new ProcesarPago(instanciaId, pedidoId));

        var pagoExitoso = await contexto.WaitForExternalEvent<bool>(nameof(ResultadoProcesarPago));

        if (!pagoExitoso)
        {
            var mensaje = "Pago rechazado";
            await contexto.CallActivityAsync(nameof(ActividadesSagaPedidos.LiberarInventario), new LiberarInventario(instanciaId, pedidoId));
            await contexto.CallActivityAsync(nameof(ActividadesSagaPedidos.CambiarEstatusPedido),
                                new CambiarEstatusPedido(instanciaId, pedidoId, aprobado: false, mensaje));
            return new(false, mensaje);
        }

        // Continuamos si el pago fue realizado
        var mensajeAprobacion = "Pedido aprobado";
        await contexto.CallActivityAsync(nameof(ActividadesSagaPedidos.CambiarEstatusPedido),
            new CambiarEstatusPedido(instanciaId, pedidoId, aprobado: true, mensajeAprobacion));


        return new(true, mensajeAprobacion);

    }

    [Function(nameof(SagaPedido_Iniciar))]
    public async Task<IActionResult> SagaPedido_Iniciar([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req,
    [DurableClient] DurableTaskClient client, FunctionContext executionContext, CancellationToken cancellationToken)
    {
        ILogger logger = executionContext.GetLogger("SagaPedido");
        var iniciarSagaPedido = await req.ReadFromJsonAsync<IniciarSagaPedido>(cancellationToken);
        var instanciaId = iniciarSagaPedido!.EventoId.ToString();
        var pedidoId = iniciarSagaPedido.PedidoId;
        var existente = await client.GetInstanceAsync(instanciaId, cancellation: cancellationToken);

        if (existente is null)
        {
            await client.ScheduleNewOrchestrationInstanceAsync(nameof(SagaPedido), iniciarSagaPedido,
                new StartOrchestrationOptions { InstanceId = instanciaId }, cancellationToken);
            logger.LogInformation("Iniciada la orquestación con ID = '{EventoId}'.", instanciaId);
            return new AcceptedResult();
        }
        else
        {
            logger.LogWarning("La orquestación ya había sido iniciada '{EventoId}'.", instanciaId);
            return new BadRequestResult();
        }
    }

    [Function(nameof(ConsultarSaga))]
    public static async Task<IActionResult> ConsultarSaga(
    [HttpTrigger(AuthorizationLevel.Function, "get", Route = "sagas/{instancia:guid}")] HttpRequest solicitud,
    string instancia, [DurableClient] DurableTaskClient cliente, CancellationToken ct)
    {
        var estado = await cliente.GetInstanceAsync(instancia, getInputsAndOutputs: true, cancellation: ct);
        if (estado is null)
            return new NotFoundResult();

        var resultado = estado.RuntimeStatus == OrchestrationRuntimeStatus.Completed ? estado.ReadOutputAs<ResultadoSaga>() : null;
        return new OkObjectResult(new EstatusSagaDto(instancia, estado.RuntimeStatus.ToString(), resultado?.Aprobado, resultado?.Mensaje));
    }

    [Function(nameof(RecibirResultado))]
    public static async Task<IActionResult> RecibirResultado(
    [HttpTrigger(AuthorizationLevel.Function, "post", Route = "sagas/{instancia:guid}/resultados/{evento}")] HttpRequest solicitud,
    string instancia, string evento, [DurableClient] DurableTaskClient cliente, CancellationToken ct)
    {
        bool exito = await solicitud.ReadFromJsonAsync<bool>(ct)!;

        var estado = await cliente.GetInstanceAsync(instancia, cancellation: ct);
        if (estado is null || estado.IsCompleted)
            return new NoContentResult();

        await cliente.RaiseEventAsync(instancia, evento, exito, ct);
        return new AcceptedResult();
    }




}
