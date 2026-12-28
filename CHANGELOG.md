# Changelog

## [2.2.0]

### Added

- **Column selection in `ODataGrid`**: Set `AllowColumnSelection` to let users show and hide columns with Radzen's column picker, and reorder them by dragging their headers. Set `ShowColumnControls` to false to hide those controls and keep the chosen columns. `DefaultHiddenColumns` lists the columns that start hidden. Hiding a column removes its header filter.
- **Header filters together with the filter bar**: Set `AllowHeaderFilters` to show filters in the column headers when `UseInlineSearch` is false. Rows must match both.
- **Rows per page**: Added `PageSize` (default 50) and `PageSizeOptions` to `ODataGrid`.
- **Readable views in `ODataGrid`**: `GetView()` returns the search, filters, sort, columns and rows per page as a query string such as `Name.contains=ann&sort=-Name`, to save or to put in a link. `ApplyView()` and `InitialView` restore it, and `OnViewChanged` reports changes. See the README for the format. `FiltersQueryString` works as before.
- **Export without import**: Set `AllowImport` to false on `ODataGrid` or `ImportExportButtons` to only show the export button.
- **"Clear all" in the filter bar**: Removes all filters in the filter bar and the column headers at once. The search text, sort and columns stay.
- **Toolbar in `ODataGrid`**: `ToolbarContent` shows a page's own content after the grid's buttons. Set `ShowToolbarBelowFilters` to move the buttons from above the search box to the right of the total count.
- **Narrow spaces in `ODataGrid`**: Set `FitToWidth` to wrap text that doesn't fit its column instead of cutting it off, and to show rows as compact cards when the grid is at most 800 pixels wide. Without it, cards depend on the width of the window. `ActionsColumnWidth` sets the width of the column with the row actions.
- **Message when `ODataGrid` has no rows**: `EmptyContent` replaces the default message. `ClearSearchAndFilters()` clears the search text and all filters, for a button in that content.
- **CSV options for exports**: `IImportExportDataService.CsvWriterOptions` sets how a service writes CSV files, such as `Injection` to escape text that a spreadsheet would run as a formula.

### Changed

- **Row actions in `ODataGrid`**: The buttons are now centered below the header of their column. They were on the left.
- **Look of `ODataGrid`**: There is now even space between the buttons, search box, filters, total count and grid, and filters in the filter bar are rounded with the value in bold. Every grid is slightly taller above the table.
- **Encoding of CSV exports**: CSV files now start with a UTF-8 byte order mark, so that Excel shows accented letters correctly.
- **Date filters without a time**: "Less than or equal", "Greater than" and "Not equal" now treat midnight in the field's time zone as the whole day, as "Equals" already did. "Less than or equal to January 31" now includes January 31. Every date filter written by `ODataExpressionGenerator` can return different rows. The filter bar shows these dates without a time.
- **`GetQuery()` in `ODataGrid`**: Now returns null while data is loading and after a failed request. It returned the query of the last request that succeeded.

### Fixed

- **Filter groups in the filter bar**: `DataQueryFilterGroup` filters loaded from `FiltersQueryString` are now shown, and can be edited or removed. They were applied without being shown.
- **Null and empty checks in the filter bar**: A filter such as "Is null" loaded from `FiltersQueryString` no longer turns into another operator.
- **Links to columns that aren't search fields**: A `FiltersQueryString` that sorts or filters by such a column no longer throws an exception.
- **GUID fields without a value**: A read-only GUID field, such as a filter in the filter bar, now shows nothing when it has no value. It showed a GUID of zeros.
- **Dates in `ODataGrid` header filters**: A picked date now means that day in the time zone that the column is shown in. It was read as UTC, so in the Americas "Equals" searched the day before.
- **Repeated requests**: Queries with equal filter values, such as numbers and dates, are now seen as equal, so `ODataGrid` skips a request that would return the same rows.
- **Links with some header filters**: A `FiltersQueryString` with part of a GUID, a date for a `DateSearchFieldDefinition`, or a single value for a list no longer throws an exception.
- **Filters repeated in exports**: `DataPageEnumerable` now passes a copy of the query for each page. Filters that a data service added to the query used to pile up with every page.
- **Slow requests**: When a newer request has started, `ODataGrid` now ignores the result of an older one. It could show rows that didn't match the filters.
- **Custom fields in the filter bar**: `ODataGrid` now uses `CustomFormFieldTypes` there too.
- **Exports after a failed request**: Exporting from an `ODataGrid` whose last request failed now uses the filters that are shown. It could export everything.
- **Filter bar cleared on re-render**: `ODataGrid` now keeps the search text and filters when its parent component re-renders.

