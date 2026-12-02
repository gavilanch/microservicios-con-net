using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver();

builder.AddServiceDefaults();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddFixedWindowLimiter("limite-api", config =>
    {
        config.PermitLimit = 20;
        config.Window = TimeSpan.FromSeconds(10);
        config.QueueLimit = 0;
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("cors-frontend", policy =>
    {
        policy.WithOrigins("https://localhost:7200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});



var app = builder.Build();

app.UseCors();

app.UseRateLimiter();

app.MapReverseProxy();

app.MapDefaultEndpoints();

app.Run();
