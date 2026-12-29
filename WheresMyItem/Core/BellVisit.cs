using System;

namespace WheresMyItem.Core;

/// <summary>
/// One use of the summoning bell, from the retainer list to leaving it. The game may stop reporting the bell while a
/// retainer talks or between two windows, so the visit goes on while the player is busy and for a moment after.
/// </summary>
public sealed class BellVisit
{
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(1);

    private TimeSpan endsAt;

    public bool IsOn { get; private set; }

    /// <param name="usingBell">The game reports the bell in use.</param>
    /// <param name="busy">The player is in a dialogue or an event of any kind.</param>
    public void Update(bool usingBell, bool busy, TimeSpan now)
    {
        if (usingBell || (IsOn && busy)) endsAt = now + Pause;
        IsOn = usingBell || (IsOn && now < endsAt);
    }
}
