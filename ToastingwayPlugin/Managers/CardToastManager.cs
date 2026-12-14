using Dalamud.Bindings.ImGui;

using Toastingway.Enums;
using Toastingway.Models;
using Toastingway.Rendering;

namespace Toastingway.Managers;

public sealed class CardToastManager(
    Configuration configuration,
    ToastQueue? queue = null)
{
    private readonly ToastQueue queue = queue ?? new ToastQueue();

    public void Enqueue(ToastPayload payload)
    {
        this.queue.Enqueue(payload, configuration.Anchor.HoldSeconds);
    }

    public void Draw()
    {
        if (configuration.NotifierProvider != NotifierProvider.Card && this.queue.IsEmpty)
        {
            return;
        }

        var anchor = configuration.Anchor;
        this.queue.PromotePending(anchor);

        if (this.queue.Active.Count == 0)
        {
            return;
        }

        var dt = Math.Clamp(ImGui.GetIO().DeltaTime, 0.0001f, 0.1f);
        var scale = ToastLayoutCalculator.ClampScale(anchor.Scale);
        var basePos = ToastLayoutCalculator.ResolveAnchorPosition(anchor);
        var scaledSize = anchor.CardSize * scale;
        var stepOffset = ToastLayoutCalculator.GetStepOffset(anchor.Growth, scaledSize, anchor.Spacing * scale);
        var entranceOffset = ToastLayoutCalculator.GetEntranceOffset(anchor.Growth);

        for (var i = this.queue.Active.Count - 1; i >= 0; i--)
        {
            var card = this.queue.Active[i];
            var targetPos = basePos + (stepOffset * i);

            if (!ToastAnimator.UpdateCard(card, targetPos, entranceOffset, dt, anchor, configuration.PauseOnHover))
            {
                this.queue.RemoveActiveAt(i);
                continue;
            }

            ToastCardRenderer.DrawCard(card, anchor, configuration);
        }
    }
}
