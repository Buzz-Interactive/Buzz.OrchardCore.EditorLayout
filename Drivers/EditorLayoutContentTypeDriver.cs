using System.Threading.Tasks;
using Buzz.OrchardCore.EditorLayout.Services;
using Buzz.OrchardCore.EditorLayout.ViewModels;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentTypes.Editors;
using OrchardCore.DisplayManagement.Handlers;
using OrchardCore.DisplayManagement.Views;

namespace Buzz.OrchardCore.EditorLayout.Drivers;

public sealed class EditorLayoutContentTypeDriver : ContentTypeDefinitionDisplayDriver
{
    private readonly EditorLayoutManager _editorLayoutManager;

    public EditorLayoutContentTypeDriver(EditorLayoutManager editorLayoutManager)
    {
        _editorLayoutManager = editorLayoutManager;
    }

    public override async Task<IDisplayResult> EditAsync(ContentTypeDefinition contentTypeDefinition, BuildEditorContext context)
    {
        var settings = await _editorLayoutManager.GetEditorLayoutAsync(contentTypeDefinition.Name);

        return Initialize<EditorLayoutButtonViewModel>("EditorLayoutButton", model =>
        {
            model.ContentType = contentTypeDefinition.Name;
            model.IsEnabled = settings?.IsEnabled ?? false;
        }).Location("Content:15");
    }
}
