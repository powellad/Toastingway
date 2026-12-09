using Toastingway.Enums;
using Toastingway.Models;

namespace Toastingway;

public class NotifierManager
{
    private DalamudToastNotifier DalamudToastNotifier { get; init; } = new();

    private InGameToastNotifier InGameToastNotifier { get; init; } = new();

    public void RequestShowToast(ToastPayload payload)
    {
        if (!Service.ToastFilterManager.ShouldAllow(payload))
        {
            return;
        }

        switch (Service.Configuration.NotifierProvider)
        {
            case NotifierProvider.InGame:
                this.InGameToastNotifier.ShowToast(payload);
                return;

            case NotifierProvider.DalamudDefault:
                this.DalamudToastNotifier.ShowToast(payload);
                return;

            case NotifierProvider.Card:
                Service.CardToastManager.Enqueue(payload);
                return;

            default:
                return;
        }
    }
}
