using CommunityToolkit.Maui.Views;
using Mediaplayerr.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace Mediaplayerr.Services;

public class PlaybackService : INotifyPropertyChanged
{
    public static PlaybackService Instance { get; } = new();

    public event PropertyChangedEventHandler PropertyChanged;

    private MediaElement _player;

    public MediaElement Player
    {
        get => _player;
        set => _player = value;
    }

    private ObservableCollection<object> _queue = new();
    private int _currentIndex = -1;
    private object _currentTrack;

    private bool _isPlaying;
    private bool _isPlayerVisible;
    private bool _isVideo;
    private ImageSource _cachedCoverSource;
    private object _cachedCoverTrack;

    private int _attachGeneration = 0;

    private TimeSpan _lastPosition = TimeSpan.Zero;
    private bool _wasPlayingBeforeSwitch = false;

    private DateTime _lastMediaEndedAt = DateTime.MinValue;
    private bool _notificationAllowed = false;

    public bool HasNext => _queue.Count > 0 && _currentIndex < _queue.Count - 1;
    public bool HasPrev => _queue.Count > 0 && _currentIndex > 0;

    public bool IsPlayerVisible
    {
        get => _isPlayerVisible;
        set
        {
            if (_isPlayerVisible == value) return;
            _isPlayerVisible = value;
            OnPropertyChanged();
        }
    }

    public bool IsVideo
    {
        get => _isVideo;
        set
        {
            if (_isVideo == value) return;
            _isVideo = value;
            OnPropertyChanged();
        }
    }

    public object CurrentTrack
    {
        get => _currentTrack;
        set
        {
            
            _currentTrack = value;
            _cachedCoverSource = null;  // ✅ Сброс кеша
            _cachedCoverTrack = null;   // ✅
            OnPropertyChanged();
            OnPropertyChanged(nameof(CurrentTitle));
            OnPropertyChanged(nameof(CurrentSubtitle));
            OnPropertyChanged(nameof(CurrentCover));
        }
    }

    public string CurrentTitle
    {
        get
        {
            if (_currentTrack is AudioFile a)
                return string.IsNullOrWhiteSpace(a.Title) ? a.FileName : a.Title;

            if (_currentTrack is VideoFileInfo v)
                return v.FileName;

            return "";
        }
    }

    public string CurrentSubtitle
    {
        get
        {
            if (_currentTrack is AudioFile a)
                return a.ArtistAlbum;

            if (_currentTrack is VideoFileInfo v)
                return v.FileSize;

            return "";
        }
    }

    public ImageSource CurrentCover => CreateCurrentCoverSource();

    public bool IsPlaying
    {
        get => _isPlaying;
        set
        {
            if (_isPlaying == value) return;
            _isPlaying = value;
            OnPropertyChanged();
        }
    }
    public ImageSource CreateCurrentCoverSource()
    {
        // Если трек не изменился — возвращаем закешированный
        if (_cachedCoverTrack == _currentTrack && _cachedCoverSource != null)
            return _cachedCoverSource;

        try
        {
            if (_currentTrack is AudioFile audio)
            {
                _cachedCoverSource = audio.CoverSource ?? ImageSource.FromFile("default_cover.png");
            }
            else if (_currentTrack is VideoFileInfo video)
            {
                _cachedCoverSource = video.ThumbnailSource ?? ImageSource.FromFile("video_placeholder.png");
            }
            else
            {
                _cachedCoverSource = ImageSource.FromFile("default_cover.png");
            }

            _cachedCoverTrack = _currentTrack;
            return _cachedCoverSource;
        }
        catch (Exception ex)
        {
            
            return ImageSource.FromFile("default_cover.png");
        }
    }

    public void SaveCurrentPosition()
    {
        if (_player == null)
            return;

        try
        {
            _lastPosition = _player.Position;
            _wasPlayingBeforeSwitch = IsPlaying;

            
        }
        catch (Exception ex)
        {
            
        }
    }

