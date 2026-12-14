using Microsoft.VisualStudio.TestTools.UnitTesting;

using Toastingway.Enums;
using Toastingway.Managers;
using Toastingway.Models;

namespace ToastingwayPlugin.Tests;

[TestClass]
public class CommendationTrackerTests
{
    [TestMethod]
    public void Update_AbsorbsInitialCountDuringWarmupThenEmitsPositiveDeltas()
    {
        var emitted = new List<ToastPayload>();
        const bool inWorld = true;
        short commendations = 42;

        var tracker = new CommendationTracker(
            emitted.Add,
            () => inWorld,
            () => commendations);

        // Inside the login warmup, 42 to 45 is the initial load and must not fire
        tracker.Update(1.0f);
        commendations = 45;
        tracker.Update(1.0f);

        Assert.AreEqual(0, emitted.Count);

        commendations = 47;
        tracker.Update(0.1f);

        Assert.AreEqual(1, emitted.Count);
        Assert.AreEqual(ToastCategory.Commendation, emitted[0].Category);
        Assert.AreEqual(2u, emitted[0].Quantity);

        tracker.Update(0.1f);
        Assert.AreEqual(1, emitted.Count);
    }

    [TestMethod]
    public void OnLoginAndOnLogout_ResetBaselineAndRestoreWarmup()
    {
        var emitted = new List<ToastPayload>();
        short commendations = 10;

        var tracker = new CommendationTracker(
            emitted.Add,
            () => true,
            () => commendations);

        tracker.InitializeIfLoggedIn();

        commendations = 11;
        tracker.Update(0.1f);
        Assert.AreEqual(1, emitted.Count);

        tracker.OnLogout(0, 0);
        tracker.OnLogin();
        commendations = 500;

        tracker.Update(1.0f);
        tracker.Update(1.0f);
        tracker.Update(0.1f);

        // Character switch must not produce a +489 toast
        Assert.AreEqual(1, emitted.Count);

        commendations = 501;
        tracker.Update(0.1f);
        Assert.AreEqual(2, emitted.Count);
        Assert.AreEqual(1u, emitted[1].Quantity);
    }

    [TestMethod]
    public void Update_IgnoresUpdatesWhenNotInWorldOrNegativeCount()
    {
        var emitted = new List<ToastPayload>();
        var inWorld = false;
        short commendations = 10;

        var tracker = new CommendationTracker(
            emitted.Add,
            () => inWorld,
            () => commendations);

        tracker.Update(3.0f);
        commendations = 15;
        tracker.Update(0.5f);
        Assert.AreEqual(0, emitted.Count);

        inWorld = true;
        commendations = -1;
        tracker.Update(3.0f);
        Assert.AreEqual(0, emitted.Count);
    }
}
