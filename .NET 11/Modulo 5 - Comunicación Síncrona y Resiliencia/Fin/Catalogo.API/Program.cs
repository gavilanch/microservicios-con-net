using Catalogo.API.Datos;
using Catalogo.API.DTOs;
using Catalogo.API.Entidades;
using Catalogo.API.Servicios;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("catalogodb") ?? throw new InvalidOperationException("No se encontró la cadena de conexión.");

builder.Services.AddDbContext<CatalogoDbContext>(options =>
{
    options.UseSqlServer(connectionString);
});

builder.EnrichSqlServerDbContext<CatalogoDbContext>();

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

productos.MapGet("/", async (CatalogoDbContext db) =>
{
    var productos = await db.Productos.AsNoTracking().ToListAsync();

    return Results.Ok(productos);
});

productos.MapGet("/{id:int}", async (int id, CatalogoDbContext db,
    ILogger<Program> logger, CancellationToken cancellationToken) =>
{
    logger.LogInformation("Consultando producto {id} en Catálogo", id);

    await Task.Delay(2000);

    //logger.LogInformation($"{DateTime.UtcNow:hh:mm:ss}");

    return Results.Problem("problema", statusCode: StatusCodes.Status503ServiceUnavailable);

    await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);

    var producto = await db.Productos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);

    if (producto is null)
    {
        logger.LogInformation("El producto {id} no fue encontrado", id);
        return Results.NotFound();
    }

    return Results.Ok(producto);
});

productos.MapPost("/",
    async (CrearProductoDTO dto, CatalogoDbContext db) =>
    {
        var producto = new Producto
        {
            Nombre = dto.Nombre,
            Descripcion = dto.Descripcion,
            Precio = dto.Precio
        };

        db.Productos.Add(producto);

        await db.SaveChangesAsync();

        return Results.Created(
            $"/productos/{producto.Id}",
            producto);
    });


app.MapDefaultEndpoints();


app.Run();

