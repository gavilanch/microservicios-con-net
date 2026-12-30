using ContratosIntegracion;
using Mensajeria.Saga;
using RabbitMQ.Client;

namespace Pagos.API.Servicios;

public class ConsumidorPago(IConnection conexion, IServiceScopeFactory serviceScopeFactory, ILogger<ConsumidorPago> logger)
    : ConsumidorComando<ProcesarPago>(conexion, ColasSaga.Cobrar, logger)
{
    protected override async Task ProcesarAsync(ProcesarPago comando, CancellationToken ct)
    {
        logger.LogInformation("Procesando pago para el pedido {PedidoId}. Instancia {InstanciaId}", comando.PedidoId, comando.InstanciaId);
        
        // Simulamos el pago.
        
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var saga = scope.ServiceProvider.GetRequiredService<ClienteSaga>();
        await saga.Enviar(comando.InstanciaId, nameof(ResultadoProcesarPago), exito: true, ct);
    }
}
