using Aspire.Hosting.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace AppHost1;

internal static class EFMigrationExtensions
{
    public static IResourceBuilder<EFMigrationResource> AddEFMigrationsWithIsolatedEnvironment(
        this IResourceBuilder<IDotnetProgramResource> project, string name)
    {
        var migrations = project.AddEFMigrations(name);

        var annotations = project.Resource.Annotations;
        for (var i = 0; i < annotations.Count; i++)
        {
            if (annotations[i] is EnvironmentCallbackAnnotation callback)
            {
                annotations[i] = new EnvironmentCallbackAnnotation(callback.Callback);
            }
        }

        return migrations;
    }
}
