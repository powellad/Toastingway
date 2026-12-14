using Toastingway.Managers;

namespace Toastingway.Notifiers;

public sealed class CardToastNotifier(CardToastManager cardToastManager) : Notifier
{
    protected override void ShowNotification()
    {
        cardToastManager.Enqueue(this.Payload!);
    }
}
