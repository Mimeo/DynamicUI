using AwesomeAssertions;
using Mimeo.DynamicUI.Blazor.Forms;

namespace Mimeo.DynamicUI.Blazor.Tests.Forms
{
    public class ColumnLayoutTests
    {
        [Fact]
        public void Hide_KeepsTheLastVisibleColumn()
        {
            var layout = new ColumnLayout(["A", "B"]);

            layout.Hide("A");
            layout.Hide("B");

            layout.IsVisible("A").Should().BeFalse();
            layout.IsVisible("B").Should().BeTrue();
        }

        [Fact]
        public void Move_ReordersColumnsAndStopsAtTheEnds()
        {
            var layout = new ColumnLayout(["A", "B", "C"]);

            layout.MoveUp("C");
            layout.Columns.Should().Equal("A", "C", "B");

            layout.MoveUp("A");
            layout.MoveDown("B");
            layout.Columns.Should().Equal("A", "C", "B");
        }

        [Fact]
        public void Reset_RestoresDefaultOrderAndVisibility()
        {
            var layout = new ColumnLayout(["A", "B", "C"], hiddenByDefault: ["C"]);
            layout.Show("C");
            layout.Hide("A");
            layout.MoveDown("A");

            layout.Reset();

            layout.Columns.Should().Equal("A", "B", "C");
            layout.Columns.Where(layout.IsVisible).Should().Equal("A", "B");
        }

        [Fact]
        public void Constructor_ShowsEveryColumnWhenAllAreHiddenByDefault()
        {
            var layout = new ColumnLayout(["A", "B"], hiddenByDefault: ["A", "B"]);

            layout.Columns.Should().OnlyContain(c => layout.IsVisible(c));
        }
    }
}
