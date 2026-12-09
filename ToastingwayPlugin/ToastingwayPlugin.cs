using System.Numerics;

using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;

using Toastingway.Enums;
using Toastingway.Models;
using Toastingway.Rendering;
using Toastingway.Windows;

namespace Toastingway;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class ToastingwayPlugin : IDalamudPlugin
{
    private const string CommandName = "/tw";

    public readonly WindowSystem WindowSystem = new("Toastingway");

    private ConfigWindow ConfigWindow { get; init; }

    public ToastingwayPlugin(IDalamudPluginInterface pluginInterface)
    {
        pluginInterface.Create<Service>();

        Service.Configuration = pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        Service.Configuration.NormalizeAndMigrate();

        Service.ItemManager = new ItemManager();
        Service.CommendationTracker = new CommendationTracker();
        Service.CardToastManager = new CardToastManager();
        Service.AnchorOverlayRenderer = new AnchorOverlayRenderer();
        Service.ToastFilterManager = new ToastFilterManager();
        Service.NotifierManager = new NotifierManager();

        this.ConfigWindow = new ConfigWindow();
        this.WindowSystem.AddWindow(this.ConfigWindow);

        Service.CommandManager.AddHandler(
            CommandName,
            new CommandInfo(this.OnCommand)
            {
                HelpMessage = "Open configuration (/tw anchor, /tw test, /tw resetanchor)",
            });

        Service.PluginInterface.UiBuilder.Draw += this.DrawUi;
        Service.PluginInterface.UiBuilder.OpenConfigUi += this.ToggleConfigUi;
        Service.PluginInterface.UiBuilder.OpenMainUi += this.ToggleConfigUi;

        Service.GameInventory.InventoryChanged += Service.ItemManager.OnInventoryChanged;
        Service.Framework.Update += Service.ItemManager.OnFrameworkUpdate;
        Service.Framework.Update += Service.CommendationTracker.OnFrameworkUpdate;
        Service.ClientState.Login += Service.ItemManager.OnLogin;
        Service.ClientState.Login += Service.CommendationTracker.OnLogin;
        Service.ClientState.Logout += Service.ItemManager.OnLogout;
        Service.ClientState.Logout += Service.CommendationTracker.OnLogout;

        if (Service.ClientState.IsLoggedIn)
        {
            Service.Framework.RunOnFrameworkThread(() =>
            {
                Service.ItemManager.InitializeIfLoggedIn();
                Service.CommendationTracker.InitializeIfLoggedIn();
            });
        }
    }

    public void Dispose()
    {
        this.WindowSystem.RemoveAllWindows();
        this.ConfigWindow.Dispose();

        Service.CommandManager.RemoveHandler(CommandName);

        Service.PluginInterface.UiBuilder.Draw -= this.DrawUi;
        Service.PluginInterface.UiBuilder.OpenConfigUi -= this.ToggleConfigUi;
        Service.PluginInterface.UiBuilder.OpenMainUi -= this.ToggleConfigUi;

        Service.GameInventory.InventoryChanged -= Service.ItemManager.OnInventoryChanged;
        Service.Framework.Update -= Service.ItemManager.OnFrameworkUpdate;
        Service.Framework.Update -= Service.CommendationTracker.OnFrameworkUpdate;
        Service.ClientState.Login -= Service.ItemManager.OnLogin;
        Service.ClientState.Login -= Service.CommendationTracker.OnLogin;
        Service.ClientState.Logout -= Service.ItemManager.OnLogout;
        Service.ClientState.Logout -= Service.CommendationTracker.OnLogout;
    }

    private void OnCommand(string command, string args)
    {
        var subcommand = args.Trim().ToLowerInvariant();
        switch (subcommand)
        {
            case "":
            case "config":
                this.ToggleConfigUi();
                break;

            case "anchor":
            case "anchors":
            case "unlock":
                Service.AnchorOverlayRenderer.IsUnlocked = !Service.AnchorOverlayRenderer.IsUnlocked;
                break;

            case "test":
                if (Service.Configuration.NotifierProvider == NotifierProvider.Card)
                {
                    Service.CardToastManager.SpawnTestToasts();
                }
                else
                {
                    Service.NotifierManager.RequestShowToast(
                        new ToastPayload(ToastCategory.Inventory, 1, 1, 65002, "Gil", "Currency", 1250, false, false, 1));
                }

                break;

            case "resetanchor":
            case "resetanchors":
                Service.Configuration.Anchor.Position = new Vector2(-1f, -1f);
                Service.Configuration.Save();
                Service.AnchorOverlayRenderer.RequestPositionSync();
                break;

            default:
                this.ToggleConfigUi();
                break;
        }
    }

    private void DrawUi()
    {
        this.WindowSystem.Draw();
        Service.CardToastManager.Draw();
        Service.AnchorOverlayRenderer.Draw();
    }

    public void ToggleConfigUi() => this.ConfigWindow.Toggle();
}
