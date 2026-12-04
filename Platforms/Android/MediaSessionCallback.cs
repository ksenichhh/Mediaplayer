using Android.Runtime;
using Android.Support.V4.Media.Session;
using Mediaplayerr.Services;

namespace Mediaplayerr.Platforms.Android;

[Register("mediaplayerr/platforms/android/MediaSessionCallback")]
public class MediaSessionCallback : MediaSessionCompat.Callback
{
    public MediaSessionCallback() { }

    protected MediaSessionCallback(IntPtr handle, JniHandleOwnership transfer)
        : base(handle, transfer) { }

    public override void OnPlay()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (!PlaybackService.Instance.IsPlaying)
                PlaybackService.Instance.TogglePlay();
        });
    }

    public override void OnPause()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (PlaybackService.Instance.IsPlaying)
                PlaybackService.Instance.TogglePlay();
        });
    }

    public override void OnSkipToNext()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            PlaybackService.Instance.Next();
        });
    }

    public override void OnSkipToPrevious()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            PlaybackService.Instance.Prev();
        });
    }

    public override void OnSeekTo(long pos)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            PlaybackService.Instance.Player?.SeekTo(
                TimeSpan.FromMilliseconds(pos));
        });
    }
}