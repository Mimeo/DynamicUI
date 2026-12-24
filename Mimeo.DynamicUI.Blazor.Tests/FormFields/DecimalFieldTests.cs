using AwesomeAssertions;
using Bunit;
using Mimeo.DynamicUI.Blazor.FormFields;
using Radzen;
using Radzen.Blazor;
using System.ComponentModel.DataAnnotations;

namespace Mimeo.DynamicUI.Blazor.Tests.FormFields
{
    public class DecimalFieldTests
    {
        [Fact]
        public void RendersMinAndMax_FromDecimalFieldDefinition()
        {
            using var context = CreateContext();
            var vm = new TestViewModel { PlainValue = 5.5m };
            var definition = new DecimalFieldDefinition(() => vm.PlainValue)
            {
                DecimalPlaces = 2,
                Min = 1.5m,
                Max = 10.5m
            };

            var component = context.Render<DecimalField>(parameters => parameters
                .Add(p => p.Definition, definition)
                .Add(p => p.ViewModel, vm));

            var numeric = component.FindComponent<RadzenNumeric<decimal>>().Instance;
            numeric.Min.Should().Be(1.5m);
            numeric.Max.Should().Be(10.5m);
        }

        [Fact]
        public void RendersMinAndMax_FromRangeAttribute_WhenUsingDecimalFieldDefinition()
        {
            using var context = CreateContext();
            var vm = new TestViewModel { RangeValue = 25.5m };
            var definition = new DecimalFieldDefinition(() => vm.RangeValue)
            {
                DecimalPlaces = 2
            };

            var component = context.Render<DecimalField>(parameters => parameters
                .Add(p => p.Definition, definition)
                .Add(p => p.ViewModel, vm));

            var numeric = component.FindComponent<RadzenNumeric<decimal>>().Instance;
            numeric.Min.Should().Be(0.5m);
            numeric.Max.Should().Be(99.5m);
        }

        [Fact]
        public void ComponentParameters_OverrideDefinitionAndRangeAttribute()
        {
            using var context = CreateContext();
            var vm = new TestViewModel { RangeValue = 25.5m };
            var definition = new DecimalFieldDefinition(() => vm.RangeValue)
            {
                DecimalPlaces = 2,
                Min = 20m,
                Max = 80m
            };

            var component = context.Render<DecimalField>(parameters => parameters
                .Add(p => p.Definition, definition)
                .Add(p => p.ViewModel, vm)
                .Add(p => p.Min, 5.25m));

            var numeric = component.FindComponent<RadzenNumeric<decimal>>().Instance;
            numeric.Min.Should().Be(5.25m);
            numeric.Max.Should().Be(80m);
        }

        [Fact]
        public void LeavesMinAndMaxNull_WhenNotConfiguredAndNoRangeAttribute()
        {
            using var context = CreateContext();
            var vm = new TestViewModel { PlainValue = 42.5m };
            var definition = new DecimalFieldDefinition(() => vm.PlainValue)
            {
                DecimalPlaces = 2
            };

            var component = context.Render<DecimalField>(parameters => parameters
                .Add(p => p.Definition, definition)
                .Add(p => p.ViewModel, vm));

            var numeric = component.FindComponent<RadzenNumeric<decimal>>().Instance;
            numeric.Min.Should().BeNull();
            numeric.Max.Should().BeNull();
        }

        [Fact]
        public void RendersSpan_WhenReadOnly()
        {
            using var context = CreateContext();
            var vm = new TestViewModel { RangeValue = 42.5m };
            var definition = new DecimalFieldDefinition(() => vm.RangeValue)
            {
                DecimalPlaces = 2,
                ReadOnly = true
            };

            var component = context.Render<DecimalField>(parameters => parameters
                .Add(p => p.Definition, definition)
                .Add(p => p.ViewModel, vm));

            component.Find("span").TextContent.Should().Be("42.5");
            component.FindComponents<RadzenNumeric<decimal>>().Should().BeEmpty();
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
            public decimal PlainValue { get; set; }

            [Range(0.5, 99.5)]
            public decimal RangeValue { get; set; }
        }
    }
}
