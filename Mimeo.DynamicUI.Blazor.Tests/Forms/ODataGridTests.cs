using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Mimeo.DynamicUI.Blazor.Forms;
using Mimeo.DynamicUI.Blazor.Forms.DataFilter;
using Mimeo.DynamicUI.Blazor.Services;
using Mimeo.DynamicUI.Data;
using Mimeo.DynamicUI.Data.OData;
using Radzen;

namespace Mimeo.DynamicUI.Blazor.Tests.Forms
{
    public class ODataGridTests
    {
        [Fact]
        public void Defaults_ShowNoHeaderFiltersOrColumnPickerBesideTheFilterBar()
        {
            using var context = CreateContext();

            var grid = RenderGrid(context, new ItemService());

            grid.FindAll("form.rz-grid-filter").Should().BeEmpty();
            grid.FindAll(".rz-column-picker, .rz-column-drag").Should().BeEmpty();
            GetHeaders(grid).Should().Equal("Name", "City", "Note");
        }

        [Fact]
        public void HeaderFilter_IsCombinedWithFilterBar()
        {
            using var context = CreateContext();
            var service = new ItemService();
            var grid = RenderGrid(context, service, p => p.Add(g => g.AllowHeaderFilters, true));
            AddToFilterBar(grid, new DataQueryFilter(new DataFieldDefinition(new Item().GetListForm()["Name"]), DataFilterOperator.Equals, "Ann"));

            ApplyHeaderFilter(grid, "City", "Paris");

            GetFilterText(service.LastQuery).Should().Equal("Name Equals Ann", "City Contains Paris");
        }

        [Fact]
        public void ParentRender_KeepsFilterBar()
        {
            using var context = CreateContext();
            var service = new ItemService();
            var grid = RenderGrid(context, service);
            AddToFilterBar(grid, new DataQueryFilter(new DataFieldDefinition(new Item().GetListForm()["Name"]), DataFilterOperator.Equals, "Ann"));

            grid.Render(p => p.Add(g => g.Service, service));

            grid.FindComponents<DataFilterField>().Should().ContainSingle();
        }

        [Fact]
        public async Task HeaderFilter_IsNotCopiedToFilterBarWhenGridRendersDuringReload()
        {
            using var context = CreateContext();
            var service = new ItemService();
            var grid = RenderGrid(context, service, p => p.Add(g => g.AllowHeaderFilters, true).Add(g => g.FiltersQueryString, "q"));
            ApplyHeaderFilter(grid, "City", "Paris");

            var response = new TaskCompletionSource();
            service.BeforeResponse = response.Task;
            var reload = grid.InvokeAsync(grid.Instance.Reload);
            grid.Render(p => p.Add(g => g.Service, service));
            response.SetResult();
            await reload;

            GetFilterText(service.LastQuery).Should().Equal("City Contains Paris");
            grid.FindComponents<DataFilterField>().Should().BeEmpty();
        }

        [Fact]
        public void Link_ShowsItsFiltersInFilterBarWithoutChangingThem()
        {
            using var context = CreateContext();
            var fields = new Item().GetListForm();
            var query = new DataQuery
            {
                Filters =
                [
                    new DataQueryFilterGroup
                    {
                        FiltersConjunction = DataFilterConjunction.Or,
                        Filters =
                        [
                            new DataQueryFilter(new DataFieldDefinition(fields["City"]), DataFilterOperator.Equals, "Paris"),
                            new DataQueryFilter(new DataFieldDefinition(fields["City"]), DataFilterOperator.IsNull, null)
                        ]
                    },
                    // Note is a column but not a search field
                    new DataQueryFilter(new DataFieldDefinition(fields["Note"]), DataFilterOperator.Contains, "x")
                ]
            };
            NavigateToQuery(context, query);
            var service = new ItemService();

            var grid = RenderGrid(context, service, p => p.Add(g => g.AllowHeaderFilters, true).Add(g => g.FiltersQueryString, "q"));

            GetFilterText(service.LastQuery).Should().BeEquivalentTo("(City Equals Paris Or City IsNull )", "Note Contains x");
            var group = grid.FindComponent<DataFilterGroup>();
            group.FindComponents<DataFilterField>().Should().HaveCount(2);
            group.Find(".data-filter-group-conjunction").TextContent.Should().Be("or");
        }

