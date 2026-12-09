using Dalamud.Configuration;
using Dalamud.Game.Gui.Toast;

using Toastingway.Enums;
using Toastingway.Models;

namespace Toastingway;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 0;

    public bool ShowInventory { get; set; } = true;

    public bool ShowCurrency { get; set; } = true;

    public bool ShowCrystals { get; set; } = true;

    public bool ShowCommendations { get; set; } = true;

    public QuestToastPosition ToastPosition { get; set; } = QuestToastPosition.Centre;

    public NotifierProvider NotifierProvider { get; set; } = NotifierProvider.InGame;

    public ToastAnchorConfig Anchor { get; set; } = new();

    public Dictionary<ToastCategory, CategoryRuleConfig> CategoryRules { get; set; } = [];

    public ClickThroughMode ClickThrough { get; set; } = ClickThroughMode.InCombat;

    public bool PauseOnHover { get; set; } = true;

    public bool RightClickDismiss { get; set; } = true;

    public void NormalizeAndMigrate()
    {
        var changed = false;

        if (this.Anchor == null)
        {
            this.Anchor = new ToastAnchorConfig();
            changed = true;
        }

        if (!Enum.IsDefined(this.Anchor.Growth))
        {
            this.Anchor.Growth = GrowthDirection.Up;
            changed = true;
        }

        this.CategoryRules ??= [];

        foreach (var category in Enum.GetValues<ToastCategory>())
        {
            if (!this.CategoryRules.TryGetValue(category, out var rule) || rule == null)
            {
                this.CategoryRules[category] = new CategoryRuleConfig
                {
                    Enabled = this.GetLegacyEnabled(category),
                };
                changed = true;
            }
        }

        if (this.Version == 0)
        {
            foreach (var category in Enum.GetValues<ToastCategory>())
            {
                this.CategoryRules[category].Enabled = this.GetLegacyEnabled(category);
            }

            this.Version = 1;
            changed = true;
        }

        this.ShowInventory = this.CategoryRules[ToastCategory.Inventory].Enabled;
        this.ShowCurrency = this.CategoryRules[ToastCategory.Currency].Enabled;
        this.ShowCrystals = this.CategoryRules[ToastCategory.Crystals].Enabled;
        this.ShowCommendations = this.CategoryRules[ToastCategory.Commendation].Enabled;

        if (changed)
        {
            this.Save();
        }
    }

    public bool IsCategoryEnabled(ToastCategory category)
    {
        return this.CategoryRules.TryGetValue(category, out var rule)
            ? rule.Enabled
            : this.GetLegacyEnabled(category);
    }

    public void SetCategoryEnabled(ToastCategory category, bool enabled)
    {
        if (this.CategoryRules.TryGetValue(category, out var rule))
        {
            rule.Enabled = enabled;
        }
        else
        {
            this.CategoryRules[category] = new CategoryRuleConfig
            {
                Enabled = enabled,
            };
        }

        switch (category)
        {
            case ToastCategory.Inventory:
                this.ShowInventory = enabled;
                break;
            case ToastCategory.Currency:
                this.ShowCurrency = enabled;
                break;
            case ToastCategory.Crystals:
                this.ShowCrystals = enabled;
                break;
            case ToastCategory.Commendation:
                this.ShowCommendations = enabled;
                break;
        }
    }

    public void Save()
    {
        Service.PluginInterface.SavePluginConfig(this);
    }

    private bool GetLegacyEnabled(ToastCategory category)
    {
        return category switch
        {
            ToastCategory.Inventory => this.ShowInventory,
            ToastCategory.Currency => this.ShowCurrency,
            ToastCategory.Crystals => this.ShowCrystals,
            ToastCategory.Commendation => this.ShowCommendations,
            _ => true,
        };
    }
}
