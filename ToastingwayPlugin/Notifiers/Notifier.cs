using Toastingway.Models;

namespace Toastingway.Notifiers;

public abstract class Notifier
{
    protected ToastPayload? Payload { get; private set; }

    protected string QuantityString => this.Payload!.Quantity > 1 ? $" ({this.Payload.Quantity:N0})" : string.Empty;

    protected string HqString => this.Payload!.IsHq ? " (HQ)" : string.Empty;

    protected string ToastMessage => $"{this.Payload!.Title}{this.HqString}{this.QuantityString}";

    protected ushort Icon => (ushort)this.Payload!.IconId;

    protected abstract void ShowNotification();

    public void ShowToast(ToastPayload payload)
    {
        Service.PluginLog?.Verbose(
            $"Wanting to show item ID: {payload.BaseItemId}, quantity: {payload.Quantity}, HQ: {payload.IsHq}.");

        if (string.IsNullOrWhiteSpace(payload.Title))
        {
            Service.PluginLog?.Information("Skipping toast. Empty title given.");
            return;
        }

        this.Payload = payload;

        Service.PluginLog?.Verbose($"Showing: {this.ToastMessage}");

        this.ShowNotification();
    }
}
