using Dalamud.Plugin.Services;

using Toastingway.Models;

namespace Toastingway.Managers;

public sealed class CommendationTracker : ISessionTracker
{
    internal const float LoginWarmupDuration = 2.0f;

    private readonly Action<ToastPayload> emitToast;
    private readonly Func<bool> isPlayerInWorld;
    private readonly Func<short> getCommendations;

    private short previousCommendations;
    private bool isBaselineReady;
    private float loginWarmupSeconds = LoginWarmupDuration;

    public CommendationTracker(
        Action<ToastPayload> emitToast,
        Func<bool> isPlayerInWorld,
        Func<short> getCommendations)
    {
        this.emitToast = emitToast;
        this.isPlayerInWorld = isPlayerInWorld;
        this.getCommendations = getCommendations;
    }

    public void OnLogin() => this.Reset();

    public void OnLogout(int type, int code) => this.Reset();

    public void InitializeIfLoggedIn()
    {
        if (this.isPlayerInWorld())
        {
            this.previousCommendations = this.getCommendations();
            this.isBaselineReady = true;
            this.loginWarmupSeconds = 0f;
        }
    }

    public void OnFrameworkUpdate(IFramework framework)
    {
        this.Update((float)framework.UpdateDelta.TotalSeconds);
    }

    internal void Update(float deltaSeconds)
    {
        if (!this.isPlayerInWorld())
        {
            return;
        }

        var current = this.getCommendations();
        if (current < 0)
        {
            return;
        }

        if (this.loginWarmupSeconds > 0f)
        {
            this.loginWarmupSeconds = MathF.Max(0f, this.loginWarmupSeconds - deltaSeconds);
            this.previousCommendations = current;
            this.isBaselineReady = true;
            return;
        }

        if (!this.isBaselineReady)
        {
            this.previousCommendations = current;
            this.isBaselineReady = true;
            return;
        }

        var delta = current - this.previousCommendations;
        this.previousCommendations = current;

        if (delta > 0)
        {
            this.emitToast(ToastPayload.ForCommendation((uint)delta));
        }
    }

    private void Reset()
    {
        this.previousCommendations = 0;
        this.isBaselineReady = false;
        this.loginWarmupSeconds = LoginWarmupDuration;
    }
}
