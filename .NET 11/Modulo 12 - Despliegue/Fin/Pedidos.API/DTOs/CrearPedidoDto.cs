namespace Pedidos.API.DTOs;

public record CrearPedidoDto(
    List<CrearDetallePedidoDto> Detalles);
