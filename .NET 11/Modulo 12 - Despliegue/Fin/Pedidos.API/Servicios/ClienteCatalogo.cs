using Pedidos.API.DTOs;
using System.Net;
using System.Net.Http.Headers;

namespace Pedidos.API.Servicios;

public class ClienteCatalogo(HttpClient httpClient, ClienteToken clienteToken) : IClienteCatalogo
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

    public async Task ConsultarEndpointProtegido(CancellationToken cancellationToken = default)
    {
        var accessToken = await clienteToken.ObtenerToken(cancellationToken);
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var respuesta = await httpClient.GetAsync($"productos/endpoint-protegido", cancellationToken);
        respuesta.EnsureSuccessStatusCode();
    }

}
