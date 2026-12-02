var builder = DistributedApplication.CreateBuilder(args);

var maximoProductos = builder.AddParameter("maximo-productos");

var llaveIA = builder.AddParameter("llave-ia", secret: true);

var catalogo = builder.AddDotnetProject("catalogo", "../Catalogo.API/Catalogo.API.csproj")
    .WithEnvironment("llaveIA", llaveIA);

builder.AddDotnetProject("pedidos", "../Pedidos.API/Pedidos.API.csproj")
        .WithReference(catalogo)
        .WithEnvironment("Pedidos__MaximoProductos", maximoProductos)
        .WithEnvironment("llaveIA", llaveIA);


builder.Build().Run();
