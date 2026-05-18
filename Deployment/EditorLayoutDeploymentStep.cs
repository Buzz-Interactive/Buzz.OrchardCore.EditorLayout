using OrchardCore.Deployment;

namespace Buzz.OrchardCore.EditorLayout.Deployment;

/// <summary>
/// Adds editor layouts to a <see cref="DeploymentPlanResult"/>.
/// </summary>
public sealed class EditorLayoutDeploymentStep : DeploymentStep
{
    public EditorLayoutDeploymentStep()
    {
        Name = "EditorLayouts";
    }
}