    public void AttachPlayer(MediaElement newPlayer)
    {

        if (newPlayer == null)
            return;

        if (_player == newPlayer)
        {
            
            return;
        }

        // Если уже есть живой плеер и он сейчас играет,
        // НЕ переключаемся на новый MediaElement при переходе между вкладками.
        // Это убирает торможение музыки.
        if (_player != null && _player != newPlayer && IsPlaying && _player.Handler != null)
        {

            IsPlayerVisible = CurrentTrack != null;
            NotifyTrackChanged();
            return;
        }

        // Если не играет — можно спокойно переключить плеер
        if (_player != null && _player != newPlayer)
        {
            try
            {
                SaveCurrentPosition();
            }
            catch { }

            try
            {
                _player.Pause();
            }
            catch { }
        }

        _player = newPlayer;

        if (CurrentTrack == null)
        {
            
            return;
        }

        string filePath = GetFilePath(CurrentTrack);

        if (string.IsNullOrEmpty(filePath))
            return;

        var capturedPlayer = newPlayer;
        var capturedTrack = CurrentTrack;
        var capturedPath = filePath;
        var capturedPosition = _lastPosition;
        var capturedWasPlaying = _wasPlayingBeforeSwitch;
        var generation = ++_attachGeneration;

        // НЕ обнуляем сразу — обнулим после успешного восстановления
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                int attempts = 0;
                while (capturedPlayer.Handler == null && attempts < 40)
                {
                    await Task.Delay(50);
                    attempts++;
                }

                if (generation != _attachGeneration)
                    return;

                if (capturedPlayer.Handler == null || _player != capturedPlayer)
                    return;

                // Устанавливаем Source
                capturedPlayer.Source = MediaSource.FromFile(capturedPath);

                // Ждём, пока медиа реально откроется (MediaOpened вызовет UpdateUI)
                // Используем более длительную задержку для надёжности
                int waitAttempts = 0;
                while (capturedPlayer.Duration.TotalMilliseconds <= 0 && waitAttempts < 30)
                {
                    await Task.Delay(100);
                    waitAttempts++;
                }

                if (generation != _attachGeneration || _player != capturedPlayer)
                    return;

                // Восстанавливаем позицию
                if (capturedPosition > TimeSpan.FromMilliseconds(500))
                {
                    try
                    {
                        capturedPlayer.SeekTo(capturedPosition);
                        await Task.Delay(200);
                    }
                    catch (Exception ex)
                    {
                        
                    }
                }

                if (generation != _attachGeneration || _player != capturedPlayer)
                    return;

                // Возобновляем воспроизведение, если играло
                if (capturedWasPlaying)
                {
                    try
                    {
                        capturedPlayer.Play();
                        IsPlaying = true;
                    }
                    catch (Exception ex)
                    {
                       
                    }
                }

                // Сбрасываем сохранённые значения только после успешного восстановления
                _lastPosition = TimeSpan.Zero;
                _wasPlayingBeforeSwitch = false;

                IsPlayerVisible = true;
                NotifyTrackChanged();
            }
            catch (Exception ex)
            {
                
            }
        });
    }

    public void DetachPlayer(MediaElement player)
    {
        if (player == null || _player != player)
        {
            
            return;
        }

        // ВАЖНО:
        // Если воспроизведение активно — НЕ отсоединяем и НЕ ставим на паузу.
        // Иначе при переходе между вкладками музыка будет тормозить.
        if (IsPlaying && player.Handler != null)
        {
            

            try
            {
                SaveCurrentPosition();
            }
            catch { }

            return;
        }

        

        try
        {
            SaveCurrentPosition();
        }
        catch { }

        try
        {
            player.Pause();
        }
        catch { }

        _player = null;

       
    }

    public void SetQueue(IEnumerable<object> tracks, int startIndex)
    {
        var list = tracks?
            .Where(x => x != null)
            .ToList() ?? new List<object>();

        if (list.Count == 0)
            return;

        if (startIndex < 0 || startIndex >= list.Count)
            startIndex = 0;

        _queue = new ObservableCollection<object>(list);
        _currentIndex = startIndex;

        NotifyQueueChanged();

        Play(_queue[_currentIndex]);
    }

    public void Play(object track)
    {
        if (track == null)
            return;

        string filePath = GetFilePath(track);

        if (string.IsNullOrEmpty(filePath))
            return;

        // ✅ ОПРЕДЕЛЯЕМ ТИП КОНТЕНТА И ВЫВОДИМ ИНФОРМАЦИЮ
        bool isVideo = track is VideoFileInfo;
        System.Diagnostics.Debug.WriteLine(
            $"[PlaybackService.Play] Starting playback: " +
            $"Type={track.GetType().Name}, IsVideo={isVideo}, Path={filePath}");

        int indexInQueue = _queue.IndexOf(track);
        if (indexInQueue >= 0)
        {
            _currentIndex = indexInQueue;
            NotifyQueueChanged();
        }

        CurrentTrack = track;
        IsVideo = isVideo; // ✅ УБЕЖДАЕМСЯ, ЧТО ФЛАГ ОБНОВЛЯЕТСЯ
        IsPlayerVisible = true;

        _lastPosition = TimeSpan.Zero;
        _wasPlayingBeforeSwitch = true;

        if (Player == null)
        {
            IsPlaying = true;

            // ✅ ДОБАВИЛИ: Отправка уведомления даже если Player еще не присвоен
            System.Diagnostics.Debug.WriteLine($"[PlaybackService.Play] No player assigned, but sending notification. IsVideo={IsVideo}");
            ForceUpdateSystemNotification();
            return;
        }

        var capturedPlayer = Player;
        var capturedTrack = track;
        var capturedPath = filePath;
        var generation = ++_attachGeneration;

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                if (_player != capturedPlayer)
                    return;

                ApplyNotificationMetadata(capturedPlayer, capturedTrack);

                capturedPlayer.Source = MediaSource.FromFile(capturedPath);

                await Task.Delay(150);

                if (generation != _attachGeneration || _player != capturedPlayer)
                    return;

                ApplyNotificationMetadata(capturedPlayer, capturedTrack);

                capturedPlayer.Play();

                IsPlaying = true;
                IsPlayerVisible = true;

                // Разрешаем уведомление только сейчас, когда реально пошло воспроизведение
                _notificationAllowed = true;

                StartNotificationTimer();

                // ✅ ДОБАВИЛИ: Отладка перед обновлением уведомления
                System.Diagnostics.Debug.WriteLine(
                    $"[PlaybackService.Play] About to update notification after playing. " +
                    $"IsVideo={IsVideo}, IsPlaying={IsPlaying}");

                ForceUpdateSystemNotification();

                _lastPosition = TimeSpan.Zero;
                _wasPlayingBeforeSwitch = true;

                NotifyTrackChanged();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlaybackService.Play] Error during async play: {ex.Message}");
            }
        });
    }

    public void TogglePlay()
    {
        


        if (Player == null)
        {
            
            return;
        }

        try
        {

            if (IsPlaying)
            {
                System.Diagnostics.Debug.WriteLine($"[TogglePlay] Calling Player.Pause()");
                Player.Pause();
                IsPlaying = false;
                _wasPlayingBeforeSwitch = false;
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[TogglePlay] Calling Player.Play()");
                Player.Play();
                IsPlaying = true;
                _wasPlayingBeforeSwitch = true;
            }

            

            ForceUpdateSystemNotification();
        }
        catch (Exception ex)
        {
            
        }

        
    }

    public void Next()
    {
        if (!HasNext)
            return;

        _currentIndex++;
        NotifyQueueChanged();

        Play(_queue[_currentIndex]);
    }

    public void Prev()
    {
        if (!HasPrev)
            return;

        _currentIndex--;
        NotifyQueueChanged();

        Play(_queue[_currentIndex]);
    }

    public void HandleMediaEnded()
    {
        var now = DateTime.UtcNow;

        // защита от двойного срабатывания MediaEnded
        if ((now - _lastMediaEndedAt).TotalMilliseconds < 700)
            return;

        _lastMediaEndedAt = now;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                IsPlaying = false;
                _wasPlayingBeforeSwitch = false;
                _lastPosition = TimeSpan.Zero;

                if (HasNext)
                {
                    Next();
                }
                else
                {
                    ForceUpdateSystemNotification();
                    try
                    {
                        Player?.SeekTo(TimeSpan.Zero);
                    }
                    catch { }

                    IsPlaying = false;
                    IsPlayerVisible = CurrentTrack != null;

                    ForceUpdateSystemNotification();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PlaybackService] HandleMediaEnded error: {ex.Message}");
            }
        });
    }

    public void Stop()
    {
        // 1. Сначала останавливаем таймер уведомления, чтобы он
        // не пытался обновить уведомление в момент закрытия
        StopNotificationTimer();
        _notificationAllowed = false;

        if (Player != null)
        {
            try { Player.Pause(); } catch { }
            try { Player.Stop(); } catch { }
            try { Player.Source = null; } catch { }
        }

        IsPlaying = false;
        IsPlayerVisible = false;
        CurrentTrack = null;

        _lastPosition = TimeSpan.Zero;
        _wasPlayingBeforeSwitch = false;

        _queue.Clear();
        _currentIndex = -1;

        NotifyQueueChanged();
        NotifyTrackChanged();

#if ANDROID
        try
        {
            var notif = Application.Current?.Handler?.MauiContext?
                .Services.GetService<IMediaNotificationService>();

            notif?.Cancel();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PlaybackService] Stop notification cancel error: {ex.Message}");
        }
