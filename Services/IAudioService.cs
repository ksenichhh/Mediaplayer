using Mediaplayerr.Models;

namespace Mediaplayerr.Services
{
    public interface IAudioService
    {
        Task<IList<AudioFile>> GetAllAudiosAsync();
    }
}




