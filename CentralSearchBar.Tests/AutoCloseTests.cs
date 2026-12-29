using CentralSearchBar.Core;
using Xunit;

namespace CentralSearchBar.Tests;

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
        Assert.Equal(closes, autoClose.Closes(leftDown: true, box, overSearch, windowShown));

    [Fact]
    public void APressThatStartedInsideStaysInsideWhereverItIsDragged()
    {
        autoClose.Closes(true, BoxState.Focused, overSearch: true, windowShown: false);

        Assert.False(autoClose.Closes(true, BoxState.Focused, overSearch: false, windowShown: false));
        Assert.False(autoClose.Closes(false, BoxState.Focused, overSearch: false, windowShown: false));
        Assert.True(autoClose.Closes(true, BoxState.Focused, overSearch: false, windowShown: false));
    }

    [Fact]
    public void AButtonHeldSinceBeforeTheSearchOpenedDoesNotCloseIt()
    {
        autoClose.Closes(true, BoxState.Hidden, false, false);

        Assert.False(autoClose.Closes(true, BoxState.Focused, false, false));
    }

    [Fact]
    public void ClosingTheLastSearchedWindowClosesTheSearchOnce()
    {
        autoClose.Closes(false, BoxState.Focused, overSearch: false, windowShown: true);

        Assert.True(autoClose.Closes(false, BoxState.Unfocused, overSearch: true, windowShown: false));
        Assert.False(autoClose.Closes(false, BoxState.Focused, overSearch: false, windowShown: false));
    }

    [Fact]
    public void AWindowClosedBeforeTheSearchOpenedDoesNotCloseIt()
    {
        autoClose.Closes(false, BoxState.Hidden, false, windowShown: true);
        autoClose.Closes(false, BoxState.Hidden, false, windowShown: false);

        Assert.False(autoClose.Closes(false, BoxState.Focused, false, windowShown: false));
    }
}
