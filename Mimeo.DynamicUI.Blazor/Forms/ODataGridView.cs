using Microsoft.AspNetCore.WebUtilities;
using Mimeo.DynamicUI.Blazor.Forms.DataFilter;
using Mimeo.DynamicUI.Data;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Mimeo.DynamicUI.Blazor.Forms;

/// <summary>
/// The search, filters, sort, columns and rows per page of a grid, as a query string that people can read and edit
/// </summary>
/// <remarks>
/// For example, <c>q=smith&amp;Name.contains=ann&amp;or1.City=Paris&amp;or1.City.isNull&amp;sort=-Name&amp;columns=Name,City&amp;pageSize=25</c>.
/// Filters with the same "or1." prefix are combined with "or".
/// </remarks>
internal partial class ODataGridView
{
    private const string SearchKey = "q";
    private const string SortKey = "sort";
    private const string ColumnsKey = "columns";
    private const string PageSizeKey = "pageSize";

    private static readonly Dictionary<DataFilterOperator, string> operatorNames = new()
    {
        [DataFilterOperator.Equals] = "is",
        [DataFilterOperator.NotEquals] = "not",
        [DataFilterOperator.LessThan] = "below",
        [DataFilterOperator.LessThanOrEquals] = "to",
        [DataFilterOperator.GreaterThan] = "above",
        [DataFilterOperator.GreaterThanOrEquals] = "from",
        [DataFilterOperator.Contains] = "contains",
        [DataFilterOperator.DoesNotContain] = "notContains",
        [DataFilterOperator.StartsWith] = "startsWith",
        [DataFilterOperator.EndsWith] = "endsWith",
        [DataFilterOperator.In] = "in",
        [DataFilterOperator.NotIn] = "notIn",
        [DataFilterOperator.IsNull] = "isNull",
        [DataFilterOperator.IsNotNull] = "isNotNull",
        [DataFilterOperator.IsEmpty] = "isEmpty",
        [DataFilterOperator.IsNotEmpty] = "isNotEmpty",
        [DataFilterOperator.Custom] = "custom"
    };

    private static readonly Dictionary<string, DataFilterOperator> operatorsByName = operatorNames.ToDictionary(o => o.Value, o => o.Key, StringComparer.OrdinalIgnoreCase);

    public string? SearchText { get; set; }

    public List<DataQueryFilterBase> Filters { get; set; } = [];

    /// <summary>
    /// The sorts, or null for the grid's default
    /// </summary>
    public List<DataQuerySort>? Sorts { get; set; }

    /// <summary>
    /// The property names of the visible columns in display order, or null for the grid's default
    /// </summary>
    public List<string>? Columns { get; set; }

    /// <summary>
    /// The rows per page, or null for the grid's default
    /// </summary>
    public int? PageSize { get; set; }

    public string ToQueryString(FilterViewModel? fields, IDateTimeConverter dateTimeConverter)
    {
        var parameters = new List<string>();
        if (!string.IsNullOrEmpty(SearchText))
        {
            parameters.Add($"{SearchKey}={Escape(SearchText)}");
        }
        AddFilters(parameters, Filters, prefix: "", fields, dateTimeConverter);
        if (Sorts != null)
        {
            parameters.Add($"{SortKey}={string.Join(',', Sorts.Select(s => (s.Descending ? "-" : "") + s.Field.ODataPath))}");
        }
        if (Columns != null)
        {
            parameters.Add($"{ColumnsKey}={string.Join(',', Columns)}");
        }
        if (PageSize != null)
        {
            parameters.Add($"{PageSizeKey}={PageSize.Value.ToString(CultureInfo.InvariantCulture)}");
        }
        return string.Join('&', parameters);
    }

