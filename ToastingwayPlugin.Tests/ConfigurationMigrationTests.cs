using Microsoft.VisualStudio.TestTools.UnitTesting;

using Newtonsoft.Json;

using Toastingway;
using Toastingway.Enums;

namespace ToastingwayPlugin.Tests;

[TestClass]
public class ConfigurationMigrationTests
{
    [TestMethod]
    public void NormalizeAndMigrate_MigratesLegacyV0FlagsAndStripsThemOnSerialize()
    {
        const string legacyJson = """
        {
          "Version": 0,
          "ShowInventory": false,
          "ShowCurrency": true,
          "ShowCrystals": false
        }
        """;

        var config = JsonConvert.DeserializeObject<Configuration>(legacyJson)!;
        var saveCount = 0;
        config.SetSaveHandler(_ => saveCount++);

        config.NormalizeAndMigrate();

        Assert.AreEqual(1, config.Version);
        Assert.AreEqual(1, saveCount);
        Assert.IsFalse(config.IsCategoryEnabled(ToastCategory.Inventory));
        Assert.IsTrue(config.IsCategoryEnabled(ToastCategory.Currency));
        Assert.IsFalse(config.IsCategoryEnabled(ToastCategory.Crystals));
        Assert.IsTrue(config.IsCategoryEnabled(ToastCategory.Commendation));

        var reserialized = JsonConvert.SerializeObject(config);
        Assert.IsFalse(reserialized.Contains("ShowInventory", StringComparison.Ordinal));
        Assert.IsFalse(reserialized.Contains("ShowCurrency", StringComparison.Ordinal));
        Assert.IsFalse(reserialized.Contains("ShowCrystals", StringComparison.Ordinal));
        Assert.IsFalse(reserialized.Contains("ShowCommendations", StringComparison.Ordinal));
    }

    [TestMethod]
    public void NormalizeAndMigrate_AlreadyNormalizedV1Config_DoesNotSaveAgain()
    {
        var config = new Configuration();
        config.SetSaveHandler(_ => { });
        config.NormalizeAndMigrate();

        var subsequentSaves = 0;
        config.SetSaveHandler(_ => subsequentSaves++);
        config.NormalizeAndMigrate();

        Assert.AreEqual(0, subsequentSaves);
    }

    [TestMethod]
    public void NormalizeAndMigrate_InvalidGrowthDirection_ResetsToUpAndSaves()
    {
        var config = new Configuration();
        config.SetSaveHandler(_ => { });
        config.NormalizeAndMigrate();

        config.Anchor.Growth = (GrowthDirection)999;
        var saveCount = 0;
        config.SetSaveHandler(_ => saveCount++);

        config.NormalizeAndMigrate();

        Assert.AreEqual(GrowthDirection.Up, config.Anchor.Growth);
        Assert.AreEqual(1, saveCount);
    }

    [TestMethod]
    public void SetCategoryEnabled_UpdatesRuleState()
    {
        var config = new Configuration();
        config.SetSaveHandler(_ => { });
        config.NormalizeAndMigrate();

        config.SetCategoryEnabled(ToastCategory.Crystals, false);
        Assert.IsFalse(config.IsCategoryEnabled(ToastCategory.Crystals));

        config.SetCategoryEnabled(ToastCategory.Crystals, true);
        Assert.IsTrue(config.IsCategoryEnabled(ToastCategory.Crystals));
    }

    [TestMethod]
    public void NewConfiguration_DefaultsToCardProvider_WhileLegacyConfigPreservesSavedProvider()
    {
        var fresh = new Configuration();
        Assert.AreEqual(NotifierProvider.Card, fresh.NotifierProvider);

        const string legacyJson = """
        {
          "Version": 0,
          "NotifierProvider": 0
        }
        """;

        var migrated = JsonConvert.DeserializeObject<Configuration>(legacyJson)!;
        migrated.SetSaveHandler(_ => { });
        migrated.NormalizeAndMigrate();

        Assert.AreEqual(NotifierProvider.InGame, migrated.NotifierProvider);
    }
}
