using Pedidos.API.DTOs;

namespace Pedidos.API.Servicios;

public interface IClienteCatalogo
{
    Task<ProductoCatalogoDto?> ObtenerProductoPorId(int id, CancellationToken cancellationToken = default);
}
