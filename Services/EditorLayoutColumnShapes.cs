using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Html;
using OrchardCore.DisplayManagement;
using OrchardCore.DisplayManagement.Descriptors;
using OrchardCore.DisplayManagement.Shapes;
using OrchardCore.DisplayManagement.ViewModels;
using OrchardCore.DisplayManagement.Zones;
using OrchardCore.Mvc.Utilities;

namespace Buzz.OrchardCore.EditorLayout.Services;

/// <summary>
/// Restores name-based column grouping for editor layouts.
/// </summary>
/// <remarks>
/// OrchardCore 3.0 changed the core <c>ColumnGrouping</c> shape so that every shape with a column
/// modifier gets its own column wrapper. Editor layouts stack several fields inside one named
/// column (as OrchardCore 2.x did), so when a column grouping contains shapes placed by this module
/// we add the <c>ColumnGrouping__EditorLayout</c> alternate, which groups items by column name.
/// Column groupings that don't come from an editor layout keep the core behaviour.
/// </remarks>
public sealed class EditorLayoutColumnShapes : ShapeTableProvider, IShapeAttributeProvider
{
    private const string ContentKey = "Content";
    private const string Alternate = "ColumnGrouping__EditorLayout";

    public override ValueTask DiscoverAsync(ShapeTableBuilder builder)
    {
        builder.Describe("ColumnGrouping")
            .OnDisplaying(context =>
            {
                if (context.Shape is GroupingViewModel model && IsEditorLayoutGrouping(model))
                {
                    context.Shape.Metadata.Alternates.Add(Alternate);
                }
            });

        return ValueTask.CompletedTask;
    }

    [Shape(Alternate)]
#pragma warning disable CA1822 // Mark members as static
    public async Task<IHtmlContent> ColumnGroupingEditorLayout(IDisplayHelper DisplayAsync, GroupingViewModel Shape, IShapeFactory ShapeFactory)
#pragma warning restore CA1822 // Mark members as static
    {
        var htmlContentBuilder = new HtmlContentBuilder();

        // Items without a column fall into the implicit "Content" column, as in OrchardCore 2.x.
        var groupings = Shape.Grouping.ToLookup(x =>
            x is IShape s && s.Metadata.ColumnGrouping.HasValue ? s.Metadata.ColumnGrouping.Name : ContentKey);

        if (groupings.Count <= 1)
        {
            // When nothing is grouped in a column, the grouping is rendered directly.
            foreach (var item in Shape.Grouping)
            {
                htmlContentBuilder.AppendHtml(await DisplayAsync.ShapeExecuteAsync((IShape)item));
            }

            return htmlContentBuilder;
        }

        var orderedGroupings = groupings.OrderBy(g => FirstColumnValue(g, c => c.Position), FlatPositionComparer.Instance);

        var container = await ShapeFactory.CreateAsync<GroupViewModel>("ColumnContainer", m =>
        {
            m.Identifier = Shape.Identifier;
        });

        foreach (var orderedGrouping in orderedGroupings)
        {
            var groupingShape = await ShapeFactory.CreateAsync<GroupingViewModel>("Column", m =>
            {
                m.Identifier = Shape.Identifier;
                m.Grouping = orderedGrouping;
            });

            groupingShape.Classes.Add("ta-col-grouping");
            groupingShape.Classes.Add("column-" + orderedGrouping.Key.HtmlClassify());

            // To adjust this breakpoint apply a modifier of lg-3 to every column.
            var columnClasses = "col-12 col-md";
            var width = FirstColumnValue(orderedGrouping, c => c.Width);
            if (!string.IsNullOrEmpty(width))
            {
                // When the modifier also has a - assume it is providing a breakpointed class.
                columnClasses = width.Contains('-')
                    ? "col-12 col-" + width
                    : "col-12 col-md-" + width;
            }

            groupingShape.Classes.Add(columnClasses);

            foreach (var item in orderedGrouping)
            {
                await groupingShape.AddAsync(item);
            }

            await container.AddAsync(groupingShape);
        }

        htmlContentBuilder.AppendHtml(await DisplayAsync.ShapeExecuteAsync(container));

        return htmlContentBuilder;
    }

    private static bool IsEditorLayoutGrouping(GroupingViewModel model)
        => model.Grouping != null && model.Grouping.Any(x =>
            x is IShape s
            && s.Metadata.ColumnGrouping.HasValue
            && s.Metadata.PlacementSource != null
            && s.Metadata.PlacementSource.Contains(EditorLayoutPlacementInfoResolver.EditorLayoutPlacementSource, StringComparison.Ordinal));

    private static string FirstColumnValue(IEnumerable<object> items, Func<GroupingMetadata, string> selector)
        => items
            .OfType<IShape>()
            .Select(s => selector(s.Metadata.ColumnGrouping))
            .FirstOrDefault(v => !string.IsNullOrEmpty(v));
}