## [2.1.2]

### Fixed

- **Grid header filters without a value**: "Is null", "Is not null", "Is empty" and "Is not empty" are no longer dropped, in either half of a two-part filter. `ODataExpressionGenerator` also writes them for every non-collection field type (empty checks are for text only). Checks that a column's type can't use, such as "Is empty" on a list, are still ignored.
- **"Or" in grid header filters**: Two conditions joined with "Or" are now sent as an `Or` `DataQueryFilterGroup` instead of being combined with "And".
- **Partial searches on GUID fields**: "Contains", "Does not contain", "Starts with" and "Ends with" now compare the GUID as text. They used to produce an invalid filter.

### Upgrade notes

- **Data services that read `DataQuery.Filters` themselves**: A header filter can now be a `DataQueryFilterGroup` ("Or"), or a `DataQueryFilter` whose `Value` is null (null and empty checks). Services that use `ODataExpressionGenerator` don't need to change.
- **Null and empty checks built in code or saved**: `ODataExpressionGenerator` used to skip these when they had no value. They now apply, so the same query may return fewer rows.

## [2.1.1]

### Fixed

- **Nested OData filter groups**: `ODataExpressionGenerator` now wraps a `DataQueryFilterGroup` nested inside another group in parentheses. Previously, an `Or` group nested in an `And` group could return results that didn't match the other filters.

## [2.1.0]

### Breaking Changes

- **`ViewModel.Table<T>(...)` runtime return type**: For `List<TViewModel>` where `TViewModel : ViewModel`, `ViewModel.Table<T>(...)` now returns a `TableFieldDefinition` (which inherits `ListFieldDefinition<ViewModel>`) instead of `ListFieldDefinition<TViewModel>`. The declared return type remains `FormFieldDefinition`, so existing code continues to compile, but consumers casting the result to `ListFieldDefinition<TViewModel>` will get an `InvalidCastException` (or `null` with `as`) at runtime. Update casts to `TableFieldDefinition` or `IListFieldDefinition`.
- **`DynamicEditForm.OnSubmit` parameter type**: Changed from `EventCallback` to `EventCallback<ViewModel>`. Razor markup bindings (`OnSubmit="Handler"`) continue to work unchanged, but callers passing component parameters via `Dictionary<string, object?>` (such as `DialogService.OpenAsync<DynamicEditForm>(...)`) must use `EventCallback.Factory.Create<ViewModel>(...)` instead of `EventCallback.Factory.Create(...)` to avoid an `InvalidCastException` at runtime.

### Added

- **`TableEditMode` support**: Added `TableEditMode` (`Unspecified`, `FullInline`, `IndividualInline`, `Dialog`) to `ViewModel.Table<T>`, `TableFieldDefinition`, `TableField`, and `InlineEditGrid`.
- **Tabs support**: Added `TabsFieldDefinition` and `FormFieldType.Tabs`.
- **`SectionViewModel`**: Added `SectionViewModel` with `HeaderFormField` and `HeaderName` properties (replacing the now-obsolete `headerField` parameters on `ListFieldDefinition<T>` and `ViewModel` list helpers).
- **`[Display]` attribute fallback**: `FormFieldDefinition` now falls back to `[Display(Name = ..., Description = ...)]` when no localization resource entry is found.
