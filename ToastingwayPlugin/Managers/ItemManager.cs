using Dalamud.Game.Inventory.InventoryEventArgTypes;
using Dalamud.Plugin.Services;

using Lumina.Excel.Sheets;

using Toastingway.Enums;
using Toastingway.Models;

namespace Toastingway;

public class ItemManager
{
    private readonly record struct ItemSnapshotKey(
        ToastCategory Category,
        uint BaseItemId,
        bool IsHq,
        bool IsCollectable);

    private static readonly (GameInventoryType Type, ToastCategory Category)[] MonitoredInventories =
    [
        (GameInventoryType.Inventory1, ToastCategory.Inventory),
        (GameInventoryType.Inventory2, ToastCategory.Inventory),
        (GameInventoryType.Inventory3, ToastCategory.Inventory),
        (GameInventoryType.Inventory4, ToastCategory.Inventory),
        (GameInventoryType.Currency, ToastCategory.Currency),
        (GameInventoryType.Crystals, ToastCategory.Crystals),
    ];

    private Dictionary<ItemSnapshotKey, long> previousTotals = [];
    private bool isBaselineReady;
    private bool isDirty;
    private float loginWarmupSeconds;

    public void OnInventoryChanged(IReadOnlyCollection<InventoryEventArgs> events)
    {
        this.isDirty = true;
    }

    public void OnLogin()
    {
        this.previousTotals.Clear();
        this.isBaselineReady = false;
        this.loginWarmupSeconds = 1.5f;
        this.isDirty = true;
    }

    public void OnLogout(int type, int code)
    {
        this.previousTotals.Clear();
        this.isBaselineReady = false;
        this.isDirty = false;
        this.loginWarmupSeconds = 0f;
    }

    public void InitializeIfLoggedIn()
    {
        this.TakeSnapshot(emitToasts: false);
        this.isBaselineReady = true;
        this.isDirty = false;
        this.loginWarmupSeconds = 0f;
    }

    public void OnFrameworkUpdate(IFramework framework)
    {
        if (!Service.ClientState.IsLoggedIn)
        {
            return;
        }

        if (this.loginWarmupSeconds > 0f)
        {
            this.loginWarmupSeconds -= (float)framework.UpdateDelta.TotalSeconds;
            if (this.isDirty || !this.isBaselineReady)
            {
                this.TakeSnapshot(emitToasts: false);
                this.isBaselineReady = true;
                this.isDirty = false;
            }

            return;
        }

        if (!this.isBaselineReady)
        {
            this.TakeSnapshot(emitToasts: false);
            this.isBaselineReady = true;
            this.isDirty = false;
            return;
        }

        if (this.isDirty)
        {
            this.isDirty = false;
            this.TakeSnapshot(emitToasts: true);
        }
    }

    private void TakeSnapshot(bool emitToasts)
    {
        var newTotals = new Dictionary<ItemSnapshotKey, long>();
        var representativeIds = emitToasts ? new Dictionary<ItemSnapshotKey, uint>() : null;

        foreach (var (inventoryType, category) in MonitoredInventories)
        {
            var items = Service.GameInventory.GetInventoryItems(inventoryType);
            foreach (var item in items)
            {
                if (item.IsEmpty || item.BaseItemId == 0 || item.Quantity <= 0)
                {
                    continue;
                }

                var key = new ItemSnapshotKey(category, item.BaseItemId, item.IsHq, item.IsCollectable);
                newTotals[key] = newTotals.GetValueOrDefault(key) + item.Quantity;
                representativeIds?.TryAdd(key, item.ItemId);
            }
        }

        if (emitToasts)
        {
            var itemSheet = Service.DataManager.GetExcelSheet<Item>();
            foreach (var (key, newQty) in newTotals)
            {
                var delta = newQty - this.previousTotals.GetValueOrDefault(key);
                if (delta <= 0 || !Service.Configuration.IsCategoryEnabled(key.Category))
                {
                    continue;
                }

                if (!itemSheet.TryGetRow(key.BaseItemId, out var excelItem))
                {
                    Service.PluginLog.Debug($"Couldn't find Lumina item row for base item {key.BaseItemId}.");
                    continue;
                }

                var title = excelItem.Name.ExtractText();
                if (string.IsNullOrWhiteSpace(title))
                {
                    title = $"Item #{key.BaseItemId}";
                }

                var subtitle = key.Category switch
                {
                    ToastCategory.Currency => "Currency",
                    ToastCategory.Crystals => "Crystals",
                    _ => key.IsHq
                        ? "High-Quality Item"
                        : key.IsCollectable
                            ? "Collectable Item"
                            : "Item Received",
                };

                var repItemId = representativeIds!.GetValueOrDefault(key, key.BaseItemId);
                var clampedQty = (uint)Math.Min(delta, uint.MaxValue);
                var payload = new ToastPayload(
                    key.Category,
                    repItemId,
                    key.BaseItemId,
                    excelItem.Icon,
                    title,
                    subtitle,
                    clampedQty,
                    key.IsHq,
                    key.IsCollectable,
                    excelItem.Rarity);

                Service.NotifierManager.RequestShowToast(payload);
            }
        }

        this.previousTotals = newTotals;
    }
}
