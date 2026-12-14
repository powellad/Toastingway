using Dalamud.Game.Inventory;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using Toastingway;
using Toastingway.Enums;
using Toastingway.Managers;
using Toastingway.Models;

namespace ToastingwayPlugin.Tests;

[TestClass]
public class ItemManagerTests
{
    private sealed class FakeItemInfoResolver(Dictionary<uint, ResolvedItemInfo> items) : IItemInfoResolver
    {
        public bool TryResolve(uint baseItemId, out ResolvedItemInfo info) =>
            items.TryGetValue(baseItemId, out info);
    }

    [TestMethod]
    public void AddedItems_BatchWithinSettleWindowAndFlushAfterCountdown()
    {
        var (manager, emitted, _) = CreateReadyManager();

        manager.ProcessAdded(GameInventoryType.Inventory1, new(5333, 2, IsHq: true));
        manager.Update(0.05f);
        manager.ProcessAdded(GameInventoryType.Inventory2, new(5333, 3, IsHq: true));

        Assert.AreEqual(0, emitted.Count);

        manager.Update(0.15f);

        Assert.AreEqual(1, emitted.Count);
        Assert.AreEqual(5333u, emitted[0].BaseItemId);
        Assert.AreEqual(5u, emitted[0].Quantity);
        Assert.IsTrue(emitted[0].IsHq);
        Assert.AreEqual("High-Quality Item", emitted[0].Subtitle);
        Assert.AreEqual("Mythril Ingot", emitted[0].Title);
    }

    [TestMethod]
    public void StorageWithdrawalAndStackSplit_NetOutToZeroWithoutToasting()
    {
        var (manager, emitted, _) = CreateReadyManager();

        // Retainer withdrawal: removed from RetainerPage1, added to Inventory1
        manager.ProcessRemoved(GameInventoryType.RetainerPage1, new(5333, 10));
        manager.ProcessAdded(GameInventoryType.Inventory1, new(5333, 10));
        manager.Update(0.20f);

        Assert.AreEqual(0, emitted.Count);

        // Stack split in inventory: slot A shrinks 20 to 12 (-8), slot B added with +8
        manager.ProcessChanged(GameInventoryType.Inventory1, new(5333, 20), new(5333, 12));
        manager.ProcessAdded(GameInventoryType.Inventory1, new(5333, 8));
        manager.Update(0.20f);

        Assert.AreEqual(0, emitted.Count);
    }

    [TestMethod]
    public void PartialAbsorption_EmitsOnlyNetPositiveGain()
    {
        var (manager, emitted, _) = CreateReadyManager();

        manager.ProcessRemoved(GameInventoryType.SaddleBag1, new(5333, 3));
        manager.ProcessAdded(GameInventoryType.Inventory1, new(5333, 8));
        manager.Update(0.20f);

        Assert.AreEqual(1, emitted.Count);
        Assert.AreEqual(5u, emitted[0].Quantity);
    }

    [TestMethod]
    public void GearEquipSwap_AcrossArmoryAndEquipped_EmitsNoFalseToasts()
    {
        var (manager, emitted, _) = CreateReadyManager();

        // Equipping item 7002 from ArmoryBody in place of currently-equipped item 7001
        manager.ProcessChanged(GameInventoryType.EquippedItems, new(7001, 1), new(7002, 1));
        manager.ProcessChanged(GameInventoryType.ArmoryBody, new(7002, 1), new(7001, 1));
        manager.Update(0.20f);

        Assert.AreEqual(0, emitted.Count);
    }

    [TestMethod]
    public void ComplexMove_IgnoresOwnedSourceAndToastsExternalSource()
    {
        var (manager, emitted, _) = CreateReadyManager();

        // Moving from SaddleBag to Inventory should not toast
        manager.ProcessMove(GameInventoryType.SaddleBag1, GameInventoryType.Inventory1, new(5333, 4));
        manager.Update(0.20f);
        Assert.AreEqual(0, emitted.Count);

        // Claiming attachment from Mail (non-owned) to Inventory should toast
        manager.ProcessMove(GameInventoryType.Mail, GameInventoryType.Inventory1, new(5333, 4));
        manager.Update(0.20f);
        Assert.AreEqual(1, emitted.Count);
        Assert.AreEqual(4u, emitted[0].Quantity);
    }

