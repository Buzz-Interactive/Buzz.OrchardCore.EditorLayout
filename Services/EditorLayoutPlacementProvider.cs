using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Buzz.OrchardCore.EditorLayout.Models;
using OrchardCore.ContentManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Handlers;

namespace Buzz.OrchardCore.EditorLayout.Services;

public sealed class EditorLayoutPlacementProvider : IShapePlacementProvider
{
    private readonly EditorLayoutManager _manager;
    private readonly IEditorLayoutDiscoveryState _discoveryState;

    public EditorLayoutPlacementProvider(EditorLayoutManager manager, IEditorLayoutDiscoveryState discoveryState)
    {
        _manager = manager;
        _discoveryState = discoveryState;
    }

    public async Task<IPlacementInfoResolver> BuildPlacementInfoResolverAsync(IBuildShapeContext context)
    {
        // While discovering shapes for the layout admin UI we want to see every editable shape,
        // including ones that placement.json (or any other provider) marks as hidden. Module
        // placement providers run after the framework's ShapeTablePlacementProvider, and Combine
        // lets a later non-empty Location override an earlier "-", so emitting a non-hidden
        // placement here neutralises any upstream hide and the shape ends up in the tree where
        // the walker can find it. The actual zone doesn't matter — discovery walks the whole tree.
        if (_discoveryState.IsDiscovering)
        {
            return DiscoveryUnhideResolver.Instance;
        }

        // Layouts only apply to the editor display type.
        if (context is not BuildEditorContext)
        {
            return null;
        }

        if (context.Shape?.Properties == null
            || !context.Shape.Properties.TryGetValue("ContentItem", out var contentItemObj)
            || contentItemObj is not ContentItem contentItem)
        {
            return null;
        }

        var settings = await _manager.GetEditorLayoutAsync(contentItem.ContentType);
        if (settings is null || !settings.IsEnabled || settings.Tabs is null || settings.Tabs.Count == 0)
        {
            return null;
        }

        // No internal cache: IDocumentManager.GetOrCreateImmutableAsync (used by the manager)
        // already returns a cached snapshot per request, and BuildPlacementMap is O(items).
        var placementMap = BuildPlacementMap(settings, contentItem.ContentType);
        return new EditorLayoutPlacementInfoResolver(placementMap);
    }

    private static void AddToMap(
        Dictionary<(string, string), string> map,
        EditorLayoutItem item,
        string contentType,
        string location)
    {
        var effectiveLocation = item.IsHidden ? "-" : location;

        if (IsPart(item))
        {
            // Override BOTH the ContentPart_Edit wrapper and the inner part shape. Moving only
            // the wrapper works for parts whose driver does not call .Location(...) — the inner
            // shape lives inside the wrapper via Parts.{partName} inheritance and follows it.
            // But drivers like SeoMetaPartDisplayDriver explicitly call .Location("Parts#SEO;50")
            // on the inner shape, which escapes the wrapper to a different tab; without
            // overriding the inner shape too, our wrapper move leaves the form stranded.
            map[("ContentPart_Edit", $"{contentType}-{item.Differentiator}")] = effectiveLocation;
            map[(item.ShapeType, item.Differentiator)] = effectiveLocation;
        }
        else
        {
            map[(item.ShapeType, item.Differentiator)] = effectiveLocation;
        }
    }

    private static bool IsPart(EditorLayoutItem item)
    {
        if (string.Equals(item.ItemType, "Part", StringComparison.Ordinal))
        {
            return true;
        }

        // Legacy items saved before ItemType was tracked: a top-level part shape's
        // differentiator is the part name with no dash; fields and sub-shapes always
        // include a "{partName}-..." segment.
        if (string.IsNullOrEmpty(item.ItemType) && !string.IsNullOrEmpty(item.Differentiator) && !item.Differentiator.Contains('-'))
        {
            return true;
        }

        return false;
    }

