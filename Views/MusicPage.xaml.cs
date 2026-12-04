using CommunityToolkit.Maui.Extensions;
using Mediaplayerr.Models;
using Mediaplayerr.Services;
using Mediaplayerr.ViewModels;

namespace Mediaplayerr.Views;

public partial class MusicPage : ContentPage
{
    private AudioViewModel _viewModel;

    public MusicPage()
    {
        InitializeComponent();

        // Подписка на обновление счетчика выбора
        MessagingCenter.Subscribe<AudioFile>(this, "UpdateCount", (s) =>
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                _viewModel?.UpdateSelectionCount();
            });
        });
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            if (_viewModel == null)
            {
                var audioService = Application.Current?.Handler?.MauiContext?
                    .Services.GetService<IAudioService>();

                if (audioService == null)
                {
                    System.Diagnostics.Debug.WriteLine("IAudioService не найден!");
                    return;
                }

                _viewModel = new AudioViewModel(audioService);

                // Скрываем нижние вкладки в режиме выбора
                _viewModel.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == nameof(AudioViewModel.IsSelectionMode))
                    {
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            Shell.SetTabBarIsVisible(this, !_viewModel.IsSelectionMode);
                        });
                    }
                };

                BindingContext = _viewModel;
            }

            if (_viewModel.FilteredAudios.Count == 0)
            {
                await _viewModel.LoadAudiosAsync();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка в MusicPage: {ex.Message}");
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        GlobalPlayer?.CollapseFullPlayer();
    }


    private void OnMenuClicked(object sender, EventArgs e)
    {
        if (_viewModel == null) return;

        var popup = new MenuPopup();

        popup.RefreshClicked += async () => await _viewModel.LoadAudiosAsync();
        popup.SelectClicked += () => _viewModel.IsSelectionMode = true;

        popup.SortClicked += async () =>
        {
            string? choice = await SelectionPopup.ShowAsync(
                "Сортировать по",
                new[]
                {
            "Названию (А-Я)",
            "Названию (Я-А)",
            "Исполнителю",
            "Альбому",
            "Дате добавления",
            "Сбросить сортировку"
                });

            if (string.IsNullOrEmpty(choice))
                return;

            switch (choice)
            {
                case "Названию (А-Я)":
                    _viewModel.SortAZ();
                    break;

                case "Названию (Я-А)":
                    _viewModel.SortZA();
                    break;

                case "Исполнителю":
                    _viewModel.SortArtists();
                    break;

                case "Альбому":
                    _viewModel.SortAlbums();
                    break;

                case "Дате добавления":
                    _viewModel.SortDate();
                    break;

                case "Сбросить сортировку":
                    _viewModel.ResetSorting();
                    break;
            }
        };

        this.ShowPopup(popup);   // ✅ ВАЖНО
    }
}