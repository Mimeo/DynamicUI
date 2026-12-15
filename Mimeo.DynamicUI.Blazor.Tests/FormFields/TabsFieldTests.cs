using AwesomeAssertions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Mimeo.DynamicUI.Blazor.FormFields;
using Mimeo.DynamicUI.Blazor.Services;
using Radzen;

namespace Mimeo.DynamicUI.Blazor.Tests.FormFields
{
    public class TabsFieldTests
    {
        [Fact]
        public void RendersHeaderNameFromSectionViewModel()
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["tab_one_key"] = "Tab One Localized"
            });
            var parent = new ParentViewModel
            {
                Tabs =
                [
                    new NamedTabViewModel { Title = "tab_one_key", Body = "Body 1" },
                    new NamedTabViewModel { Title = "Literal Tab Two", Body = "Body 2" }
                ]
            };
            var definition = new TabsFieldDefinition(() => parent.Tabs);

            var component = RenderTabsField(context, parent, definition);

            var tabTitles = component.FindAll(".rz-tabview-title").Select(e => e.TextContent.Trim()).ToList();
            tabTitles.Should().Equal("Tab One Localized", "Literal Tab Two");
        }

        [Fact]
        public void RendersHeaderFieldFromSectionViewModel()
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["fieldtabviewmodel_title"] = "Tab Title"
            });
            var parent = new ParentViewModel
            {
                Tabs =
                [
                    new FieldTabViewModel { Title = "First", Body = "Body 1" },
                    new FieldTabViewModel { Title = "Second", Body = "Body 2" }
                ]
            };
            var definition = new TabsFieldDefinition(() => parent.Tabs);

            var component = RenderTabsField(context, parent, definition);

            var headers = component.FindAll(".rz-tabview-nav li");
            headers.Should().HaveCount(2);
            headers[0].TextContent.Should().Contain("Tab Title:");
            headers[0].QuerySelector("input")!.GetAttribute("value").Should().Be("First");
            headers[1].TextContent.Should().Contain("Tab Title:");
            headers[1].QuerySelector("input")!.GetAttribute("value").Should().Be("Second");
        }

        [Fact]
        public void PrefersHeaderFormFieldOverHeaderNameOnSectionViewModel()
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["bothheadertabviewmodel_title"] = "Tab Title"
            });
            var parent = new ParentViewModel
            {
                Tabs =
                [
                    new BothHeaderTabViewModel { Title = "Field Value", FallbackName = "Fallback String Name", Body = "Body 1" }
                ]
            };
            var definition = new TabsFieldDefinition(() => parent.Tabs);

            var component = RenderTabsField(context, parent, definition);

            var headerText = component.Find(".rz-tabview-nav li").TextContent;
            headerText.Should().Contain("Tab Title:");
            headerText.Should().Contain("Field Value");
            headerText.Should().NotContain("Fallback String Name");
        }

        [Fact]
        public void SupportsRegularViewModelsAndMixedTabLists()
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["named_tab"] = "Named Tab"
            });
            var parent = new ParentViewModel
            {
                Tabs =
                [
                    new NamedTabViewModel { Title = "named_tab", Body = "Body 1" },
                    new PlainViewModel { Body = "Plain Body" },
                    new NamedTabViewModel { Title = "  ", Body = "Blank Name Body" }
                ]
            };
            var definition = new TabsFieldDefinition(() => parent.Tabs);

            var component = RenderTabsField(context, parent, definition);

            var tabTitles = component.FindAll(".rz-tabview-title").Select(e => e.TextContent.Trim()).ToList();
            tabTitles.Should().Equal("Named Tab", nameof(PlainViewModel), nameof(NamedTabViewModel));
        }

        [Fact]
        public void StillSupportsObsoleteHeaderFieldOnRegularViewModel()
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["plainviewmodel_body"] = "Body"
            });
            var parent = new ParentViewModel
            {
                Tabs =
                [
                    new PlainViewModel { Body = "Plain Value" }
                ]
            };
            var definition = new TabsFieldDefinition(() => parent.Tabs)
            {
#pragma warning disable CS0618 // Type or member is obsolete
                HeaderField = vm => vm.FormField(() => ((PlainViewModel)vm).Body, readOnly: true)
#pragma warning restore CS0618
            };

            var component = RenderTabsField(context, parent, definition);

            var headerText = component.Find(".rz-tabview-nav li").TextContent;
            headerText.Should().Contain("Body:");
            headerText.Should().Contain("Plain Value");
        }

        [Fact]
        public void RendersReadOnlyHeaderAndViewWhenReadOnly()
        {
            using var context = CreateContext(new Dictionary<string, string>
            {
                ["fieldtabviewmodel_title"] = "Tab Title"
            });
            var parent = new ParentViewModel
            {
                Tabs =
                [
                    new FieldTabViewModel { Title = "ReadOnly Title", Body = "ReadOnly Body" },
                    new PlainViewModel { Body = "Plain Body" }
                ]
            };
            var definition = new TabsFieldDefinition(() => parent.Tabs)
            {
                ReadOnly = true
            };

            var component = RenderTabsField(context, parent, definition);

            var headers = component.FindAll(".rz-tabview-nav li");
            headers[0].QuerySelector("input").Should().BeNull();
            headers[0].TextContent.Should().Contain("Tab Title:");
            headers[0].TextContent.Should().Contain("ReadOnly Title");
            headers[1].TextContent.Trim().Should().Be(nameof(PlainViewModel));
            component.FindAll(".dynamic-view-row").Should().NotBeEmpty();
            component.FindAll(".dynamic-form-row").Should().BeEmpty();
        }

        private static IRenderedComponent<TabsField> RenderTabsField(BunitContext context, ParentViewModel viewModel, TabsFieldDefinition definition)
        {
            return context.Render<TabsField>(parameters => parameters
                .Add(p => p.Definition, definition)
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
            public List<ViewModel> Tabs { get; set; } = [];
        }

        private class NamedTabViewModel : SectionViewModel
        {
            public string? Title { get; set; }
            public string? Body { get; set; }

            public override string? HeaderName => Title;

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => Body);
            }
        }

        private class FieldTabViewModel : SectionViewModel
        {
            public string? Title { get; set; }
            public string? Body { get; set; }

            public override FormFieldDefinition? HeaderFormField => FormField(() => Title);

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => Body);
            }
        }

        private class BothHeaderTabViewModel : SectionViewModel
        {
            public string? Title { get; set; }
            public string? FallbackName { get; set; }
            public string? Body { get; set; }

            public override FormFieldDefinition? HeaderFormField => FormField(() => Title, readOnly: true);

            public override string? HeaderName => FallbackName;

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => Body);
            }
        }

        private class PlainViewModel : ViewModel
        {
            public string? Body { get; set; }

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => Body);
            }
        }
    }
}
