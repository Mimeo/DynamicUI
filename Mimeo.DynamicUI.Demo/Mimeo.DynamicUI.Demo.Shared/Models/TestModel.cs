using CsvHelper;

namespace Mimeo.DynamicUI.Demo.Shared.Models
{
    [CsvRecord]
    public partial class TestModel
    {
        public Guid Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? HTML { get; set; }
        public string? JSON { get; set; }
        public int Number { get; set; }
        public int RangeNumber { get; set; }
        public decimal Decimal { get; set; }
        public decimal RangeDecimal { get; set; }
        public DateTime DateTimeUtc { get; set; }
        public DateTimeOffset DateTimeOffset { get; set; }
        public TimeSpan Time { get; set; }
        public string? SingleSelect { get; set; }
        [CsvConverter(typeof(JsonCsvConverter<List<string>>))]
        public List<string> MultiSelect { get; set; } = new();
        public string? ComboBox { get; set; }
        public string? Color { get; set; }
        [CsvColumn(Prefix = "Section.")]
        public SubModelSimple Section { get; set; } = new();
        [CsvConverter(typeof(JsonCsvConverter<List<string>>))]
        public List<string> StringList { get; set; } = new();

        // Lists of objects have no flat CSV representation; they round-trip through JSON import/export only
        [CsvIgnore]
        public List<SubModelSimple> SimpleModelList { get; set; } = new();
        [CsvIgnore]
        public List<SubModelSimple> IndividualInlineModelList { get; set; } = new();
        [CsvIgnore]
        public List<SubModelAdvanced> AdvancedModelList { get; set; } = new();
        [CsvIgnore]
        public List<SubModelAdvanced> DialogModelList { get; set; } = new();
        [CsvIgnore]
        public List<SubModelSimple> TabItems { get; set; } = new();
        public string? NullableString { get; set; }
        public bool Enabled { get; set; }
        public bool EnableHiddenProperties { get; set; }
        public string? HiddenString { get; set; }
        public Guid? RelatedModelId { get; set; }
        [CsvConverter(typeof(JsonCsvConverter<List<Guid>>))]
        public List<Guid>? RelatedModelIds { get; set; }
        public int CustomFormField { get; set; }
        public int CustomFormFieldWithKey { get; set; }
        public string? DisplayAttributeField { get; set; }

        [CsvRecord]
        public partial class SubModelSimple
        {
            public string? Property1 { get; set; }
            public int Property2 { get; set; }
        }

        public class SubModelAdvanced
        {
            public string? Property1 { get; set; }
            public int Property2 { get; set; }
            public List<string> SubList { get; set; } = [];
        }
    }
}
