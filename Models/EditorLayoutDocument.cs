using System;
using System.Collections.Generic;
using OrchardCore.Data.Documents;

namespace Buzz.OrchardCore.EditorLayout.Models;

public class EditorLayoutDocument : Document
{
    public Dictionary<string, EditorLayoutSettings> EditorLayouts { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
