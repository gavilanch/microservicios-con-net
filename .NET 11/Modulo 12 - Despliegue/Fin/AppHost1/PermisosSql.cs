using Aspire.Hosting.Azure;
using Azure.Provisioning;
using Azure.Provisioning.Primitives;
using Azure.Provisioning.Resources;

namespace AppHost1;

internal sealed class PermisosSql(AzureSqlServerResource servidor) : InfrastructureResolver
{
    public override void ResolveInfrastructure(Infrastructure infraestructura, ProvisioningBuildOptions opciones)
    {
        if (infraestructura is not AzureResourceInfrastructure { AspireResource: AzureRoleAssignmentResource permisos } || permisos.TargetAzureResource != servidor)
            return;

        var recurso = permisos.OwnerResource;
        var dbResource = recurso!.Annotations.OfType<ResourceRelationshipAnnotation>()
            .Where(relacion => relacion.Type == "Reference")
            .Select(relacion => relacion.Resource)
            .OfType<AzureSqlDatabaseResource>()
            .Where(db => db.Parent == servidor)
            .Distinct()
            .Single();

        var scripts = infraestructura.GetProvisionableResources().OfType<AzurePowerShellScript>().ToList();
        var nombreBase = dbResource.DatabaseName;
        var permitido = scripts.SingleOrDefault(script => script.EnvironmentVariables
            .Select(variable => variable.Value!)
            .Any(variable => variable.Name.Value == "DBNAME" && variable.Value.Value == nombreBase));

        foreach (var script in scripts)
        {
            if (script != permitido)
                infraestructura.Remove(script);
        }
    }
}
