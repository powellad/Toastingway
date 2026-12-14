using System.Numerics;

using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface.Textures;

using Toastingway.Enums;
using Toastingway.Models;

namespace Toastingway.Rendering;

public static class ToastCardRenderer
{
    private const ImGuiWindowFlags BaseWindowFlags =
        ImGuiWindowFlags.NoTitleBar |
        ImGuiWindowFlags.NoResize |
        ImGuiWindowFlags.NoMove |
        ImGuiWindowFlags.NoScrollbar |
        ImGuiWindowFlags.NoScrollWithMouse |
        ImGuiWindowFlags.NoCollapse |
        ImGuiWindowFlags.NoBackground |
        ImGuiWindowFlags.NoSavedSettings |
        ImGuiWindowFlags.NoFocusOnAppearing |
        ImGuiWindowFlags.NoNav;

    private static readonly Vector4 BackdropColor = new(0.11f, 0.11f, 0.14f, 0.94f);
    private static readonly Vector4 IconBackdropColor = new(0.05f, 0.05f, 0.07f, 0.9f);
    private static readonly Vector4 QuantityColor = new(0.98f, 0.96f, 0.88f, 1f);
    private static readonly Vector4 SubtitleColor = new(0.72f, 0.74f, 0.79f, 0.95f);
    private static readonly Vector4 ShadowStrongColor = new(0f, 0f, 0f, 0.85f);
    private static readonly Vector4 ShadowSoftColor = new(0f, 0f, 0f, 0.75f);

    private readonly record struct CardDrawContext(
        ImDrawListPtr DrawList,
        Vector2 Pos,
        Vector2 Max,
        Vector2 Size,
        float Scale,
        float Alpha,
        float PulseBoost,
        Vector4 TitleColor,
        Vector4 AccentColor,
        Vector4 BorderColor);

    public static void DrawCard(ToastInstance card, ToastAnchorConfig anchor, Configuration config)
    {
        var scale = ToastLayoutCalculator.ClampScale(anchor.Scale);
        var cardSize = anchor.CardSize * scale;
        var pos = card.CurrentPos;

        var isClickThrough = config.ClickThrough == ClickThroughMode.Always ||
                             (config.ClickThrough == ClickThroughMode.InCombat && Service.Condition[ConditionFlag.InCombat]);

        ImGui.SetNextWindowPos(pos, ImGuiCond.Always);
        ImGui.SetNextWindowSize(cardSize, ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);

        var flags = isClickThrough ? BaseWindowFlags | ImGuiWindowFlags.NoInputs : BaseWindowFlags;

        if (ImGui.Begin($"##ToastingwayCard_{card.Id}", flags))
        {
            HandleInteraction(card, pos, cardSize, isClickThrough, config.RightClickDismiss);

            var ctx = CreateDrawContext(card, pos, cardSize, scale);
            DrawOuterGlow(in ctx, card);
            DrawBackdrop(in ctx);
            var iconRight = DrawIcon(in ctx, card.Payload);
            DrawText(in ctx, card, iconRight);
            DrawSheen(in ctx, card.SheenProgress);
        }

        ImGui.End();
        ImGui.PopStyleVar(2);
    }

    private static void HandleInteraction(
        ToastInstance card,
        Vector2 pos,
        Vector2 cardSize,
        bool isClickThrough,
        bool rightClickDismiss)
    {
        if (isClickThrough)
        {
            card.IsHovered = false;
            return;
        }

        ImGui.SetCursorScreenPos(pos);
        ImGui.InvisibleButton("##hit", cardSize);
        card.IsHovered = ImGui.IsItemHovered();

        if (rightClickDismiss &&
            ImGui.IsItemClicked(ImGuiMouseButton.Right) &&
            card.Phase != ToastLifecyclePhase.Exiting)
        {
            card.Phase = ToastLifecyclePhase.Exiting;
            card.PhaseElapsed = 0f;
        }
    }

