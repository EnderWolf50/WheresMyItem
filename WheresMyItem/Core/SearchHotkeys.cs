namespace WheresMyItem.Core;

/// <summary>The search box as it was last drawn.</summary>
public enum BoxState
{
    /// <summary>Closed, or open while the interface is not drawn (cutscenes, hidden UI).</summary>
    Hidden,
    Unfocused,
    Focused,
}

public enum SearchCommand
{
    None,

    /// <summary>Open the search if it is closed, and put the cursor in the box.</summary>
    Focus,
    Close,
}

/// <param name="Key">The hotkey's own key, without its modifiers.</param>
public readonly record struct KeySample(bool Key, bool Escape, bool Ctrl, bool Alt, bool Shift, bool LeftButton = false, bool RightButton = false);

/// <param name="SwallowKey">Keep the hotkey's key from the game this frame.</param>
/// <param name="SwallowEscape">Keep Escape from the game this frame.</param>
public readonly record struct HotkeyDecision(SearchCommand Command, bool SwallowKey, bool SwallowEscape);

/// <summary>Turns the keys held each frame into commands, one per press.</summary>
public sealed class SearchHotkeys
{
    private KeySample previous;
    private bool ownsKey;
    private bool ownsEscape;

    /// <summary>Notes the keys without acting on them, so that a key let go meanwhile is not still taken as ours.</summary>
    public void Watch(KeySample keys)
    {
        previous = keys;
        ownsKey &= keys.Key;
        ownsEscape &= keys.Escape;
    }

    /// <param name="canOpen">Whether the hotkey may open a closed search. If not, the game gets the key.</param>
    /// <param name="typingElsewhere">The game's text input or another plugin's text field has the keyboard.</param>
    public HotkeyDecision Update(KeySample keys, Hotkey hotkey, BoxState box, bool typingElsewhere, bool canOpen = true)
    {
        var keyPressed = keys.Key && !previous.Key;
        var escapePressed = keys.Escape && !previous.Escape;

        // A key we acted on stays ours until it is let go, or the game would take the rest of the press as its own.
        Watch(keys);

        var command = SearchCommand.None;
        if (box == BoxState.Focused || !typingElsewhere)
        {
            if (keyPressed && (canOpen || box != BoxState.Hidden)
                && (keys.Ctrl, keys.Alt, keys.Shift) == (hotkey.Ctrl, hotkey.Alt, hotkey.Shift))
            {
                command = box == BoxState.Focused ? SearchCommand.Close : SearchCommand.Focus;
                ownsKey = true;
            }
            else if (escapePressed && box != BoxState.Hidden)
            {
                // The focused box closes on Escape itself: only it can tell an Escape that cancels an IME composition.
                if (box == BoxState.Unfocused) command = SearchCommand.Close;
                ownsEscape = true;
            }
        }

        return new(command, ownsKey, ownsEscape);
    }
}
