using Microsoft.VisualStudio.TestTools.UnitTesting;

using Toastingway;
using Toastingway.Enums;
using Toastingway.Managers;
using Toastingway.Models;
using Toastingway.Notifiers;

namespace ToastingwayPlugin.Tests;

[TestClass]
public class CardToastNotifierTests
{
    [TestMethod]
    public void ShowToast_EnqueuesValidPayloadIntoCardToastManager()
    {
        var config = new Configuration { NotifierProvider = NotifierProvider.Card };
        var queue = new ToastQueue();
        var cardManager = new CardToastManager(config, queue);
        var notifier = new CardToastNotifier(cardManager);

        notifier.ShowToast(new ToastPayload
        {
            Category = ToastCategory.Inventory,
            BaseItemId = 5333,
            Title = "Mythril Ingot",
            Quantity = 2,
        });

        Assert.AreEqual(1, queue.Pending.Count);
        Assert.AreEqual("Mythril Ingot", queue.Pending[0].Payload.Title);
        Assert.AreEqual(2u, queue.Pending[0].Quantity);
    }

    [TestMethod]
    public void ShowToast_SkipsEmptyOrWhitespaceTitleViaBaseNotifierGuard()
    {
        var config = new Configuration { NotifierProvider = NotifierProvider.Card };
        var queue = new ToastQueue();
        var cardManager = new CardToastManager(config, queue);
        var notifier = new CardToastNotifier(cardManager);

        notifier.ShowToast(new ToastPayload { Category = ToastCategory.Inventory, Title = string.Empty, Quantity = 1 });
        notifier.ShowToast(new ToastPayload { Category = ToastCategory.Inventory, Title = "   ", Quantity = 1 });

        Assert.IsTrue(queue.IsEmpty);
    }

    [TestMethod]
    public void NotifierManager_DispatchesCardProviderThroughCardToastNotifier()
    {
        var config = new Configuration { NotifierProvider = NotifierProvider.Card };
        config.NormalizeAndMigrate();
        var filterManager = new ToastFilterManager(config);
        var queue = new ToastQueue();
        var cardManager = new CardToastManager(config, queue);
        var notifierManager = new NotifierManager(config, filterManager, cardManager);

        notifierManager.RequestShowToast(new ToastPayload
        {
            Category = ToastCategory.Currency,
            BaseItemId = 1,
            Title = "Gil",
            Quantity = 500,
        });
        notifierManager.RequestShowToast(new ToastPayload
        {
            Category = ToastCategory.Currency,
            BaseItemId = 1,
            Title = "   ",
            Quantity = 500,
        });

        Assert.AreEqual(1, queue.Pending.Count);
        Assert.AreEqual("Gil", queue.Pending[0].Payload.Title);
        Assert.AreEqual(500u, queue.Pending[0].Quantity);
    }
}
