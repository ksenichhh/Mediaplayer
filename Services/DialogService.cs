using System.Threading.Tasks;
using Mediaplayerr.Views;

namespace Mediaplayerr.Services;

public class DialogService : IDialogService
{
    // Popup, который зарегистрирует страница при загрузке
    private static InputDialogPopup _inputPopup;

    public static void RegisterInputPopup(InputDialogPopup popup)
    {
        _inputPopup = popup;
    }

    public Task<string> ShowInputAsync(string title, string message, string initialValue = "", string placeholder = "")
    {
        if (_inputPopup == null)
            return Task.FromResult<string>(null);

        return _inputPopup.ShowAsync(title, message, initialValue, placeholder);
    }
}