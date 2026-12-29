using CentralSearchBar.Core;
using Xunit;

namespace CentralSearchBar.Tests;

public class OutsideClickTests
{
    private readonly OutsideClick click = new();

    [Theory]
    [InlineData(BoxState.Focused, false, false, true)]
    [InlineData(BoxState.Unfocused, false, false, true)]
    [InlineData(BoxState.Hidden, false, false, false)]
    [InlineData(BoxState.Focused, true, false, false)] // on the box or the list
    [InlineData(BoxState.Focused, false, true, false)] // a window with marked items is open
    public void ALeftPressElsewhereClosesOnlyWhenNoWindowIsBeingSearched(
        BoxState box, bool overSearch, bool windowShown, bool closes) =>
        Assert.Equal(closes, click.Closes(leftDown: true, box, overSearch, windowShown));

    [Fact]
    public void APressThatStartedInsideStaysInsideWhereverItIsDragged()
    {
        click.Closes(true, BoxState.Focused, overSearch: true, windowShown: false);

        Assert.False(click.Closes(true, BoxState.Focused, overSearch: false, windowShown: false));
        Assert.False(click.Closes(false, BoxState.Focused, overSearch: false, windowShown: false));
        Assert.True(click.Closes(true, BoxState.Focused, overSearch: false, windowShown: false));
    }

    [Fact]
    public void AButtonHeldSinceBeforeTheSearchOpenedDoesNotCloseIt()
    {
        click.Closes(true, BoxState.Hidden, false, false);

        Assert.False(click.Closes(true, BoxState.Focused, false, false));
    }
}
