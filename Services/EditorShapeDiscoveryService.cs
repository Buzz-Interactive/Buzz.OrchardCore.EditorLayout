using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Buzz.OrchardCore.EditorLayout.ViewModels;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Display;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.ModelBinding;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.DisplayManagement.Zones;

namespace Buzz.OrchardCore.EditorLayout.Services;

public sealed class EditorShapeDiscoveryService
{
    private readonly IContentManager _contentManager;
    private readonly IContentItemDisplayManager _displayManager;
    private readonly IUpdateModelAccessor _updateModelAccessor;
    private readonly IEditorLayoutDiscoveryState _discoveryState;

    public EditorShapeDiscoveryService(
        IContentManager contentManager,
        IContentItemDisplayManager displayManager,
        IUpdateModelAccessor updateModelAccessor,
        IEditorLayoutDiscoveryState discoveryState)
    {
        _contentManager = contentManager;
        _displayManager = displayManager;
        _updateModelAccessor = updateModelAccessor;
        _discoveryState = discoveryState;
    }

    public async Task<List<AvailableLayoutItem>> DiscoverAsync(ContentTypeDefinition typeDefinition)
    {
        var contentItem = await _contentManager.NewAsync(typeDefinition.Name);

        IShape rootShape;
        _discoveryState.IsDiscovering = true;
        try
        {
            rootShape = await _displayManager.BuildEditorAsync(
                contentItem,
                _updateModelAccessor.ModelUpdater,
                isNew: true,
                groupId: string.Empty,
                htmlFieldPrefix: string.Empty);
        }
        finally
        {
            _discoveryState.IsDiscovering = false;
        }

        var partLookup = BuildPartLookup(typeDefinition);
        var seenShapes = new HashSet<IShape>();
        var seenKeys = new HashSet<(string ShapeType, string Differentiator)>();
        var items = new List<AvailableLayoutItem>();

        Walk(rootShape, partLookup, seenShapes, seenKeys, items);

        return items;
    }

    private static void Walk(
        IShape shape,
        Dictionary<string, PartInfo> partLookup,
        HashSet<IShape> seenShapes,
        HashSet<(string, string)> seenKeys,
        List<AvailableLayoutItem> items)
    {
        if (shape == null || !seenShapes.Add(shape))
        {
            return;
        }

        TryRecord(shape, partLookup, seenKeys, items);

        if (shape is Shape s)
        {
            foreach (var positioned in s.Items)
            {
                if (positioned is IShape childShape)
                {
                    Walk(childShape, partLookup, seenShapes, seenKeys, items);
                }
            }
        }

        // Zones live in Properties. Materialised zones implement IShape; ZoneOnDemand
        // placeholders also implement IShape but have no real children — skip them.
        foreach (var kvp in shape.Properties)
        {
            if (kvp.Value is IShape candidate && candidate is not ZoneOnDemand)
            {
                Walk(candidate, partLookup, seenShapes, seenKeys, items);
            }
        }
    }

    private static void TryRecord(
        IShape shape,
        Dictionary<string, PartInfo> partLookup,
        HashSet<(string, string)> seenKeys,
        List<AvailableLayoutItem> items)
    {
        var metadata = shape.Metadata;
        if (metadata == null)
        {
            return;
        }

        var shapeType = metadata.Type;
        var differentiator = metadata.Differentiator;

        if (string.IsNullOrEmpty(shapeType) || string.IsNullOrEmpty(differentiator))
        {
            return;
        }

        // Only editor shapes are placeable here.
        if (!shapeType.EndsWith("_Edit", StringComparison.Ordinal))
        {
            return;
        }

        // ContentPart_Edit is a generic wrapper that OrchardCore emits once per part
        // (ContentItemDisplayCoordinator.CreateShapeResult). The user already places the
        // real part editor shape (e.g. TitlePart_Edit with diff TitlePart), so surfacing
        // these wrappers would just duplicate every part as a meaningless "Content Part" row.
        if (shapeType == "ContentPart_Edit")
        {
            return;
        }

        if (!seenKeys.Add((shapeType, differentiator)))
        {
            return;
        }

        var item = Classify(shapeType, differentiator, partLookup);
        if (item != null)
        {
            items.Add(item);
        }
    }

