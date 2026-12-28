using AwesomeAssertions;
using System.ComponentModel.DataAnnotations;

namespace Mimeo.DynamicUI.Tests.FormFieldDefinitions
{
    public class IntegerFieldDefinitionTests
    {
        [Fact]
        public void Constructors_SetIntegerTypeAndMetadata()
        {
            var vm = new TestViewModel();

            var nonNullable = new IntegerFieldDefinition(() => vm.PlainInt);
            var nullable = new IntegerFieldDefinition(() => vm.NullableInt);

            nonNullable.Type.Should().Be(FormFieldType.Integer);
            nonNullable.LanguageKey.Should().Be("testviewmodel_plainint");
            nonNullable.Min.Should().BeNull();
            nonNullable.Max.Should().BeNull();

            nullable.Type.Should().Be(FormFieldType.Integer);
            nullable.LanguageKey.Should().Be("testviewmodel_nullableint");
            nullable.Min.Should().BeNull();
            nullable.Max.Should().BeNull();
        }

        [Fact]
        public void MinAndMax_PullFromIntRangeAttribute_WhenNotExplicitlySet()
        {
            var vm = new TestViewModel();
            var definition = new IntegerFieldDefinition(() => vm.IntRangeProp);

            definition.Min.Should().Be(5);
            definition.Max.Should().Be(50);
        }

        [Fact]
        public void MinAndMax_PullFromDoubleAndTypedRangeAttributes()
        {
            var vm = new TestViewModel();
            var doubleRange = new IntegerFieldDefinition(() => vm.DoubleRangeProp);
            var typedRange = new IntegerFieldDefinition(() => vm.TypedRangeProp);

            doubleRange.Min.Should().Be(0);
            doubleRange.Max.Should().Be(int.MaxValue);

            typedRange.Min.Should().Be(-10);
            typedRange.Max.Should().Be(10);
        }

        [Fact]
        public void ExplicitMinAndMax_OverrideRangeAttributeValues()
        {
            var vm = new TestViewModel();
            var bothOverridden = new IntegerFieldDefinition(() => vm.IntRangeProp)
            {
                Min = 1,
                Max = 100
            };
            var onlyMinOverridden = new IntegerFieldDefinition(() => vm.IntRangeProp)
            {
                Min = 1
            };
            var onlyMaxOverridden = new IntegerFieldDefinition(() => vm.IntRangeProp)
            {
                Max = 100
            };

            bothOverridden.Min.Should().Be(1);
            bothOverridden.Max.Should().Be(100);

            onlyMinOverridden.Min.Should().Be(1);
            onlyMinOverridden.Max.Should().Be(50);

            onlyMaxOverridden.Min.Should().Be(5);
            onlyMaxOverridden.Max.Should().Be(100);
        }

        [Fact]
        public void ViewModelFormField_ReturnsIntegerFieldDefinitionAndRespectsRangeFallback()
        {
            var vm = new TestViewModel();
            var fields = vm.GetEditForm();

            var rangeField = fields[nameof(TestViewModel.IntRangeProp)].Should().BeOfType<IntegerFieldDefinition>().Subject;
            rangeField.Min.Should().Be(5);
            rangeField.Max.Should().Be(50);

            var explicitField = fields[nameof(TestViewModel.ExplicitOverrideProp)].Should().BeOfType<IntegerFieldDefinition>().Subject;
            explicitField.Min.Should().Be(2);
            explicitField.Max.Should().Be(20);

            var nullableField = fields[nameof(TestViewModel.NullableRangeProp)].Should().BeOfType<IntegerFieldDefinition>().Subject;
            nullableField.Min.Should().Be(1);
            nullableField.Max.Should().Be(9);
        }

        private class TestViewModel : ViewModel
        {
            public int PlainInt { get; set; }

            public int? NullableInt { get; set; }

            [Range(5, 50)]
            public int IntRangeProp { get; set; }

            [Range(5, 50)]
            public int ExplicitOverrideProp { get; set; }

            [Range(1, 9)]
            public int? NullableRangeProp { get; set; }

            [Range(0, double.MaxValue)]
            public int DoubleRangeProp { get; set; }

            [Range(typeof(int), "-10", "10")]
            public int TypedRangeProp { get; set; }

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => IntRangeProp);
                yield return FormField(() => ExplicitOverrideProp, min: 2, max: 20);
                yield return FormField(() => NullableRangeProp);
            }
        }
    }
}
