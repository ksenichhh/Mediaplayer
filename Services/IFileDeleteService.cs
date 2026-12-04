using System.Collections.Generic;
using System.Threading.Tasks;

namespace Mediaplayerr.Services
{
    public interface IFileDeleteService
    {
        Task<bool> DeleteVideoAsync(string filePath);
        Task<int> DeleteVideosAsync(IEnumerable<string> filePaths);
        Task<int> DeleteAudiosAsync(IEnumerable<string> filePaths);
    }
}