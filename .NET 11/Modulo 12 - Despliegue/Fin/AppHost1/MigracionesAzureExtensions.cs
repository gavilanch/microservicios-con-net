using AppHost1;
using Aspire.Hosting.Azure;
using Aspire.Hosting.Pipelines;
using Azure;
using Azure.Core;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.AppContainers;
using Azure.ResourceManager.AppContainers.Models;
using Microsoft.Extensions.Logging;

internal static class MigracionesAzureExtensions
{
    public static void PublicarMigraciones(this IResourceBuilder<IDotnetProgramResource> proyecto,
        string nombre, IResourceBuilder<AzureSqlDatabaseResource> baseDatos)
    {
        var job = proyecto.AddEFMigrationsWithIsolatedEnvironment(nombre)
            .WithReference(baseDatos)
            .WaitFor(baseDatos)
            .PublishAsMigrationBundle(publishContainer: true, baseImage: "mcr.microsoft.com/dotnet/aspnet:11.0")
            .PublishAsAzureContainerAppJob();

        var paso = $"migrar-{proyecto.Resource.Name}";
        job.WithPipelineStepFactory(paso, ctx => EjecutarJob(nombre, baseDatos.Resource.Parent, ctx));
        job.WithPipelineConfiguration(ctx =>
        {
            var desplegar = ctx.Steps.SingleOrDefault(p => p.Name == $"provision-{proyecto.Resource.Name}-containerapp");
            if (desplegar is null) return;

            var migrar = ctx.Steps.Single(p => p.Name == paso);
            migrar.DependsOn(ctx.Steps.Single(p => p.Name == $"provision-{nombre}-containerapp"));
            desplegar.DependsOn(migrar);
        });
    }

    private static async Task EjecutarJob(string nombre, AzureSqlServerResource servidor,
        PipelineStepContext ctx)
    {
        // En MicroVentas SQL y los Jobs se aprovisionan en el mismo grupo de recursos.
        var idServidor = new ResourceIdentifier(servidor.Id.Value!);
        var idJob = ContainerAppJobResource.CreateResourceIdentifier(
            idServidor.SubscriptionId!, idServidor.ResourceGroupName!, nombre);
        var job = new ArmClient(new AzureCliCredential()).GetContainerAppJobResource(idJob);
        var ct = ctx.CancellationToken;
        var inicio = await job.StartAsync(WaitUntil.Completed, cancellationToken: ct);
        var ejecucion = inicio.Value.Name;
        ctx.Logger.LogInformation("Esperando la ejecución {Ejecucion} de {Job}.", ejecucion, nombre);

        // Consultamos la ejecución que acabamos de iniciar, aunque haya otros despliegues.
        for (var intento = 0; intento < 360; intento++)
        {
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
            JobExecutionRunningState? estado;
            try
            {
                var resultado = await job.GetContainerAppJobExecutionAsync(ejecucion, ct);
                estado = resultado.Value.Data.Status;
            }
            catch (RequestFailedException ex) when (ex.Status == 404 && intento < 6)
            {
                // Azure puede tardar unos segundos en mostrar la ejecución recién creada.
                continue;
            }
            if (estado == JobExecutionRunningState.Succeeded) return;
            if (estado == JobExecutionRunningState.Failed || estado == JobExecutionRunningState.Stopped ||
                estado == JobExecutionRunningState.Degraded)
                throw new InvalidOperationException($"La ejecución {ejecucion} de {nombre} terminó con estado {estado}.");
        }

        throw new TimeoutException($"La ejecución {ejecucion} de {nombre} no terminó a tiempo. Revisa el Job en Azure.");
    }
}
