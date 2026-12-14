using Dalamud.Game.Inventory;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using Toastingway.Enums;
using Toastingway.Extensions;

namespace ToastingwayPlugin.Tests;

[TestClass]
public class GameInventoryTypeExtensionsTests
{
    public static readonly (GameInventoryType Type, ToastCategory ExpectedCategory)[] ActiveInventoryTypes =
    [
        (GameInventoryType.Inventory1, ToastCategory.Inventory),
        (GameInventoryType.Inventory2, ToastCategory.Inventory),
        (GameInventoryType.Inventory3, ToastCategory.Inventory),
        (GameInventoryType.Inventory4, ToastCategory.Inventory),
        (GameInventoryType.EquippedItems, ToastCategory.Inventory),
        (GameInventoryType.ArmoryOffHand, ToastCategory.Inventory),
        (GameInventoryType.ArmoryHead, ToastCategory.Inventory),
        (GameInventoryType.ArmoryBody, ToastCategory.Inventory),
        (GameInventoryType.ArmoryHands, ToastCategory.Inventory),
        (GameInventoryType.ArmoryWaist, ToastCategory.Inventory),
        (GameInventoryType.ArmoryLegs, ToastCategory.Inventory),
        (GameInventoryType.ArmoryFeets, ToastCategory.Inventory),
        (GameInventoryType.ArmoryEar, ToastCategory.Inventory),
        (GameInventoryType.ArmoryNeck, ToastCategory.Inventory),
        (GameInventoryType.ArmoryWrist, ToastCategory.Inventory),
        (GameInventoryType.ArmoryRings, ToastCategory.Inventory),
        (GameInventoryType.ArmorySoulCrystal, ToastCategory.Inventory),
        (GameInventoryType.ArmoryMainHand, ToastCategory.Inventory),
        (GameInventoryType.Currency, ToastCategory.Currency),
        (GameInventoryType.Crystals, ToastCategory.Crystals),
    ];

    public static readonly GameInventoryType[] OwnedStorageTypes =
    [
        GameInventoryType.SaddleBag1,
        GameInventoryType.SaddleBag2,
        GameInventoryType.PremiumSaddleBag1,
        GameInventoryType.PremiumSaddleBag2,
        GameInventoryType.RetainerPage1,
        GameInventoryType.RetainerPage2,
        GameInventoryType.RetainerPage3,
        GameInventoryType.RetainerPage4,
        GameInventoryType.RetainerPage5,
        GameInventoryType.RetainerPage6,
        GameInventoryType.RetainerPage7,
        GameInventoryType.RetainerEquippedItems,
        GameInventoryType.RetainerGil,
        GameInventoryType.RetainerCrystals,
        GameInventoryType.RetainerMarket,
        GameInventoryType.FreeCompanyPage1,
        GameInventoryType.FreeCompanyPage2,
        GameInventoryType.FreeCompanyPage3,
        GameInventoryType.FreeCompanyPage4,
        GameInventoryType.FreeCompanyPage5,
        GameInventoryType.FreeCompanyGil,
        GameInventoryType.FreeCompanyCrystals,
        GameInventoryType.HandIn,
        GameInventoryType.BlockedItems,
        GameInventoryType.MailEdit,
        GameInventoryType.HousingExteriorAppearance,
        GameInventoryType.HousingExteriorAppearanceEdit,
        GameInventoryType.HousingExteriorPlacedItems,
        GameInventoryType.HousingExteriorPlacedItems2,
        GameInventoryType.HousingExteriorStoreroom,
        GameInventoryType.HousingExteriorStoreroom2,
        GameInventoryType.HousingInteriorAppearance,
        GameInventoryType.HousingInteriorAppearanceEdit,
        GameInventoryType.HousingInteriorPlacedItems1,
        GameInventoryType.HousingInteriorPlacedItems2,
        GameInventoryType.HousingInteriorPlacedItems3,
        GameInventoryType.HousingInteriorPlacedItems4,
        GameInventoryType.HousingInteriorPlacedItems5,
        GameInventoryType.HousingInteriorPlacedItems6,
        GameInventoryType.HousingInteriorPlacedItems7,
        GameInventoryType.HousingInteriorPlacedItems8,
        GameInventoryType.HousingInteriorPlacedItems9,
        GameInventoryType.HousingInteriorPlacedItems10,
        GameInventoryType.HousingInteriorPlacedItems11,
        GameInventoryType.HousingInteriorPlacedItems12,
        GameInventoryType.HousingInteriorStoreroom1,
        GameInventoryType.HousingInteriorStoreroom2,
        GameInventoryType.HousingInteriorStoreroom3,
        GameInventoryType.HousingInteriorStoreroom4,
        GameInventoryType.HousingInteriorStoreroom5,
        GameInventoryType.HousingInteriorStoreroom6,
        GameInventoryType.HousingInteriorStoreroom7,
        GameInventoryType.HousingInteriorStoreroom8,
        GameInventoryType.HousingInteriorStoreroom9,
        GameInventoryType.HousingInteriorStoreroom10,
        GameInventoryType.HousingInteriorStoreroom11,
    ];

