using CentralSearchBar.Core;
using Xunit;

namespace CentralSearchBar.Tests;

public class ItemNameIndexTests
{
    private static readonly ItemNameIndex Index = new(
    [
        (2, "火之碎晶"),
        (8, "火之水晶"),
        (5187, "紅寶石"),
        (4551, "Hi-Potion"),
        (9999, ""),
    ]);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("　")]
    public void BlankTextIsNoSearch(string text) => Assert.Null(Index.Find(text));

    [Fact]
    public void OneCharacterMatchesAnywhereInTheName()
    {
        var matches = Index.Find("晶")!;

        Assert.True(matches.Contains(2));
        Assert.True(matches.Contains(8));
        Assert.False(matches.Contains(5187));
    }

    [Fact]
    public void IgnoresCaseAndSurroundingSpaces()
    {
        var matches = Index.Find("  hi-POT ")!;

        Assert.True(matches.Contains(4551));
        Assert.Equal("Hi-Potion", matches.NameOf(4551));
        Assert.Equal("hi-POT", matches.Text);
    }

    [Fact]
    public void TextNothingMatchesIsStillASearch()
    {
        var matches = Index.Find("沒有這個道具");

        Assert.NotNull(matches);
        Assert.False(matches.Contains(2));
        Assert.False(matches.Contains(9999));
    }
}
