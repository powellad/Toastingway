using System.Numerics;

using Dalamud.Bindings.ImGui;

using Lumina.Excel.Sheets;

using Toastingway.Enums;
using Toastingway.Models;
using Toastingway.Rendering;

namespace Toastingway;

public sealed class CardToastManager
{
    private readonly List<ToastInstance> pending = [];
    private readonly List<ToastInstance> active = [];

    public static Vector2 ResolveAnchorPosition(ToastAnchorConfig anchor)
    {
        var vp = ImGui.GetMainViewport();
        var workPos = vp.WorkPos;
        var workSize = vp.WorkSize;
        var cardSize = anchor.CardSize * Math.Clamp(anchor.Scale, 0.5f, 2.5f);

        if (anchor.Position.X < 0f || anchor.Position.Y < 0f)
        {
            anchor.Position = workPos + new Vector2(workSize.X * 0.70f, workSize.Y * 0.72f);
        }

        var maxX = MathF.Max(workPos.X, workPos.X + workSize.X - cardSize.X);
        var maxY = MathF.Max(workPos.Y, workPos.Y + workSize.Y - cardSize.Y);

        return new Vector2(
            Math.Clamp(anchor.Position.X, workPos.X, maxX),
            Math.Clamp(anchor.Position.Y, workPos.Y, maxY));
    }

    public void Enqueue(ToastPayload payload)
    {
        var anchor = Service.Configuration.Anchor;

        foreach (var item in this.active)
        {
            if (item.Phase != ToastLifecyclePhase.Exiting && item.Payload.CoalesceKey == payload.CoalesceKey)
            {
                item.Quantity += payload.Quantity;
                item.HoldRemaining = MathF.Max(0.25f, anchor.HoldSeconds);
                item.PulseTimer = 1.0f;
                item.SheenProgress = 0.0f;
                return;
            }
        }

        foreach (var item in this.pending)
        {
            if (item.Payload.CoalesceKey == payload.CoalesceKey)
            {
                item.Quantity += payload.Quantity;
                return;
            }
        }

        this.pending.Add(new ToastInstance(payload));
    }

    public void Draw()
    {
        var config = Service.Configuration;
        if (config.NotifierProvider != NotifierProvider.Card &&
            this.active.Count == 0 &&
            this.pending.Count == 0)
        {
            return;
        }

        var anchor = config.Anchor;
        var dt = Math.Clamp(ImGui.GetIO().DeltaTime, 0.0001f, 0.1f);
        var maxActive = Math.Clamp(anchor.MaxActiveToasts, 1, 15);

        while (this.active.Count < maxActive && this.pending.Count > 0)
        {
            var next = this.pending[0];
            this.pending.RemoveAt(0);
            next.Phase = ToastLifecyclePhase.Entering;
            next.PhaseElapsed = 0f;
            next.HoldRemaining = MathF.Max(0.25f, anchor.HoldSeconds);
            next.Opacity = anchor.FadeInSeconds <= 0.01f ? 1f : 0f;
            next.PulseTimer = 1.0f;
            next.SheenProgress = 0.0f;
            this.active.Add(next);
        }

        if (this.active.Count == 0)
        {
            return;
        }

        var scale = Math.Clamp(anchor.Scale, 0.5f, 2.5f);
        var basePos = ResolveAnchorPosition(anchor);
        var scaledSize = anchor.CardSize * scale;
        var stepOffset = GetStepOffset(anchor.Growth, scaledSize, anchor.Spacing * scale);
        var entranceOffset = GetEntranceOffset(anchor.Growth);

        for (var i = this.active.Count - 1; i >= 0; i--)
        {
            var card = this.active[i];
            card.TargetPos = basePos + stepOffset * i;

            if (!card.HasInitializedPos)
            {
                card.CurrentPos = card.TargetPos + entranceOffset;
                card.HasInitializedPos = true;
            }
            else
            {
                var lerpFactor = 1f - MathF.Exp(-14f * dt);
                card.CurrentPos = Vector2.Lerp(card.CurrentPos, card.TargetPos, lerpFactor);
            }

            if (card.PulseTimer > 0f)
            {
                card.PulseTimer = MathF.Max(0f, card.PulseTimer - dt / 0.35f);
            }

            if (card.SheenProgress <= 1f)
            {
                card.SheenProgress += dt / 0.45f;
            }

            switch (card.Phase)
            {
                case ToastLifecyclePhase.Entering:
                    card.PhaseElapsed += dt;
                    if (anchor.FadeInSeconds <= 0.01f || card.PhaseElapsed >= anchor.FadeInSeconds)
                    {
                        card.Opacity = 1f;
                        card.Phase = ToastLifecyclePhase.Active;
                        card.PhaseElapsed = 0f;
                    }
                    else
                    {
                        card.Opacity = Math.Clamp(card.PhaseElapsed / anchor.FadeInSeconds, 0f, 1f);
                    }

                    break;

                case ToastLifecyclePhase.Active:
                    card.Opacity = 1f;
                    if (!(config.PauseOnHover && card.IsHovered))
                    {
                        card.HoldRemaining -= dt;
                    }

                    if (card.HoldRemaining <= 0f)
                    {
                        card.Phase = ToastLifecyclePhase.Exiting;
                        card.PhaseElapsed = 0f;
                    }

                    break;

                case ToastLifecyclePhase.Exiting:
                    card.PhaseElapsed += dt;
                    if (anchor.FadeOutSeconds <= 0.01f || card.PhaseElapsed >= anchor.FadeOutSeconds)
                    {
                        this.active.RemoveAt(i);
                        continue;
                    }

                    card.Opacity = 1f - Math.Clamp(card.PhaseElapsed / anchor.FadeOutSeconds, 0f, 1f);
                    break;
            }

            ToastCardRenderer.DrawCard(card, anchor, config);
        }
    }

