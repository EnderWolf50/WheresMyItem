using System;
using CentralSearchBar.Core;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace CentralSearchBar.Game;

/// <summary>Opens the window the player asked for, and turns it to the right tab once it is there.</summary>
internal sealed unsafe class WindowOpener(PendingOpen pending, GameWindows windows)
{
    public void Update(TimeSpan now)
    {
        if (pending.Target is not { } target) return;

        var state = StateOf(target, out var shown);
        switch (pending.Next(state, now))
        {
            case OpenAction.SendCommand:
                SendCommand(target.MainCommand);
                break;
            case OpenAction.SelectTab:
                SelectTab(shown.Window, windows.Find(shown.Window.Addon), shown.Tab!.Value);
                break;
        }
    }

    private TargetState StateOf(OpenTarget target, out WindowTab shown)
    {
        foreach (var candidate in target.Windows)
        {
            if (!windows.IsShown(candidate.Window.Addon)) continue;

            shown = candidate;
            var addon = windows.Find(candidate.Window.Addon);
            if (addon == null) return TargetState.Loading;

            return candidate.Tab is not { } tab || GameWindows.TabIndexOf(candidate.Window.Addon, addon) == tab
                       ? TargetState.Shown
                       : TargetState.OnAnotherTab;
        }

        shown = default;
        return TargetState.Closed;
    }

    private void SendCommand(uint command)
    {
        var ui = UIModule.Instance();
        if (ui != null && ui->IsMainCommandUnlocked(command)) ui->ExecuteMainCommand(command);
        else pending.Cancel();
    }

    private static void SelectTab(WindowLayout window, AtkUnitBase* addon, int tab)
    {
        switch (window.Addon)
        {
            // It shows all four bags at once, so its tabs are not the registry's: they lead to crystals and key items.
            case "InventoryExpansion":
                ((AddonInventoryExpansion*)addon)->SetTab(tab, false);
                break;
            case "Character":
                var button = ((AddonCharacter*)addon)->Tabs[tab].Value;
                if (button != null) Click(addon, (AtkResNode*)button->OwnerNode);
                break;
            default:
                var index = window.Tabs[tab].NodeIndex;
                if (index < addon->UldManager.NodeListCount) Click(addon, addon->UldManager.NodeList[index]);
                break;
        }
    }

    /// <summary>
    /// Tells the window that its button was clicked, with the event registered on the button, as ECommons'
    /// <c>ClickHelper</c> does.
    /// </summary>
    private static void Click(AtkUnitBase* addon, AtkResNode* button)
    {
        if (button == null) return;

        var click = button->AtkEventManager.Event;
        for (var registered = click; registered != null; registered = registered->NextEvent)
            if (registered->State.EventType == AtkEventType.ButtonClick) click = registered;
        if (click == null) return;

        var data = default(AtkEventData);
        addon->ReceiveEvent(click->State.EventType, (int)click->Param, click, &data);
    }
}
