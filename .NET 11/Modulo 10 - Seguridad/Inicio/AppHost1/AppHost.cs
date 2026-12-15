using AppHost1;

var builder = DistributedApplication.CreateBuilder(args);

var rabbitmq = builder.AddRabbitMQ("rabbitmq")
    .WithManagementPlugin()
    .WithDataVolume();

var redis = builder.AddRedis("redis");

var passwordSQL = builder.AddParameter("passwordSQL", secret: true);

var sqlServer = builder.AddSqlServer("sql", password: passwordSQL).WithDataVolume();

var catalogoDB = sqlServer.AddDatabase("catalogodb", "CatalogoDB");
var pedidosDB = sqlServer.AddDatabase("pedidosdb", "PedidosDB");
var notificacionesDB = sqlServer.AddDatabase("notificacionesdb", "NotificacionesDB");

var catalogo = builder.AddDotnetProject("catalogo", "../Catalogo.API/Catalogo.API.csproj")
                .WithReference(catalogoDB)
                .WaitFor(catalogoDB)
                .WithReference(redis)
                .WaitFor(redis);

catalogo.AddEFMigrationsWithIsolatedEnvironment("catalogos-migration").RunDatabaseUpdateOnStart();

var pedidos = builder.AddDotnetProject("pedidos", "../Pedidos.API/Pedidos.API.csproj")
        .WithReference(catalogo)
        .WithReference(pedidosDB)
        .WaitFor(pedidosDB)
        .WithReference(rabbitmq);

pedidos.AddEFMigrationsWithIsolatedEnvironment("pedidos-migration").RunDatabaseUpdateOnStart();

var gateway = builder.AddDotnetProject("gateway", "../Gateway/Gateway.csproj")
    .WithExternalHttpEndpoints()
    .WithReference(catalogo)
    .WithReference(pedidos);

builder.AddDotnetProject("tienda", "../TiendaMVC/TiendaMVC.csproj")
    .WithExternalHttpEndpoints()
    .WithReference(gateway);

var notificaciones = builder.AddDotnetProject("notificaciones", "../Notificaciones/Notificaciones.csproj")
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq)
    .WithReference(notificacionesDB)
    .WaitFor(notificacionesDB);


notificaciones.AddEFMigrationsWithIsolatedEnvironment("notificaciones-migration").RunDatabaseUpdateOnStart();

var almacenamientoSaga = builder.AddAzureStorage("saga-storage")
    .RunAsEmulator(emulador => emulador.WithDataVolume());

var saga = builder.AddAzureFunctionsProject("saga-pedidos", "../SagaPedidos.Functions/SagaPedidos.Functions.csproj")
    .WithHostStorage(almacenamientoSaga)
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq);

pedidos.WithEnvironment("Saga__Url", saga.GetEndpoint("http"));

builder.AddDotnetProject("inventario", "../Inventario.API/Inventario.API.csproj")
    .WithEnvironment("Saga__Url", saga.GetEndpoint("http"))
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq);

builder.AddDotnetProject("pagos", "../Pagos.API/Pagos.API.csproj")
    .WithEnvironment("Saga__Url", saga.GetEndpoint("http"))
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq);



builder.Build().Run();
