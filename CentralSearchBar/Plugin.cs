using System;
using System.Linq;
using CentralSearchBar.Core;
using CentralSearchBar.Game;
using CentralSearchBar.Windows;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Game.Command;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace CentralSearchBar;

public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/csb";
    private static readonly TimeSpan RetainerNameInterval = TimeSpan.FromSeconds(1);

    private readonly IDalamudPluginInterface pluginInterface;
    private readonly IFramework framework;
    private readonly IClientState clientState;
    private readonly IKeyState keyState;
    private readonly ICommandManager commands;
    private readonly IPluginLog log;

    private readonly SearchSession session;
    private readonly SearchWindow window;
    private readonly GameWindows gameWindows;
    private readonly WindowHighlighter highlighter;
    private readonly WindowOpener opener;
    private readonly RetainerNames retainerNames;
    private readonly PendingOpen pendingOpen = new();
    private readonly SearchHotkeys hotkeys = new();
    private readonly OutsideClick outsideClick = new();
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
        retainerNames = new(pluginInterface.GetPluginConfig() as Configuration ?? new Configuration(), pluginInterface);
        var look = new Look(new UiTextures(textures));
        window = new(session, new ResultList(session, pendingOpen, retainerNames, new ItemIcons(data, textures), look), look);
        gameWindows = new(gameGui);
        highlighter = new(gameWindows);
        opener = new(pendingOpen, gameWindows);

        framework.Update += OnUpdate;
        clientState.Logout += OnLogout;
        pluginInterface.UiBuilder.Draw += window.Draw;
        pluginInterface.UiBuilder.OpenMainUi += FocusSearch;
        commands.AddHandler(Command, new CommandInfo(OnCommand) { HelpMessage = "開關中央搜尋列（和 Ctrl+F 相同）" });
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
        pluginInterface.UiBuilder.OpenMainUi -= FocusSearch;
        pluginInterface.UiBuilder.Draw -= window.Draw;
        clientState.Logout -= OnLogout;
    }

    private void OnUpdate(IFramework _)
    {
        try
        {
            var now = TimeSpan.FromMilliseconds(Environment.TickCount64);
            if (clientState.IsLoggedIn)
            {
                HandleInput();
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

    private void HandleInput()
    {
        var keys = keyboard.Read();
        var box = window.TakeBoxState();
        var typingElsewhere = Keyboard.IsGameTextInputActive() || ImGui.GetIO().WantTextInput;
        var decision = hotkeys.Update(keys, box, typingElsewhere);

        if (decision.SwallowF) keyState[VirtualKey.F] = false;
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

        if (outsideClick.Closes(keys.LeftButton, box, window.IsHovered, gameWindows.AnyShown)) session.Close();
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
        if (session.IsOpen) session.Close();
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
