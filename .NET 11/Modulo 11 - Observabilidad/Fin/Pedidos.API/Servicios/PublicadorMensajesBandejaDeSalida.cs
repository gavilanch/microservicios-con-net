using ContratosIntegracion;
using Microsoft.EntityFrameworkCore;
using Pedidos.API.Datos;
using System.Text.Json;

namespace Pedidos.API.Servicios
{
    public class PublicadorMensajesBandejaDeSalida(IServiceScopeFactory scopeFactory, ILogger<PublicadorMensajesBandejaDeSalida> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcesarPendientes(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error al procesar pedidos pendientes. Se reintentará más adelante");
                }

                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }

        private async Task ProcesarPendientes(CancellationToken cancellationToken)
        {
            using var scope = scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<PedidosDbContext>();
            var pendientes = await dbContext.MensajesBandejaTransaccional
            //.Where(x => x.FechaPublicacion == null && x.Intentos < 3) // Esto es lo realista, pero lo removemos para el ejemplo
            .Where(x => x.FechaPublicacion == null)
            .OrderBy(x => x.FechaCreacion)
            .Take(20)
            .ToListAsync(cancellationToken);

            if (pendientes.Count == 0)
                return;

            var publicadorEvento = scope.ServiceProvider.GetRequiredService<PublicadorEventosPedido>();

            foreach (var mensaje in pendientes)
            {
                mensaje.Intentos += 1;

              

                try
                {
                    switch (mensaje.Tipo)
                    {
                        case nameof(PedidoCreado):
                            PedidoCreado pedido = JsonSerializer.Deserialize<PedidoCreado>(mensaje.Contenido)!;
                            await publicadorEvento.Publicar(pedido, cancellationToken);
                            logger.LogInformation("Publicado mensaje {id} del evento {EventoId}", mensaje.Id, pedido.EventoId);
                            break;
                        case nameof(IniciarSagaPedido):
                            IniciarSagaPedido iniciarSagaPedido = JsonSerializer.Deserialize<IniciarSagaPedido>(mensaje.Contenido)!;
                            var saga = scope.ServiceProvider.GetRequiredService<ClienteSagaPedidos>();
                            await saga.Iniciar(iniciarSagaPedido, cancellationToken);
                            logger.LogInformation("Publicado mensaje {id} del evento {EventoId}", mensaje.Id, iniciarSagaPedido.EventoId);
                            break;
                        default:
                            throw new InvalidOperationException($"Tipo de mensaje desconocido: {mensaje.Tipo}");
                    }


                   
                    mensaje.FechaPublicacion = DateTime.UtcNow;
                    mensaje.UltimoError = null;
                    
                }
                catch (Exception ex)
                {
                    mensaje.UltimoError = ex.Message;
                    logger.LogError(ex, "Error publicando mensaje {id}", mensaje.Id);
                }

            }

            //throw new Exception();
            await dbContext.SaveChangesAsync();

        }
    }
}
