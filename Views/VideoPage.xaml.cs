using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;
using Mediaplayerr.Models;
using Mediaplayerr.Services;
using Mediaplayerr.ViewModels;

namespace Mediaplayerr.Views;

public partial class VideoPage : ContentPage
{
    private VideoViewModel _viewModel;

    public VideoPage()
    {
        InitializeComponent();

        MessagingCenter.Subscribe<VideoFileInfo>(this, "UpdateCount", (s) => {
            MainThread.BeginInvokeOnMainThread(() => {
                _viewModel?.UpdateSelectionCount();
            });
        });

        var videoScanner = Application.Current?.Handler?.MauiContext?.Services.GetService<IVideoScannerService>();

        if (videoScanner != null)
        {
            _viewModel = new VideoViewModel(videoScanner);
            BindingContext = _viewModel;

            // Скрытие/Показ вкладок Shell при входе в режим выбора
            _viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(VideoViewModel.IsSelectionMode))
                {
                    MainThread.BeginInvokeOnMainThread(() => {
                        Shell.SetTabBarIsVisible(this, !_viewModel.IsSelectionMode);
                    });
                }
            };
        }

        // Подписка на обновление счетчика "X выбрано"
        MessagingCenter.Subscribe<VideoFileInfo>(this, "UpdateCount", (s) => {
            MainThread.BeginInvokeOnMainThread(() => {
                _viewModel?.UpdateSelectionCount();
            });
        }); }

        private void OnBackFromSelectionClicked(object sender, EventArgs e)
    {
        if (_viewModel == null) return;

        // Снимаем выделение со всех видео
        foreach (var video in _viewModel.FilteredVideos)
            video.IsSelected = false;

        _viewModel.IsSelectionMode = false;
        _viewModel.UpdateSelectionCount();
    }
    

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel == null)
        {
            var videoScanner = Application.Current?.Handler?.MauiContext?
                .Services.GetService<IVideoScannerService>();

            if (videoScanner == null)
            {
                System.Diagnostics.Debug.WriteLine("[VideoPage] IVideoScannerService не найден!");
                return;
            }

            _viewModel = new VideoViewModel(videoScanner);
            BindingContext = _viewModel;

            // Скрытие/Показ вкладок Shell при входе в режим выбора
            _viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(VideoViewModel.IsSelectionMode))
                {
                    MainThread.BeginInvokeOnMainThread(() => {
                        Shell.SetTabBarIsVisible(this, !_viewModel.IsSelectionMode);
                    });
                }
            };
        }

        if (_viewModel != null && (_viewModel.FilteredVideos == null || _viewModel.FilteredVideos.Count == 0))
        {
            await _viewModel.LoadVideosAsync();
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        try
        {
            
            GlobalPlayer?.CollapseFullPlayer();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PlaylistDetailPage] OnDisappearing error: {ex.Message}");
        }
    }

    

    private void OnMenuClicked(object sender, EventArgs e)
    {
        var popup = new MenuPopup();

        popup.RefreshClicked += async () => await _viewModel?.LoadVideosAsync();
        popup.SelectClicked += () => { if (_viewModel != null) _viewModel.IsSelectionMode = true; };
        popup.SortClicked += async () => await ShowSortMenu();
        popup.ThemeClicked += async () => await ShowThemeMenu();

        this.ShowPopup(popup);
    }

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

        if (_viewModel == null || string.IsNullOrEmpty(sort))
            return;

        if (sort == "A-Z (Имя)")
            _viewModel.SortAZ();
        else if (sort == "Z-A (Имя)")
            _viewModel.SortZA();
        else if (sort == "Дата добавления")
            _viewModel.SortDate();
        else if (sort == "Сбросить сортировку")
            _viewModel.ResetSorting();
    }

    private async Task ShowThemeMenu()
    {
        var themePopup = new MenuPopup();
        this.ShowPopup(themePopup);
    }
    
}