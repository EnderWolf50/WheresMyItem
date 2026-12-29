using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class AutoCloseTests
{
    private readonly AutoClose autoClose = new();

    [Theory]
    [InlineData(BoxState.Focused, false, false, true)]
    [InlineData(BoxState.Unfocused, false, false, true)]
    [InlineData(BoxState.Hidden, false, false, false)]
    [InlineData(BoxState.Focused, true, false, false)] // on the box or the list
    [InlineData(BoxState.Focused, false, true, false)] // a window with marked items is open
    public void ALeftPressElsewhereClosesOnlyWhenNoWindowIsBeingSearched(
        BoxState box, bool overSearch, bool windowShown, bool closes) =>
        Assert.Equal(closes, autoClose.Closes(leftDown: true, searching: true, box, overSearch, windowShown));

    [Fact]
    public void APressThatStartedInsideStaysInsideWhereverItIsDragged()
    {
        autoClose.Closes(true, true, BoxState.Focused, overSearch: true, windowShown: false);

        Assert.False(autoClose.Closes(true, true, BoxState.Focused, overSearch: false, windowShown: false));
        Assert.False(autoClose.Closes(false, true, BoxState.Focused, overSearch: false, windowShown: false));
        Assert.True(autoClose.Closes(true, true, BoxState.Focused, overSearch: false, windowShown: false));
    }

    [Fact]
    public void AButtonHeldSinceBeforeTheSearchOpenedDoesNotCloseIt()
    {
        autoClose.Closes(true, false, BoxState.Hidden, false, false);

        Assert.False(autoClose.Closes(true, true, BoxState.Focused, false, false));
    }

    [Fact]
    public void ClosingTheLastSearchedWindowClosesTheSearchOnce()
    {
        autoClose.Closes(false, true, BoxState.Focused, overSearch: false, windowShown: true);

        Assert.True(autoClose.Closes(false, true, BoxState.Unfocused, overSearch: true, windowShown: false));
        Assert.False(autoClose.Closes(false, true, BoxState.Focused, overSearch: false, windowShown: false));
    }

    [Fact]
    public void AWindowClosedBeforeTheSearchOpenedDoesNotCloseIt()
    {
        autoClose.Closes(false, false, BoxState.Hidden, false, windowShown: true);
        autoClose.Closes(false, false, BoxState.Hidden, false, windowShown: false);

        Assert.False(autoClose.Closes(false, true, BoxState.Focused, false, windowShown: false));
    }

    [Fact]
    public void TheLastWindowMayCloseWhileTheInterfaceIsNotDrawn()
    {
        autoClose.Closes(false, true, BoxState.Unfocused, false, windowShown: true);

        Assert.True(autoClose.Closes(false, true, BoxState.Hidden, false, windowShown: false));
        Assert.False(autoClose.Closes(true, true, BoxState.Hidden, false, windowShown: false));
    }

    [Fact]
    public void ASearchOpenedAsTheLastWindowClosesStaysOpen()
    {
        autoClose.Closes(false, false, BoxState.Hidden, false, windowShown: true);

        Assert.False(autoClose.Closes(false, true, BoxState.Hidden, false, windowShown: false));
        Assert.False(autoClose.Closes(false, true, BoxState.Focused, false, windowShown: false));
    }
}
