using Mimeo.DynamicUI.Blazor.Forms.DataFilter;
using Mimeo.DynamicUI.Data;
using Radzen;
using System.Collections;

namespace Mimeo.DynamicUI.Blazor.Extensions
{
    public static class RadzenLoadDataArgsExtensions
    {
        public static DataQuery ToODataQuery(this LoadDataArgs args, ViewModel viewModel) => ToODataQuery(args, viewModel, dateTimeConverter: null);

        /// <param name="dateTimeConverter">Converts the dates that users pick, which are in the time zone that the field is shown in, to UTC. If null, they are used as they are.</param>
        public static DataQuery ToODataQuery(this LoadDataArgs args, ViewModel viewModel, IDateTimeConverter? dateTimeConverter)
        {
            var query = new DataQuery
            {
                Skip = args.Skip,
                Top = args.Top,
            };
            foreach (var filter in args.Filters ?? [])
            {
                if (string.IsNullOrEmpty(filter.Property))
                {
                    continue;
                }

                var formFieldDefinition = viewModel.GetListForm().Values.SingleOrDefault(f => f.PropertyName == filter.Property);
                if (formFieldDefinition == null)
                {
                    // Attempt to guess if we can't find it
                    formFieldDefinition = new FormFieldDefinition(className: "", (filter.FilterValue ?? filter.SecondFilterValue)?.GetType() ?? typeof(string), filter.Property);
                }

                query.Filters.AddRange(ToDataQueryFilters(filter, new DataFieldDefinition(formFieldDefinition), dateTimeConverter));
            }
            foreach (var sort in args.Sorts ?? [])
            {
                if (string.IsNullOrEmpty(sort.Property))
                {
                    continue;
                }

                var formFieldDefinition = viewModel.GetListForm().Values.SingleOrDefault(f => f.PropertyName == sort.Property);
                if (formFieldDefinition == null)
                {
                    // Attempt to guess if we can't find it
                    formFieldDefinition = new FormFieldDefinition(className: "", typeof(string), sort.Property);
                }

                query.Sorts.Add(new DataQuerySort(new DataFieldDefinition(formFieldDefinition), sort.SortOrder == SortOrder.Descending));
            }
            return query;
        }


        public static DataQuery ToODataQuery(this LoadDataArgs args, Type viewModelType)
        {
            FormFieldDefinition getFormField(string propertyName, object? filterValue)
            {
                var property = viewModelType.GetProperty(propertyName);

                if (property != null)
                {
                    return new FormFieldDefinition(viewModelType, property.PropertyType, propertyName);
                }
                else
                {
                    // Attempt to guess the type if we can't find the property
                    return new FormFieldDefinition(viewModelType.Name, filterValue?.GetType() ?? typeof(string), propertyName);
                }
            }

            var query = new DataQuery
            {
                Skip = args.Skip,
                Top = args.Top,
            };
            foreach (var filter in args.Filters ?? [])
            {
                if (string.IsNullOrEmpty(filter.Property))
                {
                    continue;
                }

                query.Filters.AddRange(ToDataQueryFilters(filter, new DataFieldDefinition(getFormField(filter.Property, filter.FilterValue ?? filter.SecondFilterValue)), dateTimeConverter: null));
            }

            foreach (var sort in args.Sorts ?? [])
            {
                if (string.IsNullOrEmpty(sort.Property))
                {
                    continue;
                }

                query.Sorts.Add(new DataQuerySort(new DataFieldDefinition(getFormField(sort.Property, null)), sort.SortOrder == SortOrder.Descending));
            }
            return query;
        }

        public static DataQuery ToODataQuery<TViewModel>(this LoadDataArgs args) => ToODataQuery(args, typeof(TViewModel));

