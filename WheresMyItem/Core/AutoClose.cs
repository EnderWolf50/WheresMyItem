namespace WheresMyItem.Core;

/// <summary>
/// Ends the search with the windows it marks items in: when the last one closes, or on a click elsewhere while none is open.
/// </summary>
public sealed class AutoClose
{
    private bool wasDown;
    private bool wasWindowShown;

    /// <param name="searching">The search is open, even if the interface is not drawn right now.</param>
    /// <param name="overSearch">The pointer is over the box or the list.</param>
    /// <param name="windowShown">A window the search marks items in is on screen, or the summoning bell may still open one.</param>
    public bool Closes(bool leftDown, bool searching, BoxState box, bool overSearch, bool windowShown)
    {
        var pressed = leftDown && !wasDown;
        wasDown = leftDown;

        var lastWindowClosed = wasWindowShown && !windowShown;
        wasWindowShown = windowShown;

        if (!searching) return false;

        return lastWindowClosed || (pressed && box != BoxState.Hidden && !overSearch && !windowShown);
    }
}
