using Toastingway.Models;

namespace Toastingway;

public sealed class ToastFilterManager
{
    public bool ShouldAllow(ToastPayload payload)
    {
        _ = payload;
        return true;
    }
}
