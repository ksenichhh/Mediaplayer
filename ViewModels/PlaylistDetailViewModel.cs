using Mediaplayerr.Models;
using Mediaplayerr.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Linq; // Убедитесь, что это есть для LINQ методов
using System.Collections.Generic; // Для List<T>.FindIndex

namespace Mediaplayerr.ViewModels;

[QueryProperty(nameof(PlaylistId), "playlistId")]
public class PlaylistDetailViewModel : INotifyPropertyChanged
{
    private readonly IPlaylistService _playlistService;
    private string _playlistId;
    private Playlist _playlist;
    
    

    public string PlaylistId
    {
        get => _playlistId;
        set
        {
            _playlistId = value;
            _ = LoadAsync(value);
        }
    }

    public Playlist Playlist
    {
        get => _playlist;
        set
        {
            _playlist = value;
            OnPropertyChanged();
            RefreshItems(); // Это теперь будет использовать MixedFiles для правильного порядка
        }
    }

    public ObservableCollection<PlaylistMediaItem> Items { get; } = new();

    public ICommand AddMediaCommand { get; }
    public ICommand RemoveItemCommand { get; }
    public ICommand PlayPlaylistCommand { get; }
    public ICommand PlayItemCommand { get; }
    public ICommand ShuffleAllCommand { get; }

    public PlaylistDetailViewModel()
    {
        _playlistService = new PlaylistService();

        AddMediaCommand = new Command(async () =>
        {
            await Shell.Current.GoToAsync($"AddMedia?playlistId={PlaylistId}");
        });

        RemoveItemCommand = new Command<PlaylistMediaItem>(async (item) => await OnRemove(item));

        PlayPlaylistCommand = new Command(() =>
        {
            if (Items.Count == 0)
                return;

            var queue = Items
                .Where(i => i.Source != null)
                .Select(i => i.Source)
                .ToList(); // Нет необходимости в Cast<object>() если Source уже object или совместим

            if (queue.Count == 0)
                return;

            PlaybackService.Instance.SetQueue(queue, 0);
        });

        PlayItemCommand = new Command<PlaylistMediaItem>(item =>
        {
            if (item == null || item.Source == null)
                return;

            var queue = Items
                .Where(i => i.Source != null)
                .Select(i => i.Source)
                .ToList();

            // Ищем индекс в реальной очереди, которая теперь соответствует MixedFiles
            int index = queue.FindIndex(s =>
                (s is AudioFile a1 && item.Source is AudioFile a2 && a1.FilePath == a2.FilePath) ||
                (s is VideoFileInfo v1 && item.Source is VideoFileInfo v2 && v1.FilePath == v2.FilePath)
            );

            if (index >= 0)
            {
                PlaybackService.Instance.ToggleTrack(item.Source, queue, index);
            }
        });

        
    }

    // ... (Ваши существующие методы FindGlobalPlayerView и FindInLayout, если они нужны,
    // хотя они не связаны напрямую с порядком элементов плейлиста)

    public async Task LoadAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
            return;

        var p = await _playlistService.GetPlaylistByIdAsync(id);

        if (p != null)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                Playlist = p; // Это вызовет RefreshItems()
                // OnPropertyChanged(nameof(Playlist)); // Не нужно после Playlist = p
            });
        }
    }

    private void RefreshItems()
    {
        Items.Clear();

        if (Playlist == null)
            return;

        int idx = 1;

        if (Playlist.AudioFiles != null)
        {
            foreach (var a in Playlist.AudioFiles)
            {
                Items.Add(new PlaylistMediaItem
                {
                    Index = idx++,
                    Title = a.Title ?? a.FileName,
                    Subtitle = $"{a.ArtistAlbum} • {a.DurationFormatted}",
                    Source = a
                });
            }
        }

        if (Playlist.VideoFiles != null)
        {
            foreach (var v in Playlist.VideoFiles)
            {
                Items.Add(new PlaylistMediaItem
                {
                    Index = idx++,
                    Title = v.FileName,
                    Subtitle = $"{v.FileSize} • {v.DurationFormatted}",
                    Source = v
                });
            }
        }
    }

    private async Task OnRemove(PlaylistMediaItem item)
    {
        if (item?.Source == null)
            return;

        bool ok = false;

        if (item.Source is AudioFile a)
            ok = await _playlistService.RemoveAudioFromPlaylistAsync(PlaylistId, a.FilePath);
        else if (item.Source is VideoFileInfo v)
            ok = await _playlistService.RemoveVideoFromPlaylistAsync(PlaylistId, v.FilePath);

        if (ok)
        {
            await LoadAsync(PlaylistId);
            MessagingCenter.Send(this, "PlaylistUpdated"); // Уведомляем, что содержимое плейлиста изменилось
        }
    }

    public event PropertyChangedEventHandler PropertyChanged;

    void OnPropertyChanged([CallerMemberName] string name = "")
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

// ✅ ВСПОМОГАТЕЛЬНЫЙ МЕТОД: Расширение для ObservableCollection (поместите в отдельный файл или в конец этого)
public static class ObservableCollectionExtensions
{
    public static int FindIndex<T>(this ObservableCollection<T> source, Predicate<T> match)
    {
        for (int i = 0; i < source.Count; i++)
        {
            if (match(source[i]))
            {
                return i;
            }
        }
        return -1;
    }
}