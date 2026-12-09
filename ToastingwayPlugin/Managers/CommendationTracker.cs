using Dalamud.Plugin.Services;

using Toastingway.Enums;
using Toastingway.Models;

namespace Toastingway;

public sealed class CommendationTracker
{
    private const uint CommendationIconId = 2802;

    private short previousCommendations;
    private bool isBaselineReady;
    private float loginWarmupSeconds;

    public void OnLogin()
    {
        this.previousCommendations = 0;
        this.isBaselineReady = false;
        this.loginWarmupSeconds = 1.5f;
    }

    public void OnLogout(int type, int code)
    {
        this.previousCommendations = 0;
        this.isBaselineReady = false;
        this.loginWarmupSeconds = 0f;
    }

    public void InitializeIfLoggedIn()
    {
        if (Service.ClientState.IsLoggedIn && Service.PlayerState.IsLoaded)
        {
            this.previousCommendations = Service.PlayerState.PlayerCommendations;
            this.isBaselineReady = true;
            this.loginWarmupSeconds = 0f;
        }
    }

    public void OnFrameworkUpdate(IFramework framework)
    {
        if (!Service.ClientState.IsLoggedIn || !Service.PlayerState.IsLoaded)
        {
            return;
        }

        var current = Service.PlayerState.PlayerCommendations;
        if (current < 0)
        {
            return;
        }

        if (this.loginWarmupSeconds > 0f)
        {
            this.loginWarmupSeconds -= (float)framework.UpdateDelta.TotalSeconds;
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

        if (delta > 0 && Service.Configuration.IsCategoryEnabled(ToastCategory.Commendation))
        {
            var payload = new ToastPayload(
                ToastCategory.Commendation,
                0,
                0,
                CommendationIconId,
                "Player Commendation",
                "Commendation",
                (uint)delta,
                false,
                false,
                1);

            Service.NotifierManager.RequestShowToast(payload);
        }
    }
}
