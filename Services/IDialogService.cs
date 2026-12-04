using System.Threading.Tasks;

namespace Mediaplayerr.Services;

public interface IDialogService
{
    Task<string> ShowInputAsync(string title, string message, string initialValue = "", string placeholder = "");
}