#endif
    }

    public void ToggleTrack(object track, IEnumerable<object> queue, int index)
    {
        if (track == null)
            return;

        string newPath = GetFilePath(track);
        string currentPath = GetFilePath(CurrentTrack);

        if (!string.IsNullOrEmpty(currentPath) && currentPath == newPath)
        {
            TogglePlay();
            return;
        }

        SetQueue(queue, index);
    }

    public void SeekRelative(int seconds)
    {
        if (Player == null)
            return;

        try
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    var currentPos = Player.Position;
                    var duration = Player.Duration;

                    var newPos = currentPos + TimeSpan.FromSeconds(seconds);

                    // Ограничиваем границами
                    if (newPos < TimeSpan.Zero)
                        newPos = TimeSpan.Zero;
                    if (duration > TimeSpan.Zero && newPos > duration)
                        newPos = duration;

                    Player.SeekTo(newPos);

                    ForceUpdateSystemNotification();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[PlaybackService] SeekRelative inner error: {ex.Message}");
                }
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PlaybackService] SeekRelative error: {ex.Message}");
        }
    }

    private string GetFilePath(object track)
    {
        if (track is AudioFile audio)
            return audio.FilePath;

        if (track is VideoFileInfo video)
            return video.FilePath;

        return null;
    }

    private void ApplyNotificationMetadata(MediaElement player, object track)
    {
        
    }

    private void TrySetMediaElementProperty(MediaElement player, string propertyName, object value)
    {
        try
        {
            var property = player.GetType().GetProperty(propertyName);

            if (property == null || !property.CanWrite)
                return;

            property.SetValue(player, value);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PlaybackService] Set {propertyName} error: {ex.Message}");
        }
    }

    private void NotifyTrackChanged()
    {
        OnPropertyChanged(nameof(CurrentTrack));
        OnPropertyChanged(nameof(CurrentTitle));
        OnPropertyChanged(nameof(CurrentSubtitle));
        OnPropertyChanged(nameof(CurrentCover));
        OnPropertyChanged(nameof(IsVideo));
        OnPropertyChanged(nameof(HasNext));
        OnPropertyChanged(nameof(HasPrev));
    }

    private void NotifyQueueChanged()
    {
        OnPropertyChanged(nameof(HasNext));
        OnPropertyChanged(nameof(HasPrev));
    }

    private void OnPropertyChanged([CallerMemberName] string name = "")
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
    

    
    private string GetSafeArtworkUrl(AudioFile audio)
    {
        try
        {
            if (audio == null || string.IsNullOrWhiteSpace(audio.CoverUri))
                return null;

            string coverUri = audio.CoverUri;

            if (coverUri.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                coverUri.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                coverUri.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
            {
                return coverUri;
            }

            if (System.IO.File.Exists(coverUri))
            {
                return new Uri(coverUri).AbsoluteUri;
            }

#if ANDROID
            if (coverUri.StartsWith("content://", StringComparison.OrdinalIgnoreCase))
            {
                return CopyAndroidContentUriToCache(
                    coverUri,
                    audio.Id ?? audio.FilePath ?? audio.Title ?? "audio");
            }
#endif
        }
        catch (ObjectDisposedException ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PlaybackService] Artwork stream disposed: {ex.Message}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PlaybackService] Artwork error: {ex.Message}");
        }

        return null;
    }

