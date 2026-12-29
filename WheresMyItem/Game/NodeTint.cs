using WheresMyItem.Core;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace WheresMyItem.Game;

/// <summary>The only writer of node colours. The ledger's pointers are keys: only nodes just read from a live addon are touched.</summary>
internal sealed unsafe class NodeTint
{
    private readonly TintLedger ledger = new(), opacities = new();

    public bool IsEmpty => ledger.IsEmpty && opacities.IsEmpty;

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

    /// <summary>Gives the node and all it holds an opacity, or its own back when there is none. Text with colours of its own ignores a tint.</summary>
    public void Fade(AtkResNode* node, byte? opacity)
    {
        var current = Rgb.Grey(node->Color.A);
        var shown = opacities.Resolve((nint)node, current, opacity is { } faded ? Rgb.Grey(faded) : null);
        if (shown != current) node->Color.A = shown.R;
    }

    public void Forget()
    {
        ledger.Clear();
        opacities.Clear();
    }
}
