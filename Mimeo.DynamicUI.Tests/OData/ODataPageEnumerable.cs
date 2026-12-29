using AwesomeAssertions;
using Mimeo.DynamicUI.Data;

namespace Mimeo.DynamicUI.Tests.OData
{
    public class ODataPageEnumerable
    {
        [Fact]
        public async Task CanEnumerateMultiplePages()
        {
            // Arrange
            var dataService = new DataService();
            var loadDataArgs = new DataQuery();
            IAsyncEnumerable<int> enumerable = new DataPageEnumerable<int>(loadDataArgs, args => dataService.Query(args));

            // Act
            var results = await enumerable.ToListAsync(TestContext.Current.CancellationToken);

            // Assert
            results.Should().BeEquivalentTo(DataService.Data);
        }

        [Fact]
        public async Task FiltersAddedByTheDataService_DoNotCarryOverToTheNextPage()
        {
            // Arrange
            var dataService = new DataService();
            var filterCounts = new List<int>();
            var enumerable = new DataPageEnumerable<int>(new DataQuery(), args =>
            {
                args.Filters.Add(new DataQueryFilter("Item", typeof(string), "Site", DataFilterOperator.Equals, "here"));
                filterCounts.Add(args.Filters.Count);
                return dataService.Query(args);
            });

            // Act
            await enumerable.ToListAsync(TestContext.Current.CancellationToken);

            // Assert
            filterCounts.Should().HaveCountGreaterThan(2).And.OnlyContain(count => count == 1);
        }

        private class DataService
        {
            static DataService()
            {
                Data = new List<int>();
                for (int i = 0; i < 100; i++)
                {
                    Data.Add(i);
                }
            }

            public static readonly List<int> Data;

            public Task<DataResponse<int>> Query(DataQuery args)
            {
                var skip = args.Skip ?? 0;
                var data = Data.Skip(skip).Take(10);
                return Task.FromResult(new DataResponse<int>
                {
                    Value = data,
                    Count = data.Count()
                });
            }
        }
    }
}
