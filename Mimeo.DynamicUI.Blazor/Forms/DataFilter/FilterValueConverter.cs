using Mimeo.DynamicUI.Data;
using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mimeo.DynamicUI.Blazor.Forms.DataFilter;

/// <summary>
/// Converts filter values to and from the text used in links
/// </summary>
internal static class FilterValueConverter
{
    private const string DaysSuffix = "days";
    private const string DateOnlyFormat = "yyyy-MM-dd";
    private const string UtcFormat = "yyyy-MM-ddTHH:mm:ss.FFFFFFFZ";

    private static readonly JsonSerializerOptions jsonOptions = new()
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) }
    };

    public static bool IsValueless(DataFilterOperator? filterOperator)
        => filterOperator is DataFilterOperator.IsNull or DataFilterOperator.IsNotNull or DataFilterOperator.IsEmpty or DataFilterOperator.IsNotEmpty;

    /// <summary>
    /// Whether the value is text that the field's own control can't show, such as part of a GUID or of a list item
    /// </summary>
    public static bool IsPartialText(DataFieldDefinition field, DataFilterOperator? filterOperator, object? value)
        => IsTextSearch(filterOperator) && (IsGuid(field) || value is string && IsList(field, filterOperator.GetValueOrDefault()));

    /// <summary>
    /// Whether the operator makes sense for the field. A link can be edited by hand, and OData rejects the whole query if one filter is invalid.
    /// </summary>
    public static bool CanUse(DataFieldDefinition field, DataFilterOperator filterOperator)
    {
        var type = GetScalarType(field.FormFieldDefinition.FilterType ?? field.FormFieldDefinition.PropertyType);
        var isText = type == typeof(string);
        var isList = !isText && typeof(IEnumerable).IsAssignableFrom(type);
        return filterOperator switch
        {
            DataFilterOperator.Unspecified => false,
            DataFilterOperator.IsNull or DataFilterOperator.IsNotNull => !isList,
            DataFilterOperator.IsEmpty or DataFilterOperator.IsNotEmpty => isText,
            DataFilterOperator.In or DataFilterOperator.NotIn => isList || IsMultiSelect(field),
            DataFilterOperator.LessThan or DataFilterOperator.LessThanOrEquals or DataFilterOperator.GreaterThan or DataFilterOperator.GreaterThanOrEquals
                => !isList && !isText && type != typeof(bool) && type != typeof(Guid),
            _ when IsTextSearch(filterOperator) => isText || isList || type == typeof(Guid),
            _ => true
        };
    }

    /// <summary>
    /// Writes a value as text. A date at midnight in the field's time zone is written without a time.
    /// </summary>
    /// <returns>The value as text, or null if there is no value</returns>
    public static string? Format(DataFieldDefinition field, DataFilterOperator filterOperator, object? value, IDateTimeConverter dateTimeConverter)
    {
        var dates = new DateText(dateTimeConverter, GetDisplayMode(field));
        if (!IsList(field, filterOperator))
        {
            return FormatItem(value, dates);
        }

        var values = value is string or not IEnumerable ? [value] : ((IEnumerable)value).Cast<object?>();
        var items = values.Select(v => FormatItem(v, dates)).OfType<string>().Select(EscapeItem).ToList();
        return items.Count > 0 ? string.Join(',', items) : null;
    }

    /// <summary>
    /// Reads a value from text. Dates without an offset are in the field's time zone, or in UTC without a converter.
    /// </summary>
    /// <returns>The value, or null if the text isn't valid for the field</returns>
    public static object? Parse(DataFieldDefinition field, DataFilterOperator filterOperator, string text, IDateTimeConverter? dateTimeConverter)
    {
        var dates = new DateText(dateTimeConverter, GetDisplayMode(field));
        var type = field.FormFieldDefinition.SearchFieldType ?? field.FormFieldDefinition.PropertyType;
        if (!IsList(field, filterOperator))
        {
            if (IsTextSearch(filterOperator))
            {
                return text;
            }
            return IsGuid(field) && !Guid.TryParse(text, out _) ? null : ParseItem(text, type, dates);
        }

        // OData finds text in the items of a list, but it can't do that for several texts at once
        var items = SplitItems(text).ToList();
        if (IsTextSearch(filterOperator) && items.Count == 1)
        {
            return items[0];
        }

        var itemType = type != typeof(string) && type.IsGenericType && typeof(IEnumerable).IsAssignableFrom(type) ? type.GetGenericArguments()[0] : type;
        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(itemType))!;
        foreach (var item in items)
        {
            if (ParseItem(item, itemType, dates) is { } parsed)
            {
                list.Add(parsed);
            }
        }
        return list.Count > 0 ? list : null;
    }

    /// <summary>
    /// Reads a value from the JSON of a compressed link
    /// </summary>
    public static object? FromJson(DataFieldDefinition field, DataFilterOperator filterOperator, string json)
    {
        // Header filters can hold a single value for a list, a plain date for a relative date field, or part of a GUID
        if (json.StartsWith('"') && JsonSerializer.Deserialize<string>(json) is { } text
            && Parse(field, filterOperator, IsList(field, filterOperator) ? EscapeItem(text) : text, dateTimeConverter: null) is { } value)
        {
            return value;
        }

        return JsonSerializer.Deserialize(json, field.FormFieldDefinition.SearchFieldType ?? field.FormFieldDefinition.PropertyType);
    }

    /// <summary>
    /// Whether a filter on a date and time finds whole days, so that its time means nothing to the user
    /// </summary>
    public static bool IsWholeDay(DataFieldDefinition field, DataFilterOperator? filterOperator, object? value, IDateTimeConverter dateTimeConverter)
    {
        DateTime? utc = value switch
        {
            DateTime dateTime => dateTime,
            DateTimeOffset dateTimeOffset => dateTimeOffset.UtcDateTime,
            _ => null
        };

        // "Equals" finds the whole day whatever the time is
        return field.FormFieldDefinition.Type == FormFieldType.DateTime
            && utc.HasValue
            && (filterOperator == DataFilterOperator.Equals
                || dateTimeConverter.UtcToDisplay(utc.Value, GetDisplayMode(field)).TimeOfDay == TimeSpan.Zero);
    }

    private static bool IsTextSearch(DataFilterOperator? filterOperator)
        => filterOperator is DataFilterOperator.Contains or DataFilterOperator.DoesNotContain or DataFilterOperator.StartsWith or DataFilterOperator.EndsWith;

    // A GUID can also be stored as a string
    public static bool IsGuid(DataFieldDefinition field)
        => field.FormFieldDefinition.Type == FormFieldType.Guid
            || GetScalarType(field.FormFieldDefinition.FilterType ?? field.FormFieldDefinition.PropertyType) == typeof(Guid);

    private static Type GetScalarType(Type type) => Nullable.GetUnderlyingType(type) ?? type;

    private static bool IsList(DataFieldDefinition field, DataFilterOperator filterOperator)
    {
        var definition = field.FormFieldDefinition;
        var type = definition.SearchFieldType ?? definition.PropertyType;
        return filterOperator is DataFilterOperator.In or DataFilterOperator.NotIn
            || IsMultiSelect(field)
            || type != typeof(string) && typeof(IEnumerable).IsAssignableFrom(type);
    }

    private static bool IsMultiSelect(DataFieldDefinition field)
        => field.FormFieldDefinition.Type is FormFieldType.MultiSelect or FormFieldType.MultiSelectDropdown or FormFieldType.MultiSelectDataSourceDropdown;

    private static string EscapeItem(string item) => item.Replace(@"\", @"\\").Replace(",", @"\,");

    public static DateDisplayMode GetDisplayMode(DataFieldDefinition field) => field.FormFieldDefinition switch
    {
        DateTimeFieldDefinition dateTimeField => dateTimeField.DisplayMode,
        DateSearchFieldDefinition dateField => dateField.DisplayMode,
        _ => DateDisplayMode.Raw
    };

    private static string? FormatItem(object? value, DateText dates)
    {
        switch (value)
        {
            case null:
                return null;
            case string text:
                return text;
            case DateFilter { Option: DateFilterOption.Exact } dateFilter:
                return FormatItem(dateFilter.Date, dates);
            case DateTime dateTime:
                return dates.Format(dateTime);
            case DateTimeOffset dateTimeOffset:
                return dates.Format(dateTimeOffset.UtcDateTime);
            case DateFilter { Option: DateFilterOption.XDaysFromNow } dateFilter:
                return dateFilter.DaysToAdd.ToString(CultureInfo.InvariantCulture) + DaysSuffix;
            case DateFilter dateFilter:
                return JsonNamingPolicy.CamelCase.ConvertName(dateFilter.Option.ToString());
        }

        var json = JsonSerializer.Serialize(value, value.GetType(), jsonOptions);
        return json.StartsWith('"') ? JsonSerializer.Deserialize<string>(json) : json;
    }

    private static object? ParseItem(string text, Type type, DateText dates)
    {
        type = GetScalarType(type);
        if (type == typeof(string))
        {
            return text;
        }

        if (type == typeof(bool))
        {
            return bool.TryParse(text, out var value) ? value : null;
        }

        if (type == typeof(DateTime))
        {
            return dates.Parse(text);
        }

        if (type == typeof(DateTimeOffset))
        {
            return dates.Parse(text) is { } value ? new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc)) : null;
        }

        if (type == typeof(DateFilter))
        {
            return ParseDateFilter(text, dates);
        }

        try
        {
            return JsonSerializer.Deserialize(JsonSerializer.Serialize(text), type, jsonOptions);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return null;
        }
    }

    private static DateFilter? ParseDateFilter(string text, DateText dates)
    {
        if (text.EndsWith(DaysSuffix, StringComparison.OrdinalIgnoreCase)
            && short.TryParse(text.AsSpan(0, text.Length - DaysSuffix.Length), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var days))
        {
            return new DateFilter(DateFilterOption.XDaysFromNow, days);
        }

        foreach (var option in Enum.GetValues<DateFilterOption>())
        {
            if (option is not (DateFilterOption.Exact or DateFilterOption.XDaysFromNow) && string.Equals(option.ToString(), text, StringComparison.OrdinalIgnoreCase))
            {
                return new DateFilter(option);
            }
        }

        return dates.Parse(text) is { } date ? new DateFilter(DateFilterOption.Exact, Date: date) : null;
    }

    private static IEnumerable<string> SplitItems(string text)
    {
        var item = new StringBuilder();
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == ',')
            {
                yield return item.ToString();
                item.Clear();
                continue;
            }

            if (text[i] == '\\' && i + 1 < text.Length)
            {
                i++;
            }
            item.Append(text[i]);
        }
        yield return item.ToString();
    }

    /// <summary>
    /// Converts UTC dates to and from text in the time zone that a field is shown in
    /// </summary>
    private sealed class DateText(IDateTimeConverter? converter, DateDisplayMode displayMode)
    {
        public string Format(DateTime value)
        {
            var utc = value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value;
            var display = converter?.UtcToDisplay(utc, displayMode) ?? utc;
            return display == display.Date && ToUtc(display) == utc
                ? display.ToString(DateOnlyFormat, CultureInfo.InvariantCulture)
                : utc.ToString(UtcFormat, CultureInfo.InvariantCulture);
        }

        public DateTime? Parse(string text)
        {
            DateTime value;
            try
            {
                value = JsonSerializer.Deserialize<DateTime>(JsonSerializer.Serialize(text));
            }
            catch (JsonException)
            {
                return null;
            }

            return value.Kind switch
            {
                DateTimeKind.Unspecified => ToUtc(value),
                DateTimeKind.Local => value.ToUniversalTime(),
                _ => value
            };
        }

        private DateTime ToUtc(DateTime display) => converter?.DisplayToUtc(display, displayMode) ?? display;
    }
}
