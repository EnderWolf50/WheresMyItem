namespace WheresMyItem.Core;

/// <summary>
/// Tells when the box has to give the keyboard back to the game: when a window opens, and on a click elsewhere, which
/// ImGui never hears of when it lands on the game.
/// </summary>
public sealed class InputRelease
{
    private bool wasDown;

    /// <param name="buttonDown">The left or the right mouse button is held.</param>
    /// <param name="overSearch">The pointer is over the box or the list.</param>
    public bool Releases(bool buttonDown, bool overSearch, bool windowOpened)
    {
        var pressed = buttonDown && !wasDown;
        wasDown = buttonDown;
        return windowOpened || (pressed && !overSearch);
    }
}
