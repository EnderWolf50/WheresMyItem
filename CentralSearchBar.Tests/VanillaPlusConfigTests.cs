using CentralSearchBar.Core;
using Xunit;

namespace CentralSearchBar.Tests;

public class VanillaPlusConfigTests
{
    [Theory]
    [InlineData("InventorySearchBar")]
    [InlineData("ArmourySearchBar")]
    [InlineData("RetainerSearchBar")]
    [InlineData("SaddlebagSearchBar")]
    public void FindsAnEnabledSearchBar(string modification) =>
        Assert.True(VanillaPlusConfig.EnablesSearchBar($$"""{"Version":1,"EnabledModifications":["ClockModule","{{modification}}"]}"""));

    [Theory]
    [InlineData("""{"Version":1,"EnabledModifications":["ClockModule"]}""")]
    [InlineData("""{"Version":1,"EnabledModifications":[]}""")]
    [InlineData("""{"Version":1}""")]
    [InlineData("""{"EnabledModifications":"InventorySearchBar"}""")]
    [InlineData("""{"EnabledModifications":[1,null]}""")]
    [InlineData("""["InventorySearchBar"]""")]
    [InlineData("{\"EnabledModifications\":[\"InventorySearchBar\"")]
    [InlineData("")]
    public void OtherOrBrokenConfigsEnableNone(string json) => Assert.False(VanillaPlusConfig.EnablesSearchBar(json));
}
