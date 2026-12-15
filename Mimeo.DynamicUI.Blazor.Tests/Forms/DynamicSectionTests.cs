using AwesomeAssertions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Mimeo.DynamicUI.Blazor.Forms;
using Mimeo.DynamicUI.Blazor.Services;
using Mimeo.DynamicUI.Blazor.Views;
using Radzen;

namespace Mimeo.DynamicUI.Blazor.Tests.Forms
{
    public class DynamicSectionTests
    {
        [Fact]
        public void DynamicFormSection_SupportsSectionViewModelHeaderFieldAndNameAndRegularViewModel()
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["fieldsection_title"] = "Title",
                ["named_section_key"] = "Named Section",
                ["parentviewmodel_plainsection"] = "Plain Section"
            });

            var parent = new ParentViewModel();

            var fieldSection = context.Render<DynamicFormSection>(parameters => parameters
                .AddCascadingValue(new Microsoft.AspNetCore.Components.Forms.EditContext(parent.FieldSection))
                .Add(p => p.FormField, new SectionFormFieldDefinition(() => parent.FieldSection))
                .Add(p => p.ViewModel, parent.FieldSection));
            fieldSection.Find("legend").TextContent.Should().Contain("Title:");
            fieldSection.Find("legend input").GetAttribute("value").Should().Be("Field Header");

            var namedSection = context.Render<DynamicFormSection>(parameters => parameters
                .AddCascadingValue(new Microsoft.AspNetCore.Components.Forms.EditContext(parent.NamedSection))
                .Add(p => p.FormField, new SectionFormFieldDefinition(() => parent.NamedSection))
                .Add(p => p.ViewModel, parent.NamedSection));
            namedSection.Find("legend").TextContent.Should().Contain("Named Section");

            var plainSection = context.Render<DynamicFormSection>(parameters => parameters
                .AddCascadingValue(new Microsoft.AspNetCore.Components.Forms.EditContext(parent.PlainSection))
                .Add(p => p.FormField, new SectionFormFieldDefinition(() => parent.PlainSection))
                .Add(p => p.ViewModel, parent.PlainSection));
            plainSection.Find("legend").TextContent.Should().Contain("Plain Section");
        }

        [Fact]
        public void DynamicViewSection_SupportsSectionViewModelHeaderFieldAndNameAndRegularViewModel()
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["fieldsection_title"] = "Title",
                ["named_section_key"] = "Named Section",
                ["parentviewmodel_plainsection"] = "Plain Section"
            });

            var parent = new ParentViewModel();

            var fieldSection = context.Render<DynamicViewSection>(parameters => parameters
                .Add(p => p.FormField, new SectionFormFieldDefinition(() => parent.FieldSection))
                .Add(p => p.ViewModel, parent.FieldSection));
            var legend = fieldSection.Find("legend");
            legend.TextContent.Should().Contain("Title:");
            legend.TextContent.Should().Contain("Field Header");
            legend.QuerySelector("input").Should().BeNull();

            var namedSection = context.Render<DynamicViewSection>(parameters => parameters
                .Add(p => p.FormField, new SectionFormFieldDefinition(() => parent.NamedSection))
                .Add(p => p.ViewModel, parent.NamedSection));
            namedSection.Find("legend").TextContent.Should().Contain("Named Section");

            var plainSection = context.Render<DynamicViewSection>(parameters => parameters
                .Add(p => p.FormField, new SectionFormFieldDefinition(() => parent.PlainSection))
                .Add(p => p.ViewModel, parent.PlainSection));
            plainSection.Find("legend").TextContent.Should().Contain("Plain Section");
        }

        private static BunitContext CreateContext(Dictionary<string, string> translations)
        {
            var context = new BunitContext();
            context.JSInterop.Mode = JSRuntimeMode.Loose;
            context.Services.AddRadzenComponents();
            context.Services.AddSingleton<TaskRunningService>();
            context.Services.AddSingleton<IStringLocalizer>(new DictionaryStringLocalizer(translations));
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
            public FieldSection FieldSection { get; set; } = new() { Title = "Field Header" };
            public NamedSection NamedSection { get; set; } = new();
            public PlainSection PlainSection { get; set; } = new();
        }

        private class FieldSection : SectionViewModel
        {
            public string? Title { get; set; }
            public string? Body { get; set; }

            public override FormFieldDefinition? HeaderFormField => FormField(() => Title);

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => Body);
            }
        }

        private class NamedSection : SectionViewModel
        {
            public string? Body { get; set; }

            public override string? HeaderName => "named_section_key";

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => Body);
            }
        }

        private class PlainSection : ViewModel
        {
            public string? Body { get; set; }

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => Body);
            }
        }
    }
}
