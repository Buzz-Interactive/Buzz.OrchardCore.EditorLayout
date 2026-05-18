using System.Threading.Tasks;
using OrchardCore.Deployment;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;

namespace Buzz.OrchardCore.EditorLayout.Deployment;

public sealed class EditorLayoutDeploymentStepDriver : DisplayDriver<DeploymentStep, EditorLayoutDeploymentStep>
{
    public override Task<IDisplayResult> DisplayAsync(EditorLayoutDeploymentStep step, BuildDisplayContext context)
    {
        return
            CombineAsync(
                View("EditorLayoutDeploymentStep_Summary", step).Location("Summary", "Content"),
                View("EditorLayoutDeploymentStep_Thumbnail", step).Location("Thumbnail", "Content")
            );
    }

    public override IDisplayResult Edit(EditorLayoutDeploymentStep step, BuildEditorContext context)
    {
        return View("EditorLayoutDeploymentStep_Edit", step).Location("Content");
    }
}