    /// <summary>
    /// Reads a view, ignoring anything that the grid doesn't have, such as a renamed field or another parameter of the page
    /// </summary>
    public static ODataGridView Parse(string queryString, FilterViewModel fields, IDateTimeConverter dateTimeConverter)
    {
        var view = new ODataGridView();
        var groups = new Dictionary<string, DataQueryFilterGroup>();
        foreach (var parameter in new QueryStringEnumerable(queryString))
        {
            var name = parameter.DecodeName().ToString();
            var value = parameter.DecodeValue().ToString();
            switch (name)
            {
                case SearchKey:
                    view.SearchText = value;
                    break;
                case SortKey:
                    view.Sorts = ParseSorts(value, fields);
                    break;
                case ColumnsKey:
                    view.Columns = ParseColumns(value, fields);
                    break;
                case PageSizeKey:
                    view.PageSize = int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var pageSize) ? pageSize : null;
                    break;
                default:
                    AddFilter(view.Filters, groups, name, value, fields, dateTimeConverter);
                    break;
            }
        }
        return view;
    }

    private static void AddFilters(List<string> parameters, IEnumerable<DataQueryFilterBase> filters, string prefix, FilterViewModel? fields, IDateTimeConverter dateTimeConverter)
    {
        var groupCount = 0;
        foreach (var filterBase in filters)
        {
            if (filterBase is DataQueryFilterGroup group)
            {
                groupCount++;
                var conjunction = group.FiltersConjunction == DataFilterConjunction.Or ? "or" : "and";
                AddFilters(parameters, group.Filters, $"{prefix}{conjunction}{groupCount}.", fields, dateTimeConverter);
            }
            else if (filterBase is DataQueryFilter { Operator: { } filterOperator } filter && operatorNames.TryGetValue(filterOperator, out var operatorName))
            {
                var name = prefix + filter.FilterDefinition.ODataPath;
                // Parse reads the value with this field, which can show dates in another time zone than the column does
                var field = fields?.FindField(filter.FilterDefinition.ODataPath) ?? filter.FilterDefinition;
                if (FilterValueConverter.IsValueless(filterOperator))
                {
                    parameters.Add($"{name}.{operatorName}");
                }
                else if (FilterValueConverter.Format(field, filterOperator, filter.Value, dateTimeConverter) is { Length: > 0 } value)
                {
                    // "Equals" is only named when the field would be mistaken for one of the view's own parameters
                    var suffix = filterOperator == DataFilterOperator.Equals && name is not (SearchKey or SortKey or ColumnsKey or PageSizeKey) ? "" : $".{operatorName}";
                    parameters.Add($"{name}{suffix}={Escape(value)}");
                }
            }
        }
    }

    private static void AddFilter(List<DataQueryFilterBase> filters, Dictionary<string, DataQueryFilterGroup> groups, string name, string value, FilterViewModel fields, IDateTimeConverter dateTimeConverter)
    {
        var parts = name.Split('.');
        var groupParts = parts.TakeWhile(p => GroupRegex().IsMatch(p)).ToList();
        var filterParts = parts[groupParts.Count..];
        if (filterParts.Length is not (1 or 2) || fields.FindField(filterParts[0]) is not { } field)
        {
            return;
        }

        var filterOperator = DataFilterOperator.Equals;
        if (filterParts.Length == 2 && !operatorsByName.TryGetValue(filterParts[1], out filterOperator)
            || !FilterValueConverter.CanUse(field, filterOperator))
        {
            return;
        }

        object? filterValue = null;
        if (!FilterValueConverter.IsValueless(filterOperator))
        {
            filterValue = value.Length > 0 ? FilterValueConverter.Parse(field, filterOperator, value, dateTimeConverter) : null;
            if (filterValue == null)
            {
                return;
            }
        }

        var path = "";
        foreach (var groupPart in groupParts)
        {
            path += $"{groupPart}.";
            if (!groups.TryGetValue(path, out var group))
            {
                group = new DataQueryFilterGroup
                {
                    FiltersConjunction = groupPart.StartsWith("or") ? DataFilterConjunction.Or : DataFilterConjunction.And
                };
                groups.Add(path, group);
                filters.Add(group);
            }
            filters = group.Filters;
        }
        filters.Add(new DataQueryFilter(field, filterOperator, filterValue));
    }

    private static List<DataQuerySort>? ParseSorts(string value, FilterViewModel fields)
    {
        if (value.Length == 0)
        {
            return [];
        }

        var sorts = new List<DataQuerySort>();
        foreach (var item in value.Split(','))
        {
            var field = fields.ListFields.FirstOrDefault(f => f.FormFieldDefinition.Sortable && IsNamed(f, item.TrimStart('-')));
            if (field != null && sorts.All(s => s.Field != field))
            {
                sorts.Add(new DataQuerySort(field, Descending: item.StartsWith('-')));
            }
        }
        return sorts.Count > 0 ? sorts : null;
    }

    private static List<string>? ParseColumns(string value, FilterViewModel fields)
    {
        var columns = value.Split(',')
            .Select(name => fields.ListFields.FirstOrDefault(f => IsNamed(f, name))?.FormFieldDefinition.PropertyName)
            .OfType<string>()
            .Distinct()
            .ToList();
        return columns.Count > 0 ? columns : null;
    }

    private static bool IsNamed(DataFieldDefinition field, string name) => string.Equals(field.ODataPath, name, StringComparison.OrdinalIgnoreCase);

    // Commas, colons and slashes are allowed in a query string, and lists and dates are easier to read with them
    private static string Escape(string value) => Uri.EscapeDataString(value).Replace("%2C", ",").Replace("%3A", ":").Replace("%2F", "/");

    [GeneratedRegex(@"^(or|and)\d+$")]
    private static partial Regex GroupRegex();
}
