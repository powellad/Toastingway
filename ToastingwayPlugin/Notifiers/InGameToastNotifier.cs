using Dalamud.Game.Gui.Toast;

namespace Toastingway.Notifiers;

public sealed class InGameToastNotifier(Configuration configuration) : Notifier
{
    protected override void ShowNotification()
    {
        Service.ToastGui.ShowQuest(
            this.ToastMessage,
            new QuestToastOptions
            {
                IconId = this.Icon,
                PlaySound = false,
                Position = configuration.ToastPosition,
            });
    }
}
