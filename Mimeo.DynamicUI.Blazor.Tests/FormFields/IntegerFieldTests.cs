using AwesomeAssertions;
using Bunit;
using Mimeo.DynamicUI.Blazor.FormFields;
using Radzen;
using Radzen.Blazor;
using System.ComponentModel.DataAnnotations;

namespace Mimeo.DynamicUI.Blazor.Tests.FormFields
{
    public class IntegerFieldTests
    {
        [Fact]
        public void RendersMinAndMax_FromIntegerFieldDefinition()
        {
            using var context = CreateContext();
            var vm = new TestViewModel { PlainValue = 5 };
            var definition = new IntegerFieldDefinition(() => vm.PlainValue)
            {
                Min = 1,
                Max = 10
            };

            var component = context.Render<IntegerField>(parameters => parameters
                .Add(p => p.Definition, definition)
                .Add(p => p.ViewModel, vm));

            var numeric = component.FindComponent<RadzenNumeric<int>>().Instance;
            numeric.Min.Should().Be(1);
            numeric.Max.Should().Be(10);
        }

        [Fact]
        public void RendersMinAndMax_FromRangeAttribute_WhenUsingIntegerFieldDefinition()
        {
            using var context = CreateContext();
            var vm = new TestViewModel { RangeValue = 25 };
            var definition = new IntegerFieldDefinition(() => vm.RangeValue);

            var component = context.Render<IntegerField>(parameters => parameters
                .Add(p => p.Definition, definition)
                .Add(p => p.ViewModel, vm));

            var numeric = component.FindComponent<RadzenNumeric<int>>().Instance;
            numeric.Min.Should().Be(10);
            numeric.Max.Should().Be(100);
        }

        [Fact]
        public void ComponentParameters_OverrideDefinitionAndRangeAttribute()
        {
            using var context = CreateContext();
            var vm = new TestViewModel { RangeValue = 25 };
            var definition = new IntegerFieldDefinition(() => vm.RangeValue)
            {
                Min = 20,
                Max = 80
            };

            var component = context.Render<IntegerField>(parameters => parameters
                .Add(p => p.Definition, definition)
                .Add(p => p.ViewModel, vm)
                .Add(p => p.Min, 5));

            var numeric = component.FindComponent<RadzenNumeric<int>>().Instance;
            numeric.Min.Should().Be(5);
            numeric.Max.Should().Be(80);
        }

        [Fact]
        public void LeavesMinAndMaxNull_WhenNotConfiguredAndNoRangeAttribute()
        {
            using var context = CreateContext();
            var vm = new TestViewModel { PlainValue = 42 };
            var definition = new IntegerFieldDefinition(() => vm.PlainValue);

            var component = context.Render<IntegerField>(parameters => parameters
                .Add(p => p.Definition, definition)
                .Add(p => p.ViewModel, vm));

            var numeric = component.FindComponent<RadzenNumeric<int>>().Instance;
            numeric.Min.Should().BeNull();
            numeric.Max.Should().BeNull();
        }

        [Fact]
        public void RendersSpan_WhenReadOnly()
        {
            using var context = CreateContext();
            var vm = new TestViewModel { RangeValue = 42 };
            var definition = new IntegerFieldDefinition(() => vm.RangeValue)
            {
                ReadOnly = true
            };

            var component = context.Render<IntegerField>(parameters => parameters
                .Add(p => p.Definition, definition)
                .Add(p => p.ViewModel, vm));

            component.Find("span").TextContent.Should().Be("42");
            component.FindComponents<RadzenNumeric<int>>().Should().BeEmpty();
        }

        private static BunitContext CreateContext()
        {
            var context = new BunitContext();
            context.JSInterop.Mode = JSRuntimeMode.Loose;
            context.Services.AddRadzenComponents();
            return context;
        }

        private class TestViewModel : ViewModel
        {
            public int PlainValue { get; set; }

            [Range(10, 100)]
            public int RangeValue { get; set; }
        }
    }
}
