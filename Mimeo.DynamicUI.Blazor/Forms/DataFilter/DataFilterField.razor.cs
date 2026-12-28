using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Mimeo.DynamicUI.Blazor.Extensions;
using Mimeo.DynamicUI.Data;
using Mimeo.DynamicUI.Data.OData;
using Radzen.Blazor;

namespace Mimeo.DynamicUI.Blazor.Forms.DataFilter
{
    public partial class DataFilterField
    {
        private ElementReference _customSplitButton;
        private RadzenPopup? _popup;
        private IEnumerable<FilterOperatorItem>? _filterOperators;

        [Parameter]
        public required DataQueryFilter Filter { get; set; }

        [Parameter]
        public EventCallback OnChange { get; set; }

        [Parameter]
        public EventCallback<MouseEventArgs> OnDelete { get; set; }

        [Parameter]
        public ODataExpressionGenerator? ODataExpressionGenerator { get; set; }

        [Parameter]
        public Dictionary<string, Type> CustomFormFieldTypes { get; set; } = [];

        private FilterOperatorItem? SelectedFilterOperator
        {
            get => _selectedFilterOperator;
            set
            {
                _selectedFilterOperator = value;
                var wasPartialText = IsPartialText;
                Filter.Operator = value?.FilterOperator ?? default;
                if (wasPartialText && !IsPartialText)
                {
                    // Other operators need a complete value, which the text only is when it's a whole GUID
                    Filter.Value = Filter.Value?.ToString() is { } text && FilterValueConverter.IsGuid(Filter.FilterDefinition)
                        ? FilterValueConverter.Parse(Filter.FilterDefinition, Filter.Operator.GetValueOrDefault(), text, dateTimeConverter: null)
                        : null;
                }
            }
        }
        private FilterOperatorItem? _selectedFilterOperator;

        private bool _isNew;

        private bool IsValueless => FilterValueConverter.IsValueless(Filter.Operator);

        private bool IsPartialText => FilterValueConverter.IsPartialText(Filter.FilterDefinition, Filter.Operator, Filter.Value);

        private bool IsWholeDay => FilterValueConverter.IsWholeDay(Filter.FilterDefinition, Filter.Operator, Filter.Value, dateTimeConverter);

        protected override void OnInitialized()
        {
            // OnParametersSet gives new filters an operator, so this has to be checked first
            _isNew = Filter.Operator == null && Filter.Value == null;
        }

        protected override void OnParametersSet()
        {
            if (ODataExpressionGenerator == null)
            {
                return;
            }

            var operators = ODataExpressionGenerator.GetSupportedFilterOperators(Filter.FilterDefinition);
            if (Filter.Operator is { } currentOperator)
            {
                // Header filters have operators that this list doesn't offer, such as "Is null".
                // Without this, showing such a filter would change its operator.
                operators = operators.Union([currentOperator]);
            }

            _filterOperators = operators.Select(o => new FilterOperatorItem
            {
                FilterOperator = o,
                Label = lang.GetValueOrDefault("filteroperator_" + o.ToString("f").ToLower())
            }).ToList();
            SelectedFilterOperator = _filterOperators.SingleOrDefault(o => o.FilterOperator == Filter.Operator) ?? _filterOperators.FirstOrDefault();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender && _popup != null && _customSplitButton.Id != null 
                && _isNew /* Show if a user added the filter, don't if it was loaded from the URL */)
            {
                await _popup.ToggleAsync(_customSplitButton);
            }
        }

        private async Task OnSave()
        {
            if (_popup != null)
            {
                await _popup.CloseAsync();
            }
            
            await OnChange.InvokeAsync();
        }

        protected class FilterOperatorItem
        {
            public DataFilterOperator FilterOperator { get; set; }
            public required string Label { get; set; }
        }
    }
}
