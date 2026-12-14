using Dalamud.Configuration;
using Dalamud.Game.Gui.Toast;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using Toastingway.Enums;
using Toastingway.Models;

namespace Toastingway;

[Serializable]
public class Configuration : IPluginConfiguration
{
    [JsonExtensionData]
    private IDictionary<string, JToken>? legacyData;

    private Action<Configuration>? saveHandler;

    public int Version { get; set; }

    public QuestToastPosition ToastPosition { get; set; } = QuestToastPosition.Centre;

    public NotifierProvider NotifierProvider { get; set; } = NotifierProvider.Card;

    public ToastAnchorConfig Anchor { get; set; } = new();

    public Dictionary<ToastCategory, CategoryRuleConfig> CategoryRules { get; set; } = [];

    public ClickThroughMode ClickThrough { get; set; } = ClickThroughMode.InCombat;

    public bool PauseOnHover { get; set; } = true;

    public bool RightClickDismiss { get; set; } = true;

    internal void SetSaveHandler(Action<Configuration> handler)
    {
        this.saveHandler = handler;
    }

    public void NormalizeAndMigrate()
    {
        var changed = false;

        if (!Enum.IsDefined(this.Anchor.Growth))
        {
            this.Anchor.Growth = GrowthDirection.Up;
            changed = true;
        }

        if (this.Version == 0)
        {
            foreach (var category in Enum.GetValues<ToastCategory>())
            {
                var defaultEnabled = !this.CategoryRules.TryGetValue(category, out var existing) || existing.Enabled;

                this.CategoryRules[category] = new CategoryRuleConfig
                {
                    Enabled = this.TryReadLegacyFlag(category, defaultEnabled),
                };
            }

            this.Version = 1;
            changed = true;
        }

        foreach (var category in Enum.GetValues<ToastCategory>())
        {
            if (!this.CategoryRules.ContainsKey(category))
            {
                this.CategoryRules[category] = new CategoryRuleConfig
                {
                    Enabled = true,
                };
                changed = true;
            }
        }

        if (this.legacyData is { Count: > 0 })
        {
            this.legacyData = null;
            changed = true;
        }

        if (changed)
        {
            this.Save();
        }
    }

    public bool IsCategoryEnabled(ToastCategory category)
    {
        return !this.CategoryRules.TryGetValue(category, out var rule) || rule.Enabled;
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
    }

    public void Save()
    {
        this.saveHandler?.Invoke(this);
    }

    private bool TryReadLegacyFlag(ToastCategory category, bool fallback)
    {
        if (this.legacyData is null)
        {
            return fallback;
        }

        var legacyKey = category switch
        {
            ToastCategory.Inventory => "ShowInventory",
            ToastCategory.Currency => "ShowCurrency",
            ToastCategory.Crystals => "ShowCrystals",
            ToastCategory.Commendation => "ShowCommendations",
            _ => null,
        };

        return legacyKey is not null &&
               this.legacyData.TryGetValue(legacyKey, out var token) &&
               token.Type == JTokenType.Boolean
            ? token.Value<bool>()
            : fallback;
    }
}
