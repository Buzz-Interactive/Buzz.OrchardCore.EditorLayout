using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Buzz.OrchardCore.EditorLayout.Models;
using Buzz.OrchardCore.EditorLayout.ViewModels;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Metadata.Models;
using OrchardCore.ContentManagement.Metadata.Settings;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.DisplayManagement.Theming;

namespace Buzz.OrchardCore.EditorLayout.Services;

/// <summary>
/// Builds a sensible default <see cref="EditorLayoutSettings"/> for a content type by resolving
/// each available shape's placement against the active theme's shape table, then projecting the
/// resulting tab/card/column metadata into the layout tree the admin UI consumes.
/// </summary>
public sealed class EditorLayoutDefaultBuilder
{
    private readonly IShapeTableManager _shapeTableManager;
    private readonly IThemeManager _themeManager;

    public EditorLayoutDefaultBuilder(IShapeTableManager shapeTableManager, IThemeManager themeManager)
    {
        _shapeTableManager = shapeTableManager;
        _themeManager = themeManager;
    }

    public async Task<EditorLayoutSettings> BuildAsync(
        ContentTypeDefinition typeDefinition,
        IReadOnlyList<AvailableLayoutItem> availableItems)
    {
        var theme = await _themeManager.GetThemeAsync();
        if (theme is null)
        {
            return BuildFallbackLayout(availableItems);
        }

        var shapeTable = await _shapeTableManager.GetShapeTableAsync(theme.Id);

        // Synthesise a zone shape carrying ContentItem + Stereotype so that placement
        // filters with type/stereotype predicates evaluate correctly.
        var zoneShape = new Shape();
        zoneShape.Properties["ContentItem"] = new ContentItem { ContentType = typeDefinition.Name };
        if (typeDefinition.TryGetStereotype(out var stereotype))
        {
            zoneShape.Properties["Stereotype"] = stereotype;
        }

        var resolved = availableItems
            .Select(item => Resolve(item, shapeTable, zoneShape))
            .ToList();

        var settings = new EditorLayoutSettings { IsEnabled = true };

        // Tab grouping. Sort by explicit tab position when present, otherwise by the tab's
        // earliest item position. The Content (empty-name) tab always sorts first.
        var tabGroups = resolved
            .GroupBy(p => p.Location.TabName)
            .OrderBy(g =>
            {
                if (string.IsNullOrEmpty(g.Key))
                {
                    return "0000000000";
                }
                var explicitPos = g.Select(p => p.Location.TabPosition).FirstOrDefault(p => !string.IsNullOrEmpty(p));
                if (!string.IsNullOrEmpty(explicitPos))
                {
                    return PlacementLocationSerializer.SortKey(explicitPos);
                }
                return g.Min(p => PlacementLocationSerializer.SortKey(p.Location.Position));
            }, StringComparer.OrdinalIgnoreCase);

        foreach (var tabGroup in tabGroups)
        {
            var tabName = string.IsNullOrEmpty(tabGroup.Key) ? "Content" : tabGroup.Key;
            var tabPosition = tabGroup.Select(p => p.Location.TabPosition).FirstOrDefault(p => !string.IsNullOrEmpty(p)) ?? string.Empty;

            var editorTab = new EditorTab
            {
                Name = tabName,
                Position = tabPosition,
                Cards = [],
                Columns = [],
                Items = [],
            };

            var cardGroups = tabGroup
                .GroupBy(p => p.Location.CardName)
                .OrderBy(g =>
                {
                    var explicitPos = g.Select(p => p.Location.CardPosition).FirstOrDefault(p => !string.IsNullOrEmpty(p));
                    return PlacementLocationSerializer.SortKey(explicitPos);
                }, StringComparer.OrdinalIgnoreCase);

            foreach (var cardGroup in cardGroups)
            {
                var cardName = cardGroup.Key;
                if (!string.IsNullOrEmpty(cardName))
                {
                    var cardPosition = cardGroup.Select(p => p.Location.CardPosition).FirstOrDefault(p => !string.IsNullOrEmpty(p)) ?? string.Empty;

                    var editorCard = new EditorCard
                    {
                        Name = cardName,
                        Position = cardPosition,
                        Columns = [],
                        Items = [],
                    };

                    AddItemsToContainer(cardGroup, editorCard.Items, editorCard.Columns);
                    editorTab.Cards.Add(editorCard);
                }
                else
                {
                    AddItemsToContainer(cardGroup, editorTab.Items, editorTab.Columns);
                }
            }

            settings.Tabs.Add(editorTab);
        }

        return settings;
    }

