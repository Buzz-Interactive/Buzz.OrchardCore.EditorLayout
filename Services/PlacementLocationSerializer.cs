using System.Text;
using OrchardCore.DisplayManagement.Descriptors;

namespace Buzz.OrchardCore.EditorLayout.Services;

/// <summary>
/// Resolved view of a placement location: tab/card/column names with their optional positions
/// and the column's optional size modifier. Strings are non-null; absent segments are empty.
/// </summary>
internal sealed record ParsedLocation(
    string TabName,
    string TabPosition,
    string CardName,
    string CardPosition,
    string ColumnName,
    string ColumnSize,
    string ColumnPosition,
    string Position,
    bool IsHidden);

/// <summary>
/// Single source of truth for the placement-string grammar used by the layout module:
/// <c>Parts:{position}#{tab};{tabPos}%{card};{cardPos}|{colName}_{colSize};{colPos}</c>.
/// </summary>
internal static class PlacementLocationSerializer
{
    public static string Build(
        string position,
        string tabName, string tabPosition,
        string cardName, string cardPosition,
        string columnName, string columnSize, string columnPosition)
    {
        var sb = new StringBuilder("Parts:");
        sb.Append(position);

        if (!string.IsNullOrEmpty(tabName))
        {
            sb.Append('#').Append(tabName);
            if (!string.IsNullOrEmpty(tabPosition))
            {
                sb.Append(';').Append(tabPosition);
            }
        }

        if (!string.IsNullOrEmpty(cardName))
        {
            sb.Append('%').Append(cardName);
            if (!string.IsNullOrEmpty(cardPosition))
            {
                sb.Append(';').Append(cardPosition);
            }
        }

        if (!string.IsNullOrEmpty(columnName))
        {
            sb.Append('|').Append(columnName);
            if (!string.IsNullOrEmpty(columnSize))
            {
                sb.Append('_').Append(columnSize);
            }
            if (!string.IsNullOrEmpty(columnPosition))
            {
                sb.Append(';').Append(columnPosition);
            }
        }

        return sb.ToString();
    }

    public static ParsedLocation Parse(PlacementInfo placement)
    {
        if (placement == null)
        {
            return Empty(isHidden: false);
        }

        if (placement.IsHidden())
        {
            return Empty(isHidden: true);
        }

        if (placement.Location is null)
        {
            return Empty(isHidden: false);
        }

        var (tabName, tabPos) = SplitOnce(placement.GetTab(), ';');
        var (cardName, cardPos) = SplitOnce(placement.GetCard(), ';');

        // Column form is "{name}_{size};{position}". Split position off first so
        // the size doesn't capture trailing positional metadata.
        var (colNameAndSize, colPos) = SplitOnce(placement.GetColumn(), ';');
        var (colName, colSize) = SplitOnce(colNameAndSize, '_');

        return new ParsedLocation(
            TabName: tabName,
            TabPosition: tabPos,
            CardName: cardName,
            CardPosition: cardPos,
            ColumnName: colName,
            ColumnSize: colSize,
            ColumnPosition: colPos,
            Position: placement.GetPosition() ?? string.Empty,
            IsHidden: false);
    }

    /// <summary>
    /// Numeric-aware sort key: pads a position so ordinal string comparison sorts "2" before "10".
    /// Empty positions sort last (all-9 sentinel).
    /// </summary>
    public static string SortKey(string position)
        => string.IsNullOrEmpty(position) ? "9999999999" : position.PadLeft(10, '0');

    private static ParsedLocation Empty(bool isHidden)
        => new("", "", "", "", "", "", "", "", isHidden);

    private static (string Head, string Tail) SplitOnce(string value, char delimiter)
    {
        if (string.IsNullOrEmpty(value))
        {
            return (string.Empty, string.Empty);
        }
        var idx = value.IndexOf(delimiter);
        return idx >= 0 ? (value[..idx], value[(idx + 1)..]) : (value, string.Empty);
    }
}
