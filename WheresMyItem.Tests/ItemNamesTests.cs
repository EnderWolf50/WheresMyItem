using WheresMyItem.Core;
using Xunit;

namespace WheresMyItem.Tests;

public class ItemNamesTests
{
    private readonly ItemNames names = new(
    [
        new(1, "恢復藥"), new(2, "高級恢復藥"), new(3, "陳舊的地圖G8"), new(4, "陳舊的地圖G10"), new(5, "同名道具"), new(6, "同名道具"),
    ]);

    [Theory]
    [InlineData("恢復藥")]
    [InlineData(" 恢復藥\uE03C")]
    [InlineData("恢復\r藥")]
    public void AWholeNameIsThatItemAlone(string text) => Assert.Equal([1u], names.Find(text));

    [Theory]
    [InlineData("陳舊的地圖…")]
    [InlineData("陳舊的地圖...")]
    public void ANameCutOffIsEveryItemItCanBe(string text) => Assert.Equal([3u, 4u], names.Find(text));

    [Fact]
    public void ItemsOfOneNameAreAllFound() => Assert.Equal([5u, 6u], names.Find("同名道具"));

    [Theory]
    [InlineData("")]
    [InlineData("…")]
    [InlineData("武器")]
    [InlineData("1,200")]
    [InlineData("恢復")]
    [InlineData("沒有這個…")]
    public void OtherTextIsNoItem(string text) => Assert.Empty(names.Find(text));

    [Fact]
    public void ARowIsTheFirstNameInIt()
    {
        Assert.Equal([2u], names.FindIn(["99", "高級恢復藥", "恢復藥"]));
        Assert.Empty(names.FindIn(["武器", ""]));
    }
}
