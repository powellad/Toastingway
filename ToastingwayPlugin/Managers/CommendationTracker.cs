using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;

using Toastingway.Enums;
using Toastingway.Models;

namespace Toastingway;

public sealed class CommendationTracker
{
    private const uint CommendationIconId = 2802;
    private const float LoginWarmupDuration = 2.0f;

    private short previousCommendations;
    private bool isBaselineReady;
    private float loginWarmupSeconds = LoginWarmupDuration;

    public void OnLogin()
    {
        this.previousCommendations = 0;
        this.isBaselineReady = false;
        this.loginWarmupSeconds = LoginWarmupDuration;
    }

    public void OnLogout(int type, int code)
    {
        this.previousCommendations = 0;
        this.isBaselineReady = false;
        this.loginWarmupSeconds = LoginWarmupDuration;
    }

    public void InitializeIfLoggedIn()
    {
        if (IsPlayerInWorld())
        {
            this.previousCommendations = Service.PlayerState.PlayerCommendations;
            this.isBaselineReady = true;
            this.loginWarmupSeconds = 0f;
        }
    }

    public void OnFrameworkUpdate(IFramework framework)
    {
        if (!IsPlayerInWorld())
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
            this.loginWarmupSeconds = MathF.Max(0f, this.loginWarmupSeconds - (float)framework.UpdateDelta.TotalSeconds);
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

    private static bool IsPlayerInWorld()
    {
        return Service.ClientState.IsLoggedIn &&
               Service.PlayerState.IsLoaded &&
               !Service.Condition[ConditionFlag.BetweenAreas] &&
               !Service.Condition[ConditionFlag.BetweenAreas51] &&
               !Service.Condition[ConditionFlag.LoggingOut];
    }
}
