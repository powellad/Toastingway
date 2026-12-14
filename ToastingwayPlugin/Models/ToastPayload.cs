using Toastingway.Enums;

namespace Toastingway.Models;

public readonly record struct ToastCoalesceKey(
    ToastCategory Category,
    uint BaseItemId,
    bool IsHq,
    bool IsCollectable);

public sealed record ToastPayload
{
    public const uint CommendationIconId = 2802;

    public required ToastCategory Category { get; init; }

    /// Unmodified Lumina Item sheet row ID (without HQ or collectable ID offsets).
    /// Zero for non-item toasts such as player commendations.
    public uint BaseItemId { get; init; }

    public uint IconId { get; init; }

    public required string Title { get; init; }

    public string Subtitle { get; init; } = string.Empty;

    public uint Quantity { get; init; } = 1;

    public bool IsHq { get; init; }

    public bool IsCollectable { get; init; }

    public byte Rarity { get; init; } = 1;

    public ToastCoalesceKey CoalesceKey => new(this.Category, this.BaseItemId, this.IsHq, this.IsCollectable);

    public static ToastPayload ForCommendation(uint quantity = 1) => new()
    {
        Category = ToastCategory.Commendation,
        BaseItemId = 0,
        IconId = CommendationIconId,
        Title = "Player Commendation",
        Subtitle = "Commendation",
        Quantity = quantity,
        Rarity = 1,
    };
}