    private static ResolvedPlacement Resolve(AvailableLayoutItem item, ShapeTable shapeTable, IShape zoneShape)
    {
        var context = new ShapePlacementContext(item.ShapeType, "Edit", item.Differentiator, zoneShape);

        if (!shapeTable.Descriptors.TryGetValue(item.ShapeType, out var descriptor))
        {
            return new ResolvedPlacement(item, PlacementLocationSerializer.Parse(null));
        }

        var placement = descriptor.Placement(context);
        return new ResolvedPlacement(item, PlacementLocationSerializer.Parse(placement));
    }

    private static void AddItemsToContainer(
        IEnumerable<ResolvedPlacement> placements,
        List<EditorLayoutItem> directItems,
        List<EditorColumn> columns)
    {
        var columnGroups = placements
            .GroupBy(p => p.Location.ColumnName)
            .OrderBy(g => g.Min(p => PlacementLocationSerializer.SortKey(p.Location.Position)), StringComparer.OrdinalIgnoreCase);

        foreach (var colGroup in columnGroups)
        {
            var sortedItems = colGroup
                .OrderBy(p => PlacementLocationSerializer.SortKey(p.Location.Position), StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!string.IsNullOrEmpty(colGroup.Key))
            {
                var sample = sortedItems.FirstOrDefault(p => !string.IsNullOrEmpty(p.Location.ColumnSize) || !string.IsNullOrEmpty(p.Location.ColumnPosition));

                var editorColumn = new EditorColumn
                {
                    Size = !string.IsNullOrEmpty(sample?.Location.ColumnSize) ? sample.Location.ColumnSize : "md-6",
                    Position = sample?.Location.ColumnPosition ?? string.Empty,
                    Items = [],
                };

                foreach (var p in sortedItems)
                {
                    editorColumn.Items.Add(ToLayoutItem(p));
                }

                columns.Add(editorColumn);
            }
            else
            {
                foreach (var p in sortedItems)
                {
                    directItems.Add(ToLayoutItem(p));
                }
            }
        }
    }

    private static EditorLayoutSettings BuildFallbackLayout(IReadOnlyList<AvailableLayoutItem> availableItems)
    {
        var settings = new EditorLayoutSettings { IsEnabled = true };
        var contentTab = new EditorTab
        {
            Name = "Content",
            Position = "1",
            Cards = [],
            Columns = [],
            Items = [],
        };

        var pos = 0;
        foreach (var item in availableItems)
        {
            contentTab.Items.Add(new EditorLayoutItem
            {
                ShapeType = item.ShapeType,
                Differentiator = item.Differentiator,
                DisplayName = item.DisplayName,
                ItemType = item.ItemType,
                Position = (++pos).ToString(),
                IsHidden = false,
            });
        }

        settings.Tabs.Add(contentTab);
        return settings;
    }

    private static EditorLayoutItem ToLayoutItem(ResolvedPlacement placement)
        => new()
        {
            ShapeType = placement.Item.ShapeType,
            Differentiator = placement.Item.Differentiator,
            DisplayName = placement.Item.DisplayName,
            ItemType = placement.Item.ItemType,
            Position = placement.Location.Position,
            IsHidden = placement.Location.IsHidden,
        };

    private sealed record ResolvedPlacement(AvailableLayoutItem Item, ParsedLocation Location);
}
