using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Buzz.OrchardCore.EditorLayout.Models;
using Buzz.OrchardCore.EditorLayout.Services;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;

namespace Buzz.OrchardCore.EditorLayout.Recipes;

public sealed class EditorLayoutStep : NamedRecipeStepHandler
{
    private readonly EditorLayoutManager _editorLayoutManager;

    public EditorLayoutStep(EditorLayoutManager editorLayoutManager)
        : base("EditorLayouts")
    {
        _editorLayoutManager = editorLayoutManager;
    }

    protected override async Task HandleAsync(RecipeExecutionContext context)
    {
        if (context.Step.TryGetPropertyValue("EditorLayouts", out var jsonNode) && jsonNode is JsonObject editorLayouts)
        {
            foreach (var property in editorLayouts)
            {
                var value = property.Value?.ToObject<EditorLayoutSettings>();
                if (value is null)
                {
                    continue;
                }

                await _editorLayoutManager.UpdateEditorLayoutAsync(property.Key, value);
            }
        }
    }
}
