using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Mediaplayerr.Models;
using Mediaplayerr.Services;

namespace Mediaplayerr.ViewModels;

public class AddMediaItem
{
    public string Title { get; set; }
    public string Subtitle { get; set; }
    public object Source { get; set; } // Сюда ложится AudioFile или VideoFileInfo
}

public class AddMediaViewModel : INotifyPropertyChanged
{
    private readonly IAudioService _audioService;
    private readonly IVideoScannerService _videoScannerService;
    private readonly IPlaylistService _playlistService;

    private string _playlistId;
    private int _selectedTypeIndex = 0; // 0 = Аудио, 1 = Видео
    private string _statusMessage;
    private bool _isLoading;

    public string PlaylistId
    {
        get => _playlistId;
        set { _playlistId = value; OnPropertyChanged(); }
    }

    public int SelectedTypeIndex
    {
        get => _selectedTypeIndex;
        set { _selectedTypeIndex = value; OnPropertyChanged(); }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    public bool IsLoading
    {
        get => _isLoading;
        set { _isLoading = value; OnPropertyChanged(); }
    }

    public ObservableCollection<AddMediaItem> CurrentItems { get; } = new();

    public ICommand AddItemCommand { get; }

    public AddMediaViewModel(IAudioService audioService, IVideoScannerService videoScannerService)
    {
        _audioService = audioService;
        _videoScannerService = videoScannerService;
        _playlistService = new PlaylistService();

        AddItemCommand = new Command<object>(AddItem);
    }

    public async Task LoadItems()
    {
        if (IsLoading) return;

        IsLoading = true;
        StatusMessage = "Поиск файлов на устройстве...";
        CurrentItems.Clear();

        try
        {
            if (SelectedTypeIndex == 0) // Сканируем Аудио
            {
                if (_audioService != null)
                {
                    // Внимание: Если название метода в вашем IAudioService отличается, переименуйте вызов
                    var audios = await _audioService.GetAllAudiosAsync();
                    if (audios != null)
                    {
                        foreach (var audio in audios)
                        {
                            CurrentItems.Add(new AddMediaItem
                            {
                                Title = audio.Title ?? audio.FileName,
                                Subtitle = audio.ArtistAlbum,
                                Source = audio
                            });
                        }
                    }
                }
            }
            else // Сканируем Видео
            {
                if (_videoScannerService != null)
                {
                    // Внимание: Если название метода в вашем IVideoScannerService отличается, переименуйте вызов
                    var videos = await _videoScannerService.GetAllVideosAsync();
                    if (videos != null)
                    {
                        foreach (var video in videos)
                        {
                            CurrentItems.Add(new AddMediaItem
                            {
                                Title = video.FileName,
                                Subtitle = $"{video.FileSize} • {video.DurationFormatted}",
                                Source = video
                            });
                        }
                    }
                }
            }

            StatusMessage = $"Найдено файлов: {CurrentItems.Count}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Ошибка сканирования: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    // Это метод, который вызывает команда
    private async void AddItem(object item)
    {
        try
        {
            if (item == null)
            {
                StatusMessage = "item == null";
                return;
            }

            // ПОЛУЧАЕМ ОБЕРТКУ
            if (item is not AddMediaItem mediaItem)
            {
                StatusMessage = "Неверный тип";
                return;
            }

            if (string.IsNullOrEmpty(PlaylistId))
            {
                StatusMessage = "PlaylistId пуст";
                return;
            }

            bool success = false;

            // АУДИО
            if (mediaItem.Source is AudioFile audio)
            {
                success = await _playlistService
                    .AddAudioToPlaylistAsync(
                        PlaylistId,
                        audio);
            }

            // ВИДЕО
            else if (mediaItem.Source is VideoFileInfo video)
            {
                success = await _playlistService
                    .AddVideoToPlaylistAsync(
                        PlaylistId,
                        video);
            }

            if (success)
            {
                StatusMessage = $"Добавлено: {mediaItem.Title}";

                // Удаляем из списка выбора
                CurrentItems.Remove(mediaItem);

                // Обновляем PlaylistDetailPage
                MessagingCenter.Send(this, "MediaAdded", PlaylistId);
            }
            else
            {
                StatusMessage = "Не удалось сохранить файл";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    public event PropertyChangedEventHandler PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}