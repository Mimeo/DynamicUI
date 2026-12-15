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
    public class DynamicEditFormTests
    {
        [Fact]
        public void DynamicEditForm_ShowsFieldNamesByDefault()
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["defaultviewmodel_body"] = "Body Label"
            });

            var viewModel = new DefaultViewModel { Body = "Hello" };

            var component = context.Render<DynamicEditForm>(parameters => parameters
                .Add(p => p.ViewModel, viewModel));

            component.Markup.Should().Contain("Body Label");
            component.Find("input").GetAttribute("value").Should().Be("Hello");
        }

        [Fact]
        public void DynamicEditForm_HidesFieldNamesWhenOverriddenOnViewModel()
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["hiddenfieldsviewmodel_body"] = "Body Label"
            });

            var viewModel = new HiddenFieldsViewModel { Body = "Hello" };

            var component = context.Render<DynamicEditForm>(parameters => parameters
                .Add(p => p.ViewModel, viewModel));

            component.Markup.Should().NotContain("Body Label");
            component.Find("input").GetAttribute("value").Should().Be("Hello");
        }

        [Fact]
        public void DynamicEditForm_HidesFieldNamesWhenSetOnViewModelInstance()
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["defaultviewmodel_body"] = "Body Label"
            });

            var viewModel = new DefaultViewModel { Body = "Hello", HideFieldNames = true };

            var component = context.Render<DynamicEditForm>(parameters => parameters
                .Add(p => p.ViewModel, viewModel));

            component.Markup.Should().NotContain("Body Label");
            component.Find("input").GetAttribute("value").Should().Be("Hello");
        }

        [Fact]
        public void DynamicEditForm_HidesFieldNamesWhenSetOnComponentParameter()
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["defaultviewmodel_body"] = "Body Label"
            });

            var viewModel = new DefaultViewModel { Body = "Hello" };

            var component = context.Render<DynamicEditForm>(parameters => parameters
                .Add(p => p.ViewModel, viewModel)
                .Add(p => p.HideFieldNames, true));

            component.Markup.Should().NotContain("Body Label");
            component.Find("input").GetAttribute("value").Should().Be("Hello");
        }

        [Fact]
        public void DynamicView_UsesViewModelAndParameterHideFieldNames()
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["defaultviewmodel_body"] = "Body Label",
                ["hiddenfieldsviewmodel_body"] = "Hidden Body Label"
            });

            var defaultView = context.Render<DynamicView>(parameters => parameters
                .Add(p => p.ViewModel, new DefaultViewModel { Body = "Default Value" }));
            defaultView.Markup.Should().Contain("Body Label");
            defaultView.Markup.Should().Contain("Default Value");

            var hiddenByVm = context.Render<DynamicView>(parameters => parameters
                .Add(p => p.ViewModel, new HiddenFieldsViewModel { Body = "Hidden By VM" }));
            hiddenByVm.Markup.Should().NotContain("Hidden Body Label");
            hiddenByVm.Markup.Should().Contain("Hidden By VM");

            var hiddenByParam = context.Render<DynamicView>(parameters => parameters
                .Add(p => p.ViewModel, new DefaultViewModel { Body = "Hidden By Param" })
                .Add(p => p.HideFieldNames, true));
            hiddenByParam.Markup.Should().NotContain("Body Label");
            hiddenByParam.Markup.Should().Contain("Hidden By Param");
        }

        [Fact]
        public void DynamicFormSectionAndDynamicViewSection_RespectViewModelHideFieldNames()
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["hiddenfieldsviewmodel_body"] = "Body Label",
                ["sectionparentviewmodel_hiddensection"] = "Section Header"
            });

            var parent = new SectionParentViewModel();

            var formSection = context.Render<DynamicFormSection>(parameters => parameters
                .AddCascadingValue(new Microsoft.AspNetCore.Components.Forms.EditContext(parent.HiddenSection))
                .Add(p => p.FormField, new SectionFormFieldDefinition(() => parent.HiddenSection))
                .Add(p => p.ViewModel, parent.HiddenSection));
            formSection.Find("legend").TextContent.Should().Contain("Section Header");
            formSection.Markup.Should().NotContain("Body Label");
            formSection.Find("input").GetAttribute("value").Should().Be("Section Body");

            var viewSection = context.Render<DynamicViewSection>(parameters => parameters
                .Add(p => p.FormField, new SectionFormFieldDefinition(() => parent.HiddenSection))
                .Add(p => p.ViewModel, parent.HiddenSection));
            viewSection.Find("legend").TextContent.Should().Contain("Section Header");
            viewSection.Markup.Should().NotContain("Body Label");
            viewSection.Markup.Should().Contain("Section Body");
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

        private class DefaultViewModel : ViewModel
        {
            public string? Body { get; set; }

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => Body);
            }
        }

        private class HiddenFieldsViewModel : ViewModel
        {
            public override bool HideFieldNames => true;

            public string? Body { get; set; }

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => Body);
            }
        }

        private class SectionParentViewModel : ViewModel
        {
            public HiddenFieldsViewModel HiddenSection { get; set; } = new() { Body = "Section Body" };
        }
    }
}
