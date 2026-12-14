using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using Toastingway.Enums;
using Toastingway.Managers;
using Toastingway.Models;
using Toastingway.Rendering;

namespace ToastingwayPlugin.Tests;

[TestClass]
public class ToastQueueAndLifecycleTests
{
    [TestMethod]
    public void Enqueue_CoalescesMatchingPendingPayloads()
    {
        var queue = new ToastQueue();
        var first = CreateItemPayload(100, quantity: 3, isHq: true);
        var second = CreateItemPayload(100, quantity: 5, isHq: true);

        queue.Enqueue(first, 4f);
        queue.Enqueue(second, 4f);

        Assert.AreEqual(1, queue.Pending.Count);
        Assert.AreEqual(8u, queue.Pending[0].Quantity);
    }

    [TestMethod]
    public void Enqueue_DoesNotCoalesceDifferentQualityOrCollectableState()
    {
        var queue = new ToastQueue();

        queue.Enqueue(CreateItemPayload(100, quantity: 1, isHq: false, isCollectable: false), 4f);
        queue.Enqueue(CreateItemPayload(100, quantity: 1, isHq: true, isCollectable: false), 4f);
        queue.Enqueue(CreateItemPayload(100, quantity: 1, isHq: false, isCollectable: true), 4f);

        Assert.AreEqual(3, queue.Pending.Count);
    }

    [TestMethod]
    public void Enqueue_CoalescesIntoNonExitingActiveToastAndResetsTimers()
    {
        var anchor = new ToastAnchorConfig { HoldSeconds = 5f, FadeInSeconds = 0f };
        var queue = new ToastQueue();

        queue.Enqueue(CreateItemPayload(200, quantity: 2), anchor.HoldSeconds);
        queue.PromotePending(anchor);

        var activeCard = queue.Active[0];
        activeCard.Phase = ToastLifecyclePhase.Active;
        activeCard.HoldRemaining = 1.0f;
        activeCard.PulseTimer = 0.0f;
        activeCard.SheenProgress = 0.9f;

        queue.Enqueue(CreateItemPayload(200, quantity: 4), anchor.HoldSeconds);

        Assert.AreEqual(0, queue.Pending.Count);
        Assert.AreEqual(1, queue.Active.Count);
        Assert.AreEqual(6u, activeCard.Quantity);
        Assert.AreEqual(5f, activeCard.HoldRemaining, 0.001f);
        Assert.AreEqual(1f, activeCard.PulseTimer, 0.001f);
        Assert.AreEqual(0f, activeCard.SheenProgress, 0.001f);
    }

    [TestMethod]
    public void Enqueue_DoesNotCoalesceIntoExitingToast()
    {
        var anchor = new ToastAnchorConfig { HoldSeconds = 4f };
        var queue = new ToastQueue();

        queue.Enqueue(CreateItemPayload(200, quantity: 2), anchor.HoldSeconds);
        queue.PromotePending(anchor);
        queue.Active[0].Phase = ToastLifecyclePhase.Exiting;

        queue.Enqueue(CreateItemPayload(200, quantity: 3), anchor.HoldSeconds);

        Assert.AreEqual(1, queue.Active.Count);
        Assert.AreEqual(2u, queue.Active[0].Quantity);
        Assert.AreEqual(1, queue.Pending.Count);
        Assert.AreEqual(3u, queue.Pending[0].Quantity);
    }

    [TestMethod]
    public void PromotePending_RespectsMaxActiveToastsCap()
    {
        var anchor = new ToastAnchorConfig { MaxActiveToasts = 2, HoldSeconds = 4f };
        var queue = new ToastQueue();

        queue.Enqueue(CreateItemPayload(1, 1), anchor.HoldSeconds);
        queue.Enqueue(CreateItemPayload(2, 1), anchor.HoldSeconds);
        queue.Enqueue(CreateItemPayload(3, 1), anchor.HoldSeconds);

        queue.PromotePending(anchor);

        Assert.AreEqual(2, queue.Active.Count);
        Assert.AreEqual(1, queue.Pending.Count);

        queue.RemoveActiveAt(0);
        queue.PromotePending(anchor);

        Assert.AreEqual(2, queue.Active.Count);
        Assert.AreEqual(0, queue.Pending.Count);
    }

    [TestMethod]
    public void Animator_TransitionsThroughPhasesAndPausesOnHover()
    {
        var anchor = new ToastAnchorConfig
        {
            FadeInSeconds = 0.2f,
            HoldSeconds = 1.0f,
            FadeOutSeconds = 0.4f,
        };
        var queue = new ToastQueue();

        queue.Enqueue(CreateItemPayload(50, 1), anchor.HoldSeconds);
        queue.PromotePending(anchor);
        var card = queue.Active[0];

        Assert.IsTrue(ToastAnimator.UpdateCard(card, new Vector2(100, 200), new Vector2(0, 16), 0.1f, anchor, pauseOnHover: true));
        Assert.AreEqual(ToastLifecyclePhase.Entering, card.Phase);
        Assert.AreEqual(0.5f, card.Opacity, 0.01f);

        Assert.IsTrue(ToastAnimator.UpdateCard(card, new Vector2(100, 200), new Vector2(0, 16), 0.15f, anchor, pauseOnHover: true));
        Assert.AreEqual(ToastLifecyclePhase.Active, card.Phase);
        Assert.AreEqual(1.0f, card.Opacity, 0.01f);

        card.IsHovered = true;
        Assert.IsTrue(ToastAnimator.UpdateCard(card, new Vector2(100, 200), new Vector2(0, 16), 0.8f, anchor, pauseOnHover: true));
        Assert.AreEqual(ToastLifecyclePhase.Active, card.Phase);
        Assert.AreEqual(1.0f, card.HoldRemaining, 0.01f);

        card.IsHovered = false;
        Assert.IsTrue(ToastAnimator.UpdateCard(card, new Vector2(100, 200), new Vector2(0, 16), 1.05f, anchor, pauseOnHover: true));
        Assert.AreEqual(ToastLifecyclePhase.Exiting, card.Phase);

        Assert.IsFalse(ToastAnimator.UpdateCard(card, new Vector2(100, 200), new Vector2(0, 16), 0.45f, anchor, pauseOnHover: true));
    }

    [TestMethod]
    public void LayoutCalculator_InitializesDefaultPositionAndClampsToViewport()
    {
        var anchor = new ToastAnchorConfig
        {
            Position = new Vector2(-1f, -1f),
            CardSize = new Vector2(200f, 50f),
            Scale = 1.0f,
        };

        var resolvedDefault = ToastLayoutCalculator.ResolveAnchorPosition(
            anchor,
            workPos: new Vector2(0f, 0f),
            workSize: new Vector2(1000f, 1000f));

        Assert.AreEqual(new Vector2(700f, 720f), resolvedDefault);

        anchor.Position = new Vector2(5000f, 5000f);
        var clamped = ToastLayoutCalculator.ResolveAnchorPosition(
            anchor,
            workPos: new Vector2(0f, 0f),
            workSize: new Vector2(1000f, 1000f));

        Assert.AreEqual(new Vector2(800f, 950f), clamped);
    }

    private static ToastPayload CreateItemPayload(
        uint baseItemId,
        uint quantity,
        bool isHq = false,
        bool isCollectable = false) => new()
    {
        Category = ToastCategory.Inventory,
        BaseItemId = baseItemId,
        IconId = 20000,
        Title = $"Item {baseItemId}",
        Subtitle = "Item Received",
        Quantity = quantity,
        IsHq = isHq,
        IsCollectable = isCollectable,
    };
}
