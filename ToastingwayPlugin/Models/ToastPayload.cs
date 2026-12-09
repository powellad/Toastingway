using Toastingway.Enums;

namespace Toastingway.Models;

public readonly record struct ToastCoalesceKey(
    ToastCategory Category,
    uint BaseItemId,
    bool IsHq,
    bool IsCollectable);

public sealed record ToastPayload(
    ToastCategory Category,
    uint ItemId,
    uint BaseItemId,
    uint IconId,
    string Title,
    string Subtitle,
    uint Quantity,
    bool IsHq,
    bool IsCollectable,
    byte Rarity)
{
    public ToastCoalesceKey CoalesceKey => new(this.Category, this.BaseItemId, this.IsHq, this.IsCollectable);
}
