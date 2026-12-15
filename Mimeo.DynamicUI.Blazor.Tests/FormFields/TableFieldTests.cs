using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Mimeo.DynamicUI.Blazor.FormFields;
using Mimeo.DynamicUI.Blazor.Forms;
using Mimeo.DynamicUI.Blazor.Services;
using Radzen;
using Radzen.Blazor;

namespace Mimeo.DynamicUI.Blazor.Tests.FormFields
{
    public class TableFieldTests
    {
        [Fact]
        public void DynamicField_RoutesEachListFormFieldTypeToDedicatedComponent()
        {
            using var context = CreateContext();
            var parent = new ParentViewModel
            {
                Rows = [new RowViewModel { Summary = "Row 1", ExtraDetail = "Detail 1" }]
            };

#pragma warning disable CS0618 // Type or member is obsolete
            var obsoleteListDef = new ListFieldDefinition<RowViewModel>(() => parent.Rows);
#pragma warning restore CS0618
            var obsoleteRendered = RenderDynamicField(context, parent, obsoleteListDef);
            obsoleteRendered.FindComponents<TableField<RowViewModel>>().Should().ContainSingle();

            var tableRendered = RenderDynamicField(context, parent, parent.Table(() => parent.Rows));
            tableRendered.FindComponents<TableField<RowViewModel>>().Should().ContainSingle();

            var sectionListRendered = RenderDynamicField(context, parent, parent.SectionList(() => parent.Rows));
            sectionListRendered.FindComponents<SectionListField<RowViewModel>>().Should().ContainSingle();

            var reorderableRendered = RenderDynamicField(context, parent, parent.ReorderableSectionList(() => parent.Rows));
            reorderableRendered.FindComponents<ReorderableSectionListField<RowViewModel>>().Should().ContainSingle();
        }

        [Theory]
        [InlineData(TableEditMode.Unspecified)]
        [InlineData(TableEditMode.FullInline)]
        public void TableField_FullInlineAndUnspecified_RenderInlineEditableInputsWithoutEditColumn(TableEditMode editMode)
        {
            using var context = CreateContext();
            var parent = new ParentViewModel
            {
                Rows = [new RowViewModel { Summary = "Editable Summary", ExtraDetail = "Hidden Detail" }]
            };
            var definition = parent.Table(() => parent.Rows, editMode);

            var component = RenderDynamicField(context, parent, definition);

            component.Find("tbody input").GetAttribute("value").Should().Be("Editable Summary");
            component.FindAll("button").Select(b => b.TextContent).Should().NotContain(t => t.Contains("edit"));
        }

        [Fact]
        public void TableField_IndividualInline_RequiresClickingEditToEnableRowInlineEditing()
        {
            using var context = CreateContext();
            var parent = new ParentViewModel
            {
                Rows =
                [
                    new RowViewModel { Summary = "Row One", ExtraDetail = "Detail 1" },
                    new RowViewModel { Summary = "Row Two", ExtraDetail = "Detail 2" }
                ]
            };
            var definition = parent.Table(() => parent.Rows, TableEditMode.IndividualInline);

            var component = RenderDynamicField(context, parent, definition);

            // Initially both rows are read-only (no text inputs in tbody)
            component.FindAll("tbody input").Should().BeEmpty();
            component.Find("tbody").TextContent.Should().Contain("Row One");
            component.Find("tbody").TextContent.Should().Contain("Row Two");

            // Click edit on the first row
            var editButtons = component.FindAll("tbody button").Where(b => b.InnerHtml.Contains("edit")).ToList();
            editButtons.Should().HaveCount(2);
            editButtons[0].Click();

            // Only the first row becomes editable inline
            var inputs = component.FindAll("tbody input");
            inputs.Should().ContainSingle();
            inputs[0].GetAttribute("value").Should().Be("Row One");
        }

