using Toastingway.Models;

namespace Toastingway.Managers;

public sealed class ToastQueue
{
    private readonly List<ToastInstance> pending = [];
    private readonly List<ToastInstance> active = [];

    public IReadOnlyList<ToastInstance> Active => this.active;

    public IReadOnlyList<ToastInstance> Pending => this.pending;

    public bool IsEmpty => this.active.Count == 0 && this.pending.Count == 0;

    public void Enqueue(ToastPayload payload, float holdSeconds)
    {
        foreach (var item in this.active)
        {
            if (item.Phase != ToastLifecyclePhase.Exiting && item.Payload.CoalesceKey == payload.CoalesceKey)
            {
                item.Quantity += payload.Quantity;
                item.HoldRemaining = MathF.Max(0.25f, holdSeconds);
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

    public void PromotePending(ToastAnchorConfig anchor)
    {
        var maxActive = Math.Max(1, anchor.MaxActiveToasts);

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
    }

    public void RemoveActiveAt(int index)
    {
        this.active.RemoveAt(index);
    }
}
