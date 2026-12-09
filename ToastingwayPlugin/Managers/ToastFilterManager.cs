using Toastingway.Models;

namespace Toastingway;

public sealed class ToastFilterManager
{
    public bool ShouldAllow(ToastPayload payload)
    {
        return Service.Configuration.IsCategoryEnabled(payload.Category);
    }
}
