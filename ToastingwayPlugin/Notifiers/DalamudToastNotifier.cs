using Dalamud.Interface.ImGuiNotification;

namespace Toastingway.Notifiers;

public sealed class DalamudToastNotifier : Notifier
{
    protected override void ShowNotification()
    {
        var notification = new Notification
        {
            Content = this.ToastMessage,
            Title = string.Empty,
        };

        Service.NotificationManager.AddNotification(notification);
    }
}
