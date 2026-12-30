using Microsoft.EntityFrameworkCore;
using Notificaciones;
using Notificaciones.Datos;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("notificacionesdb");
if (connectionString is null && !EF.IsDesignTime)
    throw new InvalidOperationException("No se encontró la cadena de conexión.");

builder.Services.AddDbContext<NotificacionesDbContext>(options =>
{
    options.UseSqlServer(connectionString);
});

builder.EnrichSqlServerDbContext<NotificacionesDbContext>();

builder.AddRabbitMQClient("rabbitmq");

builder.Services.AddSingleton<ServicioNotificaciones>();

builder.Services.AddHostedService<ConsumidorPedidoCreado>();

builder.AddServiceDefaults();

//builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
