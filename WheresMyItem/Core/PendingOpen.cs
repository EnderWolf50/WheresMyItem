using System;
using System.Collections.Generic;

namespace WheresMyItem.Core;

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

    /// <summary>When each command was sent whose window has not been seen since.</summary>
    private readonly Dictionary<uint, TimeSpan> sentAt = [];

    private TimeSpan? expiresAt;
    private TimeSpan selectTabAt;

    public OpenTarget? Target { get; private set; }

    public void Request(OpenTarget target)
    {
        if (Target?.MainCommand != target.MainCommand) expiresAt = null;

        Target = target;
    }

    public void Cancel()
    {
        Target = null;
        sentAt.Clear();
    }

    /// <summary>What to do for the request this frame. The request ends once its window shows the right tab.</summary>
    public OpenAction Next(TargetState state, TimeSpan now)
    {
        if (Target is not { MainCommand: var command }) return OpenAction.None;

        var isNew = expiresAt is null;
        expiresAt ??= now + Lifetime;
        if (state != TargetState.Closed) sentAt.Remove(command);
        if (state == TargetState.Shown || now >= expiresAt)
        {
            Target = null;
            return OpenAction.None;
        }

        if (state == TargetState.Closed && isNew)
        {
            // The command toggles: sent again while its window is still on the way, it would close it.
            if (sentAt.TryGetValue(command, out var sent) && now - sent < Lifetime) return OpenAction.None;

            sentAt[command] = now;
            return OpenAction.SendCommand;
        }

        if (state != TargetState.OnAnotherTab || now < selectTabAt) return OpenAction.None;

        selectTabAt = now + TabRetry;
        return OpenAction.SelectTab;
    }
}
