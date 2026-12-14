namespace Toastingway.Managers;

public readonly record struct ResolvedItemInfo(
    string Name,
    uint IconId,
    byte Rarity);

public interface IItemInfoResolver
{
    bool TryResolve(uint baseItemId, out ResolvedItemInfo info);
}
