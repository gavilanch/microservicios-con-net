using Pedidos.API.DTOs;
using System.Net;

namespace Pedidos.API.Servicios;

public class ClienteCatalogo(HttpClient httpClient) : IClienteCatalogo
{
    public async Task<ProductoCatalogoDto?> ObtenerProductoPorId(int id, CancellationToken cancellationToken = default)
    {
        using var respuesta = await httpClient.GetAsync($"productos/{id}", cancellationToken);

        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        respuesta.EnsureSuccessStatusCode();

        return await respuesta.Content.ReadFromJsonAsync<ProductoCatalogoDto>(cancellationToken);
    }
}
