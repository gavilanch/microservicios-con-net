using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace Mensajeria.Saga;

public class ClienteSaga(HttpClient http)
{
    public async Task Enviar(string instanciaId, string evento, bool exito, CancellationToken ct)
    {
        using var respuesta = await http.PostAsJsonAsync($"api/sagas/{instanciaId}/resultados/{evento}", exito, ct);
        respuesta.EnsureSuccessStatusCode();
    }
}

public static class RegistroClienteSaga
{
    public static void AddClienteSaga(this IServiceCollection servicios, IConfiguration configuracion)
    {
        servicios.AddHttpClient<ClienteSaga>(http =>
        {
            http.BaseAddress = new Uri(configuracion["Saga:Url"] ?? throw new InvalidOperationException("Falta Saga:Url."));

            if (configuracion["Saga:FunctionKey"] is { Length: > 0 } clave)
                http.DefaultRequestHeaders.Add("x-functions-key", clave);
        });
    }
}

