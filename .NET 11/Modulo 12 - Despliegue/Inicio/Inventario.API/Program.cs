using Inventario.API.Servicios;
using Mensajeria.Saga;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.AddServiceDefaults();

builder.Services.AddClienteSaga(builder.Configuration);
builder.AddRabbitMQClient("rabbitmq");
builder.Services.AddHostedService<ConsumidorReserva>();
builder.Services.AddHostedService<ConsumidorLiberacion>();


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapDefaultEndpoints();

app.Run();

