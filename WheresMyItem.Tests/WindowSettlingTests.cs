using System;
using System.Linq;
using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class WindowSettlingTests
{
    private static readonly Frame Corner = new(new(0, 0), new(0, 0)), Moving = new(new(0, 0), new(300, 200)),
                                  Place = new(new(500, 300), new(300, 200));

    private readonly WindowSettling settling = new();

    private Frame? At(double milliseconds, Frame frame, bool isLoaded = true)
    {
        var settled = settling.Update([new("SelectString", frame, isLoaded)], TimeSpan.FromMilliseconds(milliseconds));
        return settled.Length == 0 ? null : settled.Single().Frame;
    }

    [Fact]
    public void AnOpeningWindowIsHeldBackUntilItStaysInOnePlace()
    {
        Assert.Null(At(0, Corner, isLoaded: false));
        Assert.True(settling.HasOpened);
        Assert.Null(At(100, Corner));
        Assert.Null(At(110, Moving));
        Assert.Null(At(120, Place));
        Assert.True(settling.IsAnyOpening);
        Assert.False(settling.HasOpened);

        Assert.Null(At(160, Place));
        Assert.Equal(Place, At(170, Place));
        Assert.False(settling.IsAnyOpening);
    }

    [Fact]
    public void ItIsAnnouncedOnceEachTimeItOpens()
    {
        At(0, Place);
        Assert.Empty(settling.JustSettled);
        At(60, Place);
        Assert.Equal(["SelectString"], settling.JustSettled);
        At(70, Moving);
        Assert.Empty(settling.JustSettled);

        settling.Update([], TimeSpan.FromMilliseconds(80));
        At(90, Place);
        At(150, Place);
        Assert.Equal(["SelectString"], settling.JustSettled);
    }

    [Fact]
    public void AfterThatItIsFollowedAtOnce()
    {
        At(0, Place);
        At(60, Place);

        Assert.Equal(Moving, At(70, Moving));
    }

    [Fact]
    public void ItStartsOverWhenItOpensAgain()
    {
        At(0, Place);
        At(60, Place);
        settling.Update([], TimeSpan.FromMilliseconds(70));

        Assert.False(settling.IsAnyOpening);
        Assert.Null(At(80, Place));
    }
}