    private static CardDrawContext CreateDrawContext(ToastInstance card, Vector2 pos, Vector2 cardSize, float scale)
    {
        var titleColor = GetRarityColor(card.Payload.Rarity);
        var accentColor = GetAccentColor(card.Payload, titleColor);
        var pulseBoost = MathF.Sin(card.PulseTimer * MathF.PI);
        var borderColor = Vector4.Lerp(accentColor, Vector4.One, pulseBoost * 0.45f);

        return new CardDrawContext(
            ImGui.GetWindowDrawList(),
            pos,
            pos + cardSize,
            cardSize,
            scale,
            card.Opacity,
            pulseBoost,
            titleColor,
            accentColor,
            borderColor);
    }

    private static void DrawOuterGlow(in CardDrawContext ctx, ToastInstance card)
    {
        var hasStaticGlow = card.Payload.Rarity >= 2 || card.Payload.Category == ToastCategory.Commendation;
        if (!hasStaticGlow && card.PulseTimer <= 0f)
        {
            return;
        }

        var glowAlpha = MathF.Max(hasStaticGlow ? 0.16f : 0f, ctx.PulseBoost * 0.28f);
        if (glowAlpha <= 0.005f)
        {
            return;
        }

        var glowPad = new Vector2(8f * ctx.Scale, 8f * ctx.Scale);
        var rounding = 8f * ctx.Scale;

        ctx.DrawList.PushClipRect(ctx.Pos - glowPad, ctx.Max + glowPad, false);
        ctx.DrawList.AddRect(
            ctx.Pos - new Vector2(2f, 2f),
            ctx.Max + new Vector2(2f, 2f),
            ToU32(ctx.AccentColor, ctx.Alpha * glowAlpha),
            rounding,
            ImDrawFlags.RoundCornersAll,
            2.5f * ctx.Scale);
        ctx.DrawList.AddRect(
            ctx.Pos - new Vector2(4f, 4f),
            ctx.Max + new Vector2(4f, 4f),
            ToU32(ctx.AccentColor, ctx.Alpha * glowAlpha * 0.45f),
            rounding + 2f,
            ImDrawFlags.RoundCornersAll,
            3.5f * ctx.Scale);
        ctx.DrawList.PopClipRect();
    }

    private static void DrawBackdrop(in CardDrawContext ctx)
    {
        var cardRounding = 6f * ctx.Scale;

        ctx.DrawList.AddRectFilled(ctx.Pos, ctx.Max, ToU32(BackdropColor, ctx.Alpha), cardRounding);

        ctx.DrawList.PushClipRect(ctx.Pos + Vector2.One, ctx.Max - Vector2.One, true);
        var gradMax = new Vector2(ctx.Pos.X + ctx.Size.X * 0.55f, ctx.Max.Y - 1f);
        var leftTint = ToU32(ctx.AccentColor, ctx.Alpha * (0.18f + ctx.PulseBoost * 0.12f));
        var rightClear = ToU32(ctx.AccentColor, 0f);
        ctx.DrawList.AddRectFilledMultiColor(
            ctx.Pos + Vector2.One,
            gradMax,
            leftTint,
            rightClear,
            rightClear,
            leftTint);
        ctx.DrawList.PopClipRect();

        ctx.DrawList.AddRect(
            ctx.Pos,
            ctx.Max,
            ToU32(ctx.BorderColor, ctx.Alpha),
            cardRounding,
            ImDrawFlags.RoundCornersAll,
            1.5f * ctx.Scale);
    }

