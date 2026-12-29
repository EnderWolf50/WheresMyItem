using System.Collections.Generic;

namespace CentralSearchBar.Core;

public readonly record struct Rgb(byte R, byte G, byte B)
{
    public static Rgb Grey(byte value) => new(value, value, value);
}

/// <summary>
/// Remembers the colour each tinted node had before we touched it. A node whose colour is no longer the one we wrote
/// was repainted by someone else (the game, another plugin), so the colour it shows now is its new original.
/// </summary>
public sealed class TintLedger
{
    private readonly Dictionary<nint, (Rgb Original, Rgb Written)> tints = [];

    public bool IsEmpty => tints.Count == 0;

    /// <summary>The colour the node must have now: the tint, or without one its original colour.</summary>
    public Rgb Resolve(nint node, Rgb current, Rgb? tint)
    {
        var original = tints.TryGetValue(node, out var known) && known.Written == current ? known.Original : current;
        if (tint is not { } written)
        {
            tints.Remove(node);
            return original;
        }

        tints[node] = (original, written);
        return written;
    }

    public void Clear() => tints.Clear();
}
