using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Mediaplayerr.Models;
using Mediaplayerr.Services;
using Mediaplayerr.Views;

namespace Mediaplayerr.ViewModels
{
    public class AudioViewModel : INotifyPropertyChanged
    {
        private readonly IAudioService _audioService;
        private readonly IPlaylistService _playlistService;

        private List<AudioFile> _audios = new();
        private List<AudioFile> _originalAudios = new();
        private ObservableCollection<AudioFile> _filteredAudios = new();
        private AudioFile? _selectedAudio;
        private bool _isLoading;
        private bool _isRefreshing;
        private string _searchText = string.Empty;
        private ImageSource? _coverImage;
        private string _statusMessage = "";
        private bool _isSelectionMode;
        private string _selectionHeaderText = "0 выбрано";
        public bool HasAddToPlaylist => true;
        public string HeaderTitle => IsSelectionMode ? SelectionHeaderText : "Музыка";

        public string SelectionHeaderText
        {
            get => _selectionHeaderText;
            set { _selectionHeaderText = value; OnPropertyChanged(); }
        }

        public ObservableCollection<AudioFile> FilteredAudios
        {
            get => _filteredAudios;
            set { _filteredAudios = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsEmpty)); }
        }

        public AudioFile? SelectedAudio
        {
            get => _selectedAudio;
            set
            {
                _selectedAudio = value;
                OnPropertyChanged();
                LoadCover();
            }
        }

        public ImageSource? CoverImage
        {
            get => _coverImage;
            set { _coverImage = value; OnPropertyChanged(); }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsNotLoading)); OnPropertyChanged(nameof(IsEmpty)); }
        }

        public bool IsRefreshing
        {
            get => _isRefreshing;
            set { _isRefreshing = value; OnPropertyChanged(); }
        }

        public bool IsSelectionMode
        {
            get => _isSelectionMode;
            set
            {
                _isSelectionMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HeaderTitle));

                if (!value)
                    ResetSelection();
            }
        }

        public bool IsNotLoading => !IsLoading;
        public bool IsEmpty => !IsLoading && FilteredAudios.Count == 0;

        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(); FilterAudios(); }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        // КОМАНДЫ
        public ICommand LoadAudiosCommand { get; }
        public ICommand PlayAudioCommand { get; set; }
        public ICommand RefreshCommand { get; }
        public ICommand CancelSelectionCommand { get; }
        public ICommand AddToPlaylistCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand ShareCommand { get; }
        


        public AudioViewModel(IAudioService audioService)
        {
            _audioService = audioService;
            _playlistService = new PlaylistService(); // Инициализация сервиса плейлистов

            LoadAudiosCommand = new Command(async () => await LoadAudiosAsync());
            RefreshCommand = new Command(async () => await RefreshAsync());

            // Инициализация команд для режима выбора
            CancelSelectionCommand = new Command(() =>
            {
                IsSelectionMode = false;
            });

            AddToPlaylistCommand = new Command(async () => await AddSelectedToPlaylist());
            DeleteCommand = new Command(async () => await DeleteSelected());
            ShareCommand = new Command(async () => await ShareSelected());
            

            PlayAudioCommand = new Command<AudioFile>(audio =>
            {
                if (audio == null) return;

                if (IsSelectionMode)
                {
                    audio.IsSelected = !audio.IsSelected;
                    UpdateSelectionCount();
                    return;
                }

                int index = FilteredAudios.IndexOf(audio);
                PlaybackService.Instance.ToggleTrack(
                    audio,
                    FilteredAudios,
                    index);
            });
        }

        public void UpdateSelectionCount()
        {
            int count = _audios.Count(x => x.IsSelected);
            SelectionHeaderText = $"{count} выбрано";
        }

        private void ResetSelection()
        {
            foreach (var audio in _audios) audio.IsSelected = false;
            UpdateSelectionCount();
        }

        public async Task LoadAudiosAsync()
        {
            if (IsLoading) return;
            try
            {
                IsLoading = true;
                StatusMessage = "Загрузка аудиофайлов...";
                var permissionGranted = await CheckAudioPermissionAsync();
                if (!permissionGranted) { StatusMessage = "Нет доступа"; return; }

                var list = await _audioService.GetAllAudiosAsync();
                _audios = list?.ToList() ?? new List<AudioFile>();
                _originalAudios = _audios.ToList();

                
                FilterAudios();
                StatusMessage = $"Найдено аудиофайлов: {_audios.Count}";
            }
            catch (Exception ex)
            {
                StatusMessage = "Ошибка загрузки";
                System.Diagnostics.Debug.WriteLine(ex);
            }
            finally { IsLoading = false; }
        }

        private void FilterAudios()
        {
            var filtered = string.IsNullOrWhiteSpace(SearchText)
                ? _audios
                : _audios.Where(a =>
                    (a.Title?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (a.Artist?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();

            FilteredAudios = new ObservableCollection<AudioFile>(filtered);
        }

        // --- ДЕЙСТВИЯ С ВЫБРАННЫМИ ФАЙЛАМИ ---

        private async Task AddSelectedToPlaylist()
        {
            var selected = _audios.Where(x => x.IsSelected).ToList();
            if (!selected.Any()) return;

            var playlists = await _playlistService.GetAllPlaylistsAsync();
            var names = playlists.Select(p => p.Name).ToArray();

            string? choice = await SelectionPopup.ShowAsync("Добавить в плейлист",names);
            if (string.IsNullOrEmpty(choice))
                return;
        }

        private async Task ShareSelected()
        {
            var selected = _audios.Where(x => x.IsSelected).ToList();
            if (!selected.Any()) return;

            var files = selected.Select(x => new ShareFile(x.FilePath)).ToList();
            await Share.Default.RequestAsync(new ShareMultipleFilesRequest { Title = "Поделиться аудио", Files = files });
        }

        private async Task DeleteSelected()
        {
            var selected = _audios.Where(x => x.IsSelected).ToList();
            if (!selected.Any()) return;

            bool confirm = await Shell.Current.DisplayAlert(
                "Удаление",
                $"Удалить {selected.Count} файла(ов)?",
                "Удалить",
                "Отмена");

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

                var paths = selected.Select(a => a.FilePath).ToList();
                int deleted = await deleteService.DeleteAudiosAsync(paths);

                if (deleted > 0)
                {
                    await LoadAudiosAsync();
                    IsSelectionMode = false;
                    await Shell.Current.DisplayAlert("Готово", $"Удалено: {deleted}", "OK");
                }
                else
                {
                    await Shell.Current.DisplayAlert("Ошибка", "Файлы не были удалены", "OK");
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        // --- СОРТИРОВКА ---
        public void SortAZ() => RefreshCollection(FilteredAudios.OrderBy(x => x.Title ?? x.FileName).ToList());
        public void SortZA() => RefreshCollection(FilteredAudios.OrderByDescending(x => x.Title ?? x.FileName).ToList());
        public void SortArtists() => RefreshCollection(FilteredAudios.OrderBy(x => x.Artist).ToList());
        public void SortAlbums() => RefreshCollection(FilteredAudios.OrderBy(x => x.Album).ToList());
        public void SortDate() => RefreshCollection(FilteredAudios.OrderByDescending(x => x.Id).ToList());
        public void ResetSorting() => FilterAudios();

        private void RefreshCollection(List<AudioFile> sorted)
        {
            FilteredAudios.Clear();
            foreach (var item in sorted) FilteredAudios.Add(item);
        }

        // Остальные системные методы
        public async Task RefreshAsync()
        {
            IsRefreshing = true;
            await LoadAudiosAsync();
            IsRefreshing = false;
        }

        // ============================================
        // ПРОВЕРКА И ЗАПРОС РАЗРЕШЕНИЙ НА АУДИО
        // ============================================
        private async Task<bool> CheckAudioPermissionAsync()
        {
#if ANDROID
            if (OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                // Android 13+ — READ_MEDIA_AUDIO
                var customPermission = new Mediaplayerr.Permissions.ReadMediaAudioPermission();
                var status = await customPermission.CheckStatusAsync();

                if (status != PermissionStatus.Granted)
                    status = await customPermission.RequestAsync();

                return status == PermissionStatus.Granted;
            }
            else
            {
                // Android 12 и ниже — READ_EXTERNAL_STORAGE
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

        // ============================================
        // ЗАГРУЗКА ОБЛОЖКИ ВЫБРАННОГО ТРЕКА
        // ============================================
        private void LoadCover()
        {
            try
            {
                if (SelectedAudio == null)
                {
                    CoverImage = null;
                    return;
                }

                // Если у трека уже есть обложка через CoverSource — используем её
                if (SelectedAudio.CoverSource != null)
                {
                    CoverImage = SelectedAudio.CoverSource;
                    return;
                }

                // Иначе — заглушка
                CoverImage = ImageSource.FromFile("default_cover.png");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AudioViewModel] Ошибка загрузки обложки: {ex.Message}");
                CoverImage = null;
            }

            foreach (var a in _audios)
            {
                System.Diagnostics.Debug.WriteLine($"[Audio] Title={a.Title}, CoverUri='{a.CoverUri}', HasCover={!string.IsNullOrEmpty(a.CoverUri)}");
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        
    }
}