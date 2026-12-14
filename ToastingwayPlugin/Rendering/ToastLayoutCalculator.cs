using System.Numerics;

using Dalamud.Bindings.ImGui;

using Toastingway.Enums;
using Toastingway.Models;

namespace Toastingway.Rendering;

public static class ToastLayoutCalculator
{
    public static float ClampScale(float scale) => Math.Clamp(scale, 0.5f, 2.5f);

    public static Vector2 GetScaledCardSize(ToastAnchorConfig anchor) =>
        anchor.CardSize * ClampScale(anchor.Scale);

    public static Vector2 ResolveAnchorPosition(ToastAnchorConfig anchor)
    {
        var vp = ImGui.GetMainViewport();
        return ResolveAnchorPosition(anchor, vp.WorkPos, vp.WorkSize);
    }

    public static Vector2 ResolveAnchorPosition(ToastAnchorConfig anchor, Vector2 workPos, Vector2 workSize)
    {
        var cardSize = GetScaledCardSize(anchor);

        if (anchor.Position.X < 0f || anchor.Position.Y < 0f)
        {
            anchor.Position = workPos + new Vector2(workSize.X * 0.70f, workSize.Y * 0.72f);
        }

        var maxX = MathF.Max(workPos.X, (workPos.X + workSize.X) - cardSize.X);
        var maxY = MathF.Max(workPos.Y, (workPos.Y + workSize.Y) - cardSize.Y);

        return new Vector2(
            Math.Clamp(anchor.Position.X, workPos.X, maxX),
            Math.Clamp(anchor.Position.Y, workPos.Y, maxY));
    }

    public static Vector2 GetStepOffset(GrowthDirection direction, Vector2 scaledSize, float scaledSpacing)
    {
        return direction switch
        {
            GrowthDirection.Down => new Vector2(0f, scaledSize.Y + scaledSpacing),
            _ => new Vector2(0f, -(scaledSize.Y + scaledSpacing)),
        };
    }

    public static Vector2 GetEntranceOffset(GrowthDirection direction)
    {
        return direction switch
        {
            GrowthDirection.Down => new Vector2(0f, -16f),
            _ => new Vector2(0f, 16f),
        };
    }
}
