using System.Text.Json;
using System.Threading.Tasks;
using System.Text.Json.Nodes;
using Buzz.OrchardCore.EditorLayout.Services;
using Microsoft.Extensions.Options;
using OrchardCore.Deployment;
using OrchardCore.Json;

namespace Buzz.OrchardCore.EditorLayout.Deployment;

public sealed class EditorLayoutDeploymentSource
    : DeploymentSourceBase<EditorLayoutDeploymentStep>
{
    private readonly EditorLayoutManager _editorLayoutManager;
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    public EditorLayoutDeploymentSource(
        EditorLayoutManager editorLayoutManager,
        IOptions<DocumentJsonSerializerOptions> jsonSerializerOptions)
    {
        _editorLayoutManager = editorLayoutManager;
        _jsonSerializerOptions = jsonSerializerOptions.Value.SerializerOptions;
    }

    protected override async Task ProcessAsync(EditorLayoutDeploymentStep step, DeploymentPlanResult result)
    {
        var editorLayouts = await _editorLayoutManager.GetAllEditorLayoutsAsync();

        var editorLayoutsObject = new JsonObject();

        foreach (var layout in editorLayouts)
        {
            editorLayoutsObject[layout.Key] = JObject.FromObject(layout.Value, _jsonSerializerOptions);
        }

        result.Steps.Add(new JsonObject
        {
            ["name"] = "EditorLayouts",
            ["EditorLayouts"] = editorLayoutsObject,
        });
    }
}
