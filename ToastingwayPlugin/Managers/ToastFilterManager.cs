using Toastingway.Models;

namespace Toastingway.Managers;

public sealed class ToastFilterManager(Configuration configuration)
{
    public bool ShouldAllow(ToastPayload payload)
    {
        return configuration.IsCategoryEnabled(payload.Category);
    }
}
