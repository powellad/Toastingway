using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.Inventory.InventoryEventArgTypes;
using Dalamud.Plugin.Services;

using Lumina.Excel.Sheets;

using Toastingway.Enums;
using Toastingway.Extensions;
using Toastingway.Models;

namespace Toastingway;

public class ItemManager
{
    private readonly record struct GainKey(
        ToastCategory Category,
        uint BaseItemId,
        bool IsHq,
        bool IsCollectable);

    private readonly record struct ItemIdentityKey(
        uint BaseItemId,
        bool IsHq,
        bool IsCollectable);

    private const float SettleWindowSeconds = 0.15f;
    private const float LoginWarmupDuration = 2.0f;

    private readonly Dictionary<GainKey, long> pendingGains = [];
    private readonly Dictionary<ItemIdentityKey, long> pendingRemovals = [];
    private readonly Dictionary<GainKey, uint> representativeItemIds = [];

    private bool hasPendingEvents;
    private float flushCountdownSeconds;
    private float loginWarmupSeconds = LoginWarmupDuration;

    public void OnInventoryChanged(IReadOnlyCollection<InventoryEventArgs> events)
    {
        if (!IsPlayerInWorld() || this.loginWarmupSeconds > 0f)
        {
            return;
        }

        foreach (var ev in events)
        {
            switch (ev)
            {
                case InventoryComplexEventArgs complex:
                    if (complex.SourceInventory.IsOwnedOrStorage())
                    {
                        continue;
                    }

                    if (complex.TargetInventory.GetActiveToastCategory() is { } moveCat &&
                        !complex.Item.IsEmpty &&
                        complex.Item.BaseItemId != 0 &&
                        complex.Item.Quantity > 0)
                    {
                        this.RecordGain(moveCat, complex.Item, complex.Item.Quantity);
                    }

                    break;

                case InventoryItemAddedArgs added:
                    if (added.Inventory.GetActiveToastCategory() is { } addCat &&
                        !added.Item.IsEmpty &&
                        added.Item.BaseItemId != 0 &&
                        added.Item.Quantity > 0)
                    {
                        this.RecordGain(addCat, added.Item, added.Item.Quantity);
                    }

                    break;

                case InventoryItemRemovedArgs removed:
                    if (removed.Inventory.IsOwnedOrStorage() &&
                        removed.Item.BaseItemId != 0 &&
                        removed.Item.Quantity > 0)
                    {
                        this.RecordRemoval(removed.Item, removed.Item.Quantity);
                    }

                    break;

                case InventoryItemChangedArgs changed:
                {
                    var oldItem = changed.OldItemState;
                    var newItem = changed.Item;

                    if (oldItem.BaseItemId == newItem.BaseItemId)
                    {
                        var diff = newItem.Quantity - oldItem.Quantity;
                        if (diff > 0 &&
                            changed.Inventory.GetActiveToastCategory() is { } chgCat &&
                            newItem.BaseItemId != 0)
                        {
                            this.RecordGain(chgCat, newItem, diff);
                        }
                        else if (diff < 0 &&
                                 changed.Inventory.IsOwnedOrStorage() &&
                                 oldItem.BaseItemId != 0)
                        {
                            this.RecordRemoval(oldItem, -diff);
                        }
                    }
                    else
                    {
                        if (oldItem.BaseItemId != 0 &&
                            oldItem.Quantity > 0 &&
                            changed.Inventory.IsOwnedOrStorage())
                        {
                            this.RecordRemoval(oldItem, oldItem.Quantity);
                        }

                        if (newItem.BaseItemId != 0 &&
                            newItem.Quantity > 0 &&
                            changed.Inventory.GetActiveToastCategory() is { } swapCat)
                        {
                            this.RecordGain(swapCat, newItem, newItem.Quantity);
                        }
                    }

                    break;
                }
            }
        }
    }

    public void OnLogin()
    {
        this.ClearPending();
        this.loginWarmupSeconds = LoginWarmupDuration;
    }

    public void OnLogout(int type, int code)
    {
        this.ClearPending();
        this.loginWarmupSeconds = LoginWarmupDuration;
    }

    public void InitializeIfLoggedIn()
    {
        this.ClearPending();
        this.loginWarmupSeconds = IsPlayerInWorld() ? 0f : LoginWarmupDuration;
    }