    private static float DrawIcon(in CardDrawContext ctx, ToastPayload payload)
    {
        var pad = 6f * ctx.Scale;
        var baseIconDim = MathF.Max(16f, ctx.Size.Y - pad * 2f);
        var iconDim = baseIconDim * (1f + 0.07f * ctx.PulseBoost);
        var iconCenter = new Vector2(ctx.Pos.X + pad + baseIconDim * 0.5f, ctx.Pos.Y + ctx.Size.Y * 0.5f);
        var halfDim = new Vector2(iconDim * 0.5f, iconDim * 0.5f);
        var iconMin = iconCenter - halfDim;
        var iconMax = iconCenter + halfDim;
        var iconRounding = 4f * ctx.Scale;

        ctx.DrawList.AddRectFilled(iconMin, iconMax, ToU32(IconBackdropColor, ctx.Alpha), iconRounding);

        if (payload.IconId > 0)
        {
            var lookup = new GameIconLookup(payload.IconId, payload.IsHq);
            var wrap = Service.TextureProvider.GetFromGameIcon(lookup).GetWrapOrEmpty();
            if (!wrap.Handle.IsNull)
            {
                ctx.DrawList.AddImageRounded(
                    wrap.Handle,
                    iconMin,
                    iconMax,
                    Vector2.Zero,
                    Vector2.One,
                    ToU32(Vector4.One, ctx.Alpha),
                    iconRounding);
            }
        }

        ctx.DrawList.AddRect(
            iconMin,
            iconMax,
            ToU32(ctx.BorderColor, ctx.Alpha),
            iconRounding,
            ImDrawFlags.RoundCornersAll,
            1.0f);

        return ctx.Pos.X + pad + baseIconDim;
    }

    private static void DrawText(in CardDrawContext ctx, ToastInstance card, float iconRight)
    {
        var payload = card.Payload;
        var font = ImGui.GetFont();
        var baseFontSize = ImGui.GetFontSize();
        var titleFontSize = baseFontSize * ctx.Scale;
        var subFontSize = baseFontSize * 0.86f * ctx.Scale;

        var textLeft = iconRight + 10f * ctx.Scale;
        var rightEdge = ctx.Max.X - 10f * ctx.Scale;

        if (card.Quantity > 1 || payload.Category == ToastCategory.Currency)
        {
            var qtyText = payload.Category is ToastCategory.Currency or ToastCategory.Commendation
                ? $"+{card.Quantity:N0}"
                : $"×{card.Quantity:N0}";
            var qtySize = MeasureText(qtyText, titleFontSize, baseFontSize);
            var qtyPos = new Vector2(rightEdge - qtySize.X, ctx.Pos.Y + (ctx.Size.Y - qtySize.Y) * 0.5f);

            DrawShadowedText(
                ctx.DrawList,
                font,
                titleFontSize,
                qtyPos,
                ToU32(QuantityColor, ctx.Alpha),
                ToU32(ShadowStrongColor, ctx.Alpha),
                qtyText);

            rightEdge = qtyPos.X - 8f * ctx.Scale;
        }

        var availWidth = MathF.Max(10f, rightEdge - textLeft);
        var subText = TruncateText(payload.Subtitle, availWidth, subFontSize, baseFontSize);
        var titleRaw = payload.IsHq ? $"{payload.Title} (HQ)" : payload.Title;
        var titleText = TruncateText(titleRaw, availWidth, titleFontSize, baseFontSize);

        var subHeight = MeasureText(subText, subFontSize, baseFontSize).Y;
        var titleHeight = MeasureText(titleText, titleFontSize, baseFontSize).Y;
        var totalTextHeight = subHeight + 2f * ctx.Scale + titleHeight;
        var textStartY = ctx.Pos.Y + (ctx.Size.Y - totalTextHeight) * 0.5f;

        ctx.DrawList.PushClipRect(
            new Vector2(textLeft, ctx.Pos.Y + 3f * ctx.Scale),
            new Vector2(rightEdge, ctx.Max.Y - 3f * ctx.Scale),
            true);

        DrawShadowedText(
            ctx.DrawList,
            font,
            subFontSize,
            new Vector2(textLeft, textStartY),
            ToU32(SubtitleColor, ctx.Alpha),
            ToU32(ShadowSoftColor, ctx.Alpha),
            subText);

        DrawShadowedText(
            ctx.DrawList,
            font,
            titleFontSize,
            new Vector2(textLeft, textStartY + subHeight + 2f * ctx.Scale),
            ToU32(ctx.TitleColor, ctx.Alpha),
            ToU32(ShadowStrongColor, ctx.Alpha),
            titleText);

        ctx.DrawList.PopClipRect();
    }

