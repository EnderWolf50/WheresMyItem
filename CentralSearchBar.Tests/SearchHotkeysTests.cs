using CentralSearchBar.Core;
using Xunit;

namespace CentralSearchBar.Tests;

public class SearchHotkeysTests
{
    private static readonly KeySample None = default, CtrlF = new(F: true, Escape: false, Ctrl: true, Alt: false, Shift: false),
                                      FAlone = CtrlF with { Ctrl = false }, Escape = new(false, true, false, false, false);

    private readonly SearchHotkeys hotkeys = new();

    [Theory]
    [InlineData(BoxState.Hidden, SearchCommand.Focus)]
    [InlineData(BoxState.Unfocused, SearchCommand.Focus)]
    [InlineData(BoxState.Focused, SearchCommand.Close)]
    public void CtrlFActsOnTheBoxAndKeepsFFromTheGame(BoxState box, SearchCommand command) =>
        Assert.Equal(new(command, SwallowF: true, SwallowEscape: false), hotkeys.Update(CtrlF, box, false));

    [Fact]
    public void HoldingCtrlFActsOnceAndSwallowsFUntilItIsReleased()
    {
        hotkeys.Update(CtrlF, BoxState.Hidden, false);

        Assert.Equal(new(SearchCommand.None, true, false), hotkeys.Update(CtrlF, BoxState.Focused, false));
        Assert.Equal(new(SearchCommand.None, true, false), hotkeys.Update(FAlone, BoxState.Focused, false));
        Assert.Equal(new(SearchCommand.None, false, false), hotkeys.Update(None, BoxState.Focused, false));
        Assert.Equal(new(SearchCommand.Close, true, false), hotkeys.Update(CtrlF, BoxState.Focused, false));
    }

    [Fact]
    public void OtherModifiersAndFAloneStayWithTheGame()
    {
        foreach (var keys in new[] { FAlone, CtrlF with { Alt = true }, CtrlF with { Shift = true } })
        {
            Assert.Equal(default, hotkeys.Update(keys, BoxState.Hidden, false));
            hotkeys.Update(None, BoxState.Hidden, false);
        }
    }

    [Fact]
    public void AddingCtrlToAnFAlreadyHeldDoesNothing()
    {
        hotkeys.Update(FAlone, BoxState.Hidden, false);

        Assert.Equal(default, hotkeys.Update(CtrlF, BoxState.Hidden, false));
    }

    [Theory]
    [InlineData(BoxState.Hidden)]
    [InlineData(BoxState.Unfocused)]
    public void TypingElsewhereKeepsEveryKeyWhereItIsTyped(BoxState box)
    {
        Assert.Equal(default, hotkeys.Update(CtrlF, box, typingElsewhere: true));
        hotkeys.Update(None, box, true);
        Assert.Equal(default, hotkeys.Update(Escape, box, typingElsewhere: true));
    }

    [Fact]
    public void TheFocusedBoxOwnsTheKeyboardEvenIfTheGameThinksChatIsOpen() =>
        Assert.Equal(SearchCommand.Close, hotkeys.Update(CtrlF, BoxState.Focused, typingElsewhere: true).Command);

    [Fact]
    public void EscapeClosesTheUnfocusedBoxOnceAndIsSwallowedUntilReleased()
    {
        Assert.Equal(new(SearchCommand.Close, false, true), hotkeys.Update(Escape, BoxState.Unfocused, false));
        Assert.Equal(new(SearchCommand.None, false, true), hotkeys.Update(Escape, BoxState.Hidden, false));
        Assert.Equal(default, hotkeys.Update(None, BoxState.Hidden, false));
    }

    [Fact]
    public void EscapeInTheFocusedBoxIsLeftToTheBoxButKeptFromTheGame()
    {
        Assert.Equal(new(SearchCommand.None, false, true), hotkeys.Update(Escape, BoxState.Focused, false));
        Assert.Equal(new(SearchCommand.None, false, true), hotkeys.Update(Escape, BoxState.Hidden, false));
    }

    [Fact]
    public void EscapeReachesTheGameWhileNoBoxIsDrawn() =>
        Assert.Equal(default, hotkeys.Update(Escape, BoxState.Hidden, false));
}
