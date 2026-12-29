using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class InputReleaseTests
{
    private readonly InputRelease release = new();

    [Fact]
    public void AWindowThatOpensTakesTheKeyboardBack()
    {
        Assert.False(release.Releases(false, false, windowOpened: false));
        Assert.True(release.Releases(false, true, windowOpened: true));
    }

    [Fact]
    public void SoDoesAClickElsewhereOnce()
    {
        Assert.True(release.Releases(true, false, false));
        Assert.False(release.Releases(true, false, false));
        release.Releases(false, false, false);
        Assert.True(release.Releases(true, false, false));
    }

    [Fact]
    public void AClickOnTheSearchDoesNotEvenIfItIsDraggedOut()
    {
        Assert.False(release.Releases(true, true, false));
        Assert.False(release.Releases(true, false, false));
    }
}
