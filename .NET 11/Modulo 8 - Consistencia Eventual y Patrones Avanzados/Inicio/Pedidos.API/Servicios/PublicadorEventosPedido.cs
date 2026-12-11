using ContratosIntegracion;
using RabbitMQ.Client;
using System.Text.Json;

namespace Pedidos.API.Servicios;

public class PublicadorEventosPedido(IConnection conexion)
{
    private const string Exchange = "pedidos.eventos";
    private const string RoutingKey = "pedido.creado";

    public async Task Publicar(PedidoCreado evento, CancellationToken cancellationToken = default)
    {
        await using var canal = await conexion.CreateChannelAsync(cancellationToken: cancellationToken);

        await canal.ExchangeDeclareAsync(
            exchange: Exchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        byte[] cuerpo = JsonSerializer.SerializeToUtf8Bytes(evento);

        var propiedades = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            Type = nameof(PedidoCreado),
            MessageId = evento.EventoId.ToString()
        };

        await canal.BasicPublishAsync(
                    exchange: Exchange,
                    routingKey: RoutingKey,
                    mandatory: true,
                    basicProperties: propiedades,
                    body: cuerpo,
                    cancellationToken: cancellationToken);



    }


}
