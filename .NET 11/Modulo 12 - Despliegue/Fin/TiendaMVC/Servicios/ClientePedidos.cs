using ContratosIntegracion;
using Microsoft.AspNetCore.Authentication;
using System.Net;
using System.Net.Http.Headers;
using TiendaMVC.DTOs;

namespace TiendaMVC.Servicios
{
    public class ClientePedidos(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
    {
        public async Task<PedidoCreadoRespuesta> Crear(CrearPedidoSolicitud solicitud, CancellationToken cancellationToken = default)
        {
            await ConfigurarAccessToken();
            using var response = await httpClient.PostAsJsonAsync("pedidos", solicitud, cancellationToken);

            response.EnsureSuccessStatusCode();

            var pedido = await response.Content.ReadFromJsonAsync<PedidoCreadoRespuesta>(cancellationToken);

            if (pedido is null)
                throw new InvalidOperationException("La respuesta no contiene los datos del pedido.");

            return pedido;
        }

        public async Task<PedidoDto?> ObtenerPorId(int id, CancellationToken cancellationToken = default)
        {
            await ConfigurarAccessToken();

            using var response = await httpClient.GetAsync($"/pedidos/{id}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<PedidoDto>(cancellationToken);
        }

        private async Task ConfigurarAccessToken()
        {
            var accessToken = await httpContextAccessor.HttpContext!.GetTokenAsync("access_token");

            if (string.IsNullOrWhiteSpace(accessToken))
            {
                throw new Exception("Falta el access token");
            }

            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

    }

}
