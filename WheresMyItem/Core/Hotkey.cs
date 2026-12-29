namespace WheresMyItem.Core;

/// <param name="Key">The Windows virtual-key code.</param>
public readonly record struct Hotkey(int Key, bool Ctrl, bool Alt, bool Shift)
{
    private const int F1 = 0x70, F4 = 0x73, F12 = 0x7B;

    public static readonly Hotkey Default = new('F', Ctrl: true, Alt: false, Shift: true);

    /// <summary>
    /// Whether it can open the search without getting in the way of typing: no plain letters, none of the text field's own
    /// shortcuts, and not Alt+F4. A method, since a property would be written to the configuration.
    /// </summary>
    public bool IsUsable()
    {
        if (Key is >= F1 and <= F12) return !(Alt && Key == F4);
        if (!Ctrl && !Alt) return false;
        if (Key is >= 0x21 and <= 0x28 or 0x2D or 0x2E) return Alt; // paging, arrows, insert, delete
        if (!Alt && (char)Key is 'A' or 'C' or 'V' or 'X' or 'Y' or 'Z') return false;

        return Key is 0x20 // space
            or >= '0' and <= '9'
            or >= 'A' and <= 'Z'
            or >= 0x60 and <= 0x6F // number pad
            or >= 0xBA and <= 0xC0 or >= 0xDB and <= 0xDE; // punctuation
    }
}

/// <param name="Key">A key held besides the modifiers and Escape, or null.</param>
public readonly record struct HeldKeys(int? Key, bool Escape, bool Ctrl, bool Alt, bool Shift);

/// <summary>
/// Takes the next usable combination the player presses. It ends only when the keys are let go, so the press that chose
/// the hotkey does not also use it.
/// </summary>
public sealed class HotkeyCapture
{
    private bool isCancelled;

    public bool IsOn { get; private set; }

    /// <summary>The combination being held, taken once it is let go.</summary>
    public Hotkey? Chosen { get; private set; }

    public void Start()
    {
        IsOn = true;
        isCancelled = false;
        Chosen = null;
    }

    public void Cancel()
    {
        IsOn = false;
        Chosen = null;
    }

    /// <summary>The new hotkey, in the frame its keys are let go.</summary>
    public Hotkey? Update(HeldKeys keys)
    {
        if (!IsOn) return null;

        isCancelled |= keys.Escape;
        if (isCancelled)
        {
            Chosen = null;
            IsOn = keys.Escape;
            return null;
        }

        if (Chosen is null)
        {
            if (keys.Key is { } key && new Hotkey(key, keys.Ctrl, keys.Alt, keys.Shift) is var pressed && pressed.IsUsable())
                Chosen = pressed;
            return null;
        }

        if (keys.Key is not null) return null;

        IsOn = false;
        return Chosen;
    }
}
