using ContratosIntegracion;
using Mensajeria.Saga;
using RabbitMQ.Client;

namespace Inventario.API.Servicios;

public class ConsumidorReserva(IConnection conexion, IServiceScopeFactory serviceScopeFactory, 
            ILogger<ConsumidorReserva> logger): ConsumidorComando<ReservarInventario>(conexion, ColasSaga.Reservar, logger)
{
    protected override async Task ProcesarAsync(ReservarInventario comando, CancellationToken ct)
    {
        logger.LogInformation("Reservan productos del pedido {PedidoId}. Instancia {InstanciaId}", comando.PedidoId, comando.InstanciaId);
        // Simulamos la operación de reservar inventario

        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var saga = scope.ServiceProvider.GetRequiredService<ClienteSaga>();
        await saga.Enviar(comando.InstanciaId, nameof(ResultadoReservaInventario), exito: true, ct);
    }
}

public class ConsumidorLiberacion(IConnection conexion, ILogger<ConsumidorLiberacion> logger)
: ConsumidorComando<LiberarInventario>(conexion, ColasSaga.Liberar, logger)
{
    protected override Task ProcesarAsync(LiberarInventario comando, CancellationToken ct)
    {
        logger.LogInformation("Liberando inventario para pedido {PedidoId}. Instancia {InstanciaId}", comando.PedidoId, comando.InstanciaId);
        return Task.CompletedTask;
    }
}

