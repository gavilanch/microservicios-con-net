namespace Pedidos.API.Entidades;

public class Pedido
{
    public int Id { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public EstadoPedido Estado { get; set; } = EstadoPedido.Pendiente;
    public List<DetallePedido> Detalles { get; set; } = [];
    public decimal Total { get; set; }
    public string? Comentario { get; set; }
}

public enum EstadoPedido
{
    Pendiente = 1,
    Confirmado = 2,
    Cancelado = 3
}

