using System.Net;
using TiendaMVC.DTOs;

namespace TiendaMVC.Servicios
{
    public class ClienteCatalogo(HttpClient httpClient)
    {
        public async Task<List<ProductoDto>> ObtenerProductos(CancellationToken cancellationToken = default)
        {
            return await httpClient.GetFromJsonAsync<List<ProductoDto>>("/productos", cancellationToken) ?? [];
        }

        public async Task<ProductoDto?> ObtenerPorId(int id, CancellationToken cancellationToken = default)
        {
            using var response = await httpClient.GetAsync($"/productos/{id}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<ProductoDto>(
                cancellationToken);
        }

    }
}
