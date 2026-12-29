using System;
using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class BellVisitTests
{
    private readonly BellVisit visit = new();

    private bool At(double seconds, bool usingBell = false, bool busy = false)
    {
        visit.Update(usingBell, busy, TimeSpan.FromSeconds(seconds));
        return visit.IsOn;
    }

    [Fact]
    public void ATalkAndAPauseBelongToTheVisit()
    {
        Assert.True(At(10, usingBell: true));
        Assert.True(At(10.5, busy: true));
        Assert.True(At(30, busy: true));
        Assert.True(At(30.9));
        Assert.True(At(31.5, usingBell: true));
    }

    [Fact]
    public void ItEndsAMomentAfterLeaving()
    {
        At(10, usingBell: true);

        Assert.True(At(10.9));
        Assert.False(At(11));
        Assert.False(At(11.1, busy: true));
    }

    [Fact]
    public void AnotherTalkIsNoVisit() => Assert.False(At(10, busy: true));
}
