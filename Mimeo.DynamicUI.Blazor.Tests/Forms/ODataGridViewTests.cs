using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Mimeo.DynamicUI.Blazor.FormFields;
using Mimeo.DynamicUI.Blazor.Forms;
using Mimeo.DynamicUI.Blazor.Forms.DataFilter;
using Mimeo.DynamicUI.Blazor.Services;
using Mimeo.DynamicUI.Data;
using Mimeo.DynamicUI.Data.OData;
using NodaTime;
using Radzen;

namespace Mimeo.DynamicUI.Blazor.Tests.Forms
{
    public class ODataGridViewTests
    {
        [Theory]
        [InlineData("")]
        [InlineData("q=blue%20%26%20red")]
        [InlineData("Name=Mug")]
        [InlineData("Name.contains=a,b%3D%5C")]
        [InlineData("Name.not=Mug&Name.isNotNull&Name.isNotEmpty")]
        [InlineData("Colors.in=red,dark%5C,%20blue")]
        [InlineData("Quantity.above=5&Quantity.to=10")]
        [InlineData("Status=Active")]
        [InlineData("InStock=true")]
        [InlineData("Id.startsWith=1111")]
        [InlineData("Created.from=2026-01-31&Created.below=2026-02-28T05:30:00Z")]
        [InlineData("Shipped.from=sevenDaysAgo&Shipped.to=-3days&Shipped.not=2026-01-31")]
        [InlineData("or1.Name=Mug&or1.Name.isNull&or2.Quantity=1&or2.and1.Quantity.above=5&or2.and1.Quantity.below=8")]
        [InlineData("sort=Quantity")]
        [InlineData("sort=")]
        [InlineData("columns=Quantity,Name")]
        [InlineData("pageSize=25")]
        public void OpeningAView_AppliesAllOfIt(string view)
        {
            using var context = CreateContext();

            var grid = RenderGrid(context, new ProductService(), p => p.Add(g => g.InitialView, view));

            grid.Instance.GetView().Should().Be(view);
        }

        [Theory]
        [InlineData("Weight=5")]
        [InlineData("Name.near=Mug")]
        [InlineData("Name.in=Mug,Cup")]
        [InlineData("Name.is.not=Mug")]
        [InlineData("or1.Weight=5")]
        [InlineData("Quantity=many")]
        [InlineData("Code=1111")]
        [InlineData("Quantity.contains=1")]
        [InlineData("Quantity.custom=1")]
        [InlineData("Name.above=M")]
        [InlineData("Id.above=11111111-2222-3333-4444-555555555555")]
        [InlineData("Created.from=yesterdayish")]
        [InlineData("Name=")]
        [InlineData("sort=Weight")]
        [InlineData("columns=Weight")]
        [InlineData("pageSize=33")]
        public void OpeningAView_IgnoresWhatTheGridDoesNotHave(string view)
        {
            using var context = CreateContext();
            var service = new ProductService();

            var grid = RenderGrid(context, service, p => p.Add(g => g.InitialView, $"?{view}&name=Mug"));

            grid.Instance.GetView().Should().Be("Name=Mug");
            service.Requests.Should().ContainSingle();
        }

        [Theory]
        [InlineData("2026-01-31", 5, "2026-01-31")]
        [InlineData("2026-01-31T08:30:00", 13.5, "2026-01-31T13:30:00Z")]
        [InlineData("2026-01-31T00:00:00Z", 0, "2026-01-31T00:00:00Z")]
        [InlineData("2026-01-31T02:00:00%2B02:00", 0, "2026-01-31T00:00:00Z")]
        public void DatesInAView_AreInTheTimeZoneOfTheField(string date, double expectedUtcHours, string expectedDate)
        {
            using var context = CreateContext();
            var service = new ProductService();

            var grid = RenderGrid(context, service, p => p.Add(g => g.InitialView, $"Shipped.from={date}&Packed.from={date}"));

            var expected = DateTime.Parse(date[..10]).AddHours(expectedUtcHours);
            var filters = service.Requests.Single().Filters.OfType<DataQueryFilter>().ToList();
            filters[0].Value.Should().Be(new DateFilter(DateFilterOption.Exact, Date: expected));
            filters[1].Value.Should().Be(new DateTimeOffset(expected, TimeSpan.Zero));
            grid.Instance.GetView().Should().Be($"Shipped.from={expectedDate}&Packed.from={expectedDate}");
        }

