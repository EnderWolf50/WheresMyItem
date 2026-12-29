using System;
using System.Linq;
using CentralSearchBar.Core;
using CentralSearchBar.Game;
using CentralSearchBar.Windows;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace CentralSearchBar;

public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/csb";
    private const string ConfigArgument = "config";
    private static readonly TimeSpan RetainerNameInterval = TimeSpan.FromSeconds(1);

    private readonly IDalamudPluginInterface pluginInterface;
    private readonly IFramework framework;
    private readonly IClientState clientState;
    private readonly IKeyState keyState;
    private readonly ICommandManager commands;
    private readonly IPluginLog log;

    private readonly SearchSession session;
    private readonly SearchWindow window;
    private readonly Configuration config;
    private readonly PlacementEditor placementEditor;
    private readonly SettingsWindow settings;
    private readonly WindowSystem windows = new("CentralSearchBar");
    private readonly GameWindows gameWindows;
    private readonly WindowHighlighter highlighter;
    private readonly WindowOpener opener;
    private readonly RetainerNames retainerNames;
    private readonly PendingOpen pendingOpen = new();
    private readonly SearchHotkeys hotkeys = new();
    private readonly HotkeyCapture hotkeyCapture = new();
    private readonly AutoClose autoClose = new();
    private readonly Keyboard keyboard = new();

    private TimeSpan retainerNamesDueAt;
    private bool failureLogged;

    public Plugin(
        IDalamudPluginInterface pluginInterface, IFramework framework, IClientState clientState, IKeyState keyState,
        ICommandManager commands, IPluginLog log, IGameGui gameGui, IDataManager data,
        ITextureProvider textures)
    {
        this.pluginInterface = pluginInterface;
        this.framework = framework;
        this.clientState = clientState;
        this.keyState = keyState;
        this.commands = commands;
        this.log = log;

        var index = new ItemNameIndex(data.GetExcelSheet<Item>().Select(item => (item.RowId, item.Name.ExtractText())));
        session = new(index,
                      new AllaganToolsSource(pluginInterface, log).TakeSnapshot,
                      new ConflictingPlugins(pluginInterface).FindNotice);
        config = pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        if (!config.Hotkey.IsUsable()) config.Hotkey = Hotkey.Default;
        retainerNames = new(config, pluginInterface);

        var look = new Look(new UiTextures(textures));
        var icons = new ItemIcons(data, textures);
        window = new(session, config.Placement, new ResultList(session, pendingOpen, retainerNames, icons, look), look);
        placementEditor = new(config.Placement, look, () => pluginInterface.SavePluginConfig(config));
        settings = new(hotkeyCapture, placementEditor, () => config.Hotkey, Keyboard.Describe);
        windows.AddWindow(settings);
        gameWindows = new(gameGui);
        highlighter = new(gameWindows);
        opener = new(pendingOpen, gameWindows);

        framework.Update += OnUpdate;
        clientState.Logout += OnLogout;
        pluginInterface.UiBuilder.Draw += Draw;
        pluginInterface.UiBuilder.OpenMainUi += FocusSearch;
        pluginInterface.UiBuilder.OpenConfigUi += settings.Open;
        commands.AddHandler(Command, new CommandInfo(OnCommand)
        {
            HelpMessage = $"開關中央搜尋列（和快捷鍵相同）。{Command} {ConfigArgument}：設定快捷鍵與位置。",
        });
    }

    public void Dispose()
    {
        framework.RunOnFrameworkThread(() =>
        {
            framework.Update -= OnUpdate;
            session.Close();
            RestoreWindows();
        }).Wait();

        commands.RemoveHandler(Command);
        pluginInterface.UiBuilder.OpenConfigUi -= settings.Open;
        pluginInterface.UiBuilder.OpenMainUi -= FocusSearch;
        pluginInterface.UiBuilder.Draw -= Draw;
        clientState.Logout -= OnLogout;
        windows.RemoveAllWindows();
    }

    private void OnUpdate(IFramework _)
    {
        try
        {
            var now = TimeSpan.FromMilliseconds(Environment.TickCount64);
            if (hotkeyCapture.IsOn) CaptureHotkey();
            else if (clientState.IsLoggedIn) HandleInput();

            if (clientState.IsLoggedIn)
            {
                opener.Update(now);
                RememberRetainerNames(now);
            }

            session.Update(now);
            highlighter.Update(session.Matches);
        }
        catch (Exception exception)
        {
            if (!failureLogged) log.Error(exception, "The search failed and was closed");
            failureLogged = true;
            session.Close();
            pendingOpen.Cancel();
            RestoreWindows();
        }
    }

    private void Draw()
    {
        if (placementEditor.IsOn)
        {
            placementEditor.Draw();
            return;
        }

        windows.Draw();
        window.Draw();
    }

    private void CaptureHotkey()
    {
        // The game must not act on the keys pressed for the setting.
        var chosen = hotkeyCapture.Update(keyboard.ReadHeld());
        keyState.ClearAll();
        if (chosen is not { } hotkey) return;

        config.Hotkey = hotkey;
        pluginInterface.SavePluginConfig(config);
    }

    private void HandleInput()
    {
        if (placementEditor.IsOn) return;

        var keys = keyboard.Read(config.Hotkey);
        var box = window.TakeBoxState();
        var typingElsewhere = Keyboard.IsGameTextInputActive() || ImGui.GetIO().WantTextInput;
        var decision = hotkeys.Update(keys, config.Hotkey, box, typingElsewhere);

        if (decision.SwallowKey && keyState.IsVirtualKeyValid(config.Hotkey.Key)) keyState[config.Hotkey.Key] = false;
        if (decision.SwallowEscape) keyState[VirtualKey.ESCAPE] = false;

        switch (decision.Command)
        {
            case SearchCommand.Focus:
                FocusSearch();
                break;
            case SearchCommand.Close:
                session.Close();
                break;
        }

        if (autoClose.Closes(keys.LeftButton, box, window.IsHovered, gameWindows.AnyShown)) session.Close();
    }

    private void RememberRetainerNames(TimeSpan now)
    {
        if (now < retainerNamesDueAt) return;

        retainerNamesDueAt = now + RetainerNameInterval;
        retainerNames.Remember();
    }

    private void FocusSearch()
    {
        failureLogged = false;
        session.Open();
        window.FocusInput();
    }

    private void OnCommand(string command, string args)
    {
        if (args.Trim().Equals(ConfigArgument, StringComparison.OrdinalIgnoreCase)) settings.Open();
        else if (session.IsOpen) session.Close();
        else FocusSearch();
    }

    private void OnLogout(int type, int code)
    {
        session.Close();
        pendingOpen.Cancel();
    }

    private void RestoreWindows()
    {
        try
        {
            highlighter.Update(null);
        }
        catch (Exception exception)
        {
            log.Error(exception, "Some windows may keep the search's colours until they are reopened");
        }
    }
}
