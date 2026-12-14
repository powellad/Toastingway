using Dalamud.Game.ClientState.Conditions;

namespace Toastingway.Managers;

internal static class PlayerWorldState
{
    public static bool IsPlayerInWorld()
    {
        return Service.ClientState.IsLoggedIn &&
               Service.PlayerState.IsLoaded &&
               !Service.Condition[ConditionFlag.BetweenAreas] &&
               !Service.Condition[ConditionFlag.BetweenAreas51] &&
               !Service.Condition[ConditionFlag.LoggingOut];
    }
}
