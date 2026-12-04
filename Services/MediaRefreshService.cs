namespace Mediaplayerr.Services;

public static class MediaRefreshService
{
    public static event Action RefreshRequested;

    public static void RefreshAll()
    {
        RefreshRequested?.Invoke();
    }
}