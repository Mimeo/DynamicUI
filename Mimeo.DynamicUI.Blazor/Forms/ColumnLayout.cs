namespace Mimeo.DynamicUI.Blazor.Forms;

/// <summary>
/// The order and visibility of a grid's columns, identified by property name
/// </summary>
public class ColumnLayout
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
    /// Whether the column can be hidden. The last visible column can't be.
    /// </summary>
    public bool CanHide(string column) => IsVisible(column) && order.Count - hidden.Count > 1;

    public int IndexOf(string column) => order.IndexOf(column);

    public void Show(string column) => hidden.Remove(column);

    public void Hide(string column)
    {
        if (CanHide(column))
        {
            hidden.Add(column);
        }
    }

    public void MoveUp(string column) => Move(column, -1);

    public void MoveDown(string column) => Move(column, 1);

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

    private void Move(string column, int offset)
    {
        var index = order.IndexOf(column);
        var newIndex = index + offset;
        if (index < 0 || newIndex < 0 || newIndex >= order.Count)
        {
            return;
        }

        (order[index], order[newIndex]) = (order[newIndex], order[index]);
    }
}
