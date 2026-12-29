using System.Numerics;
using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class WindowAttachmentTests
{
    private const float Gap = 10;
    private const float Enough = 100;

    private static readonly Vector2 Screen = new(1000, 800);
    private static readonly Vector2 BoxSize = new(300, 40);

    private static Frame At(float x, float y, float width, float height) => new(new(x, y), new(width, height));

    private static Frame Box(Frame window, WindowSpot? spot = null, float scale = 1) =>
        WindowAttachment.PlaceBox(spot ?? WindowSpot.Default, window, BoxSize, scale, Screen);

    private static ListRoom? List(Frame window, params Frame[] others) =>
        WindowAttachment.PlaceList(Box(window), window, [window, .. others], BoxSize.X, Gap, Enough, Screen);

    [Fact]
    public void ByDefaultTheBoxSitsAboveTheWindowOnItsLeft() =>
        Assert.Equal(new Vector2(500, 256), Box(At(500, 300, 400, 300)).Position);

    [Fact]
    public void TheGapGrowsWithTheScale() =>
        Assert.Equal(new Vector2(500, 252), Box(At(500, 300, 400, 300), scale: 2).Position);

    [Fact]
    public void WithoutRoomAboveItGoesBelow() =>
        Assert.Equal(new Vector2(500, 324), Box(At(500, 20, 400, 300)).Position);

    [Fact]
    public void AWindowAsHighAsTheScreenStillLeavesTheBoxOnIt() =>
        Assert.Equal(new Vector2(500, 0), Box(At(500, 0, 400, 800)).Position);

    [Fact]
    public void ItStaysOnTheScreenBesideAWindowAtTheEdge() =>
        Assert.Equal(new Vector2(700, 256), Box(At(900, 300, 400, 300)).Position);

    [Theory]
    [InlineData(100, 250)] // above, left
    [InlineData(600, 250)] // above, right
    [InlineData(150, 650)] // below
    [InlineData(690, 420)] // over its right side
    [InlineData(0, 0)]
    public void ASpotPutsTheBoxBackWhereItWasDropped(float x, float y)
    {
        var window = At(200, 300, 400, 300);
        var dropped = new Frame(new(x, y), BoxSize);

        var spot = WindowAttachment.SpotOf(dropped, window, 2, Screen);

        Assert.Equal(dropped, Box(window, spot, 2));
    }

    [Fact]
    public void ASpotKeepsItsDistanceFromAWindowOfAnotherSize()
    {
        var spot = WindowAttachment.SpotOf(At(300, 610, 300, 40), At(200, 300, 400, 300), 1, Screen);

        Assert.Equal(new WindowSpot(Below: true, FromRight: true, Shift: 0, Gap: 10), spot);
        Assert.Equal(new Vector2(600, 410), Box(At(100, 100, 800, 300), spot).Position);
    }

    [Fact]
    public void TheListGrowsAwayFromTheWindow() =>
        Assert.Equal(new ListRoom(500, 246, true, 246), List(At(500, 300, 400, 300)));

    [Fact]
    public void WithoutRoomThereItGoesBesideTheWindow()
    {
        Assert.Equal(new ListRoom(610, 56, false, 320), List(At(200, 100, 400, 600)));
        Assert.Equal(new ListRoom(290, 56, false, 320), List(At(600, 100, 400, 600)));
    }

    [Fact]
    public void ItKeepsClearOfTheOtherWindowsWhereItCan()
    {
        var window = At(350, 100, 300, 600);

        Assert.Equal(660, List(window)!.Value.Left);
        Assert.Equal(40, List(window, At(700, 100, 200, 200))!.Value.Left);
        Assert.Equal(660, List(window, At(700, 100, 200, 200), At(0, 100, 300, 300))!.Value.Left);
    }

    [Fact]
    public void ThereMayBeNoRoomAtAll() => Assert.Null(List(At(100, 50, 800, 700)));

    [Fact]
    public void TheLatestWindowIsTheOneOpenedLast()
    {
        var windows = new ShownWindows();
        var (bag, armoury) = (("Inventory", At(1, 1, 1, 1)), ("ArmouryBoard", At(2, 2, 2, 2)));
        Assert.False(windows.Any);
        Assert.Null(windows.Latest);

        windows.Update([armoury]);
        windows.Update([bag, armoury]);
        Assert.Equal(bag.Item2, windows.Latest);

        windows.Update([bag, armoury]);
        Assert.Equal(bag.Item2, windows.Latest);

        windows.Update([armoury]);
        Assert.Equal(armoury.Item2, windows.Latest);
    }

    [Fact]
    public void AWindowThatMovesKeepsItsTurn()
    {
        var windows = new ShownWindows();
        windows.Update([("ArmouryBoard", At(2, 2, 2, 2))]);
        windows.Update([("Inventory", At(1, 1, 1, 1)), ("ArmouryBoard", At(3, 3, 3, 3))]);
        windows.Update([("Inventory", At(5, 5, 5, 5)), ("ArmouryBoard", At(4, 4, 4, 4))]);

        Assert.Equal(At(5, 5, 5, 5), windows.Latest);
    }
}
