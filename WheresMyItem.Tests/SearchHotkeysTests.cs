using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class SearchHotkeysTests
{
    private static readonly Hotkey Hotkey = new('F', Ctrl: true, Alt: false, Shift: false);

    private static readonly KeySample None = default, CtrlF = new(Key: true, Escape: false, Ctrl: true, Alt: false, Shift: false),
                                      FAlone = CtrlF with { Ctrl = false }, Escape = new(false, true, false, false, false);

    private readonly SearchHotkeys hotkeys = new();

    [Theory]
    [InlineData(BoxState.Hidden, SearchCommand.Focus)]
    [InlineData(BoxState.Unfocused, SearchCommand.Focus)]
    [InlineData(BoxState.Focused, SearchCommand.Close)]
    public void CtrlFActsOnTheBoxAndKeepsFFromTheGame(BoxState box, SearchCommand command) =>
        Assert.Equal(new(command, SwallowKey: true, SwallowEscape: false), hotkeys.Update(CtrlF, Hotkey, box, false));

    [Fact]
    public void AKeyLetGoWhileOnlyWatchedIsTheGamesAgain()
    {
        hotkeys.Update(CtrlF, Hotkey, BoxState.Hidden, false);
        hotkeys.Watch(None);

        Assert.Equal(default, hotkeys.Update(FAlone, Hotkey, BoxState.Hidden, false));
    }

    [Fact]
    public void HoldingCtrlFActsOnceAndSwallowsFUntilItIsReleased()
    {
        hotkeys.Update(CtrlF, Hotkey, BoxState.Hidden, false);

        Assert.Equal(new(SearchCommand.None, true, false), hotkeys.Update(CtrlF, Hotkey, BoxState.Focused, false));
        Assert.Equal(new(SearchCommand.None, true, false), hotkeys.Update(FAlone, Hotkey, BoxState.Focused, false));
        Assert.Equal(new(SearchCommand.None, false, false), hotkeys.Update(None, Hotkey, BoxState.Focused, false));
        Assert.Equal(new(SearchCommand.Close, true, false), hotkeys.Update(CtrlF, Hotkey, BoxState.Focused, false));
    }

    [Fact]
    public void OtherModifiersAndFAloneStayWithTheGame()
    {
        foreach (var keys in new[] { FAlone, CtrlF with { Alt = true }, CtrlF with { Shift = true } })
        {
            Assert.Equal(default, hotkeys.Update(keys, Hotkey, BoxState.Hidden, false));
            hotkeys.Update(None, Hotkey, BoxState.Hidden, false);
        }
    }

    [Fact]
    public void AddingCtrlToAnFAlreadyHeldDoesNothing()
    {
        hotkeys.Update(FAlone, Hotkey, BoxState.Hidden, false);

        Assert.Equal(default, hotkeys.Update(CtrlF, Hotkey, BoxState.Hidden, false));
    }

    [Theory]
    [InlineData(BoxState.Hidden)]
    [InlineData(BoxState.Unfocused)]
    public void TypingElsewhereKeepsEveryKeyWhereItIsTyped(BoxState box)
    {
        Assert.Equal(default, hotkeys.Update(CtrlF, Hotkey, box, typingElsewhere: true));
        hotkeys.Update(None, Hotkey, box, true);
        Assert.Equal(default, hotkeys.Update(Escape, Hotkey, box, typingElsewhere: true));
    }

    [Fact]
    public void TheFocusedBoxOwnsTheKeyboardEvenIfTheGameThinksChatIsOpen() =>
        Assert.Equal(SearchCommand.Close, hotkeys.Update(CtrlF, Hotkey, BoxState.Focused, typingElsewhere: true).Command);

    [Fact]
    public void EscapeClosesTheUnfocusedBoxOnceAndIsSwallowedUntilReleased()
    {
        Assert.Equal(new(SearchCommand.Close, false, true), hotkeys.Update(Escape, Hotkey, BoxState.Unfocused, false));
        Assert.Equal(new(SearchCommand.None, false, true), hotkeys.Update(Escape, Hotkey, BoxState.Hidden, false));
        Assert.Equal(default, hotkeys.Update(None, Hotkey, BoxState.Hidden, false));
    }

    [Fact]
    public void EscapeInTheFocusedBoxIsLeftToTheBoxButKeptFromTheGame()
    {
        Assert.Equal(new(SearchCommand.None, false, true), hotkeys.Update(Escape, Hotkey, BoxState.Focused, false));
        Assert.Equal(new(SearchCommand.None, false, true), hotkeys.Update(Escape, Hotkey, BoxState.Hidden, false));
    }

    [Fact]
    public void EscapeReachesTheGameWhileNoBoxIsDrawn() =>
        Assert.Equal(default, hotkeys.Update(Escape, Hotkey, BoxState.Hidden, false));

    [Fact]
    public void AHotkeyThatMayNotOpenTheSearchIsLeftToTheGame() =>
        Assert.Equal(default, hotkeys.Update(CtrlF, Hotkey, BoxState.Hidden, false, canOpen: false));

    [Theory]
    [InlineData(BoxState.Unfocused, SearchCommand.Focus)]
    [InlineData(BoxState.Focused, SearchCommand.Close)]
    public void AnOpenSearchKeepsItsHotkey(BoxState box, SearchCommand command) =>
        Assert.Equal(command, hotkeys.Update(CtrlF, Hotkey, box, false, canOpen: false).Command);

    [Fact]
    public void TheHotkeysOwnModifiersAreTheOnesThatCount()
    {
        Assert.Equal(default, hotkeys.Update(CtrlF, Core.Hotkey.Default, BoxState.Hidden, false));
        hotkeys.Update(None, Core.Hotkey.Default, BoxState.Hidden, false);

        Assert.Equal(SearchCommand.Focus,
                     hotkeys.Update(CtrlF with { Shift = true }, Core.Hotkey.Default, BoxState.Hidden, false).Command);
    }
}
