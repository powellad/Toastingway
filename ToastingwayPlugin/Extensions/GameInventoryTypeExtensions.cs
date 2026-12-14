using Toastingway.Enums;

namespace Toastingway.Extensions;

public static class GameInventoryTypeExtensions
{
    extension(GameInventoryType type)
    {
        public ToastCategory? GetActiveToastCategory() => type switch
        {
            (>= GameInventoryType.Inventory1 and <= GameInventoryType.Inventory4)
                or GameInventoryType.EquippedItems
                or (>= GameInventoryType.ArmoryOffHand and <= GameInventoryType.ArmoryMainHand) => ToastCategory.Inventory,
            GameInventoryType.Currency => ToastCategory.Currency,
            GameInventoryType.Crystals => ToastCategory.Crystals,
            _ => null,
        };

        public bool IsOwnedOrStorage() =>
            type.GetActiveToastCategory() is not null || type is
                (>= GameInventoryType.SaddleBag1 and <= GameInventoryType.PremiumSaddleBag2)
                or (>= GameInventoryType.RetainerPage1 and <= GameInventoryType.RetainerMarket)
                or (>= GameInventoryType.FreeCompanyPage1 and <= GameInventoryType.FreeCompanyCrystals)
                or (>= GameInventoryType.HousingExteriorAppearance and <= GameInventoryType.HousingExteriorStoreroom2)
                or GameInventoryType.HandIn
                or GameInventoryType.BlockedItems
                or GameInventoryType.MailEdit
                or GameInventoryType.HousingExteriorAppearanceEdit
                or GameInventoryType.HousingInteriorAppearanceEdit;
    }
}
