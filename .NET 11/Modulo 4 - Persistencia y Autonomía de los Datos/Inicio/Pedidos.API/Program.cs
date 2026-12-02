using Pedidos.API.DTOs;
using Pedidos.API.Entidades;
using Pedidos.API.Servicios;
using System.Net;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.AddServiceDefaults();

builder.Services.AddHttpClient("Catalogo", client =>
{
    var url = builder.Configuration["CatalogoURL"] ?? throw new InvalidOperationException("No se configuró la URL de Catálogo.");
    client.BaseAddress = new Uri(url);
    client.Timeout = TimeSpan.FromSeconds(2);
});

builder.Services.AddSingleton<ServicioPedidosEnMemoria>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var pedidos = app.MapGroup("/pedidos");

pedidos.MapGet("/", async (ServicioPedidosEnMemoria servicio) =>
{
    var resultado = await servicio.ObtenerTodos();

    return Results.Ok(resultado);
});

pedidos.MapGet("/{id:int}", async (int id, ServicioPedidosEnMemoria servicio) =>
{
    var pedido = await servicio.ObtenerPorId(id);

    if (pedido is null)
    {
        return Results.NotFound();
    }

    return Results.Ok(pedido);
});


pedidos.MapPost("/", async (CrearPedidoDto dto, ServicioPedidosEnMemoria servicio,
    IHttpClientFactory httpClientFactory, CancellationToken cancellationToken,
    ILogger<Program> logger, IConfiguration configuration) =>
{

    var maximoProductos = configuration.GetValue<int>("Pedidos:MaximoProductos");
    logger.LogInformation("El máximo permitido de productos es {maximoProductos}", maximoProductos);


    if (dto.Detalles is null || dto.Detalles.Count == 0)
    {
        return Results.BadRequest("El pedido debe contener productos.");
    }

    logger.LogInformation("Creando un pedido de {count} artículos", dto.Detalles.Count);

    var cliente = httpClientFactory.CreateClient("Catalogo");

    var detalles = new List<DetallePedido>();

    try
    {

        foreach (var item in dto.Detalles)
        {
            using var respuesta = await cliente.GetAsync($"/productos/{item.ProductoId}", cancellationToken);

            if (respuesta.StatusCode == HttpStatusCode.NotFound)
            {
                return Results.BadRequest($"El producto {item.ProductoId} no existe.");
            }

            if (!respuesta.IsSuccessStatusCode)
            {
                return Results.Problem("No fue posible consultar el catálogo.", statusCode: StatusCodes.Status502BadGateway);
            }

            var producto = await respuesta.Content.ReadFromJsonAsync<ProductoCatalogoDto>(cancellationToken);

            if (producto is null)
            {
                return Results.Problem("Catálogo devolvió una respuesta inválida.", statusCode: StatusCodes.Status502BadGateway);
            }

            detalles.Add(new DetallePedido
            {
                ProductoId = producto.Id,
                NombreProducto = producto.Nombre,
                Cantidad = item.Cantidad,
                PrecioUnitario = producto.Precio
            });
        }
    }
    catch (OperationCanceledException ex)
       when (!cancellationToken.IsCancellationRequested)
    {
        logger.LogError(ex, ex.Message);
        return Results.Problem(
           "Catálogo tardó demasiado tiempo en responder.",
           statusCode: StatusCodes.Status504GatewayTimeout);
    }


    var pedido = await servicio.Crear(detalles);

    return Results.Created($"/pedidos/{pedido.Id}", pedido);
});

app.MapDefaultEndpoints();

app.Run();