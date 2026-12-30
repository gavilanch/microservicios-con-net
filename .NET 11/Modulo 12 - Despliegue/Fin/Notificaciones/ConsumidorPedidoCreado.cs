using ContratosIntegracion;
using Microsoft.EntityFrameworkCore;
using Notificaciones.Datos;
using Notificaciones.Entidades;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace Notificaciones;

internal class ConsumidorPedidoCreado(IConnection conexion, ServicioNotificaciones notificaciones,
    ILogger<ConsumidorPedidoCreado> logger, IServiceScopeFactory serviceScopeFactory) : BackgroundService
{
    private const string Exchange = "pedidos.eventos";
    private const string RoutingKey = "pedido.creado";
    private const string Cola = "notificaciones.pedido-creado";

    private const string DeadLetterExchange = "notificaciones.dlx";
    private const string ColaFallidos = "notificaciones.pedido-creado.fallidos";
    private const string RoutingKeyFallidos = "pedido.creado.fallido";


    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var canal = await conexion.CreateChannelAsync(cancellationToken: stoppingToken);

        await ConfigurarExhange(canal, stoppingToken);
        await ConfigurarDeadLetter(canal, stoppingToken);

        var consumidor = new AsyncEventingBasicConsumer(canal);

        consumidor.ReceivedAsync += async (_, args) =>
        {
            //await Task.Delay(TimeSpan.FromSeconds(10));
            var cuerpo = args.Body.ToArray();

            var evento = JsonSerializer.Deserialize<PedidoCreado>(cuerpo)!;

            logger.LogInformation("Evento PedidoCreado recibido: {EventoId}", evento.EventoId);

            var maxIntentos = 3;
            for (int intento = 1; intento <= maxIntentos; intento++)
            {
                try
                {
                    //throw new Exception("Probando el DLX");
                    await ProcesarConInbox(evento, stoppingToken);
                    await canal.BasicAckAsync(deliveryTag: args.DeliveryTag, multiple: false);
                    return;
                }
                catch(Exception ex)
                {
                    logger.LogError(ex, "Error notificando pedido {PedidoId}, evento {EventoId}", evento.PedidoId, evento.EventoId);

                    if (intento >= maxIntentos)
                    {
                        logger.LogError("Pedido {PedidoId} falló después de {MaxIntentos} intentos. Evento: {EventoId}", evento.PedidoId, maxIntentos, evento.EventoId);
                        await canal.BasicRejectAsync(deliveryTag: args.DeliveryTag, requeue: false);
                        break;
                    }

                    await Task.Delay(TimeSpan.FromSeconds(2 * intento), stoppingToken);
                }
            }
        };


        await canal.BasicConsumeAsync(
                    queue: Cola,
                    autoAck: false,
                    consumer: consumidor,
                    cancellationToken: stoppingToken);

        logger.LogInformation("Consumidor de Notificaciones iniciado");

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Deteniendo consumidor de Notificaciones");
        }


    }

    private async Task ProcesarConInbox(PedidoCreado evento, CancellationToken cancellationToken)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NotificacionesDbContext>();
        var yaProcesado = await dbContext.InboxMessages
           .AsNoTracking()
           .AnyAsync(x => x.EventoId == evento.EventoId, cancellationToken);

        if (yaProcesado)
        {
            logger.LogInformation("Evento {EventoId} ya fue procesado", evento.EventoId);
            return;
        }

        dbContext.InboxMessages.Add(new MensajeEntrada
        {
            EventoId = evento.EventoId
        });

        await notificaciones.NotificarPedidoCreado(evento);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Evento {EventoId} procesado registrado en Inbox", evento.EventoId);
    }

    private async Task ConfigurarExhange(IChannel canal, CancellationToken stoppingToken)
    {
        await canal.ExchangeDeclareAsync(
          exchange: Exchange,
          type: ExchangeType.Topic,
          durable: true,
          autoDelete: false,
          cancellationToken: stoppingToken);

        await canal.QueueDeclareAsync(
                                queue: Cola,
                                durable: true,
                                exclusive: false,
                                autoDelete: false,
                                cancellationToken: stoppingToken);


        await canal.QueueBindAsync(
                queue: Cola,
                exchange: Exchange,
                routingKey: RoutingKey,
                cancellationToken: stoppingToken);

        await canal.BasicQosAsync(
                        prefetchSize: 0,
                        prefetchCount: 1,
                        global: false,
                        cancellationToken: stoppingToken);
    }

    private async Task ConfigurarDeadLetter(IChannel canal, CancellationToken stoppingToken)
    {
        await canal.ExchangeDeclareAsync(
                        exchange: DeadLetterExchange,
                        type: ExchangeType.Direct,
                        durable: true,
                        cancellationToken: stoppingToken);

        await canal.QueueDeclareAsync(
            queue: ColaFallidos,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await canal.QueueBindAsync(
            queue: ColaFallidos,
            exchange: DeadLetterExchange,
            routingKey: RoutingKeyFallidos,
            cancellationToken: stoppingToken);
    }

}
