using AppHost1;

var builder = DistributedApplication.CreateBuilder(args);

var passwordSQL = builder.AddParameter("passwordSQL", secret: true);

var sqlServer = builder.AddSqlServer("sql", password: passwordSQL).WithDataVolume();

var catalogoDB = sqlServer.AddDatabase("catalogodb", "CatalogoDB");

var pedidosDB = sqlServer.AddDatabase("pedidosdb", "PedidosDB");

var catalogo = builder.AddDotnetProject("catalogo", "../Catalogo.API/Catalogo.API.csproj")
                .WithReference(catalogoDB)
                .WaitFor(catalogoDB);

catalogo.AddEFMigrationsWithIsolatedEnvironment("catalogos-migration").RunDatabaseUpdateOnStart();

var pedidos = builder.AddDotnetProject("pedidos", "../Pedidos.API/Pedidos.API.csproj")
        .WithReference(catalogo)
        .WithReference(pedidosDB)
        .WaitFor(pedidosDB);

pedidos.AddEFMigrationsWithIsolatedEnvironment("pedidos-migration").RunDatabaseUpdateOnStart();

var gateway = builder.AddDotnetProject("gateway", "../Gateway/Gateway.csproj")
    .WithExternalHttpEndpoints()
    .WithReference(catalogo)
    .WithReference(pedidos);

builder.AddDotnetProject("tienda", "../TiendaMVC/TiendaMVC.csproj")
    .WithExternalHttpEndpoints()
    .WithReference(gateway);

builder.Build().Run();
