using AppHost1;
using Aspire.Hosting.Azure;
using Azure.Provisioning.AppContainers;
using Azure.Provisioning.Storage;
using Microsoft.Extensions.DependencyInjection;

var builder = DistributedApplication.CreateBuilder(args);
var local = builder.ExecutionContext.IsRunMode;

var rabbitmq = builder.AddRabbitMQ("rabbitmq")
    .WithManagementPlugin()
    .WithDataVolume();


var redis = builder.AddRedis("redis");

var sqlServer = builder.AddAzureSqlServer("sql")
    .RunAsContainer(sql => sql
        .WithPassword(builder.AddParameter("passwordSQL", new GenerateParameterDefault
        {
            MinLength = 24,
            MinUpper = 1,
            MinLower = 1,
            MinNumeric = 1,
            MinSpecial = 1
        }, secret: true, persist: true))
        .WithDataVolume());


var catalogoDB = sqlServer.AddDatabase("catalogodb", "CatalogoDB");
var pedidosDB = sqlServer.AddDatabase("pedidosdb", "PedidosDB");
var notificacionesDB = sqlServer.AddDatabase("notificacionesdb", "NotificacionesDB");

var almacenamientoSaga = builder.AddAzureStorage("saga-storage")
    .RunAsEmulator(emulador => emulador.WithDataVolume());

var saga = builder.AddAzureFunctionsProject("saga-pedidos", "../SagaPedidos.Functions/SagaPedidos.Functions.csproj")
    .WithHostStorage(almacenamientoSaga)
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq);

var catalogo = builder.AddDotnetProject("catalogo", "../Catalogo.API/Catalogo.API.csproj")
                .WithReference(catalogoDB)
                .WaitFor(catalogoDB)
                .WithReference(redis)
                .WaitFor(redis);


var pedidos = builder.AddDotnetProject("pedidos", "../Pedidos.API/Pedidos.API.csproj")
    .WithHttpHealthCheck("/health")
        .WithReference(catalogo)
        .WithReference(pedidosDB)
        .WaitFor(pedidosDB)
        .WithReference(rabbitmq)
        .WithEnvironment("Saga__Url", saga.GetEndpoint("http"));


var gateway = builder.AddDotnetProject("gateway", "../Gateway/Gateway.csproj")
    .WithExternalHttpEndpoints()
    .WithReference(catalogo)
    .WithReference(pedidos);

var tienda = builder.AddDotnetProject("tienda", "../TiendaMVC/TiendaMVC.csproj")
    .WithExternalHttpEndpoints()
    .WithReference(gateway);
    


var notificaciones = builder.AddDotnetProject("notificaciones", "../Notificaciones/Notificaciones.csproj")
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq)
    .WithReference(notificacionesDB)
    .WaitFor(notificacionesDB);

var inventario = builder.AddDotnetProject("inventario", "../Inventario.API/Inventario.API.csproj")
    .WithEnvironment("Saga__Url", saga.GetEndpoint("http"))
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq);

var pagos = builder.AddDotnetProject("pagos", "../Pagos.API/Pagos.API.csproj")
    .WithEnvironment("Saga__Url", saga.GetEndpoint("http"))
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq);