#if ANDROID
    private string CopyAndroidContentUriToCache(string contentUri, string key)
    {
        try
        {
            var resolver = global::Android.App.Application.Context.ContentResolver;
            var uri = global::Android.Net.Uri.Parse(contentUri);

            using var input = resolver.OpenInputStream(uri);

            if (input == null)
                return null;

            string safeName = $"artwork_{key.GetHashCode():X8}.jpg";
            string filePath = System.IO.Path.Combine(
                Microsoft.Maui.Storage.FileSystem.CacheDirectory,
                safeName);

            using var output = System.IO.File.Open(
                filePath,
                System.IO.FileMode.Create,
                System.IO.FileAccess.Write);

            input.CopyTo(output);

            return new Uri(filePath).AbsoluteUri;
        }
        catch (ObjectDisposedException ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PlaybackService] Copy artwork stream disposed: {ex.Message}");
            return null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PlaybackService] Copy artwork error: {ex.Message}");
            return null;
        }
    }
#endif

    private IDispatcherTimer _notificationTimer;

    public void ForceUpdateSystemNotification()
    {
        System.Diagnostics.Debug.WriteLine(
        $"[Force] Called. NotificationAllowed={_notificationAllowed}, " +
        $"CurrentTrack={CurrentTrack?.GetType().Name}, " +
        $"IsPlaying={IsPlaying}, IsVideo={IsVideo}");
#if ANDROID
        try
        {
            // Если плеер уже закрыт — не показываем уведомление
            // Уведомление можно показывать ТОЛЬКО если разрешено и трек реально включён
            if (!_notificationAllowed || CurrentTrack == null)
            {
                var notifCancel = Application.Current?.Handler?.MauiContext?
                    .Services.GetService<IMediaNotificationService>();

                notifCancel?.Cancel();
                return;
            }

            var service = Application.Current?.Handler?.MauiContext?
                .Services.GetService<IMediaNotificationService>();

            if (service == null)
                return;

            long positionMs = 0;
            long durationMs = 0;

            try
            {
                if (Player != null)
                {
                    positionMs = (long)Player.Position.TotalMilliseconds;
                    durationMs = (long)Player.Duration.TotalMilliseconds;
                }
            }
            catch { }

            if (durationMs <= 0)
                durationMs = GetCurrentTrackDurationMs();

            var info = new MediaNotificationInfo
            {
                Title = CurrentTitle,
                Artist = CurrentSubtitle,
                ArtworkUrl = GetCurrentArtworkUrl(),
                IsPlaying = IsPlaying,
                HasPrevious = HasPrev,
                HasNext = HasNext,
                PositionMs = positionMs,
                DurationMs = durationMs,
                IsVideo = IsVideo,
                ShowSeekButtons = IsVideo,    // ✅ для видео — перемотка вместо prev/next
                SeekBackSeconds = 5,
                SeekForwardSeconds = 15
            };

            service.ShowOrUpdate(info);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PlaybackService] Notification update error: {ex}");
        }
