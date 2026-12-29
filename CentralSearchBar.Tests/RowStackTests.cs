using CentralSearchBar.Core;
using Xunit;

namespace CentralSearchBar.Tests;

public class RowStackTests
{
    // Tops: 0, 10, 40, 50. Height: 70.
    private readonly RowStack stack = new([10, 30, 10, 20]);

    [Fact]
    public void StacksRowsOfDifferentHeights()
    {
        Assert.Equal(70, stack.Height);
        Assert.Equal(40, stack.TopOf(2));
    }

    [Theory]
    [InlineData(0, 10, 0, 1)] // the next row starts exactly where the view ends
    [InlineData(0, 11, 0, 2)]
    [InlineData(10, 30, 1, 2)] // the first row ends exactly where the view starts
    [InlineData(9, 32, 0, 3)]
    [InlineData(20, 5, 1, 2)] // inside one tall row
    [InlineData(50, 100, 3, 4)]
    [InlineData(70, 20, 4, 4)]
    public void OnlyRowsThatTouchTheViewAreInView(float scroll, float viewHeight, int start, int end) =>
        Assert.Equal((start, end), stack.InView(scroll, viewHeight));

    [Fact]
    public void AnEmptyStackHasNothingInView()
    {
        var empty = new RowStack([]);

        Assert.Equal(0, empty.Height);
        Assert.Equal((0, 0), empty.InView(0, 100));
    }
}