        [Fact]
        public void View_LeavesOutFiltersThatTheDataServiceAdds()
        {
            using var context = CreateContext();

            var grid = RenderGrid(context, new ProductService(), p => p.Add(g => g.InitialView, "Name=Mug"));

            grid.Instance.GetQuery()!.Filters.Should().HaveCount(2);
            grid.Instance.GetView().Should().Be("Name=Mug");
        }

        [Fact]
        public async Task ApplyView_ReplacesTheWholeViewWithOneRequest()
        {
            using var context = CreateContext();
            var service = new ProductService();
            var views = new List<string>();
            var grid = RenderGrid(context, service, p => p
                .Add(g => g.InitialView, "q=x&Name=Mug&sort=-Quantity&columns=Quantity,Name&pageSize=100")
                .Add(g => g.OnViewChanged, EventCallback.Factory.Create<string>(this, views.Add)));
            ApplyHeaderFilter(grid, "Name", "Cup");
            grid.Instance.GetView().Should().Contain("Name=Mug&Name.contains=Cup");
            service.Requests.Clear();
            views.Clear();

            await grid.InvokeAsync(() => grid.Instance.ApplyView("Name.contains=Cup&sort=Name&columns=Name&pageSize=25"));

            var request = service.Requests.Should().ContainSingle().Subject;
            request.Top.Should().Be(25);
            request.Sorts.Should().Equal(new DataQuerySort(Field("Name"), false));
            GetHeaders(grid).Should().Equal("Name");
            grid.FindComponents<DataFilterField>().Should().ContainSingle();
            views.Should().Equal("Name.contains=Cup&sort=Name&columns=Name&pageSize=25");

            service.Requests.Clear();
            await grid.InvokeAsync(() => grid.Instance.ApplyView(""));

            request = service.Requests.Should().ContainSingle().Subject;
            request.Top.Should().Be(50);
            request.SearchText.Should().BeNullOrEmpty();
            request.Sorts.Should().Equal(new DataQuerySort(Field("Created"), true));
            GetHeaders(grid).Should().Equal("Name", "Quantity", "Created");
            grid.Instance.GetView().Should().BeEmpty();
        }

        [Fact]
        public void ClearAll_RemovesOnlyTheFiltersWithOneRequest()
        {
            using var context = CreateContext();
            var service = new ProductService();
            var grid = RenderGrid(context, service, p => p.Add(g => g.InitialView, "q=x&Quantity=1&sort=Name"));
            ApplyHeaderFilter(grid, "Name", "Cup");
            service.Requests.Clear();

            grid.Find(".data-filter-clear").Click();

            grid.Instance.GetView().Should().Be("q=x&sort=Name");
            service.Requests.Should().ContainSingle();
            grid.FindAll(".data-filter-clear").Should().BeEmpty();
        }

        [Fact]
        public async Task ClearSearchAndFilters_KeepsTheRestOfTheView()
        {
            using var context = CreateContext();
            var service = new ProductService();
            var grid = RenderGrid(context, service, p => p.Add(g => g.InitialView, "q=x&Quantity=1&sort=Name"));
            ApplyHeaderFilter(grid, "Name", "Cup");
            service.Requests.Clear();

            await grid.InvokeAsync(grid.Instance.ClearSearchAndFilters);

            grid.Instance.GetView().Should().Be("sort=Name");
            service.Requests.Should().ContainSingle();
        }

        [Fact]
        public void ClearAll_IsShownWhenOnlyAColumnHeaderHasAFilter()
        {
            using var context = CreateContext();
            var grid = RenderGrid(context, new ProductService());

            ApplyHeaderFilter(grid, "Name", "Cup");

            grid.FindAll(".data-filter-clear").Should().ContainSingle();
        }

        [Fact]
        public async Task UserChangesAfterApplyView_AreInTheView()
        {
            using var context = CreateContext();
            var views = new List<string>();
            var grid = RenderGrid(context, new ProductService(), p => p.Add(g => g.OnViewChanged, EventCallback.Factory.Create<string>(this, views.Add)));
            await grid.InvokeAsync(() => grid.Instance.ApplyView("sort="));

            GetHeaderCells(grid).Single(h => GetTitle(h) == "Quantity").QuerySelector("div")!.Click();
            ToggleColumn(grid, "Quantity");

            views.Should().Equal("", "sort=", "sort=Quantity", "sort=Quantity&columns=Name,Created");
        }

