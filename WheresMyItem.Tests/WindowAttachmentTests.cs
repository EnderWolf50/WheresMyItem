using System.Numerics;
using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class WindowAttachmentTests
{
    private static readonly Vector2 Screen = new(1000, 800);
    private static readonly Vector2 BoxSize = new(200, 40);

    private static WindowAttachment Attachment(bool hasList = true, float scale = 1) =>
        new(BoxSize, gap: 10, enoughHeight: 100, hasList, scale, Screen);

    private static Frame At(float x, float y, float width, float height) => new(new(x, y), new(width, height));

    private static Vector2 Box(Frame window, params Frame[] others) =>
        Attachment().PlaceBox(null, window, [window, .. others]).Position;

    [Fact]
    public void TheBoxSitsLeftOfTheWindowLevelWithItsTop() => Assert.Equal(new Vector2(290, 300), Box(At(500, 300, 200, 300)));

    [Fact]
    public void WithoutRoomThereItSitsOnTheRight() => Assert.Equal(new Vector2(410, 300), Box(At(100, 300, 300, 300)));

    [Fact]
    public void ItTakesTheSideWhereItCoversNoOtherWindow() =>
        Assert.Equal(new Vector2(710, 300), Box(At(500, 300, 200, 300), At(300, 350, 150, 300)));

    [Fact]
    public void AWindowUnderTheListCountsToo() =>
        Assert.Equal(new Vector2(710, 100), Box(At(500, 100, 200, 300), At(300, 400, 150, 300)));

    [Fact]
    public void ItStaysBesideItsWindowEvenIfThatCoversAnother() =>
        Assert.Equal(new Vector2(540, 300), Box(At(750, 300, 250, 300), At(450, 300, 290, 300)));

    [Fact]
    public void BetweenTwoNeighboursItTakesTheSideWhereItCoversLess() =>
        Assert.Equal(new Vector2(610, 300), Box(At(400, 300, 200, 300), At(100, 300, 290, 300), At(780, 300, 200, 300)));

    [Fact]
    public void AWindowAsWideAsTheScreenStillLeavesItOnIt() => Assert.Equal(new Vector2(0, 0), Box(At(0, 0, 1000, 800)));

    [Fact]
    public void ItsTopStaysOnTheScreen() => Assert.Equal(new Vector2(290, 0), Box(At(500, -30, 200, 300)));

    [Fact]
    public void AListOfItsOwnTakesNoRoomHere() =>
        Assert.Equal(new Vector2(290, 100), Attachment(hasList: false).PlaceBox(
            null, At(500, 100, 200, 300), [At(500, 100, 200, 300), At(300, 400, 150, 300)]).Position);

    [Fact]
    public void TheListHangsUnderTheBox() =>
        Assert.Equal(new ListRoom(290, 350, false, 320), Attachment().PlaceList(At(290, 300, 200, 40)));

    [Fact]
    public void AtTheBottomOfTheScreenItStandsOnTheBox() =>
        Assert.Equal(new ListRoom(290, 690, true, 320), Attachment().PlaceList(At(290, 700, 200, 40)));

    [Theory]
    [InlineData(100, 250)]
    [InlineData(750, 420)]
    [InlineData(450, 650)] // under the window
    [InlineData(0, 0)]
    public void ASpotPutsTheBoxBackWhereItWasDropped(float x, float y)
    {
        var window = At(400, 300, 300, 300);
        var dropped = new Frame(new(x, y), BoxSize);

        var spot = Attachment(scale: 2).SpotOf(dropped, window);

        Assert.Equal(dropped, Attachment(scale: 2).PlaceBox(spot, window, [window]));
    }

    [Fact]
    public void ASpotKeepsItsDistanceFromAnotherWindowAndChangesSideAtTheEdge()
    {
        var spot = Attachment().SpotOf(At(170, 320, 200, 40), At(400, 300, 300, 300));
        Assert.Equal(new WindowSpot(OnRight: false, Gap: 30, Down: 20), spot);

        Assert.Equal(new Vector2(270, 120), Place(At(500, 100, 200, 500)));
        Assert.Equal(new Vector2(430, 120), Place(At(100, 100, 300, 500)));

        Vector2 Place(Frame window) => Attachment().PlaceBox(spot, window, [window]).Position;
    }

    [Fact]
    public void ABoxDroppedAtTheScreensEdgeStaysThereAtAnyScale()
    {
        for (var scale = 0.8f; scale < 3; scale += 0.01f)
        for (var x = 250; x < 500; x += 7)
        {
            var window = At(x, 100, 331.2f, 300);
            var dropped = At(0, 100, 200, 40);

            var spot = Attachment(scale: scale).SpotOf(dropped, window);

            Assert.Equal(0, Attachment(scale: scale).PlaceBox(spot, window, [window]).Position.X, 0.01f);
        }
    }
}