        [Fact]
        public void DeletingFiltersFromGroup_RemovesTheGroupWithTheLastOne()
        {
            using var context = CreateContext();
            var city = new DataFieldDefinition(new Item().GetListForm()["City"]);
            var service = new ItemService();
            var grid = RenderGrid(context, service);
            AddToFilterBar(grid, new DataQueryFilterGroup
            {
                FiltersConjunction = DataFilterConjunction.Or,
                Filters = [new DataQueryFilter(city, DataFilterOperator.Equals, "Paris"), new DataQueryFilter(city, DataFilterOperator.Equals, "Rome")]
            });

            grid.Find(".data-filter-field-secondary").Click();
            GetFilterText(service.LastQuery).Should().Equal("(City Equals Rome)");

            grid.Find(".data-filter-field-secondary").Click();
            GetFilterText(service.LastQuery).Should().BeEmpty();
        }

        [Fact]
        public void Columns_CanBeShownHiddenAndMoved()
        {
            using var context = CreateContext();
            var grid = RenderGrid(context, new ItemService(), p => p
                .Add(g => g.AllowColumnSelection, true)
                .Add(g => g.DefaultHiddenColumns, ["Note"])
                .Add(g => g.CustomRowActions, [new CustomMenuLink { Name = "Open", Icon = "open", Path = _ => "#" }]));
            GetHeaders(grid).Should().Equal("Name", "City", "actions");

            ToggleColumn(grid, "Note");
            ToggleColumn(grid, "City");
            DragColumn(grid, "Note", "Name");
            DragColumn(grid, "Name", "actions");

            GetHeaders(grid).Should().Equal("Note", "Name", "actions");
            grid.FindAll("tbody td")[1].TextContent.Should().Contain("Ann");
        }

        [Fact]
        public void ShowColumnControls_HidesThePickerButKeepsTheColumns()
        {
            using var context = CreateContext();
            var grid = RenderGrid(context, new ItemService(), p => p.Add(g => g.AllowColumnSelection, true).Add(g => g.ShowColumnControls, false));
            grid.FindAll(".rz-column-picker, .rz-column-drag").Should().BeEmpty();

            grid.Render(p => p.Add(g => g.ShowColumnControls, true));
            ToggleColumn(grid, "Note");
            DragColumn(grid, "City", "Name");
            grid.Render(p => p.Add(g => g.ShowColumnControls, false));

            grid.FindAll(".rz-column-picker, .rz-column-drag").Should().BeEmpty();
            GetHeaders(grid).Should().Equal("City", "Name");
        }

        [Fact]
        public void HidingColumnsByDefault_ShowsAllWhenNoneWouldBeLeft()
        {
            using var context = CreateContext();

            var grid = RenderGrid(context, new ItemService(), p => p.Add(g => g.AllowColumnSelection, true).Add(g => g.DefaultHiddenColumns, ["Name", "City", "Note"]));

            GetHeaders(grid).Should().Equal("Name", "City", "Note");
        }

        [Fact]
        public void HidingColumn_RemovesItsHeaderFilter()
        {
            using var context = CreateContext();
            var service = new ItemService();
            var grid = RenderGrid(context, service, p => p.Add(g => g.AllowHeaderFilters, true).Add(g => g.AllowColumnSelection, true));
            ApplyHeaderFilter(grid, "City", "Paris");
            ApplyHeaderFilter(grid, "Name", "Ann");

            ToggleColumn(grid, "City");

            GetFilterText(service.LastQuery).Should().Equal("Name Contains Ann");
        }