        [Fact]
        public async Task ApplyView_BringsBackTheColumnsAfterAllAreHidden()
        {
            using var context = CreateContext();
            var grid = RenderGrid(context, new ProductService());
            ToggleColumn(grid, "Name");
            ToggleColumn(grid, "Quantity");
            ToggleColumn(grid, "Created");
            GetHeaders(grid).Should().BeEmpty();

            await grid.InvokeAsync(() => grid.Instance.ApplyView("sort=Name"));

            GetHeaders(grid).Should().Equal("Name", "Quantity", "Created");
        }

        [Fact]
        public void View_LeavesOutTheColumnsWhenAllAreHidden()
        {
            using var context = CreateContext();
            var grid = RenderGrid(context, new ProductService());
            ToggleColumn(grid, "Name");
            grid.Instance.GetView().Should().Be("columns=Quantity,Created");
            ToggleColumn(grid, "Quantity");
            ToggleColumn(grid, "Created");

            grid.Instance.GetView().Should().BeEmpty();
        }

        public static TheoryData<string, DataFilterOperator, object, string> ColumnFilters => new()
        {
            { "Colors", DataFilterOperator.Contains, "re", "Colors/any(i: contains(tolower(i), 're'))" },
            { "Colors", DataFilterOperator.StartsWith, "re", "Colors/any(i: startswith(tolower(i), 're'))" },
            // The column shows Eastern time, but the search field shows UTC
            { "Created", DataFilterOperator.GreaterThanOrEquals, new DateTime(2026, 1, 31, 5, 0, 0, DateTimeKind.Utc), "Created ge 2026-01-31T05:00:00.000000Z" }
        };

        [Theory]
        [MemberData(nameof(ColumnFilters), DisableDiscoveryEnumeration = true)]
        public async Task ReopeningAView_SendsTheSameFilterOnAColumn(string column, DataFilterOperator filterOperator, object value, string expected)
        {
            using var context = CreateContext();
            var service = new ProductService();
            var grid = RenderGrid(context, service);
            var filterBar = grid.FindComponent<DataFilterList>().Instance;
            filterBar.FilterViewModel!.Filters.Add(new DataQueryFilter(Field(column), filterOperator, value));
            await grid.InvokeAsync(() => filterBar.OnChange.InvokeAsync());
            GetODataFilter(service).Should().StartWith(expected);
            var view = grid.Instance.GetView();
            await grid.InvokeAsync(() => grid.Instance.ApplyView(""));

            await grid.InvokeAsync(() => grid.Instance.ApplyView(view));

            GetODataFilter(service).Should().StartWith(expected);
        }

        [Theory]
        [InlineData("Id.startsWith=1111", "1111")]
        [InlineData("Code.contains=1111", "1111")]
        [InlineData("Colors.contains=re", "re")]
        [InlineData("Shipped.from=sevenDaysAgo", "datefilteroption_sevendaysago")]
        [InlineData("Shipped.to=-3days", "-3 days")]
        [InlineData("Packed.to=2026-01-31", "2026-01-31")]
        [InlineData("Packed.to=2026-01-31T08:30:00", "2026-01-31 08:30")]
        [InlineData("Packed=2026-01-31T08:30:00", "2026-01-31")]
        public void OpeningAView_ShowsTheValueInTheFilterBar(string view, string expected)
        {
            using var context = CreateContext();

            var grid = RenderGrid(context, new ProductService(), p => p.Add(g => g.InitialView, view));

            grid.Find(".data-filter-field-value").TextContent.Trim().Should().Be(expected);
        }

        [Theory]
        [InlineData("Id.startsWith=1111", "", "")]
        [InlineData("Code.startsWith=1111", "", "")]
        [InlineData("Colors.contains=re", "", "")]
        [InlineData("Id.startsWith=11111111-2222-3333-4444-555555555555", "Id=11111111-2222-3333-4444-555555555555", "11111111-2222-3333-4444-555555555555")]
        public void ChangingATextSearchToEquals_KeepsOnlyACompleteGuid(string view, string expectedView, string expectedValue)
        {
            using var context = CreateContext();
            var grid = RenderGrid(context, new ProductService(), p => p.Add(g => g.InitialView, view));

            grid.FindAll(".data-field-popup .rz-dropdown-item").Single(i => i.TextContent.Trim() == "filteroperator_equals").Click();
            grid.FindAll(".data-field-popup button").Single(b => b.TextContent.Trim() == "save").Click();

            grid.Instance.GetView().Should().Be(expectedView);
            grid.Find(".data-filter-field-value").TextContent.Trim().Should().Be(expectedValue);
        }

