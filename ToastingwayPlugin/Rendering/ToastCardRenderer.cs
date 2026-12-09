using System.Numerics;

using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface.Textures;

using Toastingway.Enums;
using Toastingway.Models;

namespace Toastingway.Rendering;

public static class ToastCardRenderer
{
    public static void DrawCard(ToastInstance card, ToastAnchorConfig anchor, Configuration config)
    {
        var scale = Math.Clamp(anchor.Scale, 0.5f, 2.5f);
        var cardSize = anchor.CardSize * scale;
        var pos = card.CurrentPos;
        var pMax = pos + cardSize;

        var isClickThrough = config.ClickThrough == ClickThroughMode.Always ||
                             (config.ClickThrough == ClickThroughMode.InCombat && Service.Condition[ConditionFlag.InCombat]);

        ImGui.SetNextWindowPos(pos, ImGuiCond.Always);
        ImGui.SetNextWindowSize(cardSize, ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);

        var flags = ImGuiWindowFlags.NoTitleBar |
                    ImGuiWindowFlags.NoResize |
                    ImGuiWindowFlags.NoMove |
                    ImGuiWindowFlags.NoScrollbar |
                    ImGuiWindowFlags.NoScrollWithMouse |
                    ImGuiWindowFlags.NoCollapse |
                    ImGuiWindowFlags.NoBackground |
                    ImGuiWindowFlags.NoSavedSettings |
                    ImGuiWindowFlags.NoFocusOnAppearing |
                    ImGuiWindowFlags.NoNav;

        if (isClickThrough)
        {
            flags |= ImGuiWindowFlags.NoInputs;
        }

        if (ImGui.Begin($"##ToastingwayCard_{card.Id}", flags))
        {
            if (!isClickThrough)
            {
                ImGui.SetCursorScreenPos(pos);
                ImGui.InvisibleButton("##hit", cardSize);
                card.IsHovered = ImGui.IsItemHovered();

                if (config.RightClickDismiss &&
                    ImGui.IsItemClicked(ImGuiMouseButton.Right) &&
                    card.Phase != ToastLifecyclePhase.Exiting)
                {
                    card.Phase = ToastLifecyclePhase.Exiting;
                    card.PhaseElapsed = 0f;
                }
            }
            else
            {
                card.IsHovered = false;
            }

            var drawList = ImGui.GetWindowDrawList();
            var alpha = Math.Clamp(card.Opacity, 0f, 1f);
            var payload = card.Payload;

            var titleColor = GetRarityColor(payload.Rarity);
            var accentColor = GetAccentColor(payload, titleColor);

            var pulseBoost = MathF.Sin(Math.Clamp(card.PulseTimer, 0f, 1f) * MathF.PI);
            var borderBoostColor = Vector4.Lerp(accentColor, Vector4.One, pulseBoost * 0.45f);

            // Outer glow
            if (payload.Rarity >= 2 || payload.Category == ToastCategory.Commendation || card.PulseTimer > 0f)
            {
                var glowAlpha = (payload.Rarity >= 2 || payload.Category == ToastCategory.Commendation) ? 0.16f : 0f;
                glowAlpha = MathF.Max(glowAlpha, pulseBoost * 0.28f);

                if (glowAlpha > 0.005f)
                {
                    var glowPad = new Vector2(8f * scale, 8f * scale);
                    drawList.PushClipRect(pos - glowPad, pMax + glowPad, false);

                    var rounding = 8f * scale;
                    drawList.AddRect(
                        pos - new Vector2(2f, 2f),
                        pMax + new Vector2(2f, 2f),
                        ToU32(accentColor, alpha * glowAlpha),
                        rounding,
                        ImDrawFlags.RoundCornersAll,
                        2.5f * scale);

                    drawList.AddRect(
                        pos - new Vector2(4f, 4f),
                        pMax + new Vector2(4f, 4f),
                        ToU32(accentColor, alpha * glowAlpha * 0.45f),
                        rounding + 2f,
                        ImDrawFlags.RoundCornersAll,
                        3.5f * scale);

                    drawList.PopClipRect();
                }
            }

            // Backdrop
            var cardRounding = 6f * scale;
            drawList.AddRectFilled(
                pos,
                pMax,
                ToU32(new Vector4(0.11f, 0.11f, 0.14f, 0.94f), alpha),
                cardRounding);

            drawList.PushClipRect(pos + Vector2.One, pMax - Vector2.One, true);
            var gradMax = new Vector2(pos.X + cardSize.X * 0.55f, pMax.Y - 1f);
            var leftTint = ToU32(accentColor, alpha * (0.18f + pulseBoost * 0.12f));
            var rightClear = ToU32(accentColor, 0f);
            drawList.AddRectFilledMultiColor(
                pos + Vector2.One,
                gradMax,
                leftTint,
                rightClear,
                rightClear,
                leftTint);
            drawList.PopClipRect();

            drawList.AddRect(
                pos,
                pMax,
                ToU32(borderBoostColor, alpha),
                cardRounding,
                ImDrawFlags.RoundCornersAll,
                1.5f * scale);

            // Icon box
            var pad = 6f * scale;
            var baseIconDim = MathF.Max(16f, cardSize.Y - pad * 2f);
            var iconScale = 1f + 0.07f * pulseBoost;
            var iconDim = baseIconDim * iconScale;
            var iconCenter = new Vector2(pos.X + pad + baseIconDim * 0.5f, pos.Y + cardSize.Y * 0.5f);
            var iconMin = iconCenter - new Vector2(iconDim * 0.5f, iconDim * 0.5f);
            var iconMax = iconCenter + new Vector2(iconDim * 0.5f, iconDim * 0.5f);
            var iconRounding = 4f * scale;

            drawList.AddRectFilled(
                iconMin,
                iconMax,
                ToU32(new Vector4(0.05f, 0.05f, 0.07f, 0.9f), alpha),
                iconRounding);

            if (payload.IconId > 0)
            {
                var lookup = new GameIconLookup(payload.IconId, payload.IsHq, true, null);
                var wrap = Service.TextureProvider.GetFromGameIcon(lookup).GetWrapOrEmpty();
                if (!wrap.Handle.IsNull)
                {
                    drawList.AddImageRounded(
                        wrap.Handle,
                        iconMin,
                        iconMax,
                        Vector2.Zero,
                        Vector2.One,
                        ToU32(Vector4.One, alpha),
                        iconRounding);
                }
            }

            drawList.AddRect(
                iconMin,
                iconMax,
                ToU32(borderBoostColor, alpha),
                iconRounding,
                ImDrawFlags.RoundCornersAll,
                1.0f);

            // 4. Fonts & right-aligned quantity
            var font = ImGui.GetFont();
            var baseFontSize = ImGui.GetFontSize();
            var titleFontSize = baseFontSize * scale;
            var subFontSize = baseFontSize * 0.86f * scale;

            var iconRight = pos.X + pad + baseIconDim;
            var textLeft = iconRight + 10f * scale;
            var rightEdge = pMax.X - 10f * scale;

            var showQty = card.Quantity > 1 || payload.Category == ToastCategory.Currency;
            if (showQty)
            {
                var qtyText = payload.Category is ToastCategory.Currency or ToastCategory.Commendation
                    ? $"+{card.Quantity:N0}"
                    : $"×{card.Quantity:N0}";
                var qtySize = MeasureText(qtyText, titleFontSize, baseFontSize);
                var qtyPos = new Vector2(rightEdge - qtySize.X, pos.Y + (cardSize.Y - qtySize.Y) * 0.5f);

                DrawShadowedText(
                    drawList,
                    font,
                    titleFontSize,
                    qtyPos,
                    ToU32(new Vector4(0.98f, 0.96f, 0.88f, 1f), alpha),
                    ToU32(new Vector4(0f, 0f, 0f, 0.85f), alpha),
                    qtyText);

                rightEdge = qtyPos.X - 8f * scale;
            }

            // 5. Clipped subtitle & title
            var availWidth = MathF.Max(10f, rightEdge - textLeft);
            var textClipMin = new Vector2(textLeft, pos.Y + 3f * scale);
            var textClipMax = new Vector2(rightEdge, pMax.Y - 3f * scale);

            var subText = TruncateText(payload.Subtitle, availWidth, subFontSize, baseFontSize);
            var titleRaw = payload.IsHq ? $"{payload.Title} (HQ)" : payload.Title;
            var titleText = TruncateText(titleRaw, availWidth, titleFontSize, baseFontSize);

            var subHeight = MeasureText(subText, subFontSize, baseFontSize).Y;
            var titleHeight = MeasureText(titleText, titleFontSize, baseFontSize).Y;
            var totalTextHeight = subHeight + 2f * scale + titleHeight;
            var textStartY = pos.Y + (cardSize.Y - totalTextHeight) * 0.5f;

            drawList.PushClipRect(textClipMin, textClipMax, true);

            DrawShadowedText(
                drawList,
                font,
                subFontSize,
                new Vector2(textLeft, textStartY),
                ToU32(new Vector4(0.72f, 0.74f, 0.79f, 0.95f), alpha),
                ToU32(new Vector4(0f, 0f, 0f, 0.75f), alpha),
                subText);

            DrawShadowedText(
                drawList,
                font,
                titleFontSize,
                new Vector2(textLeft, textStartY + subHeight + 2f * scale),
                ToU32(titleColor, alpha),
                ToU32(new Vector4(0f, 0f, 0f, 0.85f), alpha),
                titleText);

            drawList.PopClipRect();

            // 6. 2D diagonal sheen sweep
            if (card.SheenProgress is >= 0f and <= 1f)
            {
                drawList.PushClipRect(pos + Vector2.One, pMax - Vector2.One, true);

                var bandWidth = 34f * scale;
                var slant = 22f * scale;
                var sweepRange = cardSize.X + bandWidth + slant * 2f;
                var leadX = pos.X - bandWidth - slant + card.SheenProgress * sweepRange;
                var sheenAlpha = 0.16f * MathF.Sin(card.SheenProgress * MathF.PI) * alpha;
                var sheenCol = ToU32(Vector4.One, sheenAlpha);

                drawList.AddQuadFilled(
                    new Vector2(leadX + slant, pos.Y),
                    new Vector2(leadX + slant + bandWidth, pos.Y),
                    new Vector2(leadX + bandWidth, pMax.Y),
                    new Vector2(leadX, pMax.Y),
                    sheenCol);

                drawList.PopClipRect();
            }
        }

        ImGui.End();
        ImGui.PopStyleVar(2);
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
        drawList.AddText(font, fontSize, pos + Vector2.One, shadowColor, text, 0f);
        drawList.AddText(font, fontSize, pos, color, text, 0f);
    }

    private static uint ToU32(Vector4 color, float alphaMult)
    {
        return ImGui.ColorConvertFloat4ToU32(
            new Vector4(color.X, color.Y, color.Z, Math.Clamp(color.W * alphaMult, 0f, 1f)));
    }
}
