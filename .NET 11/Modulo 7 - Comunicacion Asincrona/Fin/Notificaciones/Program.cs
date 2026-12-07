using Notificaciones;

var builder = Host.CreateApplicationBuilder(args);

builder.AddRabbitMQClient("rabbitmq");

builder.Services.AddSingleton<ServicioNotificaciones>();

builder.Services.AddHostedService<ConsumidorPedidoCreado>();

builder.AddServiceDefaults();

//builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
