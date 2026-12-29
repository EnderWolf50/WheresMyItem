using System;

namespace CentralSearchBar.Core;

/// <summary>What the game shows of the window that was asked for.</summary>
public enum TargetState
{
    Closed,
    Loading,
    OnAnotherTab,
    Shown,
}

public enum OpenAction
{
    None,
    SendCommand,
    SelectTab,
}

/// <summary>
/// The window the player last asked for. It appears some frames after its command, so the request waits for it, and
/// is dropped when it does not come: the game has told the player why by then.
/// </summary>
public sealed class PendingOpen
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(2), TabRetry = TimeSpan.FromSeconds(0.2);

    private TimeSpan? expiresAt;
    private TimeSpan selectTabAt;

    public OpenTarget? Target { get; private set; }

    public void Request(OpenTarget target)
    {
        // The command toggles: sent again while its window is still on the way, it would close it.
        if (Target?.MainCommand != target.MainCommand) expiresAt = null;

        Target = target;
        selectTabAt = TimeSpan.Zero;
    }

    public void Cancel() => Target = null;

    /// <summary>What to do for the request this frame. The request ends once its window shows the right tab.</summary>
    public OpenAction Next(TargetState state, TimeSpan now)
    {
        if (Target is null) return OpenAction.None;

        var isNew = expiresAt is null;
        expiresAt ??= now + Lifetime;
        if (state == TargetState.Shown || now >= expiresAt)
        {
            Cancel();
            return OpenAction.None;
        }

        if (state == TargetState.Closed && isNew) return OpenAction.SendCommand;
        if (state != TargetState.OnAnotherTab || now < selectTabAt) return OpenAction.None;

        selectTabAt = now + TabRetry;
        return OpenAction.SelectTab;
    }
}
