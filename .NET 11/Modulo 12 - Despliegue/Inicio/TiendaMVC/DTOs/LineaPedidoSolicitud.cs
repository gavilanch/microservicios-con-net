namespace TiendaMVC.DTOs;

public record LineaPedidoSolicitud(int ProductoId, int Cantidad);

public record CrearPedidoSolicitud(List<LineaPedidoSolicitud> Detalles);

public class PedidoDto
{
    public int Id { get; set; }
    public EstadoPedido Estado { get; set; } = EstadoPedido.Pendiente;
    public DateTime FechaCreacion { get; set; }
    public string? Comentario { get; set; }
}

public enum EstadoPedido
{
    Pendiente = 1,
    Confirmado = 2,
    Cancelado = 3
}
