using ContratosIntegracion;
using System;
using System.Collections.Generic;
using System.Text;

namespace Notificaciones;

internal class ServicioNotificaciones(ILogger<ServicioNotificaciones> logger)
{
    public async Task NotificarPedidoCreado(PedidoCreado evento, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Preparando notificación para el pedido: {PedidoId}. Evento: {EventoId}", evento.PedidoId, evento.EventoId);
        await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        logger.LogInformation("Notificación enviada correctamente. Pedido: {PedidoId}, Cliente: {ClienteId}, Evento: {EventoId}", evento.PedidoId, evento.ClienteId, evento.EventoId);
    }
}
