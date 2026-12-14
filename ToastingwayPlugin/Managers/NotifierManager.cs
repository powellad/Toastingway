using Toastingway.Enums;
using Toastingway.Models;
using Toastingway.Notifiers;

namespace Toastingway.Managers;

public sealed class NotifierManager(
    Configuration configuration,
    ToastFilterManager filterManager,
    CardToastManager cardToastManager,
    IItemInfoResolver? itemResolver = null)
{
    private readonly IItemInfoResolver itemResolver = itemResolver ?? new LuminaItemInfoResolver();
    private readonly Dictionary<NotifierProvider, Notifier> notifiers = new()
    {
        [NotifierProvider.InGame] = new InGameToastNotifier(configuration),
        [NotifierProvider.DalamudDefault] = new DalamudToastNotifier(),
        [NotifierProvider.Card] = new CardToastNotifier(cardToastManager),
    };

    public void RequestShowToast(ToastPayload payload)
    {
        if (!filterManager.ShouldAllow(payload))
        {
            return;
        }

        if (this.notifiers.TryGetValue(configuration.NotifierProvider, out var notifier))
        {
            notifier.ShowToast(payload);
        }
    }

    public void SpawnTestToasts()
    {
        foreach (var sample in this.BuildSamplePayloads())
        {
            this.RequestShowToast(sample);
        }
    }

    private List<ToastPayload> BuildSamplePayloads()
    {
        return
        [
            this.CreateSample(ToastCategory.Currency, 1, "Gil", "Currency", 1250, false, 1, 65002),
            this.CreateSample(ToastCategory.Crystals, 2, "Fire Shard", "Crystals", 48, false, 1, 20001),
            this.CreateSample(ToastCategory.Inventory, 5333, "High-Quality Ingot", "High-Quality Item", 3, true, 2, 20801),
            this.CreateSample(ToastCategory.Inventory, 44000, "Rare Artifact Coffer", "Item Received", 1, false, 3, 26509),
            ToastPayload.ForCommendation(1),
        ];
    }

    private ToastPayload CreateSample(
        ToastCategory category,
        uint baseItemId,
        string fallbackTitle,
        string subtitle,
        uint quantity,
        bool isHq,
        byte defaultRarity,
        uint fallbackIcon)
    {
        var resolved = this.itemResolver.TryResolve(baseItemId, out var row) && !string.IsNullOrWhiteSpace(row.Name);

        return new ToastPayload
        {
            Category = category,
            BaseItemId = baseItemId,
            IconId = resolved && row.IconId > 0 ? row.IconId : fallbackIcon,
            Title = resolved ? row.Name : fallbackTitle,
            Subtitle = subtitle,
            Quantity = quantity,
            IsHq = isHq,
            Rarity = resolved && row.Rarity > 1 ? row.Rarity : defaultRarity,
        };
    }
}