    internal static Dictionary<(string ShapeType, string Differentiator), string> BuildPlacementMap(EditorLayoutSettings settings, string contentType)
    {
        var map = new Dictionary<(string, string), string>();
        var globalPosition = 0;

        foreach (var tab in settings.Tabs)
        {
            // Items placed directly on the tab (no card, no column).
            foreach (var item in tab.Items)
            {
                EmitItem(map, contentType, item, ref globalPosition,
                    tab, card: null, column: null, columnIndex: -1);
            }

            // Columns placed directly on the tab (uses OrchardCore's implicit "Content" card).
            for (var colIdx = 0; colIdx < tab.Columns.Count; colIdx++)
            {
                var column = tab.Columns[colIdx];
                foreach (var item in column.Items)
                {
                    EmitItem(map, contentType, item, ref globalPosition,
                        tab, card: null, column: column, columnIndex: colIdx);
                }
            }

            foreach (var card in tab.Cards)
            {
                // Items placed directly on the card (no column).
                foreach (var item in card.Items)
                {
                    EmitItem(map, contentType, item, ref globalPosition,
                        tab, card, column: null, columnIndex: -1);
                }

                // Columns inside the card.
                for (var colIdx = 0; colIdx < card.Columns.Count; colIdx++)
                {
                    var column = card.Columns[colIdx];
                    foreach (var item in column.Items)
                    {
                        EmitItem(map, contentType, item, ref globalPosition,
                            tab, card, column, columnIndex: colIdx);
                    }
                }
            }
        }

        return map;
    }

    private static void EmitItem(
        Dictionary<(string, string), string> map,
        string contentType,
        EditorLayoutItem item,
        ref int globalPosition,
        EditorTab tab,
        EditorCard card,
        EditorColumn column,
        int columnIndex)
    {
        globalPosition++;
        var itemPosition = !string.IsNullOrEmpty(item.Position) ? item.Position : globalPosition.ToString();

        var columnName = column is null
            ? string.Empty
            : (columnIndex == 0 ? "Content" : $"Col{columnIndex + 1}");

        var location = PlacementLocationSerializer.Build(
            position: itemPosition,
            tabName: tab.Name,
            tabPosition: tab.Position,
            cardName: card?.Name,
            cardPosition: card?.Position,
            columnName: columnName,
            columnSize: column?.Size,
            columnPosition: column?.Position);

        AddToMap(map, item, contentType, location);
    }
}

internal sealed class EditorLayoutPlacementInfoResolver : IPlacementInfoResolver
{
    /// <summary>
    /// Placement source stamped on every shape this module places. <see cref="EditorLayoutColumnShapes"/>
    /// uses it to recognise column groupings that come from an editor layout.
    /// </summary>
    public const string EditorLayoutPlacementSource = "Buzz.OrchardCore.EditorLayout";

    private readonly Dictionary<(string ShapeType, string Differentiator), string> _placements;

    public EditorLayoutPlacementInfoResolver(Dictionary<(string, string), string> placements)
    {
        _placements = placements;
    }

    public PlacementInfo ResolvePlacement(ShapePlacementContext placementContext)
    {
        var key = (placementContext.ShapeType, placementContext.Differentiator);
        if (_placements.TryGetValue(key, out var location))
        {
            return new PlacementInfo(location, source: EditorLayoutPlacementSource);
        }

        return null;
    }
}

/// <summary>
/// Resolver used during available-items discovery. Emits a non-hidden Location for every shape
/// so any "place: '-'" from placement.json (or another provider) gets overridden by Combine.
/// The actual zone is irrelevant — discovery walks the whole shape tree.
/// </summary>
internal sealed class DiscoveryUnhideResolver : IPlacementInfoResolver
{
    public static readonly DiscoveryUnhideResolver Instance = new();

    private DiscoveryUnhideResolver() { }

    public PlacementInfo ResolvePlacement(ShapePlacementContext placementContext)
        => new("Content", source: "Buzz.OrchardCore.EditorLayout/Discovery");
}
