using Microsoft.Extensions.Localization;
using Mimeo.DynamicUI.Data;
using Mimeo.DynamicUI.Data.OData;
using Mimeo.DynamicUI.Extensions;

namespace Mimeo.DynamicUI.Blazor.Forms.DataFilter
{
    public class FilterViewModel
    {
        public FilterViewModel(IEnumerable<FormFieldDefinition> availableSearchFields, IStringLocalizer lang, ODataExpressionGenerator oDataExpressionGenerator) 
        {
            AvailableSearchFields = Flatten(availableSearchFields.Select(f => new DataFieldDefinition(f)))
                .Where(f => oDataExpressionGenerator.GetSupportedFilterOperators(f).Any())
                .ToList();
            SearchFieldsDisplay = AvailableSearchFields.ToDictionary(
                f => f.ODataPath, 
                f => string.Join("/", f.Path.Select(p => lang.GetPropertyName(p.FormFieldDefinition)))
                );
        }

        public IReadOnlyList<DataFieldDefinition> AvailableSearchFields { get; }
        public IReadOnlyDictionary<string, string> SearchFieldsDisplay { get; }

        /// <summary>
        /// Fields shown in the grid. A saved query can filter or sort by these even when they aren't search fields.
        /// </summary>
        public IReadOnlyList<DataFieldDefinition> ListFields { get; init; } = [];

        public List<DataQueryFilterBase> Filters { get; set; } = new();
        public string? SearchText { get; set; }

        internal DataFieldDefinition GetField(string? oDataPath) => AvailableSearchFields.Concat(ListFields).First(f => f.ODataPath == oDataPath);

        /// <summary>
        /// Finds a field that users can filter by, ignoring case
        /// </summary>
        internal DataFieldDefinition? FindField(string oDataPath)
            => AvailableSearchFields.Concat(ListFields.Where(f => f.FormFieldDefinition.Filterable))
                .FirstOrDefault(f => string.Equals(f.ODataPath, oDataPath, StringComparison.OrdinalIgnoreCase));

        private static IEnumerable<DataFieldDefinition> Flatten(IEnumerable<DataFieldDefinition> formFieldDefinitions)
        {
            foreach (var formFieldDefinition in formFieldDefinitions)
            {
                yield return formFieldDefinition;
                if (formFieldDefinition.IsCollection)
                {
                    var collectionItemFields = formFieldDefinition.GetCollectionItemFields();
                    if (collectionItemFields != null)
                    {
                        foreach (var child in Flatten(collectionItemFields.Select(f => new DataFieldDefinition(f, formFieldDefinition))))
                        {
                            yield return child;
                        }
                    }
                }
            }
        }
    }
}
