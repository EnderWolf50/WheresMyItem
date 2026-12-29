using System.Numerics;
using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class PlacementTests
{
    private const float DefaultBottom = 100;
    private const float Gap = 10;
    private const float RowHeight = 50;

    private static readonly Vector2 Screen = new(1000, 800);
    private static readonly Vector2 BoxSize = new(300, 40);
    private static readonly Vector2 ListSize = new(300, 200);

    private static Frame Box(ScreenPoint? place = null) => Placement.PlaceBox(place, BoxSize, Screen, DefaultBottom);

    private static ListRoom List(ScreenPoint? place, ScreenPoint? box = null) =>
        Placement.PlaceList(place, Box(box), ListSize.X, Gap, RowHeight, Screen);

    [Fact]
    public void WithoutAPlaceTheBoxSitsInTheMiddleAboveTheBottom() =>
        Assert.Equal(new Frame(new(350, 660), BoxSize), Box());

    [Fact]
    public void APlaceIsTheMiddleOfTheBoxsBottomEdge() =>
        Assert.Equal(new Frame(new(100, 160), BoxSize), Box(new(0.25f, 0.25f)));

    [Theory]
    [InlineData(-1, -1, 0, 0)]
    [InlineData(2, 2, 700, 760)]
    [InlineData(0.5f, 0, 350, 0)]
    public void TheWholeBoxStaysOnTheScreen(float x, float y, float left, float top) =>
        Assert.Equal(new Vector2(left, top), Box(new(x, y)).Position);

    [Fact]
    public void ABoxLargerThanTheScreenShowsItsStart() =>
        Assert.Equal(Vector2.Zero, Placement.PlaceBox(null, new(2000, 900), Screen, DefaultBottom).Position);

    [Fact]
    public void AListThatFollowsTheBoxGrowsUpFromItInTheLowerHalf()
    {
        var room = List(null);

        Assert.True(room.GrowsUp);
        Assert.Equal(new Frame(new(350, 450), ListSize), room.Fit(ListSize));
    }

    [Fact]
    public void AListThatFollowsTheBoxGrowsDownFromItInTheUpperHalf()
    {
        var room = List(null, box: new(0.25f, 0.25f));

        Assert.False(room.GrowsUp);
        Assert.Equal(new Frame(new(100, 210), ListSize), room.Fit(ListSize));
    }

    [Fact]
    public void AListPlacedInTheLowerHalfHoldsItsBottomEdge()
    {
        var room = List(new(0.75f, 0.75f));

        Assert.True(room.GrowsUp);
        Assert.Equal(new Frame(new(600, 400), ListSize), room.Fit(ListSize));
        Assert.Equal(new Vector2(600, 550), room.Fit(ListSize with { Y = 50 }).Position);
    }

    [Fact]
    public void AListPlacedInTheUpperHalfHoldsItsTopEdge()
    {
        var room = List(new(0.75f, 0.25f));

        Assert.False(room.GrowsUp);
        Assert.Equal(new Vector2(600, 200), room.Fit(ListSize).Position);
        Assert.Equal(new Vector2(600, 200), room.Fit(ListSize with { Y = 50 }).Position);
    }

    [Theory]
    [InlineData(-1, -1, 0, 0)]
    [InlineData(2, 2, 700, 800)]
    public void APlacedListStaysOnTheScreen(float x, float y, float left, float edge)
    {
        var room = List(new(x, y));

        Assert.Equal((left, edge), (room.Left, room.Edge));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(0f)]
    [InlineData(0.5f)]
    public void AListNeverTakesMoreThanTwoFifthsOfTheScreen(float y) => Assert.Equal(320, List(new(0.5f, y)).MaxHeight);

    [Fact]
    public void AListNeverGrowsPastTheEdgeOfTheScreen()
    {
        // A box as high as most of the screen leaves less room above it than two fifths.
        var tall = new Frame(new(350, 200), new(300, 590));
        Assert.Equal(190, Placement.PlaceList(null, tall, 300, Gap, RowHeight, Screen).MaxHeight);

        var high = new Frame(new(350, 5), new(300, 590));
        Assert.Equal(195, Placement.PlaceList(null, high, 300, Gap, RowHeight, Screen).MaxHeight);
    }

    [Theory]
    [InlineData(20, 770, 50, true)]
    [InlineData(10, 770, 750, false)]
    public void ARowOfTheListFitsEvenWhenTheBoxLeavesNoRoom(float top, float height, float edge, bool growsUp)
    {
        var room = Placement.PlaceList(null, new Frame(new(350, top), new(300, height)), 300, Gap, RowHeight, Screen);

        Assert.Equal((edge, growsUp, RowHeight), (room.Edge, room.GrowsUp, room.MaxHeight));
    }

    [Theory]
    [InlineData(100, 160)]
    [InlineData(0, 0)]
    [InlineData(700, 760)]
    public void ADroppedBoxStaysWhereItWasDropped(float left, float top)
    {
        var dropped = new Frame(new(left, top), BoxSize);

        AssertNear(dropped.Position, Box(Placement.BoxPlaceOf(dropped, Screen)).Position);
    }

    [Theory]
    [InlineData(100, 100, false)]
    [InlineData(100, 299, false)] // its middle is still in the upper half
    [InlineData(100, 301, true)]
    [InlineData(700, 600, true)]
    public void ADroppedListStaysWhereItWasDropped(float left, float top, bool growsUp)
    {
        var dropped = new Frame(new(left, top), ListSize);

        var room = List(Placement.ListPlaceOf(dropped, Screen));

        Assert.Equal(growsUp, room.GrowsUp);
        AssertNear(dropped.Position, room.Fit(ListSize).Position);
    }

    [Fact]
    public void APlaceDraggedOffTheScreenIsStoredAtItsEdge()
    {
        Assert.Equal(new ScreenPoint(0.85f, 1), Placement.BoxPlaceOf(new(new(5000, 5000), BoxSize), Screen));
        Assert.Equal(new ScreenPoint(0.15f, 0), Placement.ListPlaceOf(new(new(-5000, -5000), ListSize), Screen));
    }

    [Fact]
    public void APlaceKeepsItsShareOfAnotherScreen()
    {
        var place = Placement.BoxPlaceOf(new(new(100, 160), BoxSize), Screen);

        var box = Placement.PlaceBox(place, 2 * BoxSize, 2 * Screen, 2 * DefaultBottom);

        AssertNear(new(200, 320), box.Position);
    }

    [Fact]
    public void ResettingPutsTheListBackOnTheBox()
    {
        var placement = new SearchPlacement { Box = new(0, 0), List = new(1, 1) };

        placement.Reset();

        Assert.Null(placement.Box);
        Assert.Null(placement.List);
    }

    private static void AssertNear(Vector2 expected, Vector2 actual) =>
        Assert.True(Vector2.Distance(expected, actual) < 0.01f, $"Expected {expected}, got {actual}");

    [Theory]
    [InlineData(500, 295, 545)] // under the box, the list being above it
    [InlineData(755, 550, 515)] // the box at the bottom of the screen: over the list
    [InlineData(0, 45, 250)] // the box at the top, the list under it: under the list
    public void TheToolbarTakesTheFirstFreeSpotAroundTheBoxAndTheList(float boxTop, float listTop, float top)
    {
        var box = new Frame(new(350, boxTop), BoxSize);
        var list = new Frame(new(350, listTop), ListSize);

        Assert.Equal(new Vector2(350, top), Placement.PlaceToolbar(box, list, new(300, 30), 5, Screen).Position);
    }

    [Fact]
    public void AListElsewhereLeavesTheSpotUnderTheBoxFree() =>
        Assert.Equal(new Vector2(0, 145), Placement.PlaceToolbar(
            new(new(0, 100), BoxSize), new(new(600, 100), ListSize), new(300, 30), 5, Screen).Position);

    [Theory]
    [InlineData(0.6f)]
    [InlineData(0.9f)]
    [InlineData(0.2f)]
    [InlineData(0.49f)] // near the middle the list is on one side of it and the box on the other
    [InlineData(0.53f)]
    public void AFullListTakenOffTheBoxStaysWhereItIs(float boxBottom)
    {
        var following = List(null, box: new(0.5f, boxBottom));
        var frame = following.Fit(new(ListSize.X, following.MaxHeight));

        var room = List(Placement.ListPlaceOf(frame, Screen));

        var kept = room.Fit(frame.Size);
        Assert.Equal(frame.Position.X, kept.Position.X, 0.01f);
        Assert.Equal(frame.Position.Y, kept.Position.Y, 0.01f);
    }
}
