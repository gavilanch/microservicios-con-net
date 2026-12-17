using System.Text.Json.Serialization;

namespace Pedidos.API.Servicios;

public class ClienteToken(HttpClient httpClient, IConfiguration configuration)
{
    public async Task<string> ObtenerToken(CancellationToken cancellationToken = default)
    {
        var clientId = configuration["Keycloak:ClientId"]!;
        var clientSecret = configuration["Keycloak:ClientSecret"]!;
        var tokenEndpoint = configuration["Keycloak:TokenEndpoint"]!;

        var parametros = new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = clientId,
            ["client_secret"] = clientSecret
        };

        using var contenido = new FormUrlEncodedContent(parametros);

        using var respuesta = await httpClient.PostAsync(tokenEndpoint, contenido, cancellationToken);

        respuesta.EnsureSuccessStatusCode();

        var resultado = await respuesta.Content.ReadFromJsonAsync<RespuestaToken>(cancellationToken: cancellationToken);

        if (resultado is null)
        {
            throw new InvalidOperationException("Keycloak no devolvió un Access Token.");
        }

        return resultado.AccessToken;
    }
}

public class RespuestaToken
{
    [JsonPropertyName("access_token")]
    public required string AccessToken { get; set; }

    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }
}

