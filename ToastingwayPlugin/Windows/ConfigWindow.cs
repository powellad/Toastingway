using System.Numerics;

using Dalamud.Bindings.ImGui;
using Dalamud.Game.Gui.Toast;
using Dalamud.Interface.Windowing;

using Toastingway.Enums;
using Toastingway.Models;

namespace Toastingway.Windows;

public class ConfigWindow : Window, IDisposable
{
    private static readonly NotifierProvider[] Providers = Enum.GetValues<NotifierProvider>();
    private static readonly GrowthDirection[] GrowthDirections = Enum.GetValues<GrowthDirection>();
    private static readonly ClickThroughMode[] ClickThroughModes = Enum.GetValues<ClickThroughMode>();

    private static readonly Dictionary<NotifierProvider, string> ProviderTitles = new()
    {
        { NotifierProvider.InGame, "FFXIV" },
        { NotifierProvider.DalamudDefault, "Dalamud" },
        { NotifierProvider.Card, "Card" },
    };

    private static readonly Dictionary<ClickThroughMode, string> ClickThroughTitles = new()
    {
        { ClickThroughMode.InCombat, "In Combat" },
        { ClickThroughMode.Never, "Never" },
        { ClickThroughMode.Always, "Always" },
    };

    public ConfigWindow() : base("Toastingway Config")
    {
        this.Flags = ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse;
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }

    public override void Draw()
    {
        var configuration = Service.Configuration;

        var showInventory = configuration.IsCategoryEnabled(ToastCategory.Inventory);
        if (ImGui.Checkbox("Show toasts for new inventory items", ref showInventory))
        {
            configuration.SetCategoryEnabled(ToastCategory.Inventory, showInventory);
            configuration.Save();
        }

        var showCurrency = configuration.IsCategoryEnabled(ToastCategory.Currency);
        if (ImGui.Checkbox("Show toasts for new currency", ref showCurrency))
        {
            configuration.SetCategoryEnabled(ToastCategory.Currency, showCurrency);
            configuration.Save();
        }

        var showCrystals = configuration.IsCategoryEnabled(ToastCategory.Crystals);
        if (ImGui.Checkbox("Show toasts for new crystals", ref showCrystals))
        {
            configuration.SetCategoryEnabled(ToastCategory.Crystals, showCrystals);
            configuration.Save();
        }

        var showCommendations = configuration.IsCategoryEnabled(ToastCategory.Commendation);
        if (ImGui.Checkbox("Show toasts for player commendations", ref showCommendations))
        {
            configuration.SetCategoryEnabled(ToastCategory.Commendation, showCommendations);
            configuration.Save();
        }

        ImGui.Separator();

        var providerNames = Providers.Select(v => ProviderTitles[v]).ToList();
        var selectedProvider = Math.Max(0, Array.IndexOf(Providers, configuration.NotifierProvider));
        if (ImGui.Combo("Toast provider", ref selectedProvider, providerNames, providerNames.Count))
        {
            configuration.NotifierProvider = Providers[selectedProvider];
            configuration.Save();
        }

        if (configuration.NotifierProvider == NotifierProvider.InGame)
        {
            var selectedPosition = (int)configuration.ToastPosition;
            var positionNames = Enum.GetNames<QuestToastPosition>();
            if (ImGui.Combo("Toast position", ref selectedPosition, positionNames, positionNames.Length))
            {
                configuration.ToastPosition = (QuestToastPosition)selectedPosition;
                configuration.Save();
            }

            ImGui.Spacing();

            if (ImGui.Button("Test Toast"))
            {
                Service.NotifierManager.RequestShowToast(
                    new ToastPayload(ToastCategory.Inventory, 1, 1, 65002, "Gil", "Currency", 1250, false, false, 1));
            }
        }
        else if (configuration.NotifierProvider == NotifierProvider.Card)
        {
            var anchor = configuration.Anchor;

            var growthNames = GrowthDirections.Select(v => v.ToString()).ToList();
            var selectedGrowth = Math.Max(0, Array.IndexOf(GrowthDirections, anchor.Growth));
            if (ImGui.Combo("Growth direction", ref selectedGrowth, growthNames, growthNames.Count))
            {
                anchor.Growth = GrowthDirections[selectedGrowth];
                configuration.Save();
            }

            var maxActive = anchor.MaxActiveToasts;
            if (ImGui.SliderInt("Max visible cards", ref maxActive, 1, 15, "%d", ImGuiSliderFlags.AlwaysClamp))
            {
                anchor.MaxActiveToasts = maxActive;
            }

            if (ImGui.IsItemDeactivatedAfterEdit())
            {
                configuration.Save();
            }

            var holdSeconds = anchor.HoldSeconds;
            if (ImGui.SliderFloat("Display duration", ref holdSeconds, 1.0f, 15.0f, "%.1fs", ImGuiSliderFlags.AlwaysClamp))
            {
                anchor.HoldSeconds = holdSeconds;
            }

            if (ImGui.IsItemDeactivatedAfterEdit())
            {
                configuration.Save();
            }

            var scale = anchor.Scale;
            if (ImGui.SliderFloat("Card scale", ref scale, 0.75f, 1.75f, "%.2fx", ImGuiSliderFlags.AlwaysClamp))
            {
                anchor.Scale = scale;
            }

            if (ImGui.IsItemDeactivatedAfterEdit())
            {
                configuration.Save();
            }

            var clickThroughNames = ClickThroughModes.Select(v => ClickThroughTitles[v]).ToList();
            var selectedClickThrough = Math.Max(0, Array.IndexOf(ClickThroughModes, configuration.ClickThrough));
            if (ImGui.Combo("Click-through", ref selectedClickThrough, clickThroughNames, clickThroughNames.Count))
            {
                configuration.ClickThrough = ClickThroughModes[selectedClickThrough];
                configuration.Save();
            }

            var pauseOnHover = configuration.PauseOnHover;
            if (ImGui.Checkbox("Pause timer on hover", ref pauseOnHover))
            {
                configuration.PauseOnHover = pauseOnHover;
                configuration.Save();
            }

            var rightClickDismiss = configuration.RightClickDismiss;
            if (ImGui.Checkbox("Right-click to dismiss", ref rightClickDismiss))
            {
                configuration.RightClickDismiss = rightClickDismiss;
                configuration.Save();
            }

            ImGui.Spacing();

            var anchorBtnLabel = Service.AnchorOverlayRenderer.IsUnlocked ? "Lock Anchor" : "Unlock Anchor";
            if (ImGui.Button(anchorBtnLabel))
            {
                Service.AnchorOverlayRenderer.IsUnlocked = !Service.AnchorOverlayRenderer.IsUnlocked;
            }

            ImGui.SameLine();

            if (ImGui.Button("Reset Anchor"))
            {
                anchor.Position = new Vector2(-1f, -1f);
                configuration.Save();
                Service.AnchorOverlayRenderer.RequestPositionSync();
            }

            ImGui.SameLine();

            if (ImGui.Button("Test Toast"))
            {
                Service.CardToastManager.SpawnTestToasts();
            }
        }
        else if (configuration.NotifierProvider == NotifierProvider.DalamudDefault)
        {
            ImGui.Spacing();

            if (ImGui.Button("Test Toast"))
            {
                Service.NotifierManager.RequestShowToast(
                    new ToastPayload(ToastCategory.Inventory, 1, 1, 65002, "Gil", "Currency", 1250, false, false, 1));
            }
        }
    }
}
