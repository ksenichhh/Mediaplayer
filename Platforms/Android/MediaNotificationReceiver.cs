using Android.Content;
using Mediaplayerr.Services;

namespace Mediaplayerr.Platforms.Android;

[BroadcastReceiver(Enabled = true, Exported = false)]
public class MediaNotificationReceiver : BroadcastReceiver
{
    public const string ActionPrevious = "Mediaplayerr.MEDIA_PREVIOUS";
    public const string ActionPlayPause = "Mediaplayerr.MEDIA_PLAY_PAUSE";
    public const string ActionNext = "Mediaplayerr.MEDIA_NEXT";
    public const string ActionStop = "Mediaplayerr.MEDIA_STOP";

    // ✅ НОВЫЕ КОНСТАНТЫ
    public const string ActionSeekBack = "Mediaplayerr.MEDIA_SEEK_BACK";
    public const string ActionSeekForward = "Mediaplayerr.MEDIA_SEEK_FORWARD";

    public override void OnReceive(Context context, Intent intent)
    {
        var action = intent?.Action;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            switch (action)
            {
                case ActionPrevious:
                    PlaybackService.Instance.Prev();
                    break;

                case ActionPlayPause:
                    PlaybackService.Instance.TogglePlay();
                    break;

                case ActionNext:
                    PlaybackService.Instance.Next();
                    break;

                case ActionStop:
                    PlaybackService.Instance.Stop();
                    break;

                case ActionSeekBack:
                    PlaybackService.Instance.SeekRelative(-5);
                    break;

                case ActionSeekForward:
                    PlaybackService.Instance.SeekRelative(15);
                    break;
            }
        });
    }
}