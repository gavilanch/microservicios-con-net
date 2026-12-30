using RabbitMQ.Client;
using System.Text.Json;

namespace Mensajeria.Saga;

public static class ColasSaga
{
    public const string Reservar = "inventario.reservar";
    public const string Liberar = "inventario.liberar";
    public const string Cobrar = "pagos.procesar";
    public const string CambiarEstatus = "pedidos.cambiarestatus";

    public static async Task Declarar(IChannel canal, string cola, CancellationToken ct)
    {
        await canal.QueueDeclareAsync(cola, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
    }

    public static async Task PublicaMensaje<T>(IConnection conexion, string cola, T mensaje, 
            string instanciaId, CancellationToken ct)
    {
        var opciones = new CreateChannelOptions(publisherConfirmationsEnabled: true, 
                        publisherConfirmationTrackingEnabled: true);
        await using var canal = await conexion.CreateChannelAsync(opciones, ct);
        await Declarar(canal, cola, ct);
        var propiedades = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            Type = typeof(T).Name,
            MessageId = $"{instanciaId}:{typeof(T).Name}",
            CorrelationId = instanciaId
        };
        await canal.BasicPublishAsync(exchange: "", routingKey: cola, mandatory: true,
                        propiedades, JsonSerializer.SerializeToUtf8Bytes(mensaje), ct);
    }

}