        [Fact]
        public void HidingColumn_ReportsTheViewWhenItsHeaderFilterWasNotApplied()
        {
            using var context = CreateContext();
            var views = new List<string>();
            var grid = RenderGrid(context, new ItemService(), p => p
                .Add(g => g.AllowHeaderFilters, true)
                .Add(g => g.AllowColumnSelection, true)
                .Add(g => g.OnViewChanged, EventCallback.Factory.Create<string>(this, views.Add)));
            GetHeaderFilter(grid, "City").QuerySelector("input.rz-textbox")!.Change("Paris");
            views.Clear();

            ToggleColumn(grid, "City");

            views.Should().Equal("columns=Name,Note");
        }

        [Theory]
        [InlineData(true, "export,import")]
        [InlineData(false, "export")]
        public void AllowImport_DecidesWhetherImportIsShownBesideExport(bool allowImport, string expected)
        {
            using var context = CreateContext();

            var grid = RenderGrid(context, new ItemService(), p => p
                .Add(g => g.ImportExportDataService, new ItemExportService())
                .Add(g => g.DisableImportExportRoleCheck, true)
                .Add(g => g.AllowImport, allowImport));

            var buttons = grid.FindAll("button").Select(b => b.TextContent.Trim().ToLower()).Where(t => t is "export" or "import");
            string.Join(',', buttons).Should().Be(expected);
        }

        [Theory]
        [InlineData(false, 0)]
        [InlineData(true, 1)]
        public void ShowToolbarBelowFilters_MovesTheButtonsNextToTheTotalCount(bool below, int expectedBesideCount)
        {
            using var context = CreateContext();

            var grid = RenderGrid(context, new ItemService(), p => p.Add(g => g.ToolbarContent, "<i class=\"content\"></i>").Add(g => g.ShowToolbarBelowFilters, below));

            grid.FindAll(".content").Should().ContainSingle();
            grid.FindAll(".grid-toolbar-row .content").Should().HaveCount(expectedBesideCount);
        }

        private static IRenderedComponent<ODataGrid> RenderGrid(BunitContext context, ItemService service, Action<ComponentParameterCollectionBuilder<ODataGrid>>? configure = null)
        {
            return context.Render<ODataGrid>(p =>
            {
                p.Add(g => g.Service, service).Add(g => g.UseInlineSearch, false);
                configure?.Invoke(p);
            });
        }

        private static void AddToFilterBar(IRenderedComponent<ODataGrid> grid, DataQueryFilterBase filter)
        {
            var list = grid.FindComponent<DataFilterList>();
            list.Instance.FilterViewModel!.Filters.Add(filter);
            grid.InvokeAsync(() => list.Instance.OnChange.InvokeAsync());
        }

        private static void ApplyHeaderFilter(IRenderedComponent<ODataGrid> grid, string column, string value)
        {
            GetHeaderFilter(grid, column).QuerySelector("input.rz-textbox")!.Change(value);
            GetHeaderFilter(grid, column).Submit();
        }

        private static IElement GetHeaderFilter(IRenderedComponent<ODataGrid> grid, string column)
            => grid.FindAll("th").Single(h => GetTitle(h) == column).QuerySelector("form.rz-grid-filter")!;

        private static void ToggleColumn(IRenderedComponent<ODataGrid> grid, string title)
            => grid.FindAll(".rz-multiselect-item").Single(i => i.TextContent.Trim() == title).Click();

        private static void DragColumn(IRenderedComponent<ODataGrid> grid, string title, string target)
        {
            IElement GetHeader(string text) => grid.FindAll("th").Single(h => GetTitle(h) == text);
            GetHeader(title).QuerySelector(".rz-column-drag")!.MouseDown();
            GetHeader(target).MouseUp();
        }

        private static IEnumerable<string> GetHeaders(IRenderedComponent<ODataGrid> grid) => grid.FindAll("th").Select(GetTitle);

        private static string GetTitle(IElement header) => header.QuerySelector(".rz-column-title-content")!.TextContent.Trim();

