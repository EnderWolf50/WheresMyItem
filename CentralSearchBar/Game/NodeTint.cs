using CentralSearchBar.Core;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace CentralSearchBar.Game;

/// <summary>The only writer of node colours. The ledger's pointers are keys: only nodes just read from a live addon are touched.</summary>
internal sealed unsafe class NodeTint
{
    private readonly TintLedger ledger = new();

    public bool IsEmpty => ledger.IsEmpty;

    /// <summary>Gives the node a colour, or its own colour back when there is none.</summary>
    public void Set(AtkResNode* node, Rgb? tint)
    {
        var current = new Rgb(node->MultiplyRed, node->MultiplyGreen, node->MultiplyBlue);
        var colour = ledger.Resolve((nint)node, current, tint);
        if (colour == current) return;

        node->MultiplyRed = colour.R;
        node->MultiplyGreen = colour.G;
        node->MultiplyBlue = colour.B;
    }

    public void Forget() => ledger.Clear();
}