        private static List<DataQueryFilterBase> ToDataQueryFilters(FilterDescriptor filter, DataFieldDefinition field, IDateTimeConverter? dateTimeConverter)
        {
            var conditions = new List<DataQueryFilterBase>();
            AddCondition(filter.FilterOperator, filter.FilterValue);
            AddCondition(filter.SecondFilterOperator, filter.SecondFilterValue);

            if (conditions.Count > 1 && filter.LogicalFilterOperator == LogicalFilterOperator.Or)
            {
                // Grouped so that "or" only applies to this column, and not to the filters on other columns
                return [new DataQueryFilterGroup { FiltersConjunction = DataFilterConjunction.Or, Filters = conditions }];
            }

            return conditions;

            void AddCondition(FilterOperator filterOperator, object? value)
            {
                if (IsValueless(filterOperator))
                {
                    if (!CanCheck(field, filterOperator))
                    {
                        return;
                    }

                    // Radzen can still hold the value of the operator that was selected before this one
                    value = null;
                }
                else if (value == null)
                {
                    return;
                }

                conditions.Add(new DataQueryFilter(field, ToDataFilterOperator(filterOperator), ToUtc(value, field, dateTimeConverter)));
            }
        }

        private static object? ToUtc(object? value, DataFieldDefinition field, IDateTimeConverter? dateTimeConverter)
        {
            if (dateTimeConverter == null)
            {
                return value;
            }

            var displayMode = FilterValueConverter.GetDisplayMode(field);
            return value switch
            {
                DateTime dateTime => dateTimeConverter.DisplayToUtc(dateTime, displayMode),
                // Radzen adds the offset of the browser, which isn't always the time zone of the field
                DateTimeOffset dateTimeOffset => new DateTimeOffset(DateTime.SpecifyKind(dateTimeConverter.DisplayToUtc(dateTimeOffset.DateTime, displayMode), DateTimeKind.Utc)),
                _ => value
            };
        }

        private static bool IsValueless(FilterOperator filterOperator)
            => filterOperator is FilterOperator.IsNull or FilterOperator.IsNotNull or FilterOperator.IsEmpty or FilterOperator.IsNotEmpty;

        /// <summary>
        /// Whether OData can run the null or empty check on the field. Radzen also offers these checks for lists,
        /// and offers empty checks for text columns that are filtered as another type.
        /// </summary>
        private static bool CanCheck(DataFieldDefinition field, FilterOperator filterOperator)
        {
            var filterType = field.FormFieldDefinition.FilterType ?? field.FormFieldDefinition.PropertyType;
            if (filterType == typeof(string))
            {
                return true;
            }

            return filterOperator is FilterOperator.IsNull or FilterOperator.IsNotNull
                && !typeof(IEnumerable).IsAssignableFrom(filterType);
        }

        private static DataFilterOperator ToDataFilterOperator(FilterOperator filterOperator)
        {
            return filterOperator switch
            {
                FilterOperator.Equals => DataFilterOperator.Equals,
                FilterOperator.NotEquals => DataFilterOperator.NotEquals,
                FilterOperator.LessThan => DataFilterOperator.LessThan,
                FilterOperator.LessThanOrEquals => DataFilterOperator.LessThanOrEquals,
                FilterOperator.GreaterThan => DataFilterOperator.GreaterThan,
                FilterOperator.GreaterThanOrEquals => DataFilterOperator.GreaterThanOrEquals,
                FilterOperator.Contains => DataFilterOperator.Contains,
                FilterOperator.StartsWith => DataFilterOperator.StartsWith,
                FilterOperator.EndsWith => DataFilterOperator.EndsWith,
                FilterOperator.DoesNotContain => DataFilterOperator.DoesNotContain,
                FilterOperator.In => DataFilterOperator.In,
                FilterOperator.NotIn => DataFilterOperator.NotIn,
                FilterOperator.IsNull => DataFilterOperator.IsNull,
                FilterOperator.IsEmpty => DataFilterOperator.IsEmpty,
                FilterOperator.IsNotNull => DataFilterOperator.IsNotNull,
                FilterOperator.IsNotEmpty => DataFilterOperator.IsNotEmpty,
                FilterOperator.Custom => DataFilterOperator.Custom,
                _ => throw new NotImplementedException(),
            };
        }
    }
}
