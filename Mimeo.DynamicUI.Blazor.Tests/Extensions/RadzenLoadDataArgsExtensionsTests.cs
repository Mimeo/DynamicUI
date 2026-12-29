using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Mimeo.DynamicUI.Blazor.Extensions;
using Mimeo.DynamicUI.Blazor.Services;
using Mimeo.DynamicUI.Data;
using Mimeo.DynamicUI.Data.OData;
using NodaTime;
using Radzen;
using Radzen.Blazor;

namespace Mimeo.DynamicUI.Blazor.Tests.Extensions
{
    public class RadzenLoadDataArgsExtensionsTests
    {
        [Theory]
        [InlineData(FilterOperator.IsNull, "Name eq null")]
        [InlineData(FilterOperator.IsNotNull, "Name ne null")]
        [InlineData(FilterOperator.IsEmpty, "Name eq ''")]
        [InlineData(FilterOperator.IsNotEmpty, "Name ne ''")]
        public void OperatorsThatNeedNoValue_AreKept(FilterOperator filterOperator, string expected)
        {
            ShouldGenerate(expected, new FilterDescriptor { Property = nameof(TestViewModel.Name), FilterOperator = filterOperator });
        }

        // Data services add their default filters only when the query has none
        [Theory]
        [InlineData(nameof(TestViewModel.Tags), FilterOperator.IsNull)]
        [InlineData(nameof(TestViewModel.Tags), FilterOperator.IsEmpty)]
        [InlineData(nameof(TestViewModel.GuidText), FilterOperator.IsEmpty)]
        public void ChecksThatTheFieldTypeCannotUse_AreNotAdded(string property, FilterOperator filterOperator)
        {
            var args = new LoadDataArgs { Filters = [new FilterDescriptor { Property = property, FilterOperator = filterOperator }] };

            args.ToODataQuery(new TestViewModel()).Filters.Should().BeEmpty();
        }

        [Fact]
        public void OrConditions_AreGroupedApartFromOtherColumns()
        {
            ShouldGenerate("(tolower(Name) eq 'a' or tolower(Name) eq 'b') and Quantity gt 5",
                new FilterDescriptor
                {
                    Property = nameof(TestViewModel.Name),
                    FilterOperator = FilterOperator.Equals,
                    FilterValue = "a",
                    LogicalFilterOperator = LogicalFilterOperator.Or,
                    SecondFilterOperator = FilterOperator.Equals,
                    SecondFilterValue = "b"
                },
                new FilterDescriptor { Property = nameof(TestViewModel.Quantity), FilterOperator = FilterOperator.GreaterThan, FilterValue = 5 });
        }

        [Fact]
        public void AndConditions_BothApply()
        {
            ShouldGenerate("Quantity gt 5 and Quantity lt 10", new FilterDescriptor
            {
                Property = nameof(TestViewModel.Quantity),
                FilterOperator = FilterOperator.GreaterThan,
                FilterValue = 5,
                LogicalFilterOperator = LogicalFilterOperator.And,
                SecondFilterOperator = FilterOperator.LessThan,
                SecondFilterValue = 10
            });
        }

        [Fact]
        public void NullCheck_WorksAsEitherOrCondition()
        {
            ShouldGenerate("(Quantity lt 5 or Quantity eq null)", new FilterDescriptor
            {
                Property = nameof(TestViewModel.Quantity),
                FilterOperator = FilterOperator.LessThan,
                FilterValue = 5,
                LogicalFilterOperator = LogicalFilterOperator.Or,
                SecondFilterOperator = FilterOperator.IsNull
            });

            ShouldGenerate("(Quantity eq null or Quantity lt 5)", new FilterDescriptor
            {
                Property = nameof(TestViewModel.Quantity),
                FilterOperator = FilterOperator.IsNull,
                LogicalFilterOperator = LogicalFilterOperator.Or,
                SecondFilterOperator = FilterOperator.LessThan,
                SecondFilterValue = 5
            });
        }

        [Fact]
        public void BlankSecondCondition_IsIgnored()
        {
            ShouldGenerate("tolower(Name) eq 'a'", new FilterDescriptor
            {
                Property = nameof(TestViewModel.Name),
                FilterOperator = FilterOperator.Equals,
                FilterValue = "a",
                LogicalFilterOperator = LogicalFilterOperator.Or,
                SecondFilterOperator = FilterOperator.Equals
            });
        }

