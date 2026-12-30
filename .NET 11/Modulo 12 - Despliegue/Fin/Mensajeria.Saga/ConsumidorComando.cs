using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace Mensajeria.Saga;

public abstract class ConsumidorComando<T>(IConnection conexion, string cola, ILogger logger) 
                : BackgroundService where T : class
{
    protected abstract Task ProcesarAsync(T comando, CancellationToken ct);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var canal = await conexion.CreateChannelAsync(cancellationToken: stoppingToken);

        await ColasSaga.Declarar(canal, cola, stoppingToken);

        await canal.BasicQosAsync(0, 1, global: false, stoppingToken);

        var consumidor = new AsyncEventingBasicConsumer(canal);

        consumidor.ReceivedAsync += async (_, entrega) =>
        {
            try
            {
                var comando = JsonSerializer.Deserialize<T>(entrega.Body.Span)!;
                await ProcesarAsync(comando, stoppingToken);
                await canal.BasicAckAsync(entrega.DeliveryTag, multiple: false, stoppingToken);
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Mensaje inválido en {Cola}, ", cola);
                await canal.BasicRejectAsync(entrega.DeliveryTag, requeue: false, stoppingToken);

            }
        };

        await canal.BasicConsumeAsync(cola, autoAck: false, consumidor, stoppingToken);
        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);

    }
}
