using Microsoft.VisualStudio.TestTools.UnitTesting;

using Toastingway;
using Toastingway.Enums;
using Toastingway.Managers;
using Toastingway.Models;

namespace ToastingwayPlugin.Tests;

[TestClass]
public class ToastFilterManagerTests
{
    [TestMethod]
    public void ShouldAllow_ReflectsConfiguredCategoryRules()
    {
        var config = new Configuration();
        config.SetSaveHandler(_ => { });
        config.NormalizeAndMigrate();

        var filter = new ToastFilterManager(config);

        var inventoryToast = new ToastPayload
        {
            Category = ToastCategory.Inventory,
            BaseItemId = 5333,
            Title = "Mythril Ingot",
        };
        var currencyToast = new ToastPayload
        {
            Category = ToastCategory.Currency,
            BaseItemId = 1,
            Title = "Gil",
        };

        Assert.IsTrue(filter.ShouldAllow(inventoryToast));
        Assert.IsTrue(filter.ShouldAllow(currencyToast));

        config.SetCategoryEnabled(ToastCategory.Inventory, false);

        Assert.IsFalse(filter.ShouldAllow(inventoryToast));
        Assert.IsTrue(filter.ShouldAllow(currencyToast));
    }

    [TestMethod]
    public void NotifierManager_FiltersBlockedCategoriesBeforeEnqueueingCard()
    {
        var config = new Configuration
        {
            NotifierProvider = NotifierProvider.Card,
        };
        config.SetSaveHandler(_ => { });
        config.NormalizeAndMigrate();
        config.SetCategoryEnabled(ToastCategory.Crystals, false);

        var filter = new ToastFilterManager(config);
        var queue = new ToastQueue();
        var cardManager = new CardToastManager(config, queue);
        var notifierManager = new NotifierManager(config, filter, cardManager);

        notifierManager.RequestShowToast(new ToastPayload
        {
            Category = ToastCategory.Crystals,
            BaseItemId = 2,
            Title = "Fire Shard",
            Quantity = 10,
        });

        notifierManager.RequestShowToast(ToastPayload.ForCommendation(2));

        Assert.AreEqual(1, queue.Pending.Count);
        Assert.AreEqual(ToastCategory.Commendation, queue.Pending[0].Payload.Category);
        Assert.AreEqual(2u, queue.Pending[0].Quantity);
    }
}
