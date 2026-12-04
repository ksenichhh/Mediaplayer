namespace Mediaplayerr.Services;

public interface IMediaNotificationService
{
    void ShowOrUpdate(MediaNotificationInfo info);
    void Cancel();
}

public class MediaNotificationInfo
{
    public string Title { get; set; } = "";
    public string Artist { get; set; } = "";
    public string ArtworkUrl { get; set; }

    public bool IsPlaying { get; set; }
    public bool HasPrevious { get; set; }
    public bool HasNext { get; set; }

    public long PositionMs { get; set; }
    public long DurationMs { get; set; }
    public bool IsVideo { get; set; }
    public bool ShowSeekButtons { get; set; }   // показывать кнопки перемотки вместо prev/next
    public int SeekBackSeconds { get; set; } = 5;
    public int SeekForwardSeconds { get; set; } = 15;
}