using ContratosIntegracion;
using Mensajeria.Saga;
using Pedidos.API.Datos;
using RabbitMQ.Client;
using Microsoft.EntityFrameworkCore;

namespace Pedidos.API.Servicios;

public class ConsumidorCambioEstatus(IConnection conexion, IServiceScopeFactory serviceScopeFactory, 
                ILogger<ConsumidorCambioEstatus> logger)
    : ConsumidorComando<CambiarEstatusPedido>(conexion, ColasSaga.CambiarEstatus, logger)
{
    protected override async Task ProcesarAsync(CambiarEstatusPedido comando, CancellationToken ct)
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PedidosDbContext>();
        var pedido = await dbContext.Pedidos.FirstOrDefaultAsync(x => x.Id == comando.PedidoId);
        if (pedido is null)
        {
            logger.LogWarning("Pedido no encontrado {PedidoId}. Instancia {InstanciaId}", comando.PedidoId, comando.InstanciaId);
            return;
        }

        pedido.Estado = comando.aprobado ? Entidades.EstadoPedido.Confirmado : Entidades.EstadoPedido.Cancelado;
        pedido.Comentario = comando.mensaje;
        await dbContext.SaveChangesAsync();
    }
}