    public static readonly GameInventoryType[] NonOwnedOrExcludedTypes =
    [
        GameInventoryType.Mail,
        GameInventoryType.KeyItems,
        GameInventoryType.Examine,
        GameInventoryType.Reclaim,
        GameInventoryType.ReconstructionBuyback,
        GameInventoryType.Cosmopouch1,
        GameInventoryType.Cosmopouch2,
        GameInventoryType.Invalid,
        GameInventoryType.Unknown2006,
        GameInventoryType.Unknown2008,
    ];

    public static IEnumerable<object[]> ActiveInventoryTestData() =>
        ActiveInventoryTypes.Select(x => new object[] { x.Type, x.ExpectedCategory });

    public static IEnumerable<object[]> OwnedStorageTestData() =>
        OwnedStorageTypes.Select(x => new object[] { x });

    public static IEnumerable<object[]> NonOwnedTestData() =>
        NonOwnedOrExcludedTypes.Select(x => new object[] { x });

    [DataTestMethod]
    [DynamicData(nameof(ActiveInventoryTestData), DynamicDataSourceType.Method)]
    public void ActiveInventoryTypes_ReturnExpectedCategoryAndAreOwned(
        GameInventoryType type,
        ToastCategory expectedCategory)
    {
        Assert.AreEqual(expectedCategory, type.GetActiveToastCategory());
        Assert.IsTrue(type.IsOwnedOrStorage(), $"{type} should be treated as owned/storage.");
    }

    [DataTestMethod]
    [DynamicData(nameof(OwnedStorageTestData), DynamicDataSourceType.Method)]
    public void OwnedStorageTypes_AreOwnedButNotActiveToastSources(GameInventoryType type)
    {
        Assert.IsNull(type.GetActiveToastCategory());
        Assert.IsTrue(type.IsOwnedOrStorage(), $"{type} should be treated as owned/storage.");
    }

    [DataTestMethod]
    [DynamicData(nameof(NonOwnedTestData), DynamicDataSourceType.Method)]
    public void NonOwnedOrExcludedTypes_AreNeitherActiveNorOwned(GameInventoryType type)
    {
        Assert.IsNull(type.GetActiveToastCategory());
        Assert.IsFalse(type.IsOwnedOrStorage(), $"{type} should not be treated as owned/storage.");
    }

    [TestMethod]
    public void AllDefinedGameInventoryTypes_AreExplicitlyClassified()
    {
        var activeSet = ActiveInventoryTypes.Select(x => x.Type).ToHashSet();
        var storageSet = OwnedStorageTypes.ToHashSet();
        var excludedSet = NonOwnedOrExcludedTypes.ToHashSet();

        Assert.AreEqual(ActiveInventoryTypes.Length, activeSet.Count);
        Assert.AreEqual(OwnedStorageTypes.Length, storageSet.Count);
        Assert.AreEqual(NonOwnedOrExcludedTypes.Length, excludedSet.Count);

        Assert.IsFalse(activeSet.Overlaps(storageSet));
        Assert.IsFalse(activeSet.Overlaps(excludedSet));
        Assert.IsFalse(storageSet.Overlaps(excludedSet));

        var classified = activeSet.Concat(storageSet).Concat(excludedSet).ToHashSet();
        var allDefined = Enum.GetValues<GameInventoryType>().ToHashSet();

        var missing = allDefined.Except(classified).OrderBy(x => (int)x).ToList();
        Assert.AreEqual(
0,
            missing.Count, $"Unclassified GameInventoryType values found: {string.Join(", ", missing.Select(m => $"{m} ({(int)m})"))}");

        var extra = classified.Except(allDefined).ToList();
        Assert.AreEqual(0, extra.Count);
    }
}
