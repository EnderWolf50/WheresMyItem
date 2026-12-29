using System.Numerics;
using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class ShownWindowsTests
{
    private static readonly (string, Frame) Bag = ("Inventory", new(new(100, 0), new(50, 50))),
                                            Armoury = ("ArmouryBoard", new(new(0, 0), new(50, 50)));

    private readonly ShownWindows windows = new();

    private void ShowBoth()
    {
        windows.Update([Armoury], null);
        windows.Update([Bag, Armoury], null);
    }

    [Fact]
    public void NothingShown()
    {
        Assert.False(windows.Any);
        Assert.Null(windows.Current);
    }

    [Fact]
    public void AWindowThatOpensIsTheCurrentOneUntilItCloses()
    {
        ShowBoth();
        Assert.True(windows.HasOpened);
        Assert.Equal(Bag.Item2, windows.Current);

        windows.Update([Bag, Armoury], null);
        Assert.False(windows.HasOpened);
        Assert.Equal(Bag.Item2, windows.Current);

        windows.Update([Armoury], null);
        Assert.Equal(Armoury.Item2, windows.Current);
    }

    [Fact]
    public void AHeldWindowKeepsItsPlaceUntilTheNextOneOpens()
    {
        windows.Update([Armoury], null, hold: true);
        windows.Update([], null, hold: true);
        windows.Update([], null, hold: true);
        Assert.False(windows.Any);
        Assert.Equal(Armoury.Item2, windows.Current);

        windows.Update([Bag], null, hold: true);
        Assert.Equal(Bag.Item2, windows.Current);

        windows.Update([], null, hold: true);
        windows.Update([], null);
        Assert.Null(windows.Current);
    }

    [Fact]
    public void TheWindowThatGetsTheFocusIsTheCurrentOne()
    {
        ShowBoth();
        windows.Update([Bag, Armoury], "ArmouryBoard");
        Assert.Equal(Armoury.Item2, windows.Current);

        windows.Update([Bag, Armoury], null);
        Assert.Equal(Armoury.Item2, windows.Current);
    }

    [Fact]
    public void AFocusThatStaysDoesNotHoldBackAnotherWindow()
    {
        windows.Update([Armoury], "ArmouryBoard");
        windows.Update([Bag, Armoury], "ArmouryBoard");
        Assert.Equal(Bag.Item2, windows.Current);

        windows.Point(true, new(10, 10));
        windows.Update([Bag, Armoury], "ArmouryBoard");
        Assert.Equal(Armoury.Item2, windows.Current);
    }

    [Fact]
    public void OnlyThePressItselfCounts()
    {
        ShowBoth();
        windows.Point(true, new(300, 300));
        windows.Point(true, new(10, 10));
        Assert.Equal(Bag.Item2, windows.Current);

        windows.Point(false, new(10, 10));
        windows.Point(true, null);
        Assert.Equal(Bag.Item2, windows.Current);
    }

    [Fact]
    public void AClickWhereWindowsOverlapIsLeftToTheGame()
    {
        var over = ("ArmouryBoard", Bag.Item2);
        windows.Update([over], null);
        windows.Update([("Inventory", Bag.Item2 with { Size = new Vector2(60, 60) }), over], null);

        windows.Point(true, new(110, 10));

        Assert.Equal(new Vector2(60, 60), windows.Current!.Value.Size);
    }
}
