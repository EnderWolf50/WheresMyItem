using CentralSearchBar.Core;
using Xunit;

namespace CentralSearchBar.Tests;

public class LocationRunTests
{
    // Each location below is 30 + 5 + 15 = 50 wide, 10 apart, so 110 holds exactly two.
    private static readonly (float, float) Location = (30, 15);

    [Fact]
    public void KeepsLocationsOnOneLineWhileTheyFit() =>
        Assert.Equal([new(new(0, 0), new(0, 35)), new(new(0, 60), new(0, 95))],
                     LocationRun.Place([Location, Location], labelGap: 5, gap: 10, lineWidth: 110));

    [Fact]
    public void WrapsAWholeLocationToTheNextLine() =>
        Assert.Equal([new(new(0, 0), new(0, 35)), new(new(1, 0), new(1, 35)), new(new(2, 0), new(2, 35))],
                     LocationRun.Place([Location, Location, Location], labelGap: 5, gap: 10, lineWidth: 109));

    [Fact]
    public void BreaksALocationWiderThanALineBeforeItsAmount() =>
        Assert.Equal([new(new(0, 0), new(0, 35)), new(new(1, 0), new(2, 0)), new(new(2, 25), new(2, 60))],
                     LocationRun.Place([Location, (90, 15), Location], labelGap: 5, gap: 10, lineWidth: 100));

    [Fact]
    public void NoLocationsTakeNoSpace() => Assert.Empty(LocationRun.Place([], 5, 10, 100));
}
