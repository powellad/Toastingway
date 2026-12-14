using System.Numerics;

using Dalamud.Bindings.ImGui;
using Dalamud.Game.Gui.Toast;
using Dalamud.Interface.Windowing;

using Toastingway.Enums;
using Toastingway.Managers;
using Toastingway.Rendering;

namespace Toastingway.Windows;

public sealed class ConfigWindow : Window, IDisposable
{
    private static readonly NotifierProvider[] Providers = Enum.GetValues<NotifierProvider>();
    private static readonly QuestToastPosition[] ToastPositions = Enum.GetValues<QuestToastPosition>();
    private static readonly GrowthDirection[] GrowthDirections = Enum.GetValues<GrowthDirection>();
    private static readonly ClickThroughMode[] ClickThroughModes = Enum.GetValues<ClickThroughMode>();

    private static readonly string[] ProviderLabels =
    [
        .. Providers
            .Select(v => v switch
            {
                NotifierProvider.InGame => "FFXIV",
                NotifierProvider.DalamudDefault => "Dalamud",
                NotifierProvider.Card => "Card",
                _ => v.ToString(),
            })
    ];

    private static readonly string[] ToastPositionLabels =
    [
        .. ToastPositions
            .Select(v => v.ToString())
    ];

    private static readonly string[] GrowthLabels =
    [
        .. GrowthDirections
            .Select(v => v.ToString())
    ];

    private static readonly string[] ClickThroughLabels = ClickThroughModes
        .Select(v => v switch
        {
            ClickThroughMode.InCombat => "In Combat",
            ClickThroughMode.Never => "Never",
            ClickThroughMode.Always => "Always",
            _ => v.ToString(),
        })
        .ToArray();

    private readonly Configuration configuration;
    private readonly NotifierManager notifierManager;
    private readonly AnchorOverlayRenderer anchorOverlayRenderer;

    public ConfigWindow(
        Configuration configuration,
        NotifierManager notifierManager,
        AnchorOverlayRenderer anchorOverlayRenderer)
        : base("Toastingway Config")
    {
        this.configuration = configuration;
        this.notifierManager = notifierManager;
        this.anchorOverlayRenderer = anchorOverlayRenderer;
        this.Flags = ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse;
    }

    public void Dispose()
    {
    }

    public override void Draw()
    {
        this.DrawCategoryCheckbox("Show toasts for new inventory items", ToastCategory.Inventory);
        this.DrawCategoryCheckbox("Show toasts for new currency", ToastCategory.Currency);
        this.DrawCategoryCheckbox("Show toasts for new crystals", ToastCategory.Crystals);
        this.DrawCategoryCheckbox("Show toasts for player commendations", ToastCategory.Commendation);

        ImGui.Separator();

        this.DrawEnumCombo(
            "Toast provider",
            this.configuration.NotifierProvider,
            Providers,
            ProviderLabels,
            v => this.configuration.NotifierProvider = v);

        switch (this.configuration.NotifierProvider)
        {
            case NotifierProvider.InGame:
                this.DrawEnumCombo(
                    "Toast position",
                    this.configuration.ToastPosition,
                    ToastPositions,
                    ToastPositionLabels,
                    v => this.configuration.ToastPosition = v);
                break;
            case NotifierProvider.Card:
                this.DrawCardSettings();
                break;
            case NotifierProvider.DalamudDefault:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        ImGui.Spacing();

        if (this.configuration.NotifierProvider == NotifierProvider.Card)
        {
            this.DrawAnchorButtons();
            ImGui.SameLine();
        }

        this.DrawTestToastButton();
    }

    private void DrawCardSettings()
    {
        var anchor = this.configuration.Anchor;

        this.DrawEnumCombo(
            "Growth direction",
            anchor.Growth,
            GrowthDirections,
            GrowthLabels,
            v => anchor.Growth = v);

        this.DrawSliderInt(
            "Max visible cards",
            anchor.MaxActiveToasts,
            1,
            15,
            "%d",
            v => anchor.MaxActiveToasts = v);

        this.DrawSliderFloat(
            "Display duration",
            anchor.HoldSeconds,
            1.0f,
            15.0f,
            "%.1fs",
            v => anchor.HoldSeconds = v);

        this.DrawSliderFloat(
            "Card scale",
            anchor.Scale,
            0.75f,
            1.75f,
            "%.2fx",
            v => anchor.Scale = v);

        this.DrawEnumCombo(
            "Click-through",
            this.configuration.ClickThrough,
            ClickThroughModes,
            ClickThroughLabels,
            v => this.configuration.ClickThrough = v);

        this.DrawCheckbox(
            "Pause timer on hover",
            this.configuration.PauseOnHover,
            v => this.configuration.PauseOnHover = v);

        this.DrawCheckbox(
            "Right-click to dismiss",
            this.configuration.RightClickDismiss,
            v => this.configuration.RightClickDismiss = v);
    }

    private void DrawAnchorButtons()
    {
        var anchorBtnLabel = this.anchorOverlayRenderer.IsUnlocked ? "Lock Anchor" : "Unlock Anchor";
        if (ImGui.Button(anchorBtnLabel))
        {
            this.anchorOverlayRenderer.IsUnlocked = !this.anchorOverlayRenderer.IsUnlocked;
        }

        ImGui.SameLine();

        if (ImGui.Button("Reset Anchor"))
        {
            this.configuration.Anchor.Position = new Vector2(-1f, -1f);
            this.configuration.Save();
            this.anchorOverlayRenderer.RequestPositionSync();
        }
    }

    private void DrawTestToastButton()
    {
        if (ImGui.Button("Test Toast"))
        {
            this.notifierManager.SpawnTestToasts();
        }
    }

    private void DrawCategoryCheckbox(string label, ToastCategory category)
    {
        var enabled = this.configuration.IsCategoryEnabled(category);
        if (ImGui.Checkbox(label, ref enabled))
        {
            this.configuration.SetCategoryEnabled(category, enabled);
            this.configuration.Save();
        }
    }

    private void DrawCheckbox(string label, bool value, Action<bool> apply)
    {
        if (ImGui.Checkbox(label, ref value))
        {
            apply(value);
            this.configuration.Save();
        }
    }

    private void DrawEnumCombo<TEnum>(
        string label,
        TEnum current,
        TEnum[] values,
        string[] labels,
        Action<TEnum> apply)
        where TEnum : struct, Enum
    {
        var selected = Math.Max(0, Array.IndexOf(values, current));
        if (ImGui.Combo(label, ref selected, labels, labels.Length))
        {
            apply(values[selected]);
            this.configuration.Save();
        }
    }

    private void DrawSliderInt(string label, int value, int min, int max, string format, Action<int> apply)
    {
        if (ImGui.SliderInt(label, ref value, min, max, format, ImGuiSliderFlags.AlwaysClamp))
        {
            apply(value);
        }

        if (ImGui.IsItemDeactivatedAfterEdit())
        {
            this.configuration.Save();
        }
    }

    private void DrawSliderFloat(string label, float value, float min, float max, string format, Action<float> apply)
    {
        if (ImGui.SliderFloat(label, ref value, min, max, format, ImGuiSliderFlags.AlwaysClamp))
        {
            apply(value);
        }

        if (ImGui.IsItemDeactivatedAfterEdit())
        {
            this.configuration.Save();
        }
    }
}
