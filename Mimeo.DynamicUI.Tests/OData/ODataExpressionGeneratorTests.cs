using AwesomeAssertions;
using Mimeo.DynamicUI.Data;
using Mimeo.DynamicUI.Data.OData;
using Moq;

namespace Mimeo.DynamicUI.Tests.OData
{
    public class ODataExpressionGeneratorTests
    {
        [Fact]
        public void CanFilterSimpleString()
        {
            // Arrange
            var expressionGenerator = new ODataExpressionGenerator(Mock.Of<IDateTimeConverter>());
            var definition = new DataFieldDefinition("TestClass", typeof(string), "TestProperty");
            var filter = new DataQueryFilter(definition, DataFilterOperator.Equals, "Value");
            var query = new DataQuery
            {
                Filters = [filter]
            };

            // Act
            var expression = expressionGenerator.GenerateODataFilter(query);

            // Assert
            expression.Should().Be("tolower(TestProperty) eq 'value'");
        }

        [Theory]
        [InlineData(true, "'", "tolower(TestProperty) eq ''''")]
        [InlineData(true, "O'Brien", "tolower(TestProperty) eq 'o''brien'")]
        [InlineData(false, "O'Brien", "TestProperty eq 'O''Brien'")]
        [InlineData(false, "''", "TestProperty eq ''''''")]
        public void CanFilterString_EscapesSingleQuotes(bool ignoreCase, string value, string expectedQuery)
        {
            // Arrange
            var expressionGenerator = new ODataExpressionGenerator(Mock.Of<IDateTimeConverter>());
            var definition = new DataFieldDefinition("TestClass", typeof(string), "TestProperty");
            var filter = new DataQueryFilter(definition, DataFilterOperator.Equals, value)
            {
                IgnoreCase = ignoreCase
            };
            var query = new DataQuery
            {
                Filters = [filter]
            };

            // Act
            var expression = expressionGenerator.GenerateODataFilter(query);

            // Assert
            expression.Should().Be(expectedQuery);
        }

        [Fact]
        public void CanFilterStringIn_EscapesSingleQuotes()
        {
            // Arrange
            var expressionGenerator = new ODataExpressionGenerator(Mock.Of<IDateTimeConverter>());
            var definition = new DataFieldDefinition("TestClass", typeof(string), "TestProperty");
            var filter = new DataQueryFilter(definition, DataFilterOperator.In, new List<string> { "O'Brien", "Smith" });
            var query = new DataQuery
            {
                Filters = [filter]
            };

            // Act
            var expression = expressionGenerator.GenerateODataFilter(query);

            // Assert
            expression.Should().Be("tolower(TestProperty) in ('o''brien','smith')");
        }

        [Fact]
        public void CanFilterListOfString_EscapesSingleQuotes()
        {
            // Arrange
            var expressionGenerator = new ODataExpressionGenerator(Mock.Of<IDateTimeConverter>());
            var definition = new DataFieldDefinition("TestClass", typeof(List<string>), "TestProperty");
            var filter = new DataQueryFilter(definition, DataFilterOperator.Contains, "'");
            var query = new DataQuery
            {
                Filters = [filter]
            };

            // Act
            var expression = expressionGenerator.GenerateODataFilter(query);

            // Assert
            expression.Should().Be("TestProperty/any(i: contains(tolower(i), ''''))");
        }

        [Fact]
        public void CanFilterListOfString()
        {
            // Arrange
            var expressionGenerator = new ODataExpressionGenerator(Mock.Of<IDateTimeConverter>());
            var definition = new DataFieldDefinition("TestClass", typeof(List<string>), "TestProperty");
            var filter = new DataQueryFilter(definition, DataFilterOperator.Equals, "Value");
            var query = new DataQuery
            {
                Filters = [filter]
            };

            // Act
            var expression = expressionGenerator.GenerateODataFilter(query);

            // Assert
            expression.Should().Be("TestProperty/any(i: tolower(i) eq 'value')");
        }
        
