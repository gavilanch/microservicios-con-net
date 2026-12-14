using Pedidos.API.Entidades;

namespace Pedidos.API.DTOs;

public record PedidoDTO(int Id, DateTime FechaCreacion, EstadoPedido Estado, decimal Total, List<DetallePedidoDTO> Detalles, string? Comentario);

public record DetallePedidoDTO(int ProductoId, int Cantidad, decimal PrecioUnitario, string NombreProducto);

