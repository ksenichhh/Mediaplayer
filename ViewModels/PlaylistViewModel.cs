using Mediaplayerr.Models;
using Mediaplayerr.Services;
using Mediaplayerr.Views;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Mediaplayerr.ViewModels;

public class PlaylistViewModel : INotifyPropertyChanged
{
    private readonly IPlaylistService _playlistService;
    private readonly IDialogService _dialogService;

    private Playlist _selectedPlaylist;
    private bool _isSelectionMode;
    private string _currentSortMode = "По названию (А-Я)";

    private string _selectionHeaderText = "0 выбрано";

    public ObservableCollection<Playlist> Playlists { get; } = new();
    private List<Playlist> _allPlaylists = new(); // Храним исходный список для сортировки

    public Playlist SelectedPlaylist
    {
        get => _selectedPlaylist;
        set { _selectedPlaylist = value; OnPropertyChanged(); }
    }

    public bool IsSelectionMode
    {
        get => _isSelectionMode;
        set
        {
            if (_isSelectionMode == value) return;

            _isSelectionMode = value;
            OnPropertyChanged();

            if (!_isSelectionMode)
                ClearSelection();

            UpdateSelectionCount();
        }
    }

    public string CurrentSortMode
    {
        get => _currentSortMode;
        set
        {
            if (_currentSortMode == value) return;
            _currentSortMode = value;
            OnPropertyChanged();
        }
    }

    // Для общей нижней панели: на вкладке Плейлист кнопки "Добавить в" быть не должно
    public bool HasAddToPlaylist => false;

    public string SelectionHeaderText
    {
        get => _selectionHeaderText;
        set { _selectionHeaderText = value; OnPropertyChanged(); }
    }

    // Команды режима выбора
    public ICommand CancelSelectionCommand { get; }
    public ICommand ShareCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand AddToPlaylistCommand => null; // не используется на вкладке плейлистов

    // Основные команды
    public ICommand CreatePlaylistCommand { get; }
    public ICommand ShowOptionsCommand { get; }

    public PlaylistViewModel()
    {
        _playlistService = new PlaylistService();
        _dialogService = new DialogService();

        CreatePlaylistCommand = new Command(async () => await OnCreate());
        ShowOptionsCommand = new Command<Playlist>(async (p) => await OnOptions(p));

        CancelSelectionCommand = new Command(() => IsSelectionMode = false);
        ShareCommand = new Command(async () => await ShareSelectedPlaylistsFiles());
        DeleteCommand = new Command(async () => await DeleteSelectedPlaylists());

        MessagingCenter.Subscribe<PlaylistDetailViewModel>(this, "PlaylistUpdated", async (sender) =>
        {
            await LoadAsync();
        });

        MessagingCenter.Subscribe<object>(this, "PlaylistUpdated", async (sender) =>
        {
            await LoadAsync();
        });

        Task.Run(async () => await LoadAsync());
    }

    public async Task LoadAsync()
    {
        var list = await _playlistService.GetAllPlaylistsAsync();

        MainThread.BeginInvokeOnMainThread(() =>
        {
            _allPlaylists = list.ToList();

            // Важно: отписаться от старых, чтобы не копить подписки
            foreach (var old in Playlists)
                old.PropertyChanged -= Playlist_PropertyChanged;

            Playlists.Clear();

            foreach (var p in list)
            {
                p.AudioFiles ??= new ObservableCollection<AudioFile>();
                p.VideoFiles ??= new ObservableCollection<VideoFileInfo>();

                p.PropertyChanged -= Playlist_PropertyChanged;
                p.PropertyChanged += Playlist_PropertyChanged;

                Playlists.Add(p);
            }

            ApplyCurrentSort();
            UpdateSelectionCount();
        });
    }

