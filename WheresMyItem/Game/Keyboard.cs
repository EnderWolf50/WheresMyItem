using System;
using System.Runtime.InteropServices;
using WheresMyItem.Core;
using Dalamud.Game.ClientState.Keys;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace WheresMyItem.Game;

/// <summary>
/// The keys and mouse buttons held right now. They are read from Windows, because Dalamud clears the game's key
/// state while a text field is active, and tells ImGui only of the clicks on its own windows.
/// </summary>
internal sealed unsafe class Keyboard
{
    private readonly byte[] states = new byte[256];

    public KeySample Read(Hotkey hotkey)
    {
        if (!IsGameFocused() || !GetKeyboardState(states)) return default;

        return new(Key: IsDown((VirtualKey)hotkey.Key),
                   Escape: IsDown(VirtualKey.ESCAPE),
                   Ctrl: IsDown(VirtualKey.CONTROL),
                   Alt: IsDown(VirtualKey.MENU),
                   Shift: IsDown(VirtualKey.SHIFT),
                   LeftButton: IsDown(VirtualKey.LBUTTON),
                   RightButton: IsDown(VirtualKey.RBUTTON));
    }

    /// <summary>What the player holds while choosing a hotkey.</summary>
    public HeldKeys ReadHeld()
    {
        if (!IsGameFocused() || !GetKeyboardState(states)) return default;

        int? key = null;
        for (var code = (int)VirtualKey.BACK; code < states.Length && key is null; code++)
            if (IsDown((VirtualKey)code) && !IsModifier((VirtualKey)code)) key = code;

        return new(key, IsDown(VirtualKey.ESCAPE), IsDown(VirtualKey.CONTROL), IsDown(VirtualKey.MENU), IsDown(VirtualKey.SHIFT));
    }

    public static string Describe(Hotkey hotkey)
    {
        var modifiers = (hotkey.Ctrl ? "Ctrl + " : "") + (hotkey.Alt ? "Alt + " : "") + (hotkey.Shift ? "Shift + " : "");
        return modifiers + ((VirtualKey)hotkey.Key).GetFancyName();
    }

    public static bool IsGameTextInputActive()
    {
        var module = RaptureAtkModule.Instance();
        return module != null && module->AtkModule.IsTextInputActive();
    }

    private bool IsDown(VirtualKey key) => (states[(int)key] & 0x80) != 0;

    private static bool IsModifier(VirtualKey key) =>
        key is VirtualKey.ESCAPE or VirtualKey.SHIFT or VirtualKey.CONTROL or VirtualKey.MENU
            or (>= VirtualKey.LSHIFT and <= VirtualKey.RMENU);

    private static bool IsGameFocused()
    {
        var window = GetForegroundWindow();
        if (window == 0) return false;

        GetWindowThreadProcessId(window, out var processId);
        return processId == Environment.ProcessId;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetKeyboardState(byte[] states);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out int processId);
}
