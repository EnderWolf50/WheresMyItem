using System;
using System.Runtime.InteropServices;
using CentralSearchBar.Core;
using Dalamud.Game.ClientState.Keys;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace CentralSearchBar.Game;

/// <summary>
/// The keys and the left mouse button held right now. They are read from Windows, because Dalamud clears the game's key
/// state while a text field is active, and tells ImGui only of the clicks on its own windows.
/// </summary>
internal sealed unsafe class Keyboard
{
    private readonly byte[] states = new byte[256];

    public KeySample Read()
    {
        if (!IsGameFocused() || !GetKeyboardState(states)) return default;

        return new(F: IsDown(VirtualKey.F),
                   Escape: IsDown(VirtualKey.ESCAPE),
                   Ctrl: IsDown(VirtualKey.CONTROL),
                   Alt: IsDown(VirtualKey.MENU),
                   Shift: IsDown(VirtualKey.SHIFT),
                   LeftButton: IsDown(VirtualKey.LBUTTON));
    }

    public static bool IsGameTextInputActive()
    {
        var module = RaptureAtkModule.Instance();
        return module != null && module->AtkModule.IsTextInputActive();
    }

    private bool IsDown(VirtualKey key) => (states[(int)key] & 0x80) != 0;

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
