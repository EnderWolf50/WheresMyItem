using System.Linq;
using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class SearchTagTests
{
    private static readonly string[] Paladin = ["騎士", "PLD"], Dragoon = ["龍騎士", "DRG"];

    private static readonly ItemIndex Index = new(
    [
        new(1, "黑馬冠軍之劍", "單手劍", 100, Paladin),
        new(2, "黑馬冠軍長槍", "長槍", 100, Dragoon),
        new(3, "鐵長槍", "長槍", 20, Dragoon),
        new(4, "恢復藥", "藥品", 1),
        new(5, "九宮幻卡：渡渡鳥", "九宮幻卡", 1),
    ], id => id == 4 ? "恢復體力" : "");

    private static string Found(string text) =>
        Index.Find(text) is { } matches ? string.Concat(Enumerable.Range(1, 5).Where(id => matches.Contains((uint)id))) : "none";

    [Theory]
    [InlineData("type:長槍", "23")]
    [InlineData("t:長槍", "23")]
    [InlineData("T：長槍", "23")]
    [InlineData("name:長槍", "23")]
    [InlineData("n:劍", "1")]
    [InlineData("job:drg", "23")]
    [InlineData("j:PLD", "1")]
    [InlineData("job:騎士", "1")] // not also 龍騎士
    [InlineData("job:騎", "123")]
    [InlineData("job:沒有", "")]
    [InlineData("level:=100", "12")]
    [InlineData("l:>=20", "123")]
    [InlineData("l:>20", "12")]
    [InlineData("l:<20", "45")]
    [InlineData("l:<=20", "345")]
    [InlineData("l:20", "345")]
    [InlineData("l：＞＝１００", "12")]
    [InlineData("l:abc", "")]
    [InlineData("l:=>20", "")]
    [InlineData("$體力", "4")]
    [InlineData("＄體力", "4")]
    [InlineData("$長槍", "23")]
    [InlineData("體力", "")]
    public void ATagSearchesItsOwnField(string text, string found) => Assert.Equal(found, Found(text));

    [Theory]
    [InlineData("黑馬 t:長槍", "2")]
    [InlineData("t:長槍　l:<50", "3")]
    [InlineData("黑馬 長槍", "2")]
    [InlineData("job:drg job:pld", "")]
    public void EveryTermHasToFit(string text, string found) => Assert.Equal(found, Found(text));

    [Theory]
    [InlineData("九宮幻卡：渡", "5")]
    [InlineData("：渡", "5")]
    [InlineData("foo:bar", "")]
    public void AColonWithoutATagBelongsToTheName(string text, string found) => Assert.Equal(found, Found(text));

    [Theory]
    [InlineData("type:")]
    [InlineData("l:>")]
    [InlineData("l:＞＝")]
    [InlineData("$")]
    public void ATagWithoutAValueDoesNothingYet(string text)
    {
        Assert.Null(Index.Find(text));
        Assert.Equal("12", Found("黑馬 " + text));
    }

    [Fact]
    public void TheTextIsWhatNamesTheItem()
    {
        Assert.Equal("黑馬 冠軍", Index.Find("黑馬 t:長槍 n:冠軍")!.Text);
        Assert.Equal("", Index.Find("t:長槍")!.Text);
    }
}