#endif
    }
    private long GetCurrentTrackDurationMs()
    {
        try
        {
            if (CurrentTrack is AudioFile audio)
                return audio.Duration;

            // Для видео длительность лучше всего брать из Player.Duration
            return 0;
        }
        catch
        {
            return 0;
        }
    }

    private void StartNotificationTimer()
    {
#if ANDROID
        if (!_notificationAllowed) return;
        if (_notificationTimer != null) return;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (!_notificationAllowed || _notificationTimer != null) return;

            _notificationTimer = Application.Current.Dispatcher.CreateTimer();
            _notificationTimer.Interval = TimeSpan.FromSeconds(3); // ✅ 3 сек вместо 1

            _notificationTimer.Tick += (s, e) =>
            {
                if (CurrentTrack != null && _notificationAllowed)
                    ForceUpdateSystemNotification();
            };

            _notificationTimer.Start();
        });
#endif
    }

    private void StopNotificationTimer()
    {
#if ANDROID
        try
        {
            _notificationTimer?.Stop();
            _notificationTimer = null;
        }
        catch { }
#endif
    }



    private string GetCurrentArtworkUrl()
    {
        try
        {
            if (CurrentTrack is AudioFile audio)
            {
                if (!string.IsNullOrWhiteSpace(audio.CoverUri))
                    return audio.CoverUri;

#if ANDROID
                return EnsureCachedAsset("default_cover.png");
#else
            return null;
#endif
            }

            if (CurrentTrack is VideoFileInfo)
            {
#if ANDROID
                return EnsureCachedAsset("video_placeholder.png");
#else
            return null;
#endif
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PlaybackService] GetCurrentArtworkUrl error: {ex.Message}");
        }

        return null;
    }
    

#if ANDROID
    private string EnsureCachedAsset(string fileName)
    {
        try
        {
            string cacheDir = Microsoft.Maui.Storage.FileSystem.CacheDirectory;
            string outPath = System.IO.Path.Combine(cacheDir, fileName);

            if (!System.IO.File.Exists(outPath))
            {
                using var inputStream = Microsoft.Maui.Storage.FileSystem
                    .OpenAppPackageFileAsync(fileName)
                    .GetAwaiter()
                    .GetResult();

                using var outputStream = System.IO.File.Create(outPath);
                inputStream.CopyTo(outputStream);
            }

            return new Uri(outPath).AbsoluteUri;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PlaybackService] EnsureCachedAsset error: {ex.Message}");
            return null;
        }
    }
#endif

    public void RefreshPlayerUI()
    {
        // Сбрасываем кэш обложки, чтобы она пересоздалась заново
        _cachedCoverSource = null;
        _cachedCoverTrack = null;

        // Принудительно шлём всем слушателям событие "всё изменилось"
        NotifyTrackChanged();

        // Обновляем и уведомление в строке состояния
        ForceUpdateSystemNotification();
    }

}