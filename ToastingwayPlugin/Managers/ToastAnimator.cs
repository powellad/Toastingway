using System.Numerics;

using Toastingway.Models;

namespace Toastingway.Managers;

public static class ToastAnimator
{
    private const float PositionSmoothing = 14f;
    private const float PulseSeconds = 0.35f;
    private const float SheenSeconds = 0.45f;
    private const float MinFadeSeconds = 0.01f;

    /// Advances position, visual timers, and lifecycle phase for an active card.
    /// Returns false when the card has finished exiting and should be removed.
    public static bool UpdateCard(
        ToastInstance card,
        Vector2 targetPos,
        Vector2 entranceOffset,
        float dt,
        ToastAnchorConfig anchor,
        bool pauseOnHover)
    {
        card.TargetPos = targetPos;

        if (!card.HasInitializedPos)
        {
            card.CurrentPos = card.TargetPos + entranceOffset;
            card.HasInitializedPos = true;
        }
        else
        {
            var lerpFactor = 1f - MathF.Exp(-PositionSmoothing * dt);
            card.CurrentPos = Vector2.Lerp(card.CurrentPos, card.TargetPos, lerpFactor);
        }

        if (card.PulseTimer > 0f)
        {
            card.PulseTimer = MathF.Max(0f, card.PulseTimer - (dt / PulseSeconds));
        }

        if (card.SheenProgress <= 1f)
        {
            card.SheenProgress += dt / SheenSeconds;
        }

        switch (card.Phase)
        {
            case ToastLifecyclePhase.Entering:
                card.PhaseElapsed += dt;
                if (anchor.FadeInSeconds <= MinFadeSeconds || card.PhaseElapsed >= anchor.FadeInSeconds)
                {
                    card.Opacity = 1f;
                    card.Phase = ToastLifecyclePhase.Active;
                    card.PhaseElapsed = 0f;
                }
                else
                {
                    card.Opacity = card.PhaseElapsed / anchor.FadeInSeconds;
                }

                return true;

            case ToastLifecyclePhase.Active:
                card.Opacity = 1f;
                if (!(pauseOnHover && card.IsHovered))
                {
                    card.HoldRemaining -= dt;
                }

                if (card.HoldRemaining <= 0f)
                {
                    card.Phase = ToastLifecyclePhase.Exiting;
                    card.PhaseElapsed = 0f;
                }

                return true;

            case ToastLifecyclePhase.Exiting:
                card.PhaseElapsed += dt;
                if (anchor.FadeOutSeconds <= MinFadeSeconds || card.PhaseElapsed >= anchor.FadeOutSeconds)
                {
                    return false;
                }

                card.Opacity = 1f - (card.PhaseElapsed / anchor.FadeOutSeconds);
                return true;
        }

        return true;
    }
}
