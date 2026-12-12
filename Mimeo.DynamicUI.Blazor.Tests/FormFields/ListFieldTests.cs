using AwesomeAssertions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Mimeo.DynamicUI.Blazor.Controls;
using Mimeo.DynamicUI.Blazor.FormFields;
using Mimeo.DynamicUI.Blazor.Services;
using Radzen;

namespace Mimeo.DynamicUI.Blazor.Tests.FormFields
{
    public class ListFieldTests
    {
        [Theory]
        [InlineData(FormFieldType.SectionList)]
        [InlineData(FormFieldType.ReorderableSectionList)]
        public void RendersHeaderNameFromSectionViewModel(FormFieldType fieldType)
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["section_one_key"] = "Section One Localized"
            });
            var parent = new ParentViewModel
            {
                NamedSections =
                [
                    new NamedSectionViewModel { Title = "section_one_key", Details = "Details 1" },
                    new NamedSectionViewModel { Title = "Literal Section Two", Details = "Details 2" }
                ]
            };
            var definition = new ListFieldDefinition<NamedSectionViewModel>(fieldType, () => parent.NamedSections);

            var component = RenderListField(context, parent, definition);

            var fieldsets = component.FindComponents<CollapsableFieldset>();
            fieldsets.Should().HaveCount(2);
            fieldsets[0].Find("legend").TextContent.Should().Contain("Section One Localized");
            fieldsets[1].Find("legend").TextContent.Should().Contain("Literal Section Two");
        }

        [Theory]
        [InlineData(FormFieldType.SectionList)]
        [InlineData(FormFieldType.ReorderableSectionList)]
        public void PrefersHeaderFormFieldOverHeaderNameOnSectionViewModel(FormFieldType fieldType)
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["bothheadersectionviewmodel_title"] = "Section Title"
            });
            var parent = new ParentViewModel
            {
                BothHeaderSections =
                [
                    new BothHeaderSectionViewModel { Title = "Field Value", FallbackName = "Fallback String Name", Details = "Details 1" }
                ]
            };
            var definition = new ListFieldDefinition<BothHeaderSectionViewModel>(fieldType, () => parent.BothHeaderSections);

            var component = RenderListField(context, parent, definition);

            var legend = component.Find("legend");
            legend.TextContent.Should().Contain("Section Title:");
            legend.QuerySelector("input")!.GetAttribute("value").Should().Be("Field Value");
            legend.TextContent.Should().NotContain("Fallback String Name");
        }

        [Theory]
        [InlineData(FormFieldType.SectionList)]
        [InlineData(FormFieldType.ReorderableSectionList)]
        public void SupportsRegularViewModelsInSectionLists(FormFieldType fieldType)
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["plainsectionviewmodel_details"] = "Details"
            });
            var parent = new ParentViewModel
            {
                PlainSections =
                [
                    new PlainSectionViewModel { Details = "Plain Details" }
                ]
            };
            var definition = new ListFieldDefinition<PlainSectionViewModel>(fieldType, () => parent.PlainSections);

            var component = RenderListField(context, parent, definition);

            component.FindComponents<CollapsableFieldset>().Should().ContainSingle();
            component.FindAll(".dynamic-form-row").Should().NotBeEmpty();

            var obsoleteHeaderDef = new ListFieldDefinition<PlainSectionViewModel>(fieldType, () => parent.PlainSections)
            {
#pragma warning disable CS0618 // Type or member is obsolete
                HeaderField = item => item.FormField(() => item.Details)
#pragma warning restore CS0618
            };
            var obsoleteComponent = RenderListField(context, parent, obsoleteHeaderDef);
            var legend = obsoleteComponent.Find("legend");
            legend.TextContent.Should().Contain("Details:");
            legend.QuerySelector("input")!.GetAttribute("value").Should().Be("Plain Details");
        }

        [Theory]
        [InlineData(FormFieldType.SectionList)]
        [InlineData(FormFieldType.ReorderableSectionList)]
        public void RendersSectionViewModelInReadOnlyMode(FormFieldType fieldType)
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["section_key"] = "ReadOnly Section"
            });
            var parent = new ParentViewModel
            {
                NamedSections =
                [
                    new NamedSectionViewModel { Title = "section_key", Details = "Details 1" }
                ]
            };
            var definition = new ListFieldDefinition<NamedSectionViewModel>(fieldType, () => parent.NamedSections)
            {
                ReadOnly = true
            };

            var component = RenderListField(context, parent, definition);

            component.Find("legend").TextContent.Should().Contain("ReadOnly Section");
            component.FindAll(".dynamic-view-row").Should().NotBeEmpty();
            component.FindAll(".dynamic-form-row").Should().BeEmpty();
        }

        private static IRenderedComponent<DynamicField> RenderListField<TItem>(
            BunitContext context,
            ParentViewModel viewModel,
            ListFieldDefinition<TItem> definition)
        {
            return context.Render<DynamicField>(parameters => parameters
                .Add(p => p.FormField, definition)
                .Add(p => p.ViewModel, viewModel));
        }

        private static BunitContext CreateContext(Dictionary<string, string>? translations = null)
        {
            var context = new BunitContext();
            context.JSInterop.Mode = JSRuntimeMode.Loose;
            context.Services.AddRadzenComponents();
            context.Services.AddSingleton<TaskRunningService>();
            context.Services.AddSingleton<IStringLocalizer>(new DictionaryStringLocalizer(translations ?? []));
            return context;
        }

        private sealed class DictionaryStringLocalizer(Dictionary<string, string> entries) : IStringLocalizer
        {
            public LocalizedString this[string name] => entries.TryGetValue(name, out var value)
                ? new LocalizedString(name, value, resourceNotFound: false)
                : new LocalizedString(name, name, resourceNotFound: true);

            public LocalizedString this[string name, params object[] arguments] => this[name];

            public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
        }

        private class ParentViewModel : ViewModel
        {
            public List<NamedSectionViewModel> NamedSections { get; set; } = [];
            public List<BothHeaderSectionViewModel> BothHeaderSections { get; set; } = [];
            public List<PlainSectionViewModel> PlainSections { get; set; } = [];
        }

        private class NamedSectionViewModel : SectionViewModel
        {
            public string? Title { get; set; }
            public string? Details { get; set; }

            public override string? HeaderName => Title;

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => Details);
            }
        }

        private class BothHeaderSectionViewModel : SectionViewModel
        {
            public string? Title { get; set; }
            public string? FallbackName { get; set; }
            public string? Details { get; set; }

            public override FormFieldDefinition? HeaderFormField => FormField(() => Title);

            public override string? HeaderName => FallbackName;

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => Details);
            }
        }

        private class PlainSectionViewModel : ViewModel
        {
            public string? Details { get; set; }

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => Details);
            }
        }
    }
}
