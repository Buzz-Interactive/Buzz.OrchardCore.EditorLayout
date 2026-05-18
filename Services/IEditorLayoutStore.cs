using System.Threading.Tasks;
using Buzz.OrchardCore.EditorLayout.Models;

namespace Buzz.OrchardCore.EditorLayout.Services;

public interface IEditorLayoutStore
{
    Task<EditorLayoutDocument> LoadEditorLayoutsAsync();
    Task<EditorLayoutDocument> GetEditorLayoutsAsync();
    Task SaveEditorLayoutsAsync(EditorLayoutDocument document);
}
