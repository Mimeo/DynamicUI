using AwesomeAssertions;
using System.ComponentModel.DataAnnotations;

namespace Mimeo.DynamicUI.Tests.FormFieldDefinitions
{
    public class DecimalFieldDefinitionTests
    {
        [Fact]
        public void Constructors_SetDecimalTypeAndMetadata()
        {
            var vm = new TestViewModel();

            var nonNullable = new DecimalFieldDefinition(() => vm.PlainDecimal);
            var nullable = new DecimalFieldDefinition(() => vm.NullableDecimal);

            nonNullable.Type.Should().Be(FormFieldType.Decimal);
            nonNullable.LanguageKey.Should().Be("testviewmodel_plaindecimal");
            nonNullable.Min.Should().BeNull();
            nonNullable.Max.Should().BeNull();

            nullable.Type.Should().Be(FormFieldType.Decimal);
            nullable.LanguageKey.Should().Be("testviewmodel_nullabledecimal");
            nullable.Min.Should().BeNull();
            nullable.Max.Should().BeNull();
        }

        [Fact]
        public void MinAndMax_PullFromRangeAttributes_WhenNotExplicitlySet()
        {
            var vm = new TestViewModel();
            var doubleRange = new DecimalFieldDefinition(() => vm.DoubleRangeProp);
            var intRange = new DecimalFieldDefinition(() => vm.IntRangeProp);
            var typedRange = new DecimalFieldDefinition(() => vm.TypedRangeProp);

            doubleRange.Min.Should().Be(0.5m);
            doubleRange.Max.Should().Be(99.5m);

            intRange.Min.Should().Be(5m);
            intRange.Max.Should().Be(50m);

            typedRange.Min.Should().Be(-12.34m);
            typedRange.Max.Should().Be(56.78m);
        }

        [Fact]
        public void ExplicitMinAndMax_OverrideRangeAttributeValues()
        {
            var vm = new TestViewModel();
            var bothOverridden = new DecimalFieldDefinition(() => vm.DoubleRangeProp)
            {
                Min = 1.25m,
                Max = 200.5m
            };
            var onlyMinOverridden = new DecimalFieldDefinition(() => vm.DoubleRangeProp)
            {
                Min = 1.25m
            };
            var onlyMaxOverridden = new DecimalFieldDefinition(() => vm.DoubleRangeProp)
            {
                Max = 200.5m
            };

            bothOverridden.Min.Should().Be(1.25m);
            bothOverridden.Max.Should().Be(200.5m);

            onlyMinOverridden.Min.Should().Be(1.25m);
            onlyMinOverridden.Max.Should().Be(99.5m);

            onlyMaxOverridden.Min.Should().Be(0.5m);
            onlyMaxOverridden.Max.Should().Be(200.5m);
        }

        [Fact]
        public void ViewModelFormField_ReturnsDecimalFieldDefinitionAndRespectsRangeFallback()
        {
            var vm = new TestViewModel();
            var fields = vm.GetEditForm();

            var rangeField = fields[nameof(TestViewModel.DoubleRangeProp)].Should().BeOfType<DecimalFieldDefinition>().Subject;
            rangeField.Min.Should().Be(0.5m);
            rangeField.Max.Should().Be(99.5m);
            rangeField.DecimalPlaces.Should().Be(2);

            var explicitField = fields[nameof(TestViewModel.ExplicitOverrideProp)].Should().BeOfType<DecimalFieldDefinition>().Subject;
            explicitField.Min.Should().Be(2.5m);
            explicitField.Max.Should().Be(20.5m);

            var nullableField = fields[nameof(TestViewModel.NullableRangeProp)].Should().BeOfType<DecimalFieldDefinition>().Subject;
            nullableField.Min.Should().Be(1m);
            nullableField.Max.Should().Be(9m);
        }

        private class TestViewModel : ViewModel
        {
            public decimal PlainDecimal { get; set; }

            public decimal? NullableDecimal { get; set; }

            [Range(0.5, 99.5)]
            public decimal DoubleRangeProp { get; set; }

            [Range(5, 50)]
            public decimal IntRangeProp { get; set; }

            [Range(typeof(decimal), "-12.34", "56.78")]
            public decimal TypedRangeProp { get; set; }

            [Range(0.5, 99.5)]
            public decimal ExplicitOverrideProp { get; set; }

            [Range(1, 9)]
            public decimal? NullableRangeProp { get; set; }

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => DoubleRangeProp, decimalPlaces: 2);
                yield return FormField(() => ExplicitOverrideProp, decimalPlaces: 2, min: 2.5m, max: 20.5m);
                yield return FormField(() => NullableRangeProp, decimalPlaces: 2);
            }
        }
    }
}
