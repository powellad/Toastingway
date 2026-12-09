using System.Numerics;

using Toastingway.Enums;

namespace Toastingway.Models;

[Serializable]
public class ToastAnchorConfig
{
    public Vector2 Position { get; set; } = new(-1f, -1f);

    public GrowthDirection Growth { get; set; } = GrowthDirection.Up;

    public int MaxActiveToasts { get; set; } = 5;

    public Vector2 CardSize { get; set; } = new(276f, 52f);

    public float Scale { get; set; } = 1.0f;

    public float Spacing { get; set; } = 6.0f;

    public float FadeInSeconds { get; set; } = 0.20f;

    public float HoldSeconds { get; set; } = 4.0f;

    public float FadeOutSeconds { get; set; } = 0.45f;

    public bool ShowSheenAndGlow { get; set; } = true;
}