        [Theory]
        [InlineData(DataFilterOperator.Contains, "TestProperty/any(i: contains(tolower(i), 'value'))")]
        [InlineData(DataFilterOperator.DoesNotContain, "TestProperty/any(i: indexof(tolower(i), 'value') eq -1)")]
        [InlineData(DataFilterOperator.StartsWith, "TestProperty/any(i: startswith(tolower(i), 'value'))")]
        [InlineData(DataFilterOperator.EndsWith, "TestProperty/any(i: endswith(tolower(i), 'value'))")]
        [InlineData(DataFilterOperator.Equals, "TestProperty/any(i: tolower(i) eq 'value')")]
        [InlineData(DataFilterOperator.IsNull, "TestProperty/any(i: tolower(i) eq null)")]
        [InlineData(DataFilterOperator.IsEmpty, "TestProperty/any(i: tolower(i) eq '')")]
        public void CanFilter_CaseInsensitive(DataFilterOperator @operator, string expectedQuery)
        {
            // Arrange
            var expressionGenerator = new ODataExpressionGenerator(Mock.Of<IDateTimeConverter>());
            var definition = new DataFieldDefinition("TestClass", typeof(List<string>), "TestProperty");
            var filter = new DataQueryFilter(definition, @operator, "Value");
            var query = new DataQuery
            {
                Filters = [filter]
            };

            // Act
            var expression = expressionGenerator.GenerateODataFilter(query);

            // Assert
            expression.Should().Be(expectedQuery);
        }
        
        [Theory]
        [InlineData(DataFilterOperator.Contains, "TestProperty/any(i: contains(i, 'Value'))")]
        [InlineData(DataFilterOperator.DoesNotContain, "TestProperty/any(i: indexof(i, 'Value') eq -1)")]
        [InlineData(DataFilterOperator.StartsWith, "TestProperty/any(i: startswith(i, 'Value'))")]
        [InlineData(DataFilterOperator.EndsWith, "TestProperty/any(i: endswith(i, 'Value'))")]
        [InlineData(DataFilterOperator.Equals, "TestProperty/any(i: i eq 'Value')")]
        [InlineData(DataFilterOperator.IsNull, "TestProperty/any(i: i eq null)")]
        [InlineData(DataFilterOperator.IsEmpty, "TestProperty/any(i: i eq '')")]
        public void CanFilter_CaseSensitive(DataFilterOperator @operator, string expectedQuery)
        {
            // Arrange
            var expressionGenerator = new ODataExpressionGenerator(Mock.Of<IDateTimeConverter>());
            var definition = new DataFieldDefinition("TestClass", typeof(List<string>), "TestProperty");
            var filter = new DataQueryFilter(definition, @operator, "Value")
            {
                IgnoreCase = false
            };
            
            var query = new DataQuery
            {
                Filters = [filter]
            };

            // Act
            var expression = expressionGenerator.GenerateODataFilter(query);

            // Assert
            expression.Should().Be(expectedQuery);
        }

