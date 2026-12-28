using Microsoft.AspNetCore.Components;
using Mimeo.DynamicUI.Data;
using Mimeo.DynamicUI.Data.OData;

namespace Mimeo.DynamicUI.Blazor.Forms.DataFilter
{
    public partial class DataFilterList
    {
        [Parameter]
        public FilterViewModel? FilterViewModel { get; set; }

        [Parameter]
        public EventCallback OnChange { get; set; }

        /// <summary>
        /// Raised when the user wants to remove all filters. The link for that is only shown when this is set.
        /// </summary>
        [Parameter]
        public EventCallback OnClear { get; set; }

        /// <summary>
        /// Whether there are filters that this list doesn't show but <see cref="OnClear"/> removes
        /// </summary>
        [Parameter]
        public bool HasOtherFilters { get; set; }

        [Parameter]
        public bool Visible { get; set; } = true;

        [Parameter]
        public ODataExpressionGenerator? ODataExpressionGenerator { get; set; }

        [Parameter]
        public Dictionary<string, Type> CustomFormFieldTypes { get; set; } = [];

        public bool HasFilters => FilterViewModel?.Filters.Count > 0;

        protected override void OnParametersSet()
        {
            base.OnParametersSet();
        }

        public void AddFilter(DataFieldDefinition property)
        {
            FilterViewModel?.Filters.Add(new DataQueryFilter(property));
            this.StateHasChanged();
        }

        private async Task OnFilterChange(DataQueryFilter filter)
        {
            if (OnChange.HasDelegate)
            {
                await OnChange.InvokeAsync();
            }
        }

        private async Task OnFilterDelete(DataQueryFilterBase filter)
        {
            if (FilterViewModel != null && FilterViewModel.Filters.Remove(filter))
            {
                this.StateHasChanged();

                if (OnChange.HasDelegate)
                {
                    await OnChange.InvokeAsync();
                }
            }
        }
    }
}