    private void Playlist_PropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Playlist.IsSelected))
            UpdateSelectionCount();
    }

    public void UpdateSelectionCount()
    {
        int count = Playlists.Count(p => p.IsSelected);
        SelectionHeaderText = $"{count} выбрано";
    }

    private void ClearSelection()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            foreach (var playlist in Playlists)
                playlist.IsSelected = false;
        });
    }

    public List<Playlist> GetSelectedPlaylists() =>
        Playlists.Where(p => p.IsSelected).ToList();

    // ===== Share files from selected playlists =====
    private async Task ShareSelectedPlaylistsFiles()
    {
        var selectedPlaylists = GetSelectedPlaylists();
        if (!selectedPlaylists.Any())
            return;

        var paths = selectedPlaylists
            .SelectMany(p => (p.AudioFiles ?? new ObservableCollection<AudioFile>())
                .Select(a => a.FilePath))
            .Concat(selectedPlaylists
                .SelectMany(p => (p.VideoFiles ?? new ObservableCollection<VideoFileInfo>())
                    .Select(v => v.FilePath)))
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Distinct()
            .ToList();

        // Оставим только реальные файлы, иначе Share может падать/не открываться
        paths = paths.Where(File.Exists).ToList();

        if (paths.Count == 0)
        {
            await Shell.Current.DisplayAlert("Поделиться", "В выбранных плейлистах нет доступных файлов.", "OK");
            return;
        }

        var files = paths.Select(p => new ShareFile(p)).ToList();

        await Share.Default.RequestAsync(new ShareMultipleFilesRequest
        {
            Title = "Поделиться файлами",
            Files = files
        });

        // по желанию выходим из режима выбора
        IsSelectionMode = false;
    }

    // ===== Delete playlists (not files) =====
    public async Task DeleteSelectedPlaylists()
    {
        var selected = GetSelectedPlaylists();
        if (!selected.Any())
            return;

        bool confirm = await Shell.Current.DisplayAlert(
            "Удаление",
            $"Удалить {selected.Count} плейлист(ов)?",
            "Удалить",
            "Отмена");

        if (!confirm)
            return;

        foreach (var playlist in selected)
            await _playlistService.DeletePlaylistAsync(playlist.Id);

        await LoadAsync();
        IsSelectionMode = false;
    }

    // ===== Create playlist =====
    private async Task OnCreate()
    {
        var name = await _dialogService.ShowInputAsync(
            "Новый плейлист",
            "Введите название:",
            placeholder: "Название плейлиста");

        if (string.IsNullOrWhiteSpace(name))
            return;

        await _playlistService.AddPlaylistAsync(new Playlist
        {
            Id = Guid.NewGuid().ToString(),
            Name = name.Trim(),
            CreationDate = DateTime.Now,
            ImagePath = "default_playlist.png", // НЕ "default.png" (default — проблемное имя на Android)
            AudioFiles = new ObservableCollection<AudioFile>(),
            VideoFiles = new ObservableCollection<VideoFileInfo>()
        });

        await LoadAsync();
    }

    // ===== Options (rename/delete one playlist) =====
    private async Task OnOptions(Playlist playlist)
    {
        if (playlist == null) return;

        string? action = await SelectionPopup.ShowAsync(
            playlist.Name,
            new[]
            {
            "Переименовать",
            "Удалить"
            },
            "Отмена");

        switch (action)
        {
            case "Переименовать":
                await RenamePlaylist(playlist);
                break;

            case "Удалить":
                await _playlistService.DeletePlaylistAsync(playlist.Id);
                await LoadAsync();
                break;
        }
    }

    private async Task RenamePlaylist(Playlist playlist)
    {
        var newName = await _dialogService.ShowInputAsync(
            "Переименовать плейлист",
            "Введите новое название:",
            initialValue: playlist.Name);

        if (string.IsNullOrWhiteSpace(newName) || newName == playlist.Name)
            return;

        playlist.Name = newName.Trim();
        await _playlistService.UpdatePlaylistAsync(playlist);
        await LoadAsync();
    }

    // ===== Sorting =====
    public void SortByNameAscending()
    {
        CurrentSortMode = "По названию (А-Я)";
        UpdatePlaylistsCollection(_allPlaylists.OrderBy(p => p.Name).ToList());
    }

    public void SortByNameDescending()
    {
        CurrentSortMode = "По названию (Я-А)";
        UpdatePlaylistsCollection(_allPlaylists.OrderByDescending(p => p.Name).ToList());
    }

    public void SortByTrackCount()
    {
        CurrentSortMode = "По количеству треков";
        UpdatePlaylistsCollection(_allPlaylists.OrderByDescending(p => p.TotalItems).ToList());
    }

    public void SortByDate()
    {
        CurrentSortMode = "По дате создания";
        UpdatePlaylistsCollection(_allPlaylists.OrderByDescending(p => p.CreationDate).ToList());
    }

    private void ApplyCurrentSort()
    {
        switch (CurrentSortMode)
        {
            case "По названию (А-Я)":
                SortByNameAscending();
                break;
            case "По названию (Я-А)":
                SortByNameDescending();
                break;
            case "По количеству треков":
                SortByTrackCount();
                break;
            case "По дате создания":
                SortByDate();
                break;
        }
    }

    private void UpdatePlaylistsCollection(List<Playlist> sortedList)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            Playlists.Clear();
            foreach (var p in sortedList)
            {
                // подписки должны остаться активными
                p.PropertyChanged -= Playlist_PropertyChanged;
                p.PropertyChanged += Playlist_PropertyChanged;

                Playlists.Add(p);
            }
            UpdateSelectionCount();
        });
    }

    public event PropertyChangedEventHandler PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string name = "")
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}