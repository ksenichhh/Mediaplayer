using Android.App;
using Android.Content;
using Android.Graphics;
using Android.OS;
using AndroidX.Core.App;
using Mediaplayerr.Services;
using Android.Support.V4.Media;
using Android.Support.V4.Media.Session;

namespace Mediaplayerr.Platforms.Android;

public class AndroidMediaNotificationService : IMediaNotificationService
{
    private const int NotificationId = 2025;
    private const string ChannelId = "mediaplayerr_media_channel";

    private readonly Context _context;
    private readonly NotificationManagerCompat _notificationManager;
    private readonly MediaSessionCompat _mediaSession;

    public AndroidMediaNotificationService()
    {
        _context = global::Android.App.Application.Context;
        CreateChannel();

        _notificationManager = NotificationManagerCompat.From(_context);

        _mediaSession = new MediaSessionCompat(_context, "Mediaplayerr.MediaSession");
        _mediaSession.Active = true;
        _mediaSession.SetCallback(new MediaSessionCallback());
    }

    public void ShowOrUpdate(MediaNotificationInfo info)
    {
        if (info == null) return;

        try
        {
            var artwork = LoadBitmap(info.ArtworkUrl);

            if (artwork == null)
                artwork = GetFallbackBitmap(info.IsVideo);

            UpdateMediaSession(info, artwork);

            // ✅ МЫ УБРАЛИ _notificationManager.Cancel(NotificationId); 
            // Именно эта строка вызывала моргание при обновлении каждые 3 секунды.
            // Android сам корректно обновит уведомление по ID.

            var builder = new NotificationCompat.Builder(_context, ChannelId)
                .SetSmallIcon(GetSmallIcon())
                .SetContentTitle(info.Title ?? "Медиаплеер")
                .SetContentText(info.Artist ?? "Неизвестный исполнитель")
                .SetOnlyAlertOnce(true)
                .SetShowWhen(false)
                .SetOngoing(info.IsPlaying)
                .SetPriority(NotificationCompat.PriorityLow)
                .SetVisibility(NotificationCompat.VisibilityPublic)
                .SetDeleteIntent(CreateActionIntent(MediaNotificationReceiver.ActionStop, 0))
                .SetContentIntent(CreateContentIntent());

            if (artwork != null)
                builder.SetLargeIcon(artwork);

            var compactActionIndexes = new System.Collections.Generic.List<int>();

            if (info.IsVideo)
            {
                // === ВИДЕО: Только кнопка Play/Pause ===
                builder.AddAction(
                    info.IsPlaying
                        ? global::Android.Resource.Drawable.IcMediaPause
                        : global::Android.Resource.Drawable.IcMediaPlay,
                    info.IsPlaying ? "Пауза" : "Играть",
                    CreateActionIntent(MediaNotificationReceiver.ActionPlayPause, 2));

                // Добавляем в компактный вид только эту кнопку (индекс 0)
                compactActionIndexes.Add(0);
            }
            else
            {
                // === АУДИО: Prev | Play/Pause | Next ===
                int actionIndex = 0;

                if (info.HasPrevious)
                {
                    builder.AddAction(
                        global::Android.Resource.Drawable.IcMediaPrevious,
                        "Назад",
                        CreateActionIntent(MediaNotificationReceiver.ActionPrevious, 1));
                    compactActionIndexes.Add(actionIndex++);
                }

                builder.AddAction(
                    info.IsPlaying
                        ? global::Android.Resource.Drawable.IcMediaPause
                        : global::Android.Resource.Drawable.IcMediaPlay,
                    info.IsPlaying ? "Пауза" : "Играть",
                    CreateActionIntent(MediaNotificationReceiver.ActionPlayPause, 2));
                compactActionIndexes.Add(actionIndex++);

                if (info.HasNext)
                {
                    builder.AddAction(
                        global::Android.Resource.Drawable.IcMediaNext,
                        "Вперёд",
                        CreateActionIntent(MediaNotificationReceiver.ActionNext, 3));
                    compactActionIndexes.Add(actionIndex++);
                }
            }

            var style = new AndroidX.Media.App.NotificationCompat.MediaStyle()
                .SetMediaSession(_mediaSession.SessionToken)
                .SetShowActionsInCompactView(compactActionIndexes.ToArray());

            builder.SetStyle(style);

            var notification = builder.Build();
            _notificationManager.Notify(NotificationId, notification);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Notification] Error: {ex.Message}");
        }
    }

    private Bitmap _cachedFallbackAudio;
    private Bitmap _cachedFallbackVideo;

    private Bitmap GetFallbackBitmap(bool isVideo)
    {
        if (isVideo && _cachedFallbackVideo != null && !_cachedFallbackVideo.IsRecycled)
            return _cachedFallbackVideo;

        if (!isVideo && _cachedFallbackAudio != null && !_cachedFallbackAudio.IsRecycled)
            return _cachedFallbackAudio;

        try
        {
            string resourceName = isVideo ? "video_placeholder" : "default_cover";
            int resId = _context.Resources.GetIdentifier(resourceName, "drawable", _context.PackageName);

            if (resId != 0)
            {
                var bitmap = BitmapFactory.DecodeResource(_context.Resources, resId);
                if (isVideo)
                    _cachedFallbackVideo = bitmap;
                else
                    _cachedFallbackAudio = bitmap;
                return bitmap;
            }
        }
        catch { }

        return null;
    }

    private PendingIntent CreateContentIntent()
    {
        var intent = new Intent(_context, typeof(MainActivity));
        intent.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);

        // ✅ Флаг: открыть полноэкранный плеер
        intent.PutExtra("open_player", true);

        var flags = PendingIntentFlags.UpdateCurrent;
        if (Build.VERSION.SdkInt >= BuildVersionCodes.M)
            flags |= PendingIntentFlags.Immutable;

        // ✅ requestCode отличный от других (чтобы не конфликтовал с DeleteIntent)
        return PendingIntent.GetActivity(_context, 100, intent, flags);
    }

    private void UpdateMediaSession(MediaNotificationInfo info, Bitmap artwork)
    {
        var metadataBuilder = new MediaMetadataCompat.Builder()
            .PutString(MediaMetadataCompat.MetadataKeyTitle, info.Title ?? "Медиаплеер")
            .PutString(MediaMetadataCompat.MetadataKeyArtist, info.Artist ?? "")
            .PutLong(MediaMetadataCompat.MetadataKeyDuration, info.DurationMs);

        if (artwork != null)
            metadataBuilder.PutBitmap(MediaMetadataCompat.MetadataKeyAlbumArt, artwork);

        _mediaSession.SetMetadata(metadataBuilder.Build());

        // Базовые действия (Play, Pause, SeekTo нужен для работы ползунка времени)
        long actions = PlaybackStateCompat.ActionPlay | PlaybackStateCompat.ActionPause |
                       PlaybackStateCompat.ActionPlayPause | PlaybackStateCompat.ActionSeekTo;

        // Добавляем кнопки переключения треков ТОЛЬКО для аудио
        if (!info.IsVideo)
        {
            if (info.HasPrevious) actions |= PlaybackStateCompat.ActionSkipToPrevious;
            if (info.HasNext) actions |= PlaybackStateCompat.ActionSkipToNext;
        }

        int state = info.IsPlaying
            ? PlaybackStateCompat.StatePlaying
            : PlaybackStateCompat.StatePaused;

        var playbackState = new PlaybackStateCompat.Builder()
            .SetActions(actions)
            .SetState(state, Math.Max(0, info.PositionMs), info.IsPlaying ? 1f : 0f)
            .Build();

        _mediaSession.SetPlaybackState(playbackState);
    }

    private PendingIntent CreateActionIntent(string action, int requestCode)
    {
        var intent = new Intent(_context, typeof(MediaNotificationReceiver));
        intent.SetAction(action);

        var flags = PendingIntentFlags.UpdateCurrent;
        if (Build.VERSION.SdkInt >= BuildVersionCodes.M)
            flags |= PendingIntentFlags.Immutable;

        return PendingIntent.GetBroadcast(_context, requestCode, intent, flags);
    }

    private void CreateChannel()
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.O) return;

        var channel = new NotificationChannel(ChannelId, "Воспроизведение музыки",
            NotificationImportance.Low)
        {
            Description = "Уведомление о текущем треке"
        };
        channel.SetSound(null, null);
        channel.EnableVibration(false);

        var manager = (NotificationManager)_context.GetSystemService(Context.NotificationService);
        manager.CreateNotificationChannel(channel);
    }

    private int GetSmallIcon()
    {
        try
        {
            int id = _context.Resources.GetIdentifier("appicon", "mipmap", _context.PackageName);
            if (id != 0) return id;
        }
        catch { }
        return global::Android.Resource.Drawable.IcMediaPlay;
    }

    private Bitmap _cachedArtwork;
    private string _cachedArtworkUrl;

    private Bitmap LoadBitmap(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;

        if (_cachedArtworkUrl == url && _cachedArtwork != null && !_cachedArtwork.IsRecycled)
            return _cachedArtwork;

        try
        {
            Bitmap bitmap = null;

            if (url.StartsWith("content://", StringComparison.OrdinalIgnoreCase))
            {
                var uri = global::Android.Net.Uri.Parse(url);
                using var stream = _context.ContentResolver.OpenInputStream(uri);
                bitmap = BitmapFactory.DecodeStream(stream);
            }
            else
            {
                if (url.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                    url = new Uri(url).LocalPath;

                if (System.IO.File.Exists(url))
                    bitmap = BitmapFactory.DecodeFile(url);
            }

            if (bitmap != null)
            {
                if (bitmap.Width > 512 || bitmap.Height > 512)
                {
                    var scaled = Bitmap.CreateScaledBitmap(bitmap, 512, 512, true);
                    bitmap.Recycle();
                    bitmap = scaled;
                }

                _cachedArtwork = bitmap;
                _cachedArtworkUrl = url;
            }

            return bitmap;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Notification] LoadBitmap error: {ex.Message}");
        }

        return null;
    }

    public void Cancel()
    {
        try
        {
            _notificationManager.Cancel(NotificationId);

            var stoppedState = new PlaybackStateCompat.Builder()
                .SetState(PlaybackStateCompat.StateStopped, 0, 0f)
                .Build();

            _mediaSession.SetPlaybackState(stoppedState);
            _mediaSession.Active = false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Notification] Cancel error: {ex.Message}");
        }
    }

    public class MediaSessionCallback : MediaSessionCompat.Callback
    {
        public override void OnPlay() => PlaybackService.Instance.TogglePlay();
        public override void OnPause() => PlaybackService.Instance.TogglePlay();
        public override void OnSkipToNext() => PlaybackService.Instance.Next();
        public override void OnSkipToPrevious() => PlaybackService.Instance.Prev();
        public override void OnStop() => PlaybackService.Instance.Stop();
        // Перемотку оставим, вдруг пользователь потянет ползунок времени вручную
        public override void OnFastForward() => PlaybackService.Instance.SeekRelative(15);
        public override void OnRewind() => PlaybackService.Instance.SeekRelative(-5);
    }
}