using ContratosIntegracion;
using Mensajeria.Saga;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Pedidos.API.Datos;
using Pedidos.API.DTOs;
using Pedidos.API.Entidades;
using Pedidos.API.Servicios;
using Pedidos.API.Utilidades;
using System.Net;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("pedidosdb");

if (connectionString is null && !EF.IsDesignTime)
    throw new InvalidOperationException("No se encontró la cadena de conexión.");

builder.Services.AddDbContext<PedidosDbContext>(options =>
{
    options.UseSqlServer(connectionString);
});

builder.EnrichSqlServerDbContext<PedidosDbContext>();

builder.Services.AddHealthChecks().AddDbContextCheck<PedidosDbContext>(name: "pedidos-db");

builder.Services.AddHttpClient<ClienteToken>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones =>
    {
        opciones.Authority = builder.Configuration["Autenticacion:Authority"];
        opciones.Audience = builder.Configuration["Autenticacion:Audience"];
        opciones.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    });

builder.Services.AddAuthorization();

builder.Services.AddScoped<PublicadorEventosPedido>();

builder.Services.AddHostedService<PublicadorMensajesBandejaDeSalida>();

builder.Services.AddHostedService<ConsumidorCambioEstatus>();
builder.Services.AddClienteSaga(builder.Configuration);

builder.Services.AddHttpClient<ClienteSagaPedidos>(cliente =>
{
    cliente.BaseAddress = new Uri(builder.Configuration["Saga:Url"] ?? throw new InvalidOperationException("Falta Saga:Url."));
    if (builder.Configuration["Saga:FunctionKey"] is { Length: > 0 } clave)
        cliente.DefaultRequestHeaders.Add("x-functions-key", clave);
});


builder.AddRabbitMQClient("rabbitmq");

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.AddServiceDefaults();

builder.Services.AddHttpClient<IClienteCatalogo, ClienteCatalogo>(client =>
{
    var url = builder.Configuration["CatalogoURL"] ?? throw new InvalidOperationException("No se configuró la URL de Catálogo.");
    client.BaseAddress = new Uri(url);

});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();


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
}).RequireAuthorization();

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
}).RequireAuthorization();


pedidos.MapPost("/", async (CrearPedidoDto dto, PedidosDbContext db,
    IClienteCatalogo clienteCatalogo, CancellationToken cancellationToken,
    ILogger<Program> logger, IConfiguration configuration) =>
{
    if (dto.Detalles is null || dto.Detalles.Count == 0)
    {
        return Results.BadRequest("El pedido debe contener productos.");
    }

    logger.LogInformation("Creando un pedido de {count} articulos", dto.Detalles.Count);

    await clienteCatalogo.ConsultarEndpointProtegido(cancellationToken);

    var detalles = new List<DetallePedido>();

    try
    {
        foreach (var item in dto.Detalles)
        {
            var producto = await clienteCatalogo.ObtenerProductoPorId(item.ProductoId, cancellationToken);

            if (producto is null)
            {
                return Results.BadRequest($"El producto {item.ProductoId} no existe.");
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
    catch (HttpRequestException ex)
    {
        logger.LogError(ex, ex.Message);
        return Results.Problem(
                   "No fue posible consultar el catálogo.",
                   statusCode: StatusCodes.Status502BadGateway);
    }
    catch (OperationCanceledException ex)
       when (!cancellationToken.IsCancellationRequested)
    {
        logger.LogError(ex, ex.Message);
        return Results.Problem(
           "Catálogo tardó demasiado tiempo en responder.",
           statusCode: StatusCodes.Status504GatewayTimeout);
    }
    catch (Polly.Timeout.TimeoutRejectedException ex)
    {
        logger.LogError(ex, ex.Message);
        return Results.Problem(
           "Catálogo tardó demasiado tiempo en responder.",
           statusCode: StatusCodes.Status504GatewayTimeout);
    }
    catch (Polly.CircuitBreaker.BrokenCircuitException ex)
    {
        logger.LogError(ex, ex.Message);
        return Results.Problem("No nos pudimos comunicar con catálogo", statusCode: StatusCodes.Status504GatewayTimeout);
    }

    var strategy = db.Database.CreateExecutionStrategy();

    return await strategy.ExecuteAsync(async () =>
    {

        var pedido = new Pedido();
        pedido.Detalles = detalles;
        pedido.Total = pedido.Detalles.Sum(x => x.PrecioUnitario * x.Cantidad);

        await using var transaccion = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Pedidos.Add(pedido);
        await db.SaveChangesAsync(cancellationToken);

        var evento = new PedidoCreado(
                      EventoId: Guid.NewGuid(),
                      PedidoId: pedido.Id,
                      ClienteId: "prueba",
                      FechaCreacion: pedido.FechaCreacion
                  );

        var mensaje = new MensajeBandejaTransaccional
        {
            Tipo = nameof(PedidoCreado),
            Contenido = JsonSerializer.Serialize(evento)
        };

        var eventoIdIniciarSagaPedido = Guid.NewGuid();
        var eventoIniciarSagaPedido = new IniciarSagaPedido(eventoIdIniciarSagaPedido, pedido.Id);

        var mensajeSagaPedido = new MensajeBandejaTransaccional
        {
            Tipo = nameof(IniciarSagaPedido),
            Contenido = JsonSerializer.Serialize(eventoIniciarSagaPedido)
        };


        db.MensajesBandejaTransaccional.AddRange(mensaje, mensajeSagaPedido);
        await db.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);

        return Results.Accepted($"/pedidos/sagas/{eventoIdIniciarSagaPedido}",
                new PedidoCreadoRespuesta(pedido.Id, eventoIdIniciarSagaPedido.ToString()));
    });
}).RequireAuthorization();

pedidos.MapGet("/sagas/{instanciaId:guid}", async (Guid instanciaId, ClienteSagaPedidos saga, CancellationToken ct) =>
{
    var estado = await saga.Consultar(instanciaId, ct);
    return estado is null ? Results.NotFound() : Results.Ok(estado);
});


app.MapDefaultEndpoints();

app.Run();