        [Theory]
        [InlineData(typeof(string), DataFilterOperator.IsNull, "leftover", "TestProperty eq null")]
        [InlineData(typeof(string), DataFilterOperator.IsNotNull, null, "TestProperty ne null")]
        [InlineData(typeof(string), DataFilterOperator.IsEmpty, "leftover", "TestProperty eq ''")]
        [InlineData(typeof(string), DataFilterOperator.IsNotEmpty, null, "TestProperty ne ''")]
        [InlineData(typeof(int?), DataFilterOperator.IsNull, null, "TestProperty eq null")]
        [InlineData(typeof(int?), DataFilterOperator.IsNotNull, 5, "TestProperty ne null")]
        public void NullAndEmptyOperators_DoNotUseTheValue(Type propertyType, DataFilterOperator @operator, object? value, string expected)
        {
            GenerateFilter(propertyType, @operator, value).Should().Be(expected);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void OtherOperators_WithoutAValue_AreOmitted(string? value)
        {
            GenerateFilter(typeof(string), DataFilterOperator.Equals, value).Should().BeEmpty();
        }

        // OData can't compare a collection to null or to an empty string
        [Theory]
        [InlineData(DataFilterOperator.IsNull)]
        [InlineData(DataFilterOperator.IsEmpty)]
        public void NullAndEmptyOperators_OnACollectionWithoutAValue_AreOmitted(DataFilterOperator @operator)
        {
            GenerateFilter(typeof(List<string>), @operator, null).Should().BeEmpty();
        }

        [Theory]
        [InlineData(DataFilterOperator.Contains, "contains(tolower(cast(TestProperty, Edm.String)), '2325-e211')")]
        [InlineData(DataFilterOperator.DoesNotContain, "indexof(tolower(cast(TestProperty, Edm.String)), '2325-e211') eq -1")]
        [InlineData(DataFilterOperator.StartsWith, "startswith(tolower(cast(TestProperty, Edm.String)), '2325-e211')")]
        [InlineData(DataFilterOperator.EndsWith, "endswith(tolower(cast(TestProperty, Edm.String)), '2325-e211')")]
        [InlineData(DataFilterOperator.Equals, "TestProperty eq 2325-E211")]
        public void GuidOperators_ComparePartialValuesAsText(DataFilterOperator @operator, string expected)
        {
            GenerateFilter(typeof(Guid), @operator, "2325-E211").Should().Be(expected);
        }

        [Fact]
        public void NestedGroup_IsWrappedInParentheses()
        {
            // Arrange
            var expressionGenerator = new ODataExpressionGenerator(Mock.Of<IDateTimeConverter>());
            var query = new DataQuery
            {
                Filters =
                [
                    EqualsFilter("A"),
                    Group(DataFilterConjunction.Or, EqualsFilter("B"), EqualsFilter("C"))
                ]
            };

            // Act
            var expression = expressionGenerator.GenerateODataFilter(query);

            // Assert
            expression.Should().Be("tolower(A) eq 'value' and (tolower(B) eq 'value' or tolower(C) eq 'value')");
        }

        [Fact]
        public void DeeplyNestedGroups_AreEachWrappedInParentheses()
        {
            // Arrange
            var expressionGenerator = new ODataExpressionGenerator(Mock.Of<IDateTimeConverter>());
            var query = new DataQuery
            {
                Filters =
                [
                    EqualsFilter("A"),
                    Group(DataFilterConjunction.Or,
                        EqualsFilter("B"),
                        Group(DataFilterConjunction.And, EqualsFilter("C"), EqualsFilter("D")))
                ]
            };

            // Act
            var expression = expressionGenerator.GenerateODataFilter(query);

            // Assert
            expression.Should().Be("tolower(A) eq 'value' and (tolower(B) eq 'value' or (tolower(C) eq 'value' and tolower(D) eq 'value'))");
        }

        [Fact]
        public void NestedGroupWithoutExpressions_IsOmitted()
        {
            // Arrange
            var expressionGenerator = new ODataExpressionGenerator(Mock.Of<IDateTimeConverter>());
            var query = new DataQuery
            {
                Filters =
                [
                    EqualsFilter("A"),
                    Group(DataFilterConjunction.Or),
                    Group(DataFilterConjunction.Or, EqualsFilter("B", value: ""))
                ]
            };

            // Act
            var expression = expressionGenerator.GenerateODataFilter(query);

            // Assert
            expression.Should().Be("tolower(A) eq 'value'");
        }

        private static string GenerateFilter(Type propertyType, DataFilterOperator @operator, object? value)
        {
            var filter = new DataQueryFilter(new DataFieldDefinition("TestClass", propertyType, "TestProperty"), @operator, value);
            return new ODataExpressionGenerator(Mock.Of<IDateTimeConverter>()).GenerateODataFilter(new DataQuery { Filters = [filter] });
        }

        private static DataQueryFilter EqualsFilter(string property, string value = "value")
            => new(new DataFieldDefinition("TestClass", typeof(string), property), DataFilterOperator.Equals, value);

        private static DataQueryFilterGroup Group(DataFilterConjunction conjunction, params DataQueryFilterBase[] filters)
            => new() { FiltersConjunction = conjunction, Filters = [.. filters] };
    }
}
