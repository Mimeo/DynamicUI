using AwesomeAssertions;
using System.Linq.Expressions;

namespace Mimeo.DynamicUI.Tests.FormFieldDefinitions
{
    public class ListFieldDefinitionTests
    {
        [Fact]
        public void ViewModelDoesNotDefineNameProperty()
        {
            typeof(ViewModel).GetProperty("Name").Should().BeNull();
            var item = new ListItem("Display", "val");
            item.Name.Should().Be("Display");
        }

        [Fact]
        public void ListFieldDefinition_TwoArgConstructor_SetsTypeWithoutHeaders()
        {
            var container = new ContainerViewModel();
            var definition = new ListFieldDefinition<CustomSectionViewModel>(FormFieldType.SectionList, () => container.Items);

            definition.Type.Should().Be(FormFieldType.SectionList);
#pragma warning disable CS0618 // Type or member is obsolete
            definition.HeaderField.Should().BeNull();
#pragma warning restore CS0618
        }

        [Fact]
        public void TabsFieldDefinition_SingleArgConstructor_SetsTabsType()
        {
            var container = new ContainerViewModel();
            var definition = new TabsFieldDefinition(() => container.Tabs);

            definition.Type.Should().Be(FormFieldType.Tabs);
#pragma warning disable CS0618 // Type or member is obsolete
            definition.HeaderField.Should().BeNull();
#pragma warning restore CS0618
        }

        [Fact]
        public void TabsFieldDefinition_RejectsNonTabsFormFieldType()
        {
            var container = new ContainerViewModel();

            Action act = () => new InvalidTabsFieldDefinition(() => container.Tabs);

            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void TableFieldDefinition_InheritsListFieldDefinitionOfViewModel_AndDefaultsToUnspecifiedEditMode()
        {
            var container = new ContainerViewModel();
            var viewModelListDef = new TableFieldDefinition(() => container.Tabs);
            var derivedListDef = new TableFieldDefinition(() => container.Items);

            viewModelListDef.Should().BeAssignableTo<ListFieldDefinition<ViewModel>>();
            viewModelListDef.Type.Should().Be(FormFieldType.Table);
            viewModelListDef.EditMode.Should().Be(TableEditMode.Unspecified);

            derivedListDef.Type.Should().Be(FormFieldType.Table);
            derivedListDef.PropertyName.Should().Be(nameof(ContainerViewModel.Items));
            derivedListDef.CreateNewItem().Should().BeOfType<CustomSectionViewModel>();
        }

        [Fact]
        public void TableFieldDefinition_RejectsNonTableFormFieldType()
        {
            var container = new ContainerViewModel();

            Action act = () => new InvalidTableFieldDefinition(() => container.Tabs);

            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void ViewModel_Table_SetsEditModeAndReturnsTableFieldDefinition()
        {
            var container = new ContainerViewModel();

            var field = container.Table(() => container.Items, TableEditMode.Dialog);

            var tableDef = field.Should().BeOfType<TableFieldDefinition>().Subject;
            tableDef.EditMode.Should().Be(TableEditMode.Dialog);
            tableDef.CreateNewItem().Should().BeOfType<CustomSectionViewModel>();

            var simpleField = container.Table(() => container.Strings);
            simpleField.Should().BeOfType<ListFieldDefinition<string>>();
        }

        [Fact]
        public void ObsoleteHeaderFieldMembersAreMarkedObsolete()
        {
#pragma warning disable CS0618 // Type or member is obsolete
            typeof(ListFieldDefinition<CustomSectionViewModel>)
                .GetProperty(nameof(ListFieldDefinition<CustomSectionViewModel>.HeaderField))!
                .GetCustomAttributes(typeof(ObsoleteAttribute), false)
                .Should().ContainSingle();
#pragma warning restore CS0618

            var headerFieldMethods = typeof(ViewModel).GetMethods()
                .Where(m => m.GetParameters().Any(p => p.Name == "headerField"))
                .ToList();
            headerFieldMethods.Should().HaveCount(4);
            foreach (var method in headerFieldMethods)
            {
                method.GetCustomAttributes(typeof(ObsoleteAttribute), false).Should().ContainSingle();
            }
        }

        private class InvalidTabsFieldDefinition : TabsFieldDefinition
        {
            public InvalidTabsFieldDefinition(Expression<Func<List<ViewModel>>> @for) : base(@for)
            {
                ValidateFormFieldType(FormFieldType.SectionList);
            }
        }

        private class InvalidTableFieldDefinition : TableFieldDefinition
        {
            public InvalidTableFieldDefinition(Expression<Func<List<ViewModel>>> @for) : base(@for)
            {
                ValidateFormFieldType(FormFieldType.SectionList);
            }
        }

        private class ContainerViewModel : ViewModel
        {
            public List<CustomSectionViewModel> Items { get; set; } = [];
            public List<ViewModel> Tabs { get; set; } = [];
            public List<string> Strings { get; set; } = [];
        }

        private class DefaultSectionViewModel : SectionViewModel
        {
        }

        private class CustomSectionViewModel : SectionViewModel
        {
            public string? Title { get; set; }

            public override FormFieldDefinition? HeaderFormField => FormField(() => Title);

            public override string? HeaderName => "custom_section_key";
        }
    }
}
