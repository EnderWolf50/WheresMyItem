using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class HotkeyTests
{
    private readonly HotkeyCapture capture = new();

    [Theory]
    [InlineData('F', true, false, true, true)]
    [InlineData('F', true, false, false, true)]
    [InlineData('F', false, true, false, true)]
    [InlineData('F', false, false, false, false)] // would fire while typing
    [InlineData('F', false, false, true, false)]
    [InlineData('V', true, false, false, false)] // paste
    [InlineData('Z', true, false, true, false)] // redo
    [InlineData('V', true, true, false, true)]
    [InlineData(0x71, false, false, false, true)] // F2
    [InlineData(0x73, false, true, false, false)] // Alt+F4
    [InlineData(0x73, false, false, false, true)]
    [InlineData(0x0D, true, false, false, false)] // Enter
    [InlineData(0x7B, false, false, false, true)] // F12
    [InlineData(0x7C, false, false, false, false)] // F13
    [InlineData(0x25, true, false, false, false)] // Ctrl+Left moves by a word
    [InlineData(0x2E, true, false, true, false)] // Ctrl+Shift+Delete
    [InlineData(0x25, false, true, false, true)]
    [InlineData(0x20, true, false, false, true)]
    [InlineData(0, false, false, false, false)]
    public void OnlyCombinationsThatDoNotGetInTheWayAreUsable(int key, bool ctrl, bool alt, bool shift, bool usable) =>
        Assert.Equal(usable, new Hotkey(key, ctrl, alt, shift).IsUsable());

    [Fact]
    public void TheDefaultIsCtrlShiftFAndUsable()
    {
        Assert.Equal(new Hotkey('F', true, false, true), Hotkey.Default);
        Assert.True(Hotkey.Default.IsUsable());
    }

    [Fact]
    public void ACombinationIsTakenOnceItsKeyIsLetGo()
    {
        capture.Start();
        Assert.Null(capture.Update(new(null, false, true, false, false)));
        Assert.Null(capture.Update(new('G', false, true, false, false)));
        Assert.Equal(new Hotkey('G', true, false, false), capture.Chosen);
        Assert.True(capture.IsOn);

        Assert.Equal(new Hotkey('G', true, false, false), capture.Update(new(null, false, true, false, false)));
        Assert.False(capture.IsOn);
    }

    [Fact]
    public void AnUnusableCombinationIsPassedOver()
    {
        capture.Start();
        Assert.Null(capture.Update(new('G', false, false, false, false)));
        Assert.Null(capture.Update(default));

        Assert.True(capture.IsOn);
    }

    [Fact]
    public void EscapeCancelsAndEndsOnceItIsLetGo()
    {
        capture.Start();
        capture.Update(new('G', false, true, false, false));
        Assert.Null(capture.Update(new('G', true, true, false, false)));
        Assert.True(capture.IsOn);

        Assert.Null(capture.Update(new('G', false, true, false, false)));
        Assert.False(capture.IsOn);
    }

    [Fact]
    public void CancellingForgetsTheHeldCombination()
    {
        capture.Start();
        capture.Update(new('G', false, true, false, false));
        capture.Cancel();

        Assert.Null(capture.Chosen);
        Assert.False(capture.IsOn);
    }

    [Fact]
    public void NothingIsTakenUnlessStarted() => Assert.Null(capture.Update(new('G', false, true, false, false)));
}