        [Fact]
        public void CompressedLink_RestoresHeaderFiltersThatDifferFromTheSearchField()
        {
            using var context = CreateContext();
            var navigationManager = context.Services.GetRequiredService<NavigationManager>();
            var query = new DataQuery
            {
                Filters =
                [
                    new DataQueryFilter(Field("Id"), DataFilterOperator.StartsWith, "1111"),
                    new DataQueryFilter(Field("Shipped"), DataFilterOperator.LessThan, new DateTime(2026, 1, 31)),
                    new DataQueryFilter(Field("Colors"), DataFilterOperator.Contains, "a,b")
                ]
            };
            navigationManager.NavigateTo(navigationManager.GetUriWithQueryParameter("query", Uri.EscapeDataString(DataQuerySerializationModel.Serialize(query))));

            var grid = RenderGrid(context, new ProductService(), p => p.Add(g => g.FiltersQueryString, "query").Add(g => g.InitialView, "Name=Mug"));

            grid.Instance.GetView().Should().Be("Id.startsWith=1111&Shipped.below=2026-01-31T00:00:00Z&Colors.contains=a%5C,b");
        }

        [Fact]
        public async Task FailedRequest_KeepsTheRequestedViewAndExportFilter()
        {
            using var context = CreateContext();
            var service = new ProductService();
            var grid = RenderGrid(context, service, p => p
                .Add(g => g.ImportExportDataService, new ProductExportService())
                .Add(g => g.DisableImportExportRoleCheck, true));
            service.Fails = true;

            var act = () => grid.InvokeAsync(() => grid.Instance.ApplyView("Name=Mug"));

            await act.Should().ThrowAsync<HttpRequestException>();
            grid.Instance.GetView().Should().Be("Name=Mug");
            grid.Render();
            grid.FindComponent<ImportExportButtons>().Instance.ExportFilter!.Filters.Should().ContainSingle()
                .Which.Should().BeOfType<DataQueryFilter>().Which.Value.Should().Be("Mug");
        }

        [Fact]
        public async Task ApplyingTheSameView_LoadsItAgain()
        {
            using var context = CreateContext();
            var service = new ProductService();
            var grid = RenderGrid(context, service, p => p.Add(g => g.InitialView, "Name=Mug"));

            await grid.InvokeAsync(() => grid.Instance.ApplyView("Name=Mug"));

            service.Requests.Should().HaveCount(2, "because the rows can depend on more than the view, such as the time zone");
        }

        [Theory]
        [InlineData("Packed.to=2026-01-31", "Packed lt 2026-02-01T05:00:00.000000Z")]
        [InlineData("Packed.above=2026-01-31", "Packed ge 2026-02-01T05:00:00.000000Z")]
        [InlineData("Packed.not=2026-01-31", "(Packed lt 2026-01-31T05:00:00.000000Z or Packed ge 2026-02-01T05:00:00.000000Z or Packed eq null)")]
        [InlineData("Packed.below=2026-01-31", "Packed lt 2026-01-31T05:00:00.000000Z")]
        [InlineData("Packed.to=2026-01-31T08:30:00", "Packed le 2026-01-31T13:30:00.000000Z")]
        public void DateWithoutATime_IsTheWholeDay(string view, string expected)
        {
            using var context = CreateContext();
            var service = new ProductService();

            RenderGrid(context, service, p => p.Add(g => g.InitialView, view));

            GetODataFilter(service).Should().StartWith(expected);
        }

        [Fact]
        public void OpeningAView_WaitsForTheSearchFields()
        {
            using var context = CreateContext();
            var searchModel = new TaskCompletionSource<ViewModel>();
            var service = new ProductService { SearchModel = searchModel.Task };
            var grid = context.Render<ODataGrid>(p => p
                .Add(g => g.Service, service)
                .Add(g => g.UseInlineSearch, false)
                .Add(g => g.InitialView, "Name=Mug"));

            searchModel.SetResult(new Product());

            grid.WaitForAssertion(() => service.Requests.Should().ContainSingle());
            grid.Instance.GetView().Should().Be("Name=Mug");
        }

