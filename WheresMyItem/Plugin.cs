using System;
using System.Collections.Generic;
using System.Linq;
using WheresMyItem.Core;
using WheresMyItem.Game;
using WheresMyItem.Windows;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace WheresMyItem;

public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/wmi";
    private const string ConfigArgument = "config";
    private const string TalkWindow = "Talk";

    private static readonly ConditionFlag[] Busy =
    [
        ConditionFlag.OccupiedInEvent, ConditionFlag.OccupiedInQuestEvent, ConditionFlag.OccupiedInCutSceneEvent,
        ConditionFlag.Occupied, ConditionFlag.Occupied30, ConditionFlag.Occupied33, ConditionFlag.Occupied38, ConditionFlag.Occupied39,
    ];

    private static readonly TimeSpan RetainerNameInterval = TimeSpan.FromSeconds(1);

    private readonly IDalamudPluginInterface pluginInterface;
    private readonly IFramework framework;
    private readonly IClientState clientState;
    private readonly ICondition condition;
    private readonly IKeyState keyState;
    private readonly ICommandManager commands;
    private readonly IPluginLog log;

    private readonly SearchSession session;
    private readonly SearchWindow window;
    private readonly Configuration config;
    private readonly PlacementEditor placementEditor;
    private readonly SettingsWindow settings;
    private readonly WindowSystem windows = new("WheresMyItem");
    private readonly GameWindows gameWindows;
    private readonly WindowSettling windowSettling = new();
    private readonly ShownWindows shownWindows = new();
    private readonly WindowHighlighter highlighter;
    private readonly WindowOpener opener;
    private readonly RetainerNames retainerNames;
    private readonly PendingOpen pendingOpen = new();
    private readonly SearchHotkeys hotkeys = new();
    private readonly HotkeyCapture hotkeyCapture = new();
    private readonly AutoClose autoClose = new();
    private readonly BellVisit bell = new();
    private readonly InputRelease inputRelease = new();
    private readonly Keyboard keyboard = new();

    private TimeSpan retainerNamesDueAt;
    private bool failureLogged;

    public Plugin(
        IDalamudPluginInterface pluginInterface, IFramework framework, IClientState clientState, ICondition condition,
        IKeyState keyState, ICommandManager commands, IPluginLog log, IGameGui gameGui, IDataManager data,
        ITextureProvider textures)
    {
        this.pluginInterface = pluginInterface;
        this.framework = framework;
        this.clientState = clientState;
        this.condition = condition;
        this.keyState = keyState;
        this.commands = commands;
        this.log = log;

        var index = ItemCatalog.Read(
            data.GetExcelSheet<Item>(), data.GetExcelSheet<ClassJobCategory>(), data.GetExcelSheet<ClassJob>());
        session = new(index,
                      new AllaganToolsSource(pluginInterface, log).TakeSnapshot,
                      new ConflictingPlugins(pluginInterface).FindNotice);
        config = pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        if (!config.Hotkey.IsUsable()) config.Hotkey = Hotkey.Default;
        retainerNames = new(config, pluginInterface);

        var look = new Look(new UiTextures(textures));
        var icons = new ItemIcons(data, textures);
        window = new(session, config.Placement, shownWindows, new ResultList(session, pendingOpen, retainerNames, icons, look), look,
                     () => pluginInterface.SavePluginConfig(config));
        placementEditor = new(config.Placement, look, () => pluginInterface.SavePluginConfig(config));
        settings = new(hotkeyCapture, placementEditor, config, () => pluginInterface.SavePluginConfig(config), Keyboard.Describe);
        windows.AddWindow(settings);
        gameWindows = new(gameGui);
        highlighter = new(gameWindows, index.Names, log);
        opener = new(pendingOpen, gameWindows);

        framework.Update += OnUpdate;
        clientState.Logout += OnLogout;
        pluginInterface.UiBuilder.Draw += Draw;
        pluginInterface.UiBuilder.OpenMainUi += FocusSearch;
        pluginInterface.UiBuilder.OpenConfigUi += settings.Open;
        commands.AddHandler(Command, new CommandInfo(OnCommand)
        {
            HelpMessage = $"開關搜尋列\n{Command} {ConfigArgument} → 開啟設定",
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
            bell.Update(condition[ConditionFlag.OccupiedSummoningBell],
                        busy: gameWindows.IsShown(TalkWindow) || Busy.Any(flag => condition[flag]), now);
            shownWindows.Update(windowSettling.Update(gameWindows.Shown(bell.IsOn), now), gameWindows.Focused());
            if (hotkeyCapture.IsOn) CaptureHotkey();
            else if (clientState.IsLoggedIn && !placementEditor.IsOn) HandleInput();
            else hotkeys.Watch(keyboard.Read(config.Hotkey));

            if (clientState.IsLoggedIn)
            {
                opener.Update(now);
                RememberRetainerNames(now);
            }

            session.Update(now);
            highlighter.Update(session.Marked, session.RetainersWithout);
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
        hotkeys.Watch(keyboard.Read(config.Hotkey));
        var chosen = hotkeyCapture.Update(keyboard.ReadHeld());
        keyState.ClearAll();
        if (chosen is not { } hotkey) return;

        config.Hotkey = hotkey;
        pluginInterface.SavePluginConfig(config);
    }

    private void HandleInput()
    {
        var keys = keyboard.Read(config.Hotkey);
        shownWindows.Point(
            keys.LeftButton, ImGui.GetIO().WantCaptureMouse ? null : ImGui.GetMousePos() - ImGui.GetMainViewport().Pos);
        // A retainer talks between the bell's windows, and the search must last until the next one.
        var isWindowOpen = shownWindows.Any || windowSettling.IsAnyOpening;
        var canMark = isWindowOpen || bell.IsOn;
        var box = window.TakeBoxState();
        var typingElsewhere = Keyboard.IsGameTextInputActive() || ImGui.GetIO().WantTextInput;
        var decision = hotkeys.Update(keys, config.Hotkey, box, typingElsewhere, canOpen: isWindowOpen || !config.OnlyWithWindows);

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

        if (!session.IsOpen && decision.Command == SearchCommand.None
            && AutoOpen.Opens(windowSettling.JustSettled, config.OpensWithShops, config.OpensWithStorages))
        {
            session.Open();
            window.ShowUnfocused();
        }

        if (inputRelease.Releases(keys.LeftButton || keys.RightButton, window.IsHovered, windowSettling.HasOpened) && decision.Command != SearchCommand.Focus)
            window.ReleaseInput();
        if (autoClose.Closes(keys.LeftButton, session.IsOpen, box, window.IsHovered, canMark))
        {
            log.Information("Closed the search: no window left, click {Click}, conditions {Conditions}", keys.LeftButton,
                            string.Join(", ", Enum.GetValues<ConditionFlag>().Where(flag => condition[flag]).Distinct()));
            session.Close();
        }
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
            highlighter.Update(null, new HashSet<ulong>());
        }
        catch (Exception exception)
        {
            log.Error(exception, "Some windows may keep the search's colours until they are reopened");
        }
    }
}
