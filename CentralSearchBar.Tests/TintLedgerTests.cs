using CentralSearchBar.Core;
using Xunit;

namespace CentralSearchBar.Tests;

public class TintLedgerTests
{
    private const nint Node = 0x1000;
    private static readonly Rgb Dim = Rgb.Grey(20), Own = new(100, 90, 80);

    private readonly TintLedger ledger = new();

    [Fact]
    public void RestoresTheColourTheNodeHadBeforeTheFirstTint()
    {
        Assert.Equal(Dim, ledger.Resolve(Node, Own, Dim));
        Assert.Equal(Dim, ledger.Resolve(Node, Dim, Dim));

        Assert.Equal(Own, ledger.Resolve(Node, Dim, null));
        Assert.True(ledger.IsEmpty);
    }

    [Fact]
    public void ChangingTheTintKeepsTheOriginal()
    {
        ledger.Resolve(Node, Own, Dim);

        Assert.Equal(Rgb.Grey(250), ledger.Resolve(Node, Dim, Rgb.Grey(250)));
        Assert.Equal(Own, ledger.Resolve(Node, Rgb.Grey(250), null));
    }

    [Fact]
    public void AColourWrittenByOthersBecomesTheOriginal()
    {
        ledger.Resolve(Node, Own, Dim);

        Assert.Equal(Dim, ledger.Resolve(Node, Rgb.Grey(100), Dim));
        Assert.Equal(Rgb.Grey(100), ledger.Resolve(Node, Dim, null));
    }

    [Fact]
    public void AColourWrittenByOthersJustBeforeRestoringIsKept()
    {
        ledger.Resolve(Node, Own, Dim);

        Assert.Equal(Rgb.Grey(70), ledger.Resolve(Node, Rgb.Grey(70), null));
    }

    [Fact]
    public void AnUntintedNodeKeepsItsColour()
    {
        Assert.Equal(Own, ledger.Resolve(Node, Own, null));
        Assert.True(ledger.IsEmpty);
    }

    [Fact]
    public void ForgetsEveryNodeWhenCleared()
    {
        ledger.Resolve(Node, Own, Dim);

        ledger.Clear();

        Assert.True(ledger.IsEmpty);
        Assert.Equal(Dim, ledger.Resolve(Node, Dim, null));
    }
}