        [Fact]
        public async Task SlowRequest_DoesNotReplaceTheResultOfALaterOne()
        {
            using var context = CreateContext();
            var service = new ProductService();
            var queries = new List<DataQuery>();
            var grid = RenderGrid(context, service, p => p.Add(g => g.OnQueryChanged, EventCallback.Factory.Create<DataQuery>(this, queries.Add)));
            queries.Clear();
            var slowResponse = new TaskCompletionSource();
            service.BeforeResponse = slowResponse.Task;
            var slowRequest = grid.InvokeAsync(() => grid.Instance.ApplyView("Name=Slow"));
            service.BeforeResponse = Task.CompletedTask;
            await grid.InvokeAsync(() => grid.Instance.ApplyView("Name=Fast"));

            slowResponse.SetResult();
            await slowRequest;

            grid.Instance.GetView().Should().Be("Name=Fast");
            grid.Instance.GetQuery()!.Filters.OfType<DataQueryFilter>().First().Value.Should().Be("Fast");
            queries.Should().ContainSingle().Which.Filters.OfType<DataQueryFilter>().First().Value.Should().Be("Fast");
        }

        [Fact]
        public void CustomField_IsShownWithItsOwnControlInTheFilterBar()
        {
            using var context = CreateContext();

            var grid = RenderGrid(context, new ProductService(), p => p
                .Add(g => g.InitialView, "Status=Retired")
                .Add(g => g.CustomFormFieldTypes, new Dictionary<string, Type> { ["product_status"] = typeof(ProductStatusField) }));

            grid.Find(".data-filter-field-value").TextContent.Trim().Should().Be("Custom Retired");
        }

        private static DataFieldDefinition Field(string name)
            => new(new Product().GetListForm().GetValueOrDefault(name) ?? new Product().GetSearchForm()[name]);

        private static IRenderedComponent<ODataGrid> RenderGrid(BunitContext context, ProductService service, Action<ComponentParameterCollectionBuilder<ODataGrid>>? configure = null)
        {
            var grid = context.Render<ODataGrid>(p =>
            {
                p.Add(g => g.Service, service)
                    .Add(g => g.UseInlineSearch, false)
                    .Add(g => g.AllowHeaderFilters, true)
                    .Add(g => g.AllowColumnSelection, true)
                    .Add(g => g.DefaultHiddenColumns, ["StatusName", "Colors"])
                    .Add(g => g.PageSizeOptions, [25, 50, 100]);
                configure?.Invoke(p);
            });

            // A view is applied after the first render
            grid.WaitForState(() => service.Requests.Count > 0);
            grid.InvokeAsync(() => { });
            return grid;
        }

        private static void ApplyHeaderFilter(IRenderedComponent<ODataGrid> grid, string column, string value)
        {
            IElement GetForm() => GetHeaderCells(grid).Single(h => GetTitle(h) == column).QuerySelector("form.rz-grid-filter")!;
            GetForm().QuerySelector("input.rz-textbox")!.Change(value);
            GetForm().Submit();
        }

        private static void ToggleColumn(IRenderedComponent<ODataGrid> grid, string title)
            => grid.FindAll(".rz-column-picker .rz-multiselect-item").Single(i => i.TextContent.Trim() == title).Click();

        private static string GetODataFilter(ProductService service) => new ODataExpressionGenerator(new EasternDateTimeConverter()).GenerateODataFilter(service.Requests[^1]);

        private static IEnumerable<string> GetHeaders(IRenderedComponent<ODataGrid> grid) => GetHeaderCells(grid).Select(GetTitle);

        // The date pickers in the header filters have header cells too
        private static IEnumerable<IElement> GetHeaderCells(IRenderedComponent<ODataGrid> grid)
            => grid.FindAll("th").Where(h => h.QuerySelector(".rz-column-title-content") != null);

        private static string GetTitle(IElement header) => header.QuerySelector(".rz-column-title-content")!.TextContent.Trim();

        private static BunitContext CreateContext()
        {
            var context = new BunitContext();
            context.JSInterop.Mode = JSRuntimeMode.Loose;
            context.Services.AddRadzenComponents();
            context.Services.AddSingleton<TaskRunningService>();
            context.Services.AddSingleton<IDateTimeConverter, EasternDateTimeConverter>();
            context.Services.AddSingleton<IStringLocalizer>(new Localizer());
            return context;
        }

        private sealed class EasternDateTimeConverter : DateTimeConverter
        {
            protected override DateTimeZone? GetServerTimeZone() => DateTimeZoneProviders.Tzdb["America/New_York"];
        }

