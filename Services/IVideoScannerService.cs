using Mediaplayerr.Models;

namespace Mediaplayerr.Services
{
    public interface IVideoScannerService
    {
        Task<List<VideoFileInfo>> GetAllVideosAsync();
    }
}


