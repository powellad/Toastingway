using System.Numerics;

using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;

using Toastingway.Managers;
using Toastingway.Rendering;
using Toastingway.Windows;

namespace Toastingway;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class ToastingwayPlugin : IDalamudPlugin
{
    private const string CommandName = "/tw";

    public readonly WindowSystem WindowSystem = new("Toastingway");

    private readonly Configuration configuration;
    private readonly CardToastManager cardToastManager;
    private readonly NotifierManager notifierManager;
    private readonly ItemManager itemManager;
    private readonly AnchorOverlayRenderer anchorOverlayRenderer;
    private readonly ConfigWindow configWindow;
    private readonly ISessionTracker[] sessionTrackers;

    public ToastingwayPlugin(IDalamudPluginInterface pluginInterface)
    {
        pluginInterface.Create<Service>();

        this.configuration = pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        this.configuration.SetSaveHandler(pluginInterface.SavePluginConfig);
        this.configuration.NormalizeAndMigrate();

        var itemResolver = new LuminaItemInfoResolver();
        var toastFilterManager = new ToastFilterManager(this.configuration);
        this.cardToastManager = new CardToastManager(this.configuration);
        this.notifierManager = new NotifierManager(this.configuration, toastFilterManager, this.cardToastManager, itemResolver);
        this.itemManager = new ItemManager(
            this.notifierManager.RequestShowToast,
            itemResolver,
            PlayerWorldState.IsPlayerInWorld,
            msg => Service.PluginLog.Debug(msg));
        var commendationTracker = new CommendationTracker(
            this.notifierManager.RequestShowToast,
            PlayerWorldState.IsPlayerInWorld,
            () => Service.PlayerState.PlayerCommendations);
        this.anchorOverlayRenderer = new AnchorOverlayRenderer(this.configuration, this.notifierManager);

        this.sessionTrackers = [this.itemManager, commendationTracker];

        this.configWindow = new ConfigWindow(this.configuration, this.notifierManager, this.anchorOverlayRenderer);
        this.WindowSystem.AddWindow(this.configWindow);

        Service.CommandManager.AddHandler(
            CommandName,
            new CommandInfo(this.OnCommand)
            {
                HelpMessage = "Open configuration (/tw anchor, /tw test, /tw resetanchor)",
            });

        Service.PluginInterface.UiBuilder.Draw += this.DrawUi;
        Service.PluginInterface.UiBuilder.OpenConfigUi += this.ToggleConfigUi;
        Service.PluginInterface.UiBuilder.OpenMainUi += this.ToggleConfigUi;

        Service.GameInventory.InventoryChanged += this.itemManager.OnInventoryChanged;

        foreach (var tracker in this.sessionTrackers)
        {
            Service.Framework.Update += tracker.OnFrameworkUpdate;
            Service.ClientState.Login += tracker.OnLogin;
            Service.ClientState.Logout += tracker.OnLogout;
        }

        if (Service.ClientState.IsLoggedIn)
        {
            Service.Framework.RunOnFrameworkThread(() =>
            {
                foreach (var tracker in this.sessionTrackers)
                {
                    tracker.InitializeIfLoggedIn();
                }
            });
        }
    }

    public void Dispose()
    {
        this.WindowSystem.RemoveAllWindows();
        this.configWindow.Dispose();

        Service.CommandManager.RemoveHandler(CommandName);

        Service.PluginInterface.UiBuilder.Draw -= this.DrawUi;
        Service.PluginInterface.UiBuilder.OpenConfigUi -= this.ToggleConfigUi;
        Service.PluginInterface.UiBuilder.OpenMainUi -= this.ToggleConfigUi;

        Service.GameInventory.InventoryChanged -= this.itemManager.OnInventoryChanged;

        foreach (var tracker in this.sessionTrackers)
        {
            Service.Framework.Update -= tracker.OnFrameworkUpdate;
            Service.ClientState.Login -= tracker.OnLogin;
            Service.ClientState.Logout -= tracker.OnLogout;
        }
    }

    private void OnCommand(string command, string args)
    {
        var subcommand = args.Trim().ToLowerInvariant();
        switch (subcommand)
        {
            case "anchor":
                this.anchorOverlayRenderer.IsUnlocked = !this.anchorOverlayRenderer.IsUnlocked;
                break;

            case "test":
                this.notifierManager.SpawnTestToasts();
                break;

            case "resetanchor":
                this.configuration.Anchor.Position = new Vector2(-1f, -1f);
                this.configuration.Save();
                this.anchorOverlayRenderer.RequestPositionSync();
                break;

            default:
                this.ToggleConfigUi();
                break;
        }
    }

    private void DrawUi()
    {
        this.WindowSystem.Draw();
        this.cardToastManager.Draw();
        this.anchorOverlayRenderer.Draw();
    }

    public void ToggleConfigUi() => this.configWindow.Toggle();
}
