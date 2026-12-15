using AwesomeAssertions;
using System.ComponentModel.DataAnnotations;

namespace Mimeo.DynamicUI.Tests.FormFieldDefinitions
{
    public class FormFieldDefinitionTests
    {
        [Fact]
        public void Constructor_WithNewHiddenPropertyInHierarchy_DoesNotThrowAmbiguousMatchException()
        {
            var definition = new FormFieldDefinition(typeof(DerivedViewModel), typeof(int), nameof(DerivedViewModel.Value));

            definition.Property.Should().NotBeNull();
            definition.Property!.DeclaringType.Should().Be(typeof(IntermediateViewModel));
            definition.Property.GetCustomAttributes(typeof(DisplayAttribute), false)
                .Cast<DisplayAttribute>()
                .Single()
                .Name.Should().Be("Intermediate Value");
        }

        private class BaseViewModel
        {
            [Display(Name = "Base Value")]
            public string? Value { get; set; }
        }

        private class IntermediateViewModel : BaseViewModel
        {
            [Display(Name = "Intermediate Value")]
            public new int Value { get; set; }
        }

        private class DerivedViewModel : IntermediateViewModel
        {
        }
    }
}