    public void OnFrameworkUpdate(IFramework framework)
    {
        if (!IsPlayerInWorld())
        {
            return;
        }

        var dt = (float)framework.UpdateDelta.TotalSeconds;
        if (this.loginWarmupSeconds > 0f)
        {
            this.loginWarmupSeconds = MathF.Max(0f, this.loginWarmupSeconds - dt);
            return;
        }

        if (!this.hasPendingEvents)
        {
            return;
        }

        this.flushCountdownSeconds -= dt;
        if (this.flushCountdownSeconds > 0f)
        {
            return;
        }

        this.FlushPending();
    }

    private void FlushPending()
    {
        var itemSheet = Service.DataManager.GetExcelSheet<Item>();

        foreach (var (gainKey, gainedQty) in this.pendingGains)
        {
            var idKey = new ItemIdentityKey(gainKey.BaseItemId, gainKey.IsHq, gainKey.IsCollectable);
            var removedQty = this.pendingRemovals.GetValueOrDefault(idKey);
            var absorbed = Math.Min(gainedQty, removedQty);
            if (absorbed > 0)
            {
                this.pendingRemovals[idKey] = removedQty - absorbed;
            }

            var netGain = gainedQty - absorbed;
            if (netGain <= 0)
            {
                continue;
            }

            if (!itemSheet.TryGetRow(gainKey.BaseItemId, out var excelItem))
            {
                Service.PluginLog.Debug($"Couldn't find Lumina item row for base item {gainKey.BaseItemId}.");
                continue;
            }

            var title = excelItem.Name.ExtractText();
            if (string.IsNullOrWhiteSpace(title))
            {
                title = $"Item #{gainKey.BaseItemId}";
            }

            var subtitle = gainKey.Category switch
            {
                ToastCategory.Currency => "Currency",
                ToastCategory.Crystals => "Crystals",
                _ => gainKey.IsHq
                    ? "High-Quality Item"
                    : gainKey.IsCollectable
                        ? "Collectable Item"
                        : "Item Received",
            };

            var repItemId = this.representativeItemIds.GetValueOrDefault(gainKey, gainKey.BaseItemId);
            var clampedQty = (uint)Math.Min(netGain, uint.MaxValue);
            var payload = new ToastPayload(
                gainKey.Category,
                repItemId,
                gainKey.BaseItemId,
                excelItem.Icon,
                title,
                subtitle,
                clampedQty,
                gainKey.IsHq,
                gainKey.IsCollectable,
                excelItem.Rarity);

            Service.NotifierManager.RequestShowToast(payload);
        }

        this.ClearPending();
    }

    private void RecordGain(ToastCategory category, GameInventoryItem item, int quantity)
    {
        if (quantity <= 0)
        {
            return;
        }

        var key = new GainKey(category, item.BaseItemId, item.IsHq, item.IsCollectable);
        this.pendingGains[key] = this.pendingGains.GetValueOrDefault(key) + quantity;
        this.representativeItemIds.TryAdd(key, item.ItemId);
        this.MarkPending();
    }

    private void RecordRemoval(GameInventoryItem item, int quantity)
    {
        if (quantity <= 0)
        {
            return;
        }

        var key = new ItemIdentityKey(item.BaseItemId, item.IsHq, item.IsCollectable);
        this.pendingRemovals[key] = this.pendingRemovals.GetValueOrDefault(key) + quantity;
        this.MarkPending();
    }

    private void MarkPending()
    {
        if (!this.hasPendingEvents)
        {
            this.hasPendingEvents = true;
            this.flushCountdownSeconds = SettleWindowSeconds;
        }
    }

    private void ClearPending()
    {
        this.pendingGains.Clear();
        this.pendingRemovals.Clear();
        this.representativeItemIds.Clear();
        this.hasPendingEvents = false;
        this.flushCountdownSeconds = 0f;
    }

    private static bool IsPlayerInWorld()
    {
        return Service.ClientState.IsLoggedIn &&
               Service.PlayerState.IsLoaded &&
               !Service.Condition[ConditionFlag.BetweenAreas] &&
               !Service.Condition[ConditionFlag.BetweenAreas51] &&
               !Service.Condition[ConditionFlag.LoggingOut];
    }
}
