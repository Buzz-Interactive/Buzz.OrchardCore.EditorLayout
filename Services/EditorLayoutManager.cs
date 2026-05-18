using System.Collections.Generic;
using System.Threading.Tasks;
using Buzz.OrchardCore.EditorLayout.Models;

namespace Buzz.OrchardCore.EditorLayout.Services;

public sealed class EditorLayoutManager
{
    private readonly IEditorLayoutStore _store;

    public EditorLayoutManager(IEditorLayoutStore store)
    {
        _store = store;
    }

    public async Task<EditorLayoutSettings> GetEditorLayoutAsync(string contentType)
    {
        var document = await _store.GetEditorLayoutsAsync();
        document.EditorLayouts.TryGetValue(contentType, out var settings);
        return settings;
    }

    public async Task<IReadOnlyDictionary<string, EditorLayoutSettings>> GetAllEditorLayoutsAsync()
    {
        var document = await _store.GetEditorLayoutsAsync();
        return document.EditorLayouts;
    }

    public async Task UpdateEditorLayoutAsync(string contentType, EditorLayoutSettings settings)
    {
        var document = await _store.LoadEditorLayoutsAsync();
        document.EditorLayouts[contentType] = settings;
        await _store.SaveEditorLayoutsAsync(document);
    }

    public async Task RemoveEditorLayoutAsync(string contentType)
    {
        var document = await _store.LoadEditorLayoutsAsync();

        if (document.EditorLayouts.Remove(contentType))
        {
            await _store.SaveEditorLayoutsAsync(document);
        }
    }
}