    private static void DrawSheen(in CardDrawContext ctx, float sheenProgress)
    {
        if (sheenProgress is < 0f or > 1f)
        {
            return;
        }

        var bandWidth = 34f * ctx.Scale;
        var slant = 22f * ctx.Scale;
        var sweepRange = ctx.Size.X + bandWidth + slant * 2f;
        var leadX = ctx.Pos.X - bandWidth - slant + sheenProgress * sweepRange;
        var sheenAlpha = 0.16f * MathF.Sin(sheenProgress * MathF.PI) * ctx.Alpha;
        var sheenCol = ToU32(Vector4.One, sheenAlpha);

        ctx.DrawList.PushClipRect(ctx.Pos + Vector2.One, ctx.Max - Vector2.One, true);
        ctx.DrawList.AddQuadFilled(
            new Vector2(leadX + slant, ctx.Pos.Y),
            new Vector2(leadX + slant + bandWidth, ctx.Pos.Y),
            new Vector2(leadX + bandWidth, ctx.Max.Y),
            new Vector2(leadX, ctx.Max.Y),
            sheenCol);
        ctx.DrawList.PopClipRect();
    }

    private static Vector4 GetRarityColor(byte rarity)
    {
        return rarity switch
        {
            2 => new Vector4(0.35f, 0.85f, 0.48f, 1f),
            3 => new Vector4(0.36f, 0.65f, 0.98f, 1f),
            4 => new Vector4(0.74f, 0.45f, 0.96f, 1f),
            7 => new Vector4(0.96f, 0.52f, 0.76f, 1f),
            _ => new Vector4(0.93f, 0.93f, 0.95f, 1f),
        };
    }

    private static Vector4 GetAccentColor(ToastPayload payload, Vector4 rarityColor)
    {
        if (payload.Rarity >= 2)
        {
            return rarityColor;
        }

        return payload.Category switch
        {
            ToastCategory.Currency => new Vector4(0.88f, 0.73f, 0.34f, 1f),
            ToastCategory.Crystals => new Vector4(0.40f, 0.80f, 0.95f, 1f),
            ToastCategory.Commendation => new Vector4(0.95f, 0.68f, 0.28f, 1f),
            _ => new Vector4(0.68f, 0.58f, 0.38f, 0.95f),
        };
    }

    private static Vector2 MeasureText(string text, float targetFontSize, float baseFontSize)
    {
        var raw = ImGui.CalcTextSize(text);
        return baseFontSize > 0.01f ? raw * (targetFontSize / baseFontSize) : raw;
    }

    private static string TruncateText(string text, float maxWidth, float targetFontSize, float baseFontSize)
    {
        if (string.IsNullOrEmpty(text) || MeasureText(text, targetFontSize, baseFontSize).X <= maxWidth)
        {
            return text;
        }

        const string ellipsis = "...";
        for (var len = text.Length - 1; len > 0; len--)
        {
            var candidate = text[..len] + ellipsis;
            if (MeasureText(candidate, targetFontSize, baseFontSize).X <= maxWidth)
            {
                return candidate;
            }
        }

        return ellipsis;
    }

    private static void DrawShadowedText(
        ImDrawListPtr drawList,
        ImFontPtr font,
        float fontSize,
        Vector2 pos,
        uint color,
        uint shadowColor,
        string text)
    {
        drawList.AddText(font, fontSize, pos + Vector2.One, shadowColor, text);
        drawList.AddText(font, fontSize, pos, color, text);
    }

    private static uint ToU32(Vector4 color, float alphaMult)
    {
        return ImGui.ColorConvertFloat4ToU32(
            color with { W = Math.Clamp(color.W * alphaMult, 0f, 1f) });
    }
}
