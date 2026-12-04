using Mediaplayerr.Models;
using Mediaplayerr.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Mediaplayerr.Views;

namespace Mediaplayerr.ViewModels
{
    public class VideoViewModel : INotifyPropertyChanged
    {
        private readonly IVideoScannerService _videoScanner;
        private ObservableCollection<VideoFileInfo> _allVideos;
        private ObservableCollection<VideoFileInfo> _filteredVideos;
        private bool _isLoading;
        private bool _isEmpty;
        private string _searchText;
        private string _statusMessage;
        private string _selectionHeaderText = "0 выбрано";
        private readonly IPlaylistService _playlistService = new PlaylistService();
        private List<VideoFileInfo> _originalVideos = new();
        private bool _isSelectionMode;

        public bool HasAddToPlaylist => true;

        public ObservableCollection<VideoFileInfo> FilteredVideos
        {
            get => _filteredVideos;
            set { _filteredVideos = value; OnPropertyChanged(); }
        }

        public string SelectionHeaderText
        {
            get => _selectionHeaderText;
            set
            {
                _selectionHeaderText = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HeaderTitle));
            }
        }

        public string HeaderTitle => IsSelectionMode ? SelectionHeaderText : "Видео";

        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsNotLoading)); }
        }

        public bool IsNotLoading => !IsLoading;

        public bool IsEmpty
        {
            get => _isEmpty;
            set { _isEmpty = value; OnPropertyChanged(); }
        }

        public bool IsSelectionMode
        {
            get => _isSelectionMode;
            set
            {
                _isSelectionMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HeaderTitle));
            }
        }

        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(); FilterVideos(); }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        public ICommand LoadVideosCommand { get; }
        public ICommand PlayVideoCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand CancelSelectionCommand { get; }
        public ICommand AddToPlaylistCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand ShareCommand { get; }

        // ====== КОНСТРУКТОР ======
        public VideoViewModel(IVideoScannerService videoScanner)
        {
            _videoScanner = videoScanner;
            _allVideos = new ObservableCollection<VideoFileInfo>();
            _filteredVideos = new ObservableCollection<VideoFileInfo>();

            LoadVideosCommand = new Command(async () => await LoadVideosAsync());
            PlayVideoCommand = new Command<VideoFileInfo>(async (video) => await OnPlayVideo(video));
            RefreshCommand = new Command(async () => await LoadVideosAsync());

            CancelSelectionCommand = new Command(() =>
            {
                IsSelectionMode = false;
                foreach (var v in _allVideos) v.IsSelected = false;
                UpdateSelectionCount();
            });
            AddToPlaylistCommand = new Command(async () => await AddSelectedToPlaylist());
            DeleteCommand = new Command(async () => await DeleteSelected());
            ShareCommand = new Command(async () => await ShareSelected());
        }

        private async Task OnPlayVideo(VideoFileInfo video)
        {
            if (IsSelectionMode)
            {
                video.IsSelected = !video.IsSelected;
                UpdateSelectionCount();
            }
            else
            {
                await PlayVideoAsync(video);
            }
        }

        public void UpdateSelectionCount()
        {
            int count = _allVideos.Count(x => x.IsSelected);
            SelectionHeaderText = $"{count} выбрано";
        }

        private async Task AddSelectedToPlaylist()
        {
            var selected = _allVideos.Where(x => x.IsSelected).ToList();
            if (!selected.Any()) return;

            var playlists = await _playlistService.GetAllPlaylistsAsync();
            var names = playlists.Select(p => p.Name).ToArray();

            string? choice = await SelectionPopup.ShowAsync("Добавить в плейлист",names);

            if (string.IsNullOrWhiteSpace(choice))
                return;

            var target = playlists.FirstOrDefault(p => p.Name == choice);
            if (target == null)
            {
                await Shell.Current.DisplayAlert("Ошибка", "Плейлист не найден", "OK");
                return;
            }

            foreach (var video in selected)
                await _playlistService.AddVideoToPlaylistAsync(target.Id, video);

            IsSelectionMode = false;
            foreach (var v in _allVideos) v.IsSelected = false;
            UpdateSelectionCount();

            await Shell.Current.DisplayAlert("Успех", "Видео добавлены в плейлист", "OK");
        }

        private async Task ShareSelected()
        {
            var selected = _allVideos.Where(x => x.IsSelected).ToList();
            if (!selected.Any()) return;
            var files = selected.Select(x => new ShareFile(x.FilePath)).ToList();
            await Share.Default.RequestAsync(new ShareMultipleFilesRequest
            {
                Title = "Поделиться видео",
                Files = files
            });
        }

        private async Task DeleteSelected()
        {
            var selected = _allVideos.Where(x => x.IsSelected).ToList();
            if (!selected.Any()) return;

            bool confirm = await Shell.Current.DisplayAlert(
                "Удаление", $"Удалить {selected.Count} видео?", "Да", "Нет");

            if (!confirm) return;

            try
            {
                var deleteService = Application.Current?.Handler?.MauiContext?
                    .Services.GetService<IFileDeleteService>();

                if (deleteService == null)
                {
                    await Shell.Current.DisplayAlert("Ошибка", "Сервис удаления недоступен", "OK");
                    return;
                }

                var paths = selected.Select(v => v.FilePath).ToList();
                int deleted = await deleteService.DeleteVideosAsync(paths);

                if (deleted > 0)
                {
                    await LoadVideosAsync();
                    IsSelectionMode = false;
                    await Shell.Current.DisplayAlert("Готово", $"Удалено: {deleted}", "OK");
                }
                else
                {
                    await Shell.Current.DisplayAlert("Отмена", "Файлы не были удалены", "OK");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Delete] {ex}");
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        public async Task LoadVideosAsync()
        {
            if (IsLoading) return;

            try
            {
                IsLoading = true;
                IsEmpty = false;
                StatusMessage = "Сканирование видеофайлов...";

                var status = await CheckAndRequestPermissionAsync();
                if (!status)
                {
                    StatusMessage = "Нет разрешения на доступ к файлам";
                    IsEmpty = true;
                    return;
                }

                var videos = await _videoScanner.GetAllVideosAsync();
                _allVideos.Clear();
                foreach (var video in videos)
                    _allVideos.Add(video);

                _originalVideos = _allVideos.ToList();
                FilterVideos();

                StatusMessage = $"Найдено видеофайлов: {_allVideos.Count}";
                IsEmpty = _allVideos.Count == 0;
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка: {ex.Message}";
                IsEmpty = true;
                System.Diagnostics.Debug.WriteLine(ex);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void FilterVideos()
        {
            var filtered = string.IsNullOrWhiteSpace(SearchText)
                ? _allVideos.ToList()
                : _allVideos.Where(v => v.FileName.Contains(SearchText, StringComparison.OrdinalIgnoreCase)).ToList();

            FilteredVideos = new ObservableCollection<VideoFileInfo>(filtered);
            IsEmpty = FilteredVideos.Count == 0 && !IsLoading;
        }

        private async Task PlayVideoAsync(VideoFileInfo video)
        {
            if (video == null) return;

            try
            {
                if (PlaybackService.Instance.IsPlaying && !PlaybackService.Instance.IsVideo)
                    PlaybackService.Instance.TogglePlay();

                var playerPage = new Views.VideoPlayerPage(video.FilePath, video.FileName, video.FileSize);
                await Shell.Current.Navigation.PushAsync(playerPage);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                await Shell.Current.DisplayAlert("Ошибка", $"Не удалось открыть видео: {ex.Message}", "ОК");
            }
        }

        public void SortAZ() => RefreshCollection(FilteredVideos.OrderBy(x => x.FileName).ToList());
        public void SortZA() => RefreshCollection(FilteredVideos.OrderByDescending(x => x.FileName).ToList());
        public void SortDate() => RefreshCollection(FilteredVideos.OrderByDescending(x => x.DateAdded).ToList());
        public void ResetSorting() => RefreshCollection(_originalVideos.ToList());

        private void RefreshCollection(List<VideoFileInfo> sorted)
        {
            FilteredVideos.Clear();
            foreach (var item in sorted) FilteredVideos.Add(item);
        }

        private async Task<bool> CheckAndRequestPermissionAsync()
        {
#if ANDROID
            if (OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                var customPermission = new Mediaplayerr.Permissions.ReadMediaVideoPermission();
                var status = await customPermission.CheckStatusAsync();
                if (status != PermissionStatus.Granted)
                    status = await customPermission.RequestAsync();
                return status == PermissionStatus.Granted;
            }
            else
            {
                var status = await Microsoft.Maui.ApplicationModel.Permissions
                    .CheckStatusAsync<Microsoft.Maui.ApplicationModel.Permissions.StorageRead>();
                if (status != PermissionStatus.Granted)
                    status = await Microsoft.Maui.ApplicationModel.Permissions
                        .RequestAsync<Microsoft.Maui.ApplicationModel.Permissions.StorageRead>();
                return status == PermissionStatus.Granted;
            }
#else
            return true;
#endif
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}