        [Fact]
        public void PickedDates_AreInTheTimeZoneOfTheField()
        {
            var picked = new DateTime(2026, 1, 31);
            var args = new LoadDataArgs
            {
                Filters =
                [
                    new FilterDescriptor { Property = nameof(TestViewModel.Created), FilterOperator = FilterOperator.Equals, FilterValue = picked },
                    // Radzen gives these the offset of the browser
                    new FilterDescriptor { Property = nameof(TestViewModel.Shipped), FilterOperator = FilterOperator.LessThan, FilterValue = new DateTimeOffset(picked, TimeSpan.FromHours(9)) }
                ]
            };
            var converter = new EasternDateTimeConverter();

            var query = args.ToODataQuery(new TestViewModel(), converter);

            new ODataExpressionGenerator(converter).GenerateODataFilter(query).Should()
                .Contain("Created ge 2026-01-31T05:00:00").And.Contain("Created lt 2026-02-01T05:00:00").And.Contain("Shipped lt 2026-01-31T05:00:00");
            args.ToODataQuery(new TestViewModel(), converter).Should().Be(query, "the grid skips a request that repeats the previous one");
        }

        [Fact]
        public async Task GridHeaderFilters_AreConverted()
        {
            // Arrange
            using var context = new BunitContext();
            context.JSInterop.Mode = JSRuntimeMode.Loose;
            context.Services.AddRadzenComponents();
            LoadDataArgs? args = null;
            var grid = context.Render<RadzenDataGrid<TestViewModel>>(parameters => parameters
                .Add(p => p.AllowFiltering, true)
                .Add(p => p.FilterMode, FilterMode.Advanced)
                .Add(p => p.LoadData, EventCallback.Factory.Create<LoadDataArgs>(this, a => args = a))
                .Add<RadzenDataGridColumn<TestViewModel>>(p => p.Columns, column => column
                    .Add(c => c.Property, nameof(TestViewModel.Name))
                    .Add(c => c.Type, typeof(string))));
            var nameColumn = grid.FindComponent<RadzenDataGridColumn<TestViewModel>>().Instance;

            // Act
            await grid.InvokeAsync(async () =>
            {
                nameColumn.SetFilterOperator(FilterOperator.IsNull);
                await grid.Instance.Reload();
            });
            var isNull = Generate(args!.ToODataQuery(new TestViewModel()));

            await grid.InvokeAsync(async () =>
            {
                nameColumn.SetFilterOperator(FilterOperator.Equals);
                await nameColumn.SetFilterValueAsync("a");
                nameColumn.SetLogicalFilterOperator(LogicalFilterOperator.Or);
                nameColumn.SetSecondFilterOperator(FilterOperator.Equals);
                await nameColumn.SetFilterValueAsync("b", isFirst: false);
                await grid.Instance.Reload();
            });
            var or = Generate(args!.ToODataQuery(new TestViewModel()));

            // Assert
            isNull.Should().Be("Name eq null");
            or.Should().Be("(tolower(Name) eq 'a' or tolower(Name) eq 'b')");
        }

        private static void ShouldGenerate(string expected, params FilterDescriptor[] filters)
        {
            var args = new LoadDataArgs { Filters = filters };

            Generate(args.ToODataQuery(new TestViewModel())).Should().Be(expected);
            Generate(args.ToODataQuery<TestViewModel>()).Should().Be(expected);
        }

        private static string Generate(DataQuery query)
            => new ODataExpressionGenerator(new DateTimeConverter()).GenerateODataFilter(query);

        private sealed class EasternDateTimeConverter : DateTimeConverter
        {
            protected override DateTimeZone? GetServerTimeZone() => DateTimeZoneProviders.Tzdb["America/New_York"];
        }

        private class TestViewModel : ViewModel
        {
            public string? Name { get; set; }
            public int? Quantity { get; set; }
            public List<string> Tags { get; set; } = [];
            public string? GuidText { get; set; }
            public DateTime Created { get; set; }
            public DateTimeOffset Shipped { get; set; }

            protected override IEnumerable<FormFieldDefinition> GetEditFormFields()
            {
                yield return FormField(() => Name);
                yield return FormField(() => Quantity);
                yield return Table(() => Tags);

                var guidField = FormField(() => GuidText);
                guidField.FilterType = typeof(Guid);
                yield return guidField;

                yield return new DateTimeFieldDefinition(() => Created) { DisplayMode = DateDisplayMode.ServerLocal };
                yield return new DateTimeFieldDefinition(() => Shipped) { DisplayMode = DateDisplayMode.ServerLocal };
            }
        }
    }
}