    [TestMethod]
    public void QualityAndCategorySubtitles_AndFallbackNames_FormatCorrectly()
    {
        var (manager, emitted, debugLogs) = CreateReadyManager();

        // HQ removal must not absorb NQ gain
        manager.ProcessRemoved(GameInventoryType.Inventory1, new(5333, 2, IsHq: true));
        manager.ProcessAdded(GameInventoryType.Inventory1, new(5333, 2, IsHq: false));

        manager.ProcessChanged(GameInventoryType.Currency, new(1, 1000), new(1, 1500));
        manager.ProcessAdded(GameInventoryType.Crystals, new(2, 12));
        manager.ProcessAdded(GameInventoryType.Inventory1, new(8000, 1, IsCollectable: true));
        manager.ProcessAdded(GameInventoryType.Inventory1, new(9000, 1));
        manager.ProcessAdded(GameInventoryType.Inventory1, new(999999, 1));

        manager.Update(0.20f);

        Assert.AreEqual(5, emitted.Count);
        Assert.AreEqual(1, debugLogs.Count);

        var byId = emitted.ToDictionary(p => p.BaseItemId);
        Assert.AreEqual("Item Received", byId[5333].Subtitle);
        Assert.AreEqual("Currency", byId[1].Subtitle);
        Assert.AreEqual(500u, byId[1].Quantity);
        Assert.AreEqual("Crystals", byId[2].Subtitle);
        Assert.AreEqual("Collectable Item", byId[8000].Subtitle);
        Assert.AreEqual("Item #9000", byId[9000].Title);
    }

    [TestMethod]
    public void WarmupAndLogout_SuppressAndClearPendingEvents()
    {
        var emitted = new List<ToastPayload>();
        var resolver = DefaultResolver();
        var manager = new ItemManager(emitted.Add, resolver, () => true);

        manager.ProcessAdded(GameInventoryType.Inventory1, new(5333, 5));
        manager.Update(1.0f);
        manager.Update(1.5f);
        Assert.AreEqual(0, emitted.Count);

        manager.ProcessAdded(GameInventoryType.Inventory1, new(5333, 5));
        manager.OnLogout(0, 0);
        manager.InitializeIfLoggedIn();
        manager.Update(0.5f);

        Assert.AreEqual(0, emitted.Count);
    }

    [TestMethod]
    public void NotifierManager_SpawnTestToasts_UsesResolvedMetadataAndFallback()
    {
        var config = new Configuration { NotifierProvider = NotifierProvider.Card };
        config.SetSaveHandler(_ => { });
        config.NormalizeAndMigrate();

        var resolver = new FakeItemInfoResolver(new()
        {
            [1] = new ResolvedItemInfo("Custom Gil Name", 12345, 1),
        });

        var queue = new ToastQueue();
        var cardManager = new CardToastManager(config, queue);
        var notifier = new NotifierManager(config, new ToastFilterManager(config), cardManager, resolver);

        notifier.SpawnTestToasts();

        Assert.AreEqual(5, queue.Pending.Count);
        Assert.AreEqual("Custom Gil Name", queue.Pending[0].Payload.Title);
        Assert.AreEqual(12345u, queue.Pending[0].Payload.IconId);
        Assert.AreEqual("Fire Shard", queue.Pending[1].Payload.Title);
    }

    private static (ItemManager Manager, List<ToastPayload> Emitted, List<string> DebugLogs) CreateReadyManager()
    {
        var emitted = new List<ToastPayload>();
        var debugLogs = new List<string>();
        var manager = new ItemManager(emitted.Add, DefaultResolver(), () => true, debugLogs.Add);
        manager.InitializeIfLoggedIn();
        return (manager, emitted, debugLogs);
    }

    private static FakeItemInfoResolver DefaultResolver() => new(new()
    {
        [1] = new ResolvedItemInfo("Gil", 65002, 1),
        [2] = new ResolvedItemInfo("Fire Shard", 20001, 1),
        [5333] = new ResolvedItemInfo("Mythril Ingot", 20801, 2),
        [7001] = new ResolvedItemInfo("Iron Cuirass", 30001, 1),
        [7002] = new ResolvedItemInfo("Steel Cuirass", 30002, 2),
        [8000] = new ResolvedItemInfo("Rare Collectable", 25000, 1),
        [9000] = new ResolvedItemInfo("   ", 25001, 1),
    });
}