        private static IEnumerable<string> GetFilterText(DataQuery? query) => query!.Filters.Select(GetFilterText);

        private static string GetFilterText(DataQueryFilterBase filter) => filter switch
        {
            DataQueryFilter f => $"{f.FilterDefinition.ODataPath} {f.Operator} {f.Value}",
            DataQueryFilterGroup g => $"({string.Join($" {g.FiltersConjunction} ", g.Filters.Select(GetFilterText))})",
            _ => throw new NotSupportedException()
        };

        private static void NavigateToQuery(BunitContext context, DataQuery query)
        {
            var navigationManager = context.Services.GetRequiredService<NavigationManager>();
            navigationManager.NavigateTo(navigationManager.GetUriWithQueryParameter("q", Uri.EscapeDataString(DataQuerySerializationModel.Serialize(query))));
        }

        private static BunitContext CreateContext()
        {
            var context = new BunitContext();
            context.JSInterop.Mode = JSRuntimeMode.Loose;
            context.Services.AddRadzenComponents();
            context.Services.AddSingleton<TaskRunningService>();
            context.Services.AddSingleton<IDateTimeConverter, DateTimeConverter>();
            context.Services.AddSingleton<IStringLocalizer>(new KeyLocalizer());
            return context;
        }

        private sealed class KeyLocalizer : IStringLocalizer
        {
            private static readonly Dictionary<string, string> entries = new()
            {
                ["item_name"] = "Name",
                ["item_city"] = "City",
                ["item_note"] = "Note",
                ["actions"] = "actions"
            };

            public LocalizedString this[string name] => entries.TryGetValue(name, out var value)
                ? new LocalizedString(name, value, resourceNotFound: false)
                : new LocalizedString(name, name, resourceNotFound: true);

            public LocalizedString this[string name, params object[] arguments] => this[name];

            public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
        }

        private class Item : ViewModel
        {
            public string? Name { get; set; }
            public string? City { get; set; }
            public string? Note { get; set; }

            protected override IEnumerable<FormFieldDefinition> GetListFormFields()
            {
                yield return FormField(() => Name);
                yield return FormField(() => City);
                yield return FormField(() => Note);
            }

            protected override IEnumerable<FormFieldDefinition> GetSearchFormFields()
            {
                yield return FormField(() => Name);
                yield return FormField(() => City);
            }
        }

        private class ItemExportService : IImportExportDataService
        {
            public IEnumerable<ImportExportDataType> SupportedDataTypes => [ImportExportDataType.CSV];

            public Type GetImportModelType(ImportExportDataType dataType) => throw new NotSupportedException();
            public Task ImportData(ImportEventArgs<object?> args) => throw new NotSupportedException();
            public Task<byte[]> ExportData(ImportExportDataType dataType, DataQuery searchParameters) => throw new NotSupportedException();
        }

        private class ItemService : IDataService<Item>
        {
            public DataQuery? LastQuery { get; private set; }
            public Task BeforeResponse { get; set; } = Task.CompletedTask;

            public bool SupportsCreate => false;
            public bool SupportsUpdate => false;
            public bool SupportsCopy => false;
            public bool SupportsDelete => false;
            public bool SupportsView => false;
            public bool SupportsSearchText => false;

            public Task<Item> GetNewModel() => Task.FromResult(new Item());

            public async Task<DataResponse<Item>> GetModels(DataQuery args)
            {
                LastQuery = args.Clone();
                await BeforeResponse;
                return new DataResponse<Item> { Count = 1, Value = [new Item { Name = "Ann", City = "Paris" }] };
            }

            public Task<Item?> GetEditModel(Item listModel) => throw new NotSupportedException();
            public Task<Item?> GetCopyModel(Item listModel) => throw new NotSupportedException();
            public Task Create(Item editModel) => throw new NotSupportedException();
            public Task Update(Item editModel) => throw new NotSupportedException();
            public Task Delete(Item listModel) => throw new NotSupportedException();
        }
    }
}
