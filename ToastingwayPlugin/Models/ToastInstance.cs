using System.Numerics;
using System.Threading;

namespace Toastingway.Models;

public enum ToastLifecyclePhase
{
    Entering = 0,
    Active = 1,
    Exiting = 2,
}

public sealed class ToastInstance
{
    private static long nextId;

    public ToastInstance(ToastPayload payload)
    {
        this.Id = Interlocked.Increment(ref nextId);
        this.Payload = payload;
        this.Quantity = payload.Quantity;
    }

    public long Id { get; }

    public ToastPayload Payload { get; }

    public uint Quantity { get; set; }

    public ToastLifecyclePhase Phase { get; set; } = ToastLifecyclePhase.Entering;

    public float PhaseElapsed { get; set; }

    public float HoldRemaining { get; set; }

    public Vector2 CurrentPos { get; set; }

    public Vector2 TargetPos { get; set; }

    public bool HasInitializedPos { get; set; }

    public float Opacity { get; set; }

    public float PulseTimer { get; set; }

    public float SheenProgress { get; set; }

    public bool IsHovered { get; set; }
}
