using Microsoft.EntityFrameworkCore;
using Pedidos.API.Datos;
using Pedidos.API.DTOs;
using Pedidos.API.Entidades;
using Pedidos.API.Servicios;
using Pedidos.API.Utilidades;
using System.Net;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("pedidosdb") ?? throw new InvalidOperationException("No se encontró la cadena de conexión.");

builder.Services.AddDbContext<PedidosDbContext>(options =>
{
    options.UseSqlServer(connectionString);
});

builder.EnrichSqlServerDbContext<PedidosDbContext>();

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

pedidos.MapGet("/", async (PedidosDbContext db,
    CancellationToken cancellationToken
) =>
{
    var pedidos = await db.Pedidos
     .AsNoTracking()
     .Include(x => x.Detalles)
     .ToListAsync(cancellationToken);

    var dtos = pedidos.Select(x => x.ConvertirADTO()).ToList();

    return Results.Ok(dtos);
});

pedidos.MapGet("/{id:int}", async (int id, PedidosDbContext db,
    CancellationToken cancellationToken
) =>
{
    var pedido = await db.Pedidos
     .AsNoTracking()
     .Include(x => x.Detalles)
     .FirstOrDefaultAsync(
         x => x.Id == id,
         cancellationToken);

    if (pedido is null)
    {
        return Results.NotFound();
    }

    return Results.Ok(pedido.ConvertirADTO());
});


pedidos.MapPost("/", async (CrearPedidoDto dto, PedidosDbContext db,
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


    var pedido = new Pedido();
    pedido.Detalles = detalles;
    pedido.Total = pedido.Detalles.Sum(x => x.PrecioUnitario * x.Cantidad);

    db.Pedidos.Add(pedido);

    await db.SaveChangesAsync(cancellationToken);

    return Results.Created($"/pedidos/{pedido.Id}", pedido.ConvertirADTO());

});

app.MapDefaultEndpoints();

app.Run();