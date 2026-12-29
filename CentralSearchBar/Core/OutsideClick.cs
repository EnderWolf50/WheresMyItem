namespace CentralSearchBar.Core;

/// <summary>Ends the search on a click elsewhere, but only when no window is open for it to mark items in.</summary>
public sealed class OutsideClick
{
    private bool wasDown;

    /// <param name="overSearch">The pointer is over the box or the list.</param>
    /// <param name="windowShown">A window the search marks items in is on screen.</param>
    public bool Closes(bool leftDown, BoxState box, bool overSearch, bool windowShown)
    {
        var pressed = leftDown && !wasDown;
        wasDown = leftDown;

        return pressed && box != BoxState.Hidden && !overSearch && !windowShown;
    }
}
