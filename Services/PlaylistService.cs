using System.Collections.ObjectModel;
using System.Text.Json;
using Mediaplayerr.Models;
using System.Diagnostics;

namespace Mediaplayerr.Services
{
    public class PlaylistService : IPlaylistService
    {
        private ObservableCollection<Playlist> _playlists;
        private readonly string _playlistsFilePath;

        // Переменные для безопасной асинхронной инициализации без зависания UI
        private bool _isInitialized = false;
        private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);

        public PlaylistService()
        {
            _playlists = new ObservableCollection<Playlist>();
            _playlistsFilePath = Path.Combine(FileSystem.AppDataDirectory, "playlists.json");
        }

        // ИСПРАВЛЕНО: Метод безопасной гарантированной инициализации базы данных плейлистов
        private async Task EnsureInitializedAsync()
        {
            if (_isInitialized) return;

            await _semaphore.WaitAsync();
            try
            {
                if (!_isInitialized)
                {
                    await LoadPlaylistsAsync();
                    _isInitialized = true;
                }
            }
            finally
            {
                _semaphore.Release();
            }
        }

        private async Task InitializeDefaultPlaylistsAsync()
        {
            if (_playlists.Count == 0)
            {
                var favorites = new Playlist
                {
                    Id = "favorites",
                    Name = "Избранное",
                    Description = "Ваши любимые треки и видео",
                    CreationDate = DateTime.Now,
                    ImagePath = "favorite.png"
                };

                var defaultPlaylist = new Playlist
                {
                    Id = "all_media",
                    Name = "По умолчанию",
                    Description = "Все медиафайлы",
                    CreationDate = DateTime.Now,
                    ImagePath = "default_cover.png"
                };

                _playlists.Add(favorites);
                _playlists.Add(defaultPlaylist);

                await SavePlaylistsAsync();
            }
        }

        public async Task<ObservableCollection<Playlist>> GetAllPlaylistsAsync()
        {
            // Обязательно загружаем данные из JSON-файла
            await LoadPlaylistsAsync();
            return _playlists;
        }

        public async Task<Playlist> GetPlaylistByIdAsync(string id)
        {
            // Обязательно загружаем свежие данные из файла перед тем как искать!
            await LoadPlaylistsAsync();
            return _playlists.FirstOrDefault(p => p.Id == id);
        }

        public async Task<bool> AddPlaylistAsync(Playlist playlist)
        {
            try
            {
                await EnsureInitializedAsync();
                _playlists.Add(playlist);
                return await SavePlaylistsAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PlaylistService] Ошибка добавления плейлиста: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> UpdatePlaylistAsync(Playlist playlist)
        {
            try
            {
                await EnsureInitializedAsync();
                var existing = _playlists.FirstOrDefault(p => p.Id == playlist.Id);
                if (existing != null)
                {
                    _playlists.Remove(existing);
                    _playlists.Add(playlist);
                    return await SavePlaylistsAsync();
                }
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PlaylistService] Ошибка обновления: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeletePlaylistAsync(string id)
        {
            try
            {
                await EnsureInitializedAsync();
                var playlist = _playlists.FirstOrDefault(p => p.Id == id);
                if (playlist != null)
                {
                    _playlists.Remove(playlist);
                    return await SavePlaylistsAsync();
                }
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PlaylistService] Ошибка удаления плейлиста: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> AddAudioToPlaylistAsync(string playlistId, AudioFile audioFile)
        {
            try
            {
                await EnsureInitializedAsync();
                var playlist = _playlists.FirstOrDefault(p => p.Id == playlistId);
                if (playlist != null)
                {
                    playlist.AddAudioFile(audioFile);
                    return await SavePlaylistsAsync();
                }
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PlaylistService] Ошибка добавления аудио: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> RemoveAudioFromPlaylistAsync(string playlistId, string audioFilePath)
        {
            try
            {
                await EnsureInitializedAsync();
                var playlist = _playlists.FirstOrDefault(p => p.Id == playlistId);
                if (playlist != null)
                {
                    var result = playlist.RemoveAudioFile(audioFilePath);
                    if (result)
                    {
                        return await SavePlaylistsAsync();
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PlaylistService] Ошибка удаления аудио: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> AddVideoToPlaylistAsync(string playlistId, VideoFileInfo videoFile)
        {
            try
            {
                await EnsureInitializedAsync();
                var playlist = _playlists.FirstOrDefault(p => p.Id == playlistId);
                if (playlist != null)
                {
                    playlist.AddVideoFile(videoFile);

                    // ИСПРАВЛЕНО: возвращаем результат сохранения (теперь вернет true)
                    bool saveSuccess = await SavePlaylistsAsync();
                    if (!saveSuccess)
                    {
                        Debug.WriteLine("[PlaylistService] Не удалось записать изменения на диск в SavePlaylistsAsync.");
                        return false;
                    }
                    return true;
                }
                Debug.WriteLine($"[PlaylistService] Плейлист с ID {playlistId} не найден для добавления видео.");
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PlaylistService] КРИТИЧЕСКАЯ Ошибка добавления видео: {ex}");
                return false;
            }
        }

        public async Task<bool> RemoveVideoFromPlaylistAsync(string playlistId, string videoFilePath)
        {
            try
            {
                await EnsureInitializedAsync();
                var playlist = _playlists.FirstOrDefault(p => p.Id == playlistId);
                if (playlist != null)
                {
                    var result = playlist.RemoveVideoFile(videoFilePath);
                    if (result)
                    {
                        return await SavePlaylistsAsync();
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PlaylistService] Ошибка удаления видео: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> SavePlaylistsAsync()
        {
            try
            {
                var json = JsonSerializer.Serialize(_playlists, new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNameCaseInsensitive = true
                });

                var directory = Path.GetDirectoryName(_playlistsFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                await File.WriteAllTextAsync(_playlistsFilePath, json);
                return true;
            }
            catch (Exception ex)
            {
                // ИСПРАВЛЕНО: Логируем подробную ошибку сериализации
                Debug.WriteLine($"[PlaylistService] КРИТИЧЕСКАЯ ОШИБКА JSON СЕРИАЛИЗАЦИИ: {ex}");
                return false;
            }
        }

        public async Task<bool> LoadPlaylistsAsync()
        {
            try
            {
                if (File.Exists(_playlistsFilePath))
                {
                    // ИСПРАВЛЕНО: Просто читаем текст без предварительной ошибочной перезаписи пустотой
                    var json = await File.ReadAllTextAsync(_playlistsFilePath);

                    if (string.IsNullOrWhiteSpace(json))
                    {
                        await InitializeDefaultPlaylistsAsync();
                        return true;
                    }

                    var playlists = JsonSerializer.Deserialize<ObservableCollection<Playlist>>(json);

                    if (playlists != null)
                    {
                        _playlists = playlists;
                        return true;
                    }
                }

                await InitializeDefaultPlaylistsAsync();
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[PlaylistService] Ошибка загрузки данных с диска: {ex.Message}");
                _playlists = new ObservableCollection<Playlist>();
                await InitializeDefaultPlaylistsAsync();
                return false;
            }
        }
    }
}