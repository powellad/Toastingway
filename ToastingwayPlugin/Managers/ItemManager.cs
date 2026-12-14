using Dalamud.Game.Inventory.InventoryEventArgTypes;
using Dalamud.Plugin.Services;

using Toastingway.Enums;
using Toastingway.Extensions;
using Toastingway.Models;

namespace Toastingway.Managers;

public sealed class ItemManager : ISessionTracker
{
    internal readonly record struct ItemSnapshot(
        uint BaseItemId,
        int Quantity,
        bool IsHq = false,
        bool IsCollectable = false)
    {
        public bool HasValidItem => this.BaseItemId != 0 && this.Quantity > 0;

        public static ItemSnapshot From(GameInventoryItem item) =>
            new(item.BaseItemId, item.Quantity, item.IsHq, item.IsCollectable);
    }

    private readonly record struct GainKey(
        ToastCategory Category,
        uint BaseItemId,
        bool IsHq,
        bool IsCollectable);

    private readonly record struct ItemIdentityKey(
        uint BaseItemId,
        bool IsHq,
        bool IsCollectable);

    internal const float SettleWindowSeconds = 0.15f;
    internal const float LoginWarmupDuration = 2.0f;

    private readonly Action<ToastPayload> emitToast;
    private readonly IItemInfoResolver itemResolver;
    private readonly Func<bool> isPlayerInWorld;
    private readonly Action<string>? logDebug;

    private readonly Dictionary<GainKey, long> pendingGains = [];
    private readonly Dictionary<ItemIdentityKey, long> pendingRemovals = [];

    private bool hasPendingEvents;
    private float flushCountdownSeconds;
    private float loginWarmupSeconds = LoginWarmupDuration;

    public ItemManager(
        Action<ToastPayload> emitToast,
        IItemInfoResolver itemResolver,
        Func<bool> isPlayerInWorld,
        Action<string>? logDebug = null)
    {
        this.emitToast = emitToast;
        this.itemResolver = itemResolver;
        this.isPlayerInWorld = isPlayerInWorld;
        this.logDebug = logDebug;
    }

    private bool CanAcceptEvents => this.isPlayerInWorld() && this.loginWarmupSeconds <= 0f;

    public void OnInventoryChanged(IReadOnlyCollection<InventoryEventArgs> events)
    {
        if (!this.CanAcceptEvents)
        {
            return;
        }

        foreach (var ev in events)
        {
            switch (ev)
            {
                case InventoryComplexEventArgs { Item.IsEmpty: false } complex:
                    this.ProcessMove(complex.SourceInventory, complex.TargetInventory, ItemSnapshot.From(complex.Item));
                    break;

                case InventoryItemAddedArgs { Item.IsEmpty: false } added:
                    this.ProcessAdded(added.Inventory, ItemSnapshot.From(added.Item));
                    break;

                case InventoryItemRemovedArgs removed:
                    this.ProcessRemoved(removed.Inventory, ItemSnapshot.From(removed.Item));
                    break;

                case InventoryItemChangedArgs changed:
                    this.ProcessChanged(
                        changed.Inventory,
                        ItemSnapshot.From(changed.OldItemState),
                        ItemSnapshot.From(changed.Item));
                    break;
            }
        }
    }

    internal void ProcessMove(GameInventoryType sourceInventory, GameInventoryType targetInventory, ItemSnapshot item)
    {
        if (!this.CanAcceptEvents || sourceInventory.IsOwnedOrStorage())
        {
            return;
        }

        if (targetInventory.GetActiveToastCategory() is { } category && item.HasValidItem)
        {
            this.RecordGain(category, item, item.Quantity);
        }
    }

    internal void ProcessAdded(GameInventoryType inventory, ItemSnapshot item)
    {
        if (!this.CanAcceptEvents)
        {
            return;
        }

        if (inventory.GetActiveToastCategory() is { } category && item.HasValidItem)
        {
            this.RecordGain(category, item, item.Quantity);
        }
    }

