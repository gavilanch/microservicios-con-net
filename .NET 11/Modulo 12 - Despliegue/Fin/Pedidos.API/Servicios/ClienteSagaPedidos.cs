using ContratosIntegracion;
using System.Net;

namespace Pedidos.API.Servicios;

public class ClienteSagaPedidos(HttpClient http)
{
    public async Task Iniciar(IniciarSagaPedido iniciarSagaPedido, CancellationToken ct)
    {
        using var respuesta = await http.PostAsJsonAsync($"api/SagaPedido_Iniciar", iniciarSagaPedido, ct);
        respuesta.EnsureSuccessStatusCode();
    }

    public async Task<EstatusSagaDto?> Consultar(Guid instancia, CancellationToken ct)
    {
        using var respuesta = await http.GetAsync($"api/sagas/{instancia}", ct);
        if (respuesta.StatusCode == HttpStatusCode.NotFound) return null;
        respuesta.EnsureSuccessStatusCode();
        return await respuesta.Content.ReadFromJsonAsync<EstatusSagaDto>(ct);
    }

}
