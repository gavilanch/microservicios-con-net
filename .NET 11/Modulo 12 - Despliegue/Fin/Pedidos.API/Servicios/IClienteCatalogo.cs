using Pedidos.API.DTOs;

namespace Pedidos.API.Servicios;

public interface IClienteCatalogo
{
    Task ConsultarEndpointProtegido(CancellationToken cancellationToken = default);
    Task<ProductoCatalogoDto?> ObtenerProductoPorId(int id, CancellationToken cancellationToken = default);
}
