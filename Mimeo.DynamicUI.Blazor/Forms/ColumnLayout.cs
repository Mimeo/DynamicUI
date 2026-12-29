namespace Mimeo.DynamicUI.Blazor.Forms;

/// <summary>
/// The order and visibility of a grid's columns, identified by property name
/// </summary>
internal class ColumnLayout
{
    public ColumnLayout(IEnumerable<string> columns, IEnumerable<string>? hiddenByDefault = null)
    {
        defaultOrder = columns.ToList();
        defaultHidden = hiddenByDefault?.Where(defaultOrder.Contains).ToHashSet() ?? [];
        if (defaultHidden.Count == defaultOrder.Count)
        {
            // A grid without columns gives the user nothing to work with
            defaultHidden.Clear();
        }

        order = [.. defaultOrder];
        hidden = [.. defaultHidden];
    }

    private readonly List<string> defaultOrder;
    private readonly HashSet<string> defaultHidden;
    private List<string> order;
    private HashSet<string> hidden;

    /// <summary>
    /// All columns in display order, including the hidden ones
    /// </summary>
    public IReadOnlyList<string> Columns => order;

    public bool IsVisible(string column) => !hidden.Contains(column);

    /// <summary>
    /// The visible columns in display order
    /// </summary>
    public IEnumerable<string> VisibleColumns => order.Where(IsVisible);

    /// <summary>
    /// Whether the visible columns are the default ones in the default order
    /// </summary>
    public bool IsDefault => VisibleColumns.SequenceEqual(defaultOrder.Where(c => !defaultHidden.Contains(c)));

    public int IndexOf(string column) => order.IndexOf(column);

    /// <summary>
    /// Shows only the given columns, in the given order
    /// </summary>
    public void SetVisibleColumns(IReadOnlyCollection<string> visible)
    {
        order = [.. visible, .. defaultOrder.Except(visible)];
        hidden = defaultOrder.Except(visible).ToHashSet();
    }

    /// <summary>
    /// Sets the order of all columns, and which of them are visible
    /// </summary>
    public void SetColumns(IReadOnlyCollection<string> columns, IReadOnlyCollection<string> visible)
    {
        order = [.. columns];
        hidden = columns.Except(visible).ToHashSet();
    }

    public void Reset()
    {
        order = [.. defaultOrder];
        hidden = [.. defaultHidden];
    }

    /// <summary>
    /// Whether this layout was built from the same columns and defaults
    /// </summary>
    internal bool HasSameDefaults(ColumnLayout other)
        => defaultOrder.SequenceEqual(other.defaultOrder) && defaultHidden.SetEquals(other.defaultHidden);
}
