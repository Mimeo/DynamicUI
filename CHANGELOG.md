# Changelog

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
