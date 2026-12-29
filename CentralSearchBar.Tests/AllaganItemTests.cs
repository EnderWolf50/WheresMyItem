using CentralSearchBar.Core;
using Xunit;

namespace CentralSearchBar.Tests;

public class AllaganItemTests
{
    private const ulong Retainer = 33776997236408320;

    private static ulong[] Numbers(ulong itemId, ulong quantity, ulong sortedContainer, ulong owner, int length = 25)
    {
        var numbers = new ulong[length];
        numbers[0] = 3; // The container the item really sits in, which is not where the client shows it.
        numbers[2] = itemId;
        numbers[3] = quantity;
        if (length > 20) numbers[20] = sortedContainer;
        if (length > 23) numbers[23] = owner;
        return numbers;
    }

    [Fact]
    public void ReadsItemQuantityAndDisplayedPage() =>
        Assert.Equal(new StoredItem(5187, 12, new(StorageKind.Bag, 2)),
                     AllaganItem.TryParse(Numbers(5187, 12, 1, owner: 18014398509481984)));

    [Fact]
    public void KeepsTheRetainerThatOwnsTheItem() =>
        Assert.Equal(new StoredItem(5187, 99, new(StorageKind.RetainerMarket, null, Retainer)),
                     AllaganItem.TryParse(Numbers(5187, 99, 12002, Retainer)));

    [Fact]
    public void AcceptsTheGearSetIdsAppendedToTheEnd() =>
        Assert.NotNull(AllaganItem.TryParse(Numbers(5187, 1, 3500, 0, length: 28)));

    [Fact]
    public void AcceptsTheShortestArrayThatCarriesAnOwner() =>
        Assert.NotNull(AllaganItem.TryParse(Numbers(5187, 1, 0, 0, length: 24)));

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(23)]
    public void RejectsAShortArray(int length) =>
        Assert.Null(AllaganItem.TryParse(length < 4 ? new ulong[length] : Numbers(5187, 1, 0, 0, length)));

    [Theory]
    [InlineData(0UL, 1UL, 0UL)] // empty slot
    [InlineData(5187UL, 0UL, 0UL)] // no quantity
    [InlineData(5187UL, 1UL, 2004UL)] // a container that is not searched
    [InlineData(5187UL, 1UL, 0x1_0000_0000UL)] // truncates to container 0
    [InlineData(0x1_0000_1443UL, 1UL, 0UL)]
    public void RejectsWhatIsNotASearchedItem(ulong itemId, ulong quantity, ulong container) =>
        Assert.Null(AllaganItem.TryParse(Numbers(itemId, quantity, container, 0)));
}
