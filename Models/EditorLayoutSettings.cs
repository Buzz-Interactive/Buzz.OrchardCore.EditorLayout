using System.Collections.Generic;

namespace Buzz.OrchardCore.EditorLayout.Models;

public class EditorLayoutSettings
{
    public bool IsEnabled { get; set; }
    public List<EditorTab> Tabs { get; set; } = [];
}

public class EditorTab
{
    public string Name { get; set; }
    public string Position { get; set; }
    public List<EditorCard> Cards { get; set; } = [];
    public List<EditorColumn> Columns { get; set; } = [];
    public List<EditorLayoutItem> Items { get; set; } = [];
}

public class EditorCard
{
    public string Name { get; set; }
    public string Position { get; set; }
    public List<EditorColumn> Columns { get; set; } = [];
    public List<EditorLayoutItem> Items { get; set; } = [];
}

public class EditorColumn
{
    public string Name { get; set; }
    public string Size { get; set; }
    public string Position { get; set; }
    public List<EditorLayoutItem> Items { get; set; } = [];
}

public class EditorLayoutItem
{
    public string ShapeType { get; set; }
    public string Differentiator { get; set; }
    public string DisplayName { get; set; }
    public string ItemType { get; set; }
    public string Position { get; set; }
    public bool IsHidden { get; set; }
}
