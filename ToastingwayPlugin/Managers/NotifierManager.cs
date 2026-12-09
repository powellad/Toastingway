using Lumina.Excel.Sheets;

using Toastingway.Enums;
using Toastingway.Models;

namespace Toastingway;

public class NotifierManager
{
    private DalamudToastNotifier DalamudToastNotifier { get; init; } = new();

    private InGameToastNotifier InGameToastNotifier { get; init; } = new();

    public void RequestShowToast(ToastPayload payload)
    {
        if (!Service.ToastFilterManager.ShouldAllow(payload))
        {
            return;
        }

        switch (Service.Configuration.NotifierProvider)
        {
            case NotifierProvider.InGame:
                this.InGameToastNotifier.ShowToast(payload);
                return;

            case NotifierProvider.DalamudDefault:
                this.DalamudToastNotifier.ShowToast(payload);
                return;

            case NotifierProvider.Card:
                Service.CardToastManager.Enqueue(payload);
                return;

            default:
                return;
        }
    }

    public void SpawnTestToasts()
    {
        foreach (var sample in BuildSamplePayloads())
        {
            this.RequestShowToast(sample);
        }
    }

    private static List<ToastPayload> BuildSamplePayloads()
    {
        return
        [
            CreateSample(ToastCategory.Currency, 1, "Gil", "Currency", 1250, false, 1, 65002),
            CreateSample(ToastCategory.Crystals, 2, "Fire Shard", "Crystals", 48, false, 1, 20001),
            CreateSample(ToastCategory.Inventory, 5333, "High-Quality Ingot", "High-Quality Item", 3, true, 2, 20801),
            CreateSample(ToastCategory.Inventory, 44000, "Rare Artifact Coffer", "Item Received", 1, false, 3, 26509),
            new ToastPayload(ToastCategory.Commendation, 0, 0, 2802, "Player Commendation", "Commendation", 1, false, false, 1),
        ];
    }

    private static ToastPayload CreateSample(
        ToastCategory category,
        uint itemId,
        string fallbackTitle,
        string subtitle,
        uint quantity,
        bool isHq,
        byte defaultRarity,
        uint fallbackIcon)
    {
        var itemSheet = Service.DataManager.GetExcelSheet<Item>();
        if (itemSheet.TryGetRow(itemId, out var row))
        {
            var title = row.Name.ExtractText();
            if (!string.IsNullOrWhiteSpace(title))
            {
                var rarity = row.Rarity > 1 ? row.Rarity : defaultRarity;
                return new ToastPayload(
                    category,
                    itemId,
                    itemId,
                    row.Icon > 0 ? row.Icon : fallbackIcon,
                    title,
                    subtitle,
                    quantity,
                    isHq,
                    false,
                    rarity);
            }
        }

        return new ToastPayload(
            category,
            itemId,
            itemId,
            fallbackIcon,
            fallbackTitle,
            subtitle,
            quantity,
            isHq,
            false,
            defaultRarity);
    }
}