        [Fact]
        public void TableField_Dialog_OpensModalWithCloseButtonAndNoCancelButtonAndEditsDirectly()
        {
            using var context = CreateContext();
            var row = new RowViewModel { Summary = "Initial Summary", ExtraDetail = "Initial Extra" };
            var parent = new ParentViewModel
            {
                Rows = [row]
            };
            var definition = parent.Table(() => parent.Rows, TableEditMode.Dialog);

            var host = context.Render(builder =>
            {
                builder.OpenComponent<RadzenDialog>(0);
                builder.CloseComponent();

                builder.OpenComponent<DynamicField>(1);
                builder.AddAttribute(2, nameof(DynamicField.FormField), definition);
                builder.AddAttribute(3, nameof(DynamicField.ViewModel), parent);
                builder.CloseComponent();
            });

            // Table row is read-only and shows only GetListFormFields (Summary)
            host.FindAll("tbody input").Should().BeEmpty();
            host.Find("tbody").TextContent.Should().Contain("Initial Summary");

            // Click Edit to open the dialog
            var editButton = host.FindAll("tbody button").First(b => b.InnerHtml.Contains("edit"));
            editButton.Click();

            var modalForm = host.FindComponent<DynamicEditForm>();
            modalForm.Instance.ShowCancelButton.Should().BeFalse();
            modalForm.Instance.SubmitText.Should().Be("Close");

            // Modal shows full GetEditFormFields (Summary + ExtraDetail) and has Close button, no Cancel button
            var modalButtons = modalForm.FindAll("button").Select(b => b.TextContent.Trim()).ToList();
            modalButtons.Should().Contain("Close");
            modalButtons.Should().NotContain("Cancel");

            modalForm.FindAll("input").Should().HaveCount(2);
            modalForm.FindAll("input")[0].Change("Updated Summary");
            modalForm.FindAll("input")[1].Change("Updated Extra");

            row.Summary.Should().Be("Updated Summary");
            row.ExtraDetail.Should().Be("Updated Extra");

            // Clicking Close submits/closes the modal
            modalForm.Find("form").Submit();
            host.FindComponents<DynamicEditForm>().Should().BeEmpty();
            host.Find("tbody").TextContent.Should().Contain("Updated Summary");

            // Clicking Add in Dialog mode opens an Add/Cancel modal without adding to the list yet
            var addButton = host.FindAll("button").First(b => b.TextContent.Contains("Add"));
            addButton.Click();

            parent.Rows.Should().ContainSingle();
            var cancelModalForm = host.FindComponent<DynamicEditForm>();
            cancelModalForm.Instance.ShowCancelButton.Should().BeTrue();
            cancelModalForm.Instance.SubmitText.Should().Be("Add");
            cancelModalForm.FindAll("input")[0].Change("Discarded Summary");

            // Clicking Cancel discards the new item
            cancelModalForm.FindAll("button").First(b => b.TextContent.Trim() == "Cancel").Click();
            host.FindComponents<DynamicEditForm>().Should().BeEmpty();
            parent.Rows.Should().ContainSingle();
            host.Find("tbody").TextContent.Should().NotContain("Discarded Summary");

            // Clicking Add again and submitting adds the new item to the list
            host.FindAll("button").First(b => b.TextContent.Contains("Add")).Click();
            var addModalForm = host.FindComponent<DynamicEditForm>();
            addModalForm.Instance.ShowCancelButton.Should().BeTrue();
            addModalForm.Instance.SubmitText.Should().Be("Add");
            addModalForm.FindAll("input")[0].Change("New Row Summary");
            addModalForm.Find("form").Submit();

            parent.Rows.Should().HaveCount(2);
            parent.Rows[1].Summary.Should().Be("New Row Summary");
            host.Find("tbody").TextContent.Should().Contain("New Row Summary");
        }

        [Fact]
        public void TableField_IndividualInline_CanCancelInsertedRowAndReenableAdd()
        {
            using var context = CreateContext();
            var parent = new ParentViewModel
            {
                Rows = [new RowViewModel { Summary = "Existing Row" }]
            };
            var definition = parent.Table(() => parent.Rows, TableEditMode.IndividualInline);

            var component = RenderDynamicField(context, parent, definition);

            // Editing an existing row shows Save (check) without Cancel (close)
            component.FindAll("tbody button").First(b => b.InnerHtml.Contains("edit")).Click();
            component.FindAll("tbody button").Where(b => b.InnerHtml.Contains("close")).Should().BeEmpty();
            component.FindAll("tbody button").First(b => b.InnerHtml.Contains("check")).Click();

            // Clicking Add inserts a pending row and disables Add
            var addButton = component.FindAll("button").First(b => b.TextContent.Contains("add"));
            addButton.Click();
            component.FindAll("button").First(b => b.TextContent.Contains("add")).HasAttribute("disabled").Should().BeTrue();
            component.FindAll("tbody input").Should().ContainSingle();

            // Cancel button is shown for the inserted row and discards it without calling CreateMethod
            var cancelButton = component.FindAll("tbody button").First(b => b.InnerHtml.Contains("close"));
            cancelButton.Click();

            parent.Rows.Should().ContainSingle();
            component.FindAll("tbody input").Should().BeEmpty();
            component.FindAll("button").First(b => b.TextContent.Contains("add")).HasAttribute("disabled").Should().BeFalse();
        }

        private static IRenderedComponent<DynamicField> RenderDynamicField(
            BunitContext context,
            ParentViewModel viewModel,
            FormFieldDefinition definition)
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
            public List<RowViewModel> Rows { get; set; } = [];
        }

        private class RowViewModel : ViewModel
        {
            public string? Summary { get; set; }
            public string? ExtraDetail { get; set; }

            protected override IEnumerable<FormFieldDefinition> GetListFormFields()
            {
                yield return FormField(() => Summary);
            }

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => Summary);
                yield return FormField(() => ExtraDetail);
            }
        }
    }
}
