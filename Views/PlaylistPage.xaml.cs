using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;
using Mediaplayerr.Services;
using Mediaplayerr.ViewModels;

namespace Mediaplayerr.Views;

public partial class PlaylistPage : ContentPage
{
    private PlaylistViewModel _viewModel;

    public PlaylistPage()
    {
        InitializeComponent();
        DialogService.RegisterInputPopup(InputPopup);
        _viewModel = new ViewModels.PlaylistViewModel();
        BindingContext = _viewModel;
        _viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(PlaylistViewModel.IsSelectionMode))
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    Shell.SetTabBarIsVisible(this, !_viewModel.IsSelectionMode);
                });
            }
        };
    }

    private async void OnPlaylistTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is Models.Playlist playlist)
        {
            await Shell.Current.GoToAsync($"PlaylistDetail?playlistId={playlist.Id}");
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        

        if (_viewModel != null)
        {
            await _viewModel.LoadAsync();
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        GlobalPlayer?.CollapseFullPlayer();
    }

    
    // MENU
    private async void OnMenuClicked(object sender, EventArgs e)
    {
        var popup = new MenuPopup();

        popup.RefreshClicked += OnRefreshClicked;
        popup.SelectClicked += OnSelectClicked;
        popup.SortClicked += OnSortClicked;
        popup.ThemeClicked += OnThemeClicked;

        await this.ShowPopupAsync(popup);
    }

    // REFRESH HANDLER
    private async void OnRefreshClicked()
    {
        await RefreshAll();
    }

    // SELECT HANDLER
    private void OnSelectClicked()
    {
        EnterSelectionMode();
    }

    // SORT HANDLER
    private async void OnSortClicked()
    {
        await ShowSortMenu();
    }

    // THEME HANDLER
    private async void OnThemeClicked()
    {
        await ShowThemeMenu();
    }

    // REFRESH
    private async Task RefreshAll()
    {
        MediaRefreshService.RefreshAll();

        if (_viewModel != null)
        {
            await _viewModel.LoadAsync();
        }

    }

    // SELECTION MODE
    private void EnterSelectionMode()
    {
        if (_viewModel == null)
            return;

        _viewModel.IsSelectionMode = !_viewModel.IsSelectionMode;

        // Опционально: показать уведомление о режиме выбора
        if (_viewModel.IsSelectionMode)
        {
            System.Diagnostics.Debug.WriteLine("Режим выбора включен для плейлистов");
        }
    }

    // SORT MENU
    private async Task ShowSortMenu()
    {
        string? sort = await SelectionPopup.ShowAsync(
    "Сортировка",
    new[]
    {
        "A-Z (Имя)",
        "Z-A (Имя)",
        "Дата добавления",
        "Сбросить сортировку"
    });

        switch (sort)
        {
            case "По названию (А-Я)":
                _viewModel?.SortByNameAscending();
                break;

            case "По названию (Я-А)":
                _viewModel?.SortByNameDescending();
                break;

            case "По количеству треков":
                _viewModel?.SortByTrackCount();
                break;

            case "По дате создания":
                _viewModel?.SortByDate();
                break;
        }
    }

    // THEME MENU
    private async Task ShowThemeMenu()
    {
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

        // Здесь нужно реализовать реальную смену темы
        switch (color)
        {
            case "Системная":
                Application.Current.UserAppTheme = AppTheme.Unspecified;
                break;
            case "Розовая":
                await ApplyCustomTheme("Pink");
                break;
            case "Зеленая":
                await ApplyCustomTheme("Green");
                break;
            case "Желтая":
                await ApplyCustomTheme("Yellow");
                break;
            case "Бордовая":
                await ApplyCustomTheme("Burgundy");
                break;
            case "Фиолетовая":
                await ApplyCustomTheme("Purple");
                break;
        }

        await DisplayAlert(
            "Тема",
            $"Выбрана тема: {color}",
            "OK");
    }

    // Пример метода для смены кастомной темы
    private async Task ApplyCustomTheme(string themeName)
    {
        // Здесь логика применения кастомной темы
        System.Diagnostics.Debug.WriteLine($"Применяем тему: {themeName}");

        // Пример с загрузкой словаря ресурсов:
        // var theme = new ResourceDictionary
        // {
        //     Source = new Uri($"Themes/{themeName}Theme.xaml", UriKind.Relative)
        // };
        // Application.Current.Resources.MergedDictionaries.Add(theme);

        await Task.CompletedTask;
    }
}