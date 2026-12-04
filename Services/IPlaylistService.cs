using System.Collections.ObjectModel;
using Mediaplayerr.Models;

namespace Mediaplayerr.Services
{
    public interface IPlaylistService
    {
        Task<ObservableCollection<Playlist>> GetAllPlaylistsAsync();
        Task<Playlist> GetPlaylistByIdAsync(string id);
        Task<bool> AddPlaylistAsync(Playlist playlist);
        Task<bool> UpdatePlaylistAsync(Playlist playlist);
        Task<bool> DeletePlaylistAsync(string id);
        Task<bool> AddAudioToPlaylistAsync(string playlistId, AudioFile audioFile);
        Task<bool> AddVideoToPlaylistAsync(string playlistId, VideoFileInfo videoFile);
        Task<bool> RemoveAudioFromPlaylistAsync(string playlistId, string audioFilePath);
        Task<bool> RemoveVideoFromPlaylistAsync(string playlistId, string videoFilePath);
        Task<bool> SavePlaylistsAsync();
        Task<bool> LoadPlaylistsAsync();
    }
}