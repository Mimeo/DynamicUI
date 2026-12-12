using AwesomeAssertions;

namespace Mimeo.DynamicUI.Tests.FormFieldDefinitions
{
    public class CustomFormFieldDefinitionTests
    {
        [Fact]
        public void SingleArgConstructor_LeavesCustomKeyNull()
        {
            var vm = new TestViewModel();
            var definition = new CustomFormFieldDefinition(() => vm.Value);

            definition.Type.Should().Be(FormFieldType.Custom);
            definition.CustomKey.Should().BeNull();
            definition.LanguageKey.Should().Be("testviewmodel_value");
        }

        [Fact]
        public void TwoArgConstructor_SetsCustomKeyWithoutOverridingLanguageKey()
        {
            var vm = new TestViewModel();
            var definition = new CustomFormFieldDefinition(() => vm.Value, "MyCustomKey");

            definition.Type.Should().Be(FormFieldType.Custom);
            definition.CustomKey.Should().Be("MyCustomKey");
            definition.LanguageKey.Should().Be("testviewmodel_value");
        }

        private class TestViewModel
        {
            public string Value { get; set; } = string.Empty;
        }
    }
}