    public void SpawnTestToasts()
    {
        foreach (var sample in BuildSamplePayloads())
        {
            this.Enqueue(sample);
        }
    }

    private static List<ToastPayload> BuildSamplePayloads()
    {
        return
        [
            CreateSample(ToastCategory.Currency, 1, "Gil", "Currency", 1250, false, 1, 65002),
            CreateSample(ToastCategory.Crystals, 2, "Fire Shard", "Crystals", 48, false, 1, 20001),
            CreateSample(ToastCategory.Inventory, 5333, "High-Quality Ingot", "High-Quality Item", 3, true, 2, 20801),
            CreateSample(ToastCategory.Inventory, 44000, "Rare Artifact Coffer", "Item Received", 1, false, 3, 26509),
            new ToastPayload(ToastCategory.Commendation, 0, 0, 2802, "Player Commendation", "Commendation", 1, false, false, 1),
        ];
    }

    private static ToastPayload CreateSample(
        ToastCategory category,
        uint itemId,
        string fallbackTitle,
        string subtitle,
        uint quantity,
        bool isHq,
        byte defaultRarity,
        uint fallbackIcon)
    {
        var itemSheet = Service.DataManager.GetExcelSheet<Item>();
        if (itemSheet.TryGetRow(itemId, out var row))
        {
            var title = row.Name.ExtractText();
            if (!string.IsNullOrWhiteSpace(title))
            {
                var rarity = row.Rarity > 1 ? row.Rarity : defaultRarity;
                return new ToastPayload(
                    category,
                    itemId,
                    itemId,
                    row.Icon > 0 ? row.Icon : fallbackIcon,
                    title,
                    subtitle,
                    quantity,
                    isHq,
                    false,
                    rarity);
            }
        }

        return new ToastPayload(
            category,
            itemId,
            itemId,
            fallbackIcon,
            fallbackTitle,
            subtitle,
            quantity,
            isHq,
            false,
            defaultRarity);
    }

    private static Vector2 GetStepOffset(GrowthDirection direction, Vector2 scaledSize, float spacing)
    {
        return direction switch
        {
            GrowthDirection.Down => new Vector2(0f, scaledSize.Y + spacing),
            _ => new Vector2(0f, -(scaledSize.Y + spacing)),
        };
    }

    private static Vector2 GetEntranceOffset(GrowthDirection direction)
    {
        return direction switch
        {
            GrowthDirection.Down => new Vector2(0f, -16f),
            _ => new Vector2(0f, 16f),
        };
    }
}
