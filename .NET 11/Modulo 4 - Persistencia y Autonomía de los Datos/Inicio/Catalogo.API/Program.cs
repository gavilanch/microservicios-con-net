using Catalogo.API.Servicios;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.AddServiceDefaults();

builder.Services.AddSingleton<ServicioCatalogoEnMemoria>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var productos = app.MapGroup("/productos");

productos.MapGet("/", async (ServicioCatalogoEnMemoria catalogo) =>
{
    var resultado = await catalogo.ObtenerTodos();

    return Results.Ok(resultado);
});

productos.MapGet("/{id:int}", async (int id, ServicioCatalogoEnMemoria catalogo,
    ILogger<Program> logger) =>
{
    logger.LogInformation("Consultando producto {id} en Catálogo", id);

    var producto = await catalogo.ObtenerPorId(id);

    if (producto is null)
    {
        logger.LogInformation("El producto {id} no fue encontrado", id);
        return Results.NotFound();
    }

    return Results.Ok(producto);
});

app.MapDefaultEndpoints();


app.Run();

