using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;

namespace Mediaplayerr.Views;

public partial class SelectionPopup : Popup
{
    private readonly TaskCompletionSource<string?> _resultSource = new();
    private bool _isClosed;

    public Task<string?> Result => _resultSource.Task;

    public SelectionPopup(string title, IEnumerable<string> options, string cancelText = "Отмена")
    {
        InitializeComponent();

        TitleLabel.Text = title;
        CancelLabel.Text = cancelText;

        PopupRoot.Loaded += (_, _) => SetPopupSize();

        BuildOptions(options);
    }

    public static async Task<string?> ShowAsync(
        string title,
        IEnumerable<string> options,
        string cancelText = "Отмена")
    {
        var popup = new SelectionPopup(title, options, cancelText);

        var page = Shell.Current?.CurrentPage
                   ?? Application.Current?.Windows.FirstOrDefault()?.Page;

        if (page == null)
            return null;

        page.ShowPopup(popup);

        return await popup.Result;
    }

    private void SetPopupSize()
    {
        var displayInfo = DeviceDisplay.Current.MainDisplayInfo;

        PopupRoot.WidthRequest = displayInfo.Width / displayInfo.Density;
        PopupRoot.HeightRequest = displayInfo.Height / displayInfo.Density;
    }

    private void BuildOptions(IEnumerable<string> options)
    {
        OptionsLayout.Children.Clear();

        var list = options?.ToList() ?? new List<string>();

        for (int i = 0; i < list.Count; i++)
        {
            string option = list[i];

            var row = new Grid
            {
                Padding = new Thickness(22, 15),
                BackgroundColor = Colors.Transparent
            };

            var label = new Label
            {
                Text = option,
                FontSize = 16,
                VerticalOptions = LayoutOptions.Center
            };

            label.SetDynamicResource(Label.TextColorProperty, "PopupTextColor");

            row.Children.Add(label);

            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await SelectOptionAsync(option, row);
            row.GestureRecognizers.Add(tap);

            OptionsLayout.Children.Add(row);

            if (i < list.Count - 1)
            {
                var divider = new BoxView
                {
                    HeightRequest = 0.5,
                    Margin = new Thickness(20, 0)
                };

                divider.SetDynamicResource(BoxView.ColorProperty, "PopupDividerColor");

                OptionsLayout.Children.Add(divider);
            }
        }
    }

    private async Task SelectOptionAsync(string option, View row)
    {
        await AnimateSelection(row);
        await CloseWithResultAsync(option);
    }

    private async Task AnimateSelection(View view)
    {
        view.BackgroundColor = GetColor("PopupPressedColor", Color.FromArgb("#3A3A3C"));
        await Task.Delay(100);
        view.BackgroundColor = Colors.Transparent;
    }

    private Color GetColor(string key, Color fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) == true &&
            value is Color color)
        {
            return color;
        }

        return fallback;
    }

    private async void OnOutsideTapped(object sender, TappedEventArgs e)
    {
        await CloseWithResultAsync(null);
    }

    private async void OnCancelTapped(object sender, TappedEventArgs e)
    {
        await CloseWithResultAsync(null);
    }

    private async Task CloseWithResultAsync(string? result)
    {
        if (_isClosed)
            return;

        _isClosed = true;

        try
        {
            // Сначала полностью закрываем popup
            await CloseAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SelectionPopup] Close error: {ex.Message}");
        }
        finally
        {
            // Только после закрытия отдаём результат вызывающему коду
            _resultSource.TrySetResult(result);
        }
    }
}