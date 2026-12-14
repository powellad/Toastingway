using Dalamud.Plugin.Services;

namespace Toastingway.Managers;

public interface ISessionTracker
{
    void OnLogin();

    void OnLogout(int type, int code);

    void InitializeIfLoggedIn();

    void OnFrameworkUpdate(IFramework framework);
}
