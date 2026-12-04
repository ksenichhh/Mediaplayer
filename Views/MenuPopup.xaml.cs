using CommunityToolkit.Maui.Views;
using Mediaplayerr.Services;
using Microsoft.Maui.Devices;

namespace Mediaplayerr.Views;

public partial class MenuPopup : Popup
{
    public event Action RefreshClicked;
    public event Action SelectClicked;
    public event Action SortClicked;
    public event Action ThemeClicked;

    private bool _isClosing;

    public MenuPopup()
    {
        InitializeComponent();

        SetPopupSize();

        PopupRoot.Loaded += (_, _) =>
        {
            SetPopupSize();
        };
    }

    private void SetPopupSize()
    {
        var displayInfo = DeviceDisplay.Current.MainDisplayInfo;

        PopupRoot.WidthRequest = displayInfo.Width / displayInfo.Density;
        PopupRoot.HeightRequest = displayInfo.Height / displayInfo.Density;
    }

    private async Task CloseSafeAsync()
    {
        if (_isClosing)
            return;

        _isClosing = true;

        try
        {
            await CloseAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MenuPopup] Close error: {ex.Message}");
        }
    }

    private async Task AnimateSelection(View view)
    {
        view.BackgroundColor = GetColorFromResources("PopupPressedColor", Color.FromArgb("#3A3A3C"));

        await Task.Delay(100);

        view.BackgroundColor = Colors.Transparent;
    }
    private Color GetColorFromResources(string key, Color fallback)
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
        await CloseSafeAsync();
    }

    private async void OnRefreshTapped(object sender, TappedEventArgs e)
    {
        await AnimateSelection((View)sender);

        RefreshClicked?.Invoke();

        await CloseSafeAsync();
    }

    private async void OnSelectTapped(object sender, TappedEventArgs e)
    {
        await AnimateSelection((View)sender);

        SelectClicked?.Invoke();

        await CloseSafeAsync();
    }

    private async void OnSortTapped(object sender, TappedEventArgs e)
    {
        await AnimateSelection((View)sender);

        await CloseSafeAsync();

        await Task.Delay(120);

        SortClicked?.Invoke();
    }

    private async void OnThemeTapped(object sender, TappedEventArgs e)
    {
        await AnimateSelection((View)sender);

        // Сначала закрываем меню с пунктами Обновить/Выбрать/Сортировать/Тема
        await CloseSafeAsync();

        // Небольшая пауза, чтобы Popup точно успел уйти из ModalStack
        await Task.Delay(200);

        string? color = await SelectionPopup.ShowAsync(
            "Тема",
            new[]
            {
            "Системная",
            "Зеленая",
            "Желтая",
            "Фиолетовая",
            "Бордовая"
            });

        if (string.IsNullOrEmpty(color))
            return;

        if (color == "Системная")
        {
            // После исправления SelectionPopup это окно откроется уже безопасно
            string? mode = await SelectionPopup.ShowAsync(
                "Режим системной темы",
                new[]
                {
                "Темная тема",
                "Светлая тема"
                });

            if (string.IsNullOrEmpty(mode))
                return;

            bool isDark = mode == "Темная тема";

            ThemeService.ApplyTheme("Системная", isDark);
        }
        else
        {
            // Все цветные темы остаются только тёмными
            ThemeService.ApplyTheme(color, true);
        }
    }
}