        private sealed class Localizer : IStringLocalizer
        {
            public LocalizedString this[string name] => name switch
            {
                "datefilteroption_xdaysfromnow" => new LocalizedString(name, "{0} days"),
                "datetimeformat" => new LocalizedString(name, "yyyy-MM-dd HH:mm"),
                "datetimeformat_dateonly" => new LocalizedString(name, "yyyy-MM-dd"),
                _ when name.StartsWith("product_") => new LocalizedString(name, char.ToUpper(name[8]) + name[9..]),
                _ => new LocalizedString(name, name)
            };

            public LocalizedString this[string name, params object[] arguments] => this[name];

            public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
        }

        private enum ProductStatus
        {
            Active,
            Retired
        }

        private class ProductStatusField : FormFieldBase<ProductStatus>
        {
            protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, $"Custom {Value}");
        }

        private class Product : ViewModel
        {
            public Guid Id { get; set; }
            public string? Code { get; set; }
            public string? Name { get; set; }
            public int Quantity { get; set; }
            public bool InStock { get; set; }
            public ProductStatus Status { get; set; }
            public string? StatusName { get; set; } = "Active";
            public List<string>? Colors { get; set; } = ["red", "blue"];
            public DateTime Created { get; set; }
            public DateTime Shipped { get; set; }
            public DateTimeOffset Packed { get; set; }

            protected override IEnumerable<FormFieldDefinition> GetListFormFields()
            {
                yield return FormField(() => Name);
                yield return FormField(() => Quantity);
                yield return new DateTimeFieldDefinition(() => Created) { DisplayMode = DateDisplayMode.ServerLocal, DefaultSortDirection = SortDirection.Descending };
                yield return new SingleSelectDropDownFormFieldDefinition(() => StatusName, ["Active", "Retired"]);
                yield return new MultiSelectDropDownFormFieldDefinition(() => Colors, ["red", "blue"]);
            }

            protected override IEnumerable<FormFieldDefinition> GetSearchFormFields()
            {
                yield return FormField(() => Id);
                yield return new FormFieldDefinition(FormFieldType.Guid, () => Code) { FilterType = typeof(Guid) };
                yield return FormField(() => Name);
                yield return FormField(() => Quantity);
                yield return FormField(() => InStock);
                yield return FormField(FormFieldType.Custom, () => Status);
                yield return FormField(FormFieldType.DateTime, () => Created);
                yield return new DateSearchFieldDefinition(() => Shipped, DateDisplayMode.ServerLocal);
                yield return new DateTimeFieldDefinition(() => Packed) { DisplayMode = DateDisplayMode.ServerLocal, ShowTime = true };
            }
        }

        private class ProductExportService : IImportExportDataService<Product>
        {
            public Task<DataResponse<Product>> GetExportModels(DataQuery args) => throw new NotSupportedException();
            public Task ImportData(ImportEventArgs<Product> args) => throw new NotSupportedException();
        }

        private class ProductService : IDataService<Product>, IReadOnlyDataService
        {
            public List<DataQuery> Requests { get; } = [];
            public bool Fails { get; set; }
            public Task BeforeResponse { get; set; } = Task.CompletedTask;
            public Task<ViewModel> SearchModel { get; set; } = Task.FromResult<ViewModel>(new Product());

            public bool SupportsCreate => false;
            public bool SupportsUpdate => false;
            public bool SupportsCopy => false;
            public bool SupportsDelete => false;
            public bool SupportsView => false;
            public bool SupportsSearchText => true;

            Task<ViewModel> IReadOnlyDataService.GetSearchModel() => SearchModel;

            public Task<Product> GetNewModel() => Task.FromResult(new Product());

            public async Task<DataResponse<Product>> GetModels(DataQuery args)
            {
                args.Filters.Add(new DataQueryFilter("Product", typeof(string), "Site", DataFilterOperator.Equals, "here"));
                Requests.Add(args.Clone());
                if (Fails)
                {
                    throw new HttpRequestException();
                }
                await BeforeResponse;
                return new DataResponse<Product> { Count = 1, Value = [new Product { Name = "Mug" }] };
            }

            public Task<Product?> GetEditModel(Product listModel) => throw new NotSupportedException();
            public Task<Product?> GetCopyModel(Product listModel) => throw new NotSupportedException();
            public Task Create(Product editModel) => throw new NotSupportedException();
            public Task Update(Product editModel) => throw new NotSupportedException();
            public Task Delete(Product listModel) => throw new NotSupportedException();
        }
    }
}