    private static AvailableLayoutItem Classify(
        string shapeType,
        string differentiator,
        Dictionary<string, PartInfo> partLookup)
    {
        // Top-level part shape: differentiator equals a known part name.
        if (partLookup.TryGetValue(differentiator, out var partInfo))
        {
            return new AvailableLayoutItem
            {
                ShapeType = shapeType,
                Differentiator = differentiator,
                DisplayName = partInfo.DisplayName,
                ItemType = "Part",
                ParentPartName = null,
            };
        }

        // Composite differentiator: "{partName}-{tail}". Tail is either a field name or a sub-shape type.
        var dashIdx = differentiator.IndexOf('-');
        if (dashIdx > 0)
        {
            var partName = differentiator[..dashIdx];
            var tail = differentiator[(dashIdx + 1)..];

            if (partLookup.TryGetValue(partName, out var owningPart))
            {
                if (owningPart.Fields.TryGetValue(tail, out var fieldDisplayName))
                {
                    return new AvailableLayoutItem
                    {
                        ShapeType = shapeType,
                        Differentiator = differentiator,
                        DisplayName = fieldDisplayName,
                        ItemType = "Field",
                        ParentPartName = owningPart.DisplayName,
                    };
                }

                // Sub-shape contributed by the part's display driver.
                return new AvailableLayoutItem
                {
                    ShapeType = shapeType,
                    Differentiator = differentiator,
                    DisplayName = HumanizeSubShape(shapeType, owningPart.PartType),
                    ItemType = "SubShape",
                    ParentPartName = owningPart.DisplayName,
                };
            }
        }

        // Unknown shape that doesn't match the part naming conventions — surface it
        // so the user can still place it, falling back to a humanized shape type.
        return new AvailableLayoutItem
        {
            ShapeType = shapeType,
            Differentiator = differentiator,
            DisplayName = HumanizeIdentifier(StripEditSuffix(shapeType)),
            ItemType = "SubShape",
            ParentPartName = null,
        };
    }

    private static string HumanizeSubShape(string shapeType, string partType)
    {
        var bare = StripEditSuffix(shapeType);

        if (!string.IsNullOrEmpty(partType) && bare.StartsWith(partType, StringComparison.Ordinal) && bare.Length > partType.Length)
        {
            bare = bare[partType.Length..];
        }

        return HumanizeIdentifier(bare);
    }

    private static string StripEditSuffix(string shapeType)
        => shapeType.EndsWith("_Edit", StringComparison.Ordinal) ? shapeType[..^"_Edit".Length] : shapeType;

    private static string HumanizeIdentifier(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        var sb = new StringBuilder(value.Length + 4);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (i > 0 && char.IsUpper(c) && !char.IsUpper(value[i - 1]))
            {
                sb.Append(' ');
            }
            sb.Append(c);
        }
        return sb.ToString();
    }

    private static Dictionary<string, PartInfo> BuildPartLookup(ContentTypeDefinition typeDefinition)
    {
        var lookup = new Dictionary<string, PartInfo>(StringComparer.Ordinal);

        foreach (var part in typeDefinition.Parts)
        {
            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var field in part.PartDefinition.Fields)
            {
                var fieldDisplay = field.DisplayName();
                if (string.IsNullOrEmpty(fieldDisplay))
                {
                    fieldDisplay = field.Name;
                }
                fields[field.Name] = fieldDisplay;
            }

            lookup[part.Name] = new PartInfo(part.DisplayName(), part.PartDefinition.Name, fields);
        }

        return lookup;
    }

    private sealed record PartInfo(string DisplayName, string PartType, Dictionary<string, string> Fields);
}