if (local)
{
    // Código local

    var keycloak = builder.AddKeycloak("keycloak", 8080)
        .WithDataVolume();

    var autenticacion_authority = builder.AddParameter("Autenticacion-Authority");
    var autenticacion_clientId = builder.AddParameter("Autenticacion-ClientId");
    var autenticacion_clientSecret = builder.AddParameter("Autenticacion-ClientSecret", secret: true);

    tienda.WithReference(keycloak)
    .WaitFor(keycloak)
    .WithEnvironment("Autenticacion__Authority", autenticacion_authority)
    .WithEnvironment("Autenticacion__ClientId", autenticacion_clientId)
    .WithEnvironment("Autenticacion__ClientSecret", autenticacion_clientSecret);

    catalogo.AddEFMigrationsWithIsolatedEnvironment("catalogos-migration").RunDatabaseUpdateOnStart();
    notificaciones.AddEFMigrationsWithIsolatedEnvironment("notificaciones-migration").RunDatabaseUpdateOnStart();
    pedidos.AddEFMigrationsWithIsolatedEnvironment("pedidos-migration").RunDatabaseUpdateOnStart();

}
else
{
    // Código para despliegue

    builder.AddAzureContainerAppEnvironment("microventas");
    builder.Services.Configure<AzureProvisioningOptions>(opciones =>
     opciones.ProvisioningBuildOptions.InfrastructureResolvers.Insert(0, new PermisosSql(sqlServer.Resource)));

    catalogo.PublicarMigraciones("catalogos-migration", catalogoDB);
    pedidos.PublicarMigraciones("pedidos-migration", pedidosDB);
    notificaciones.PublicarMigraciones("notificaciones-migration", notificacionesDB);

    var secretoTienda = builder.AddParameter("tienda-secret", new GenerateParameterDefault { MinLength = 40, Special = false }, secret: true);
    var secretoPedidos = builder.AddParameter("pedidos-secret", new GenerateParameterDefault { MinLength = 40, Special = false }, secret: true);

    var keycloakDB = sqlServer.AddDatabase("keycloakdb", "KeycloakDB");
    var identidadKeycloak = builder.AddAzureUserAssignedIdentity("identidad-keycloak");

    var urlJdbc = ReferenceExpression.Create(
    $"{keycloakDB.Resource.JdbcConnectionString};authentication=ActiveDirectoryManagedIdentity;msiClientId={identidadKeycloak.Resource.ClientId}");

    var keycloak = builder.AddDockerfile("keycloak", "Keycloak")
                           .WithAzureUserAssignedIdentity(identidadKeycloak)
                           .WithReference(keycloakDB)
                           .WithEnvironment("KC_DB_URL", urlJdbc)
                           .WithHttpEndpoint(targetPort: 8080)
                           .WithExternalHttpEndpoints()
                           .WithEnvironment("KC_PROXY_HEADERS", "xforwarded")
                           .WithEnvironment("TIENDA_URL", tienda.GetEndpoint("https"))
                           .WithEnvironment("TIENDA_SECRET", secretoTienda)
                           .WithEnvironment("PEDIDOS_SECRET", secretoPedidos);

    var urlKeycloak = keycloak.GetEndpoint("http");
    keycloak.WithEnvironment("KC_HOSTNAME", urlKeycloak);
    var autoridad = ReferenceExpression.Create($"{urlKeycloak}/realms/comercio");

    tienda.WithEnvironment("Autenticacion__Authority", autoridad)
               .WithEnvironment("Autenticacion__ClientId", "tienda")
               .WithEnvironment("Autenticacion__ClientSecret", secretoTienda);


    catalogo.WithEnvironment("Autenticacion__Authority", autoridad)
    .WithEnvironment("Autenticacion__Audience", "catalogo-api");

    pedidos.WithEnvironment("Autenticacion__Authority", autoridad)
    .WithEnvironment("Autenticacion__Audience", "pedidos-api")
    .WithEnvironment("Keycloak__TokenEndpoint", $"{autoridad}/protocol/openid-connect/token")
    .WithEnvironment("Keycloak__ClientId", "pedidos-servicio")
    .WithEnvironment("Keycloak__ClientSecret", secretoPedidos)
    .WithEnvironment("CatalogoURL", "https+http://catalogo");


    var identidadSaga = builder.AddAzureUserAssignedIdentity("identidad-saga");
    var claveSaga = builder.AddParameter("saga-function-key", new GenerateParameterDefault { MinLength = 40, Special = false }, secret: true);
    var claveMaestra = builder.AddParameter("saga-master-key", new GenerateParameterDefault { MinLength = 40, Special = false }, secret: true);
    var claveDurable = builder.AddParameter("saga-durable-key", new GenerateParameterDefault { MinLength = 40, Special = false }, secret: true);

    saga.WithAzureUserAssignedIdentity(identidadSaga)
    .WithEnvironment("AzureWebJobsSecretStorageType", "containerapps")
    .WithEnvironment("WEBSITE_HOSTNAME", saga.GetEndpoint("http").Property(EndpointProperty.Host))
    .WithEnvironment("AzureWebJobsStorage__credential", "managedidentity")
    .WithEnvironment("AzureWebJobsStorage__clientId", identidadSaga.Resource.ClientId)
    .WithRoleAssignments(almacenamientoSaga, StorageBuiltInRole.StorageBlobDataOwner,
        StorageBuiltInRole.StorageQueueDataContributor, StorageBuiltInRole.StorageTableDataContributor);

    pedidos.WithEnvironment("Saga__FunctionKey", claveSaga);
    inventario.WithEnvironment("Saga__FunctionKey", claveSaga);
    pagos.WithEnvironment("Saga__FunctionKey", claveSaga);

    tienda.PublishAsAzureContainerApp((_, app) => UnaReplica(app));
    pedidos.PublishAsAzureContainerApp((_, app) => UnaReplica(app));
    inventario.PublishAsAzureContainerApp((_, app) => UnaReplica(app));
    pagos.PublishAsAzureContainerApp((_, app) => UnaReplica(app));
    notificaciones.PublishAsAzureContainerApp((_, app) => UnaReplica(app));

    rabbitmq.PublishAsAzureContainerApp((_, app) =>
    {
        UnaReplica(app);

        app.Template.Volumes.Single().Value!.MountOptions = "uid=999,gid=999,dir_mode=0700,file_mode=0600";
    });

    redis.PublishAsAzureContainerApp((_, app) => UnaReplica(app));

    keycloak.PublishAsAzureContainerApp((_, app) =>
    {
        UnaReplica(app);
        app.Template.Containers[0].Value!.Probes.Add(new ContainerAppProbe
        {
            ProbeType = ContainerAppProbeType.Startup,
            TcpSocket = new ContainerAppTcpSocketRequestInfo { Port = 8080 },
            PeriodSeconds = 45,
            FailureThreshold = 10
        });
    });

    saga.PublishAsAzureContainerApp((infra, app) =>
    {
        UnaReplica(app);
        var volumen = new ContainerAppVolume
        {
            Name = "functions-keys",
            StorageType = ContainerAppStorageType.Secret
        };

        AgregarClave("host-function-default", "host.function.default", claveSaga);
        AgregarClave("host-master", "host.master", claveMaestra);
        AgregarClave("host-systemkey-durabletask", "host.systemKey.durabletask_extension", claveDurable);

        app.Template.Volumes.Add(volumen);
        app.Template.Containers[0].Value!.VolumeMounts.Add(new ContainerAppVolumeMount
        {
            VolumeName = volumen.Name,
            MountPath = "/run/secrets/functions-keys"
        });

        void AgregarClave(string nombre, string archivo, IResourceBuilder<ParameterResource> clave)
        {
            app.Configuration.Secrets.Add(new ContainerAppWritableSecret
            {
                Name = nombre,
                Value = clave.AsProvisioningParameter(infra)
            });
            volumen.Secrets.Add(new SecretVolumeItem { SecretRef = nombre, Path = archivo });
        }
    });
}


builder.Build().Run();


static void UnaReplica(ContainerApp app)
{
    app.Template.Scale.MinReplicas = 1;
    app.Template.Scale.MaxReplicas = 1;
}

