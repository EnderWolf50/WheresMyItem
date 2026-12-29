namespace CentralSearchBar.Core;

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

public readonly record struct KeySample(bool F, bool Escape, bool Ctrl, bool Alt, bool Shift, bool LeftButton = false);

/// <param name="SwallowF">Keep F from the game this frame.</param>
/// <param name="SwallowEscape">Keep Escape from the game this frame.</param>
public readonly record struct HotkeyDecision(SearchCommand Command, bool SwallowF, bool SwallowEscape);

/// <summary>Turns the keys held each frame into commands, one per press.</summary>
public sealed class SearchHotkeys
{
    private KeySample previous;
    private bool ownsF;
    private bool ownsEscape;

    /// <param name="typingElsewhere">The game's text input or another plugin's text field has the keyboard.</param>
    public HotkeyDecision Update(KeySample keys, BoxState box, bool typingElsewhere)
    {
        var fPressed = keys.F && !previous.F;
        var escapePressed = keys.Escape && !previous.Escape;
        previous = keys;

        // A key we acted on stays ours until it is let go, or the game would take the rest of the press as its own.
        ownsF &= keys.F;
        ownsEscape &= keys.Escape;

        var command = SearchCommand.None;
        if (box == BoxState.Focused || !typingElsewhere)
        {
            if (fPressed && keys is { Ctrl: true, Alt: false, Shift: false })
            {
                command = box == BoxState.Focused ? SearchCommand.Close : SearchCommand.Focus;
                ownsF = true;
            }
            else if (escapePressed && box != BoxState.Hidden)
            {
                // The focused box closes on Escape itself: only it can tell an Escape that cancels an IME composition.
                if (box == BoxState.Unfocused) command = SearchCommand.Close;
                ownsEscape = true;
            }
        }

        return new(command, ownsF, ownsEscape);
    }
}
