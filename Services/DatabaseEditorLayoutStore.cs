using System.Threading.Tasks;
using Buzz.OrchardCore.EditorLayout.Models;
using OrchardCore.Documents;

namespace Buzz.OrchardCore.EditorLayout.Services;

public sealed class DatabaseEditorLayoutStore : IEditorLayoutStore
{
    private readonly IDocumentManager<EditorLayoutDocument> _documentManager;

    public DatabaseEditorLayoutStore(IDocumentManager<EditorLayoutDocument> documentManager)
    {
        _documentManager = documentManager;
    }

    public Task<EditorLayoutDocument> LoadEditorLayoutsAsync()
        => _documentManager.GetOrCreateMutableAsync();

    public Task<EditorLayoutDocument> GetEditorLayoutsAsync()
        => _documentManager.GetOrCreateImmutableAsync();

    public Task SaveEditorLayoutsAsync(EditorLayoutDocument document)
        => _documentManager.UpdateAsync(document);
}
