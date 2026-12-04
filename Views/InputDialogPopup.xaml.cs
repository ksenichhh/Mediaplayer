using System;
using System.Threading.Tasks;

namespace Mediaplayerr.Views;

public partial class InputDialogPopup : ContentView
{
    private TaskCompletionSource<string> _tcs;

    public InputDialogPopup()
    {
        InitializeComponent();
    }

    public Task<string> ShowAsync(string title, string message, string initialValue = "", string placeholder = "")
    {
        _tcs = new TaskCompletionSource<string>();

        TitleLabel.Text = title;
        MessageLabel.Text = message;
        InputEntry.Text = initialValue ?? string.Empty;
        InputEntry.Placeholder = placeholder ?? string.Empty;

        IsVisible = true;
        InputEntry.Focus();

        return _tcs.Task;
    }

    private void OnOkClicked(object sender, EventArgs e)
    {
        var text = InputEntry.Text?.Trim();
        IsVisible = false;
        _tcs?.TrySetResult(string.IsNullOrWhiteSpace(text) ? null : text);
    }

    private void OnCancelClicked(object sender, EventArgs e)
    {
        IsVisible = false;
        _tcs?.TrySetResult(null);
    }

    private void OnBackgroundTapped(object sender, TappedEventArgs e)
    {
        IsVisible = false;
        _tcs?.TrySetResult(null);
    }

    private void OnPopupTapped(object sender, TappedEventArgs e)
    {
        // Поглощаем тап, чтобы окно не закрывалось при клике внутрь
    }
}