    internal void ProcessRemoved(GameInventoryType inventory, ItemSnapshot item)
    {
        if (!this.CanAcceptEvents)
        {
            return;
        }

        if (inventory.IsOwnedOrStorage() && item.HasValidItem)
        {
            this.RecordRemoval(item, item.Quantity);
        }
    }

    internal void ProcessChanged(GameInventoryType inventory, ItemSnapshot oldItem, ItemSnapshot newItem)
    {
        if (!this.CanAcceptEvents)
        {
            return;
        }

        if (oldItem.BaseItemId == newItem.BaseItemId)
        {
            var diff = newItem.Quantity - oldItem.Quantity;
            if (diff > 0 &&
                inventory.GetActiveToastCategory() is { } category &&
                newItem.BaseItemId != 0)
            {
                this.RecordGain(category, newItem, diff);
            }
            else if (diff < 0 &&
                     inventory.IsOwnedOrStorage() &&
                     oldItem.BaseItemId != 0)
            {
                this.RecordRemoval(oldItem, -diff);
            }
        }
        else
        {
            if (oldItem.HasValidItem && inventory.IsOwnedOrStorage())
            {
                this.RecordRemoval(oldItem, oldItem.Quantity);
            }

            if (newItem.HasValidItem && inventory.GetActiveToastCategory() is { } category)
            {
                this.RecordGain(category, newItem, newItem.Quantity);
            }
        }
    }

    public void OnLogin() => this.Reset();

    public void OnLogout(int type, int code) => this.Reset();

    public void InitializeIfLoggedIn()
    {
        this.ClearPending();
        this.loginWarmupSeconds = this.isPlayerInWorld() ? 0f : LoginWarmupDuration;
    }

    public void OnFrameworkUpdate(IFramework framework)
    {
        this.Update((float)framework.UpdateDelta.TotalSeconds);
    }

    internal void Update(float deltaSeconds)
    {
        if (!this.isPlayerInWorld())
        {
            return;
        }

        if (this.loginWarmupSeconds > 0f)
        {
            this.loginWarmupSeconds = MathF.Max(0f, this.loginWarmupSeconds - deltaSeconds);
            return;
        }

        if (!this.hasPendingEvents)
        {
            return;
        }

        this.flushCountdownSeconds -= deltaSeconds;
        if (this.flushCountdownSeconds > 0f)
        {
            return;
        }

        this.FlushPending();
    }

    private void FlushPending()
    {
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

            if (!this.itemResolver.TryResolve(gainKey.BaseItemId, out var excelItem))
            {
                this.logDebug?.Invoke($"Couldn't find Lumina item row for base item {gainKey.BaseItemId}.");
                continue;
            }

            var title = string.IsNullOrWhiteSpace(excelItem.Name)
                ? $"Item #{gainKey.BaseItemId}"
                : excelItem.Name;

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

            var clampedQty = (uint)Math.Min(netGain, uint.MaxValue);
            var payload = new ToastPayload
            {
                Category = gainKey.Category,
                BaseItemId = gainKey.BaseItemId,
                IconId = excelItem.IconId,
                Title = title,
                Subtitle = subtitle,
                Quantity = clampedQty,
                IsHq = gainKey.IsHq,
                IsCollectable = gainKey.IsCollectable,
                Rarity = excelItem.Rarity,
            };

            this.emitToast(payload);
        }

        this.ClearPending();
    }

    private void RecordGain(ToastCategory category, ItemSnapshot item, int quantity)
    {
        if (quantity <= 0)
        {
            return;
        }

        var key = new GainKey(category, item.BaseItemId, item.IsHq, item.IsCollectable);
        this.pendingGains[key] = this.pendingGains.GetValueOrDefault(key) + quantity;
        this.MarkPending();
    }

    private void RecordRemoval(ItemSnapshot item, int quantity)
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

    private void Reset()
    {
        this.ClearPending();
        this.loginWarmupSeconds = LoginWarmupDuration;
    }

    private void ClearPending()
    {
        this.pendingGains.Clear();
        this.pendingRemovals.Clear();
        this.hasPendingEvents = false;
        this.flushCountdownSeconds = 0f;
    }
}
