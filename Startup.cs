using System;
using Buzz.OrchardCore.EditorLayout.Controllers;
using Buzz.OrchardCore.EditorLayout.Deployment;
using Buzz.OrchardCore.EditorLayout.Drivers;
using Buzz.OrchardCore.EditorLayout.Recipes;
using Buzz.OrchardCore.EditorLayout.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrchardCore.Admin;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.Deployment;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.Modules;
using OrchardCore.Mvc.Core.Utilities;
using OrchardCore.Recipes;

namespace Buzz.OrchardCore.EditorLayout;

public class Startup : StartupBase
{
    private readonly AdminOptions _adminOptions;

    public Startup(IOptions<AdminOptions> adminOptions)
    {
        _adminOptions = adminOptions.Value;
    }

    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<IEditorLayoutStore, DatabaseEditorLayoutStore>();
        services.AddScoped<EditorLayoutManager>();
        services.AddScoped<IEditorLayoutDiscoveryState, EditorLayoutDiscoveryState>();
        services.AddScoped<EditorShapeDiscoveryService>();
        services.AddScoped<EditorLayoutDefaultBuilder>();
        services.AddScoped<IShapePlacementProvider, EditorLayoutPlacementProvider>();
        services.AddScoped<IContentTypeDefinitionDisplayDriver, EditorLayoutContentTypeDriver>();
        services.AddShapeTableProvider<EditorLayoutColumnShapes>();
        services.AddShapeAttributes<EditorLayoutColumnShapes>();

        services.AddRecipeExecutionStep<EditorLayoutStep>();
    }

    public override void Configure(IApplicationBuilder builder, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        var adminControllerName = typeof(AdminController).ControllerName();

        routes.MapAreaControllerRoute(
            name: "EditorLayoutEdit",
            areaName: "Buzz.OrchardCore.EditorLayout",
            pattern: _adminOptions.AdminUrlPrefix + "/EditorLayout/Edit/{contentType}",
            defaults: new { controller = adminControllerName, action = nameof(AdminController.Edit) }
        );
    }
}

[RequireFeatures("OrchardCore.Deployment")]
public class DeploymentStartup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddDeployment<EditorLayoutDeploymentSource, EditorLayoutDeploymentStep, EditorLayoutDeploymentStepDriver>();
    }
}
