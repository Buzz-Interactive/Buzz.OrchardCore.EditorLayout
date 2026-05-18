using System.Collections.Generic;

namespace Buzz.OrchardCore.EditorLayout.ViewModels;

public class EditorLayoutViewModel
{
    public string ContentType { get; set; }
    public string ContentTypeDisplayName { get; set; }
    public bool IsEnabled { get; set; }
    public string LayoutJson { get; set; }
    public string DefaultLayoutJson { get; set; }
    public List<AvailableLayoutItem> AvailableItems { get; set; } = [];
    public int ActiveTabIndex { get; set; }
}

public class AvailableLayoutItem
{
    public string ShapeType { get; set; }
    public string Differentiator { get; set; }
    public string DisplayName { get; set; }
    public string ItemType { get; set; }
    public string ParentPartName { get; set; }
}

public class EditorLayoutButtonViewModel
{
    public string ContentType { get; set; }
    public bool IsEnabled { get; set; }
}
