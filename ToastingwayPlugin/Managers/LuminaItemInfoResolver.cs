using Lumina.Excel.Sheets;

namespace Toastingway.Managers;

public sealed class LuminaItemInfoResolver : IItemInfoResolver
{
    public bool TryResolve(uint baseItemId, out ResolvedItemInfo info)
    {
        var itemSheet = Service.DataManager.GetExcelSheet<Item>();
        if (itemSheet.TryGetRow(baseItemId, out var row))
        {
            info = new ResolvedItemInfo(row.Name.ExtractText(), row.Icon, row.Rarity);
            return true;
        }

        info = default;
        return false;
    }
}
