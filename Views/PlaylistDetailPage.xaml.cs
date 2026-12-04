using Mediaplayerr.Services;
using Mediaplayerr.ViewModels;

namespace Mediaplayerr.Views;

[QueryProperty(nameof(PlaylistId), "playlistId")]
public partial class PlaylistDetailPage : ContentPage
{
    public string PlaylistId { get; set; }

    public PlaylistDetailPage()
    {
        InitializeComponent();
        var vm = new ViewModels.PlaylistDetailViewModel();
        BindingContext = vm;

        // Слушаем, если были добавлены новые файлы
        MessagingCenter.Subscribe<AddMediaViewModel, string>(this, "MediaAdded", async (sender, id) =>
        {
            if (vm.PlaylistId == id)
            {
                await vm.LoadAsync(id); // Обновляем данные
            }
        });
    }

    private bool _isLoaded = false;

    protected override async void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (BindingContext is ViewModels.PlaylistDetailViewModel vm && !string.IsNullOrEmpty(PlaylistId))
        {
            vm.PlaylistId = PlaylistId;
            if (!_isLoaded)
            {
                await vm.LoadAsync(PlaylistId);
                _isLoaded = true;
            }
        }
    }

    private async void OnBackTapped(object sender, TappedEventArgs e)
        => await Shell.Current.GoToAsync("..");

    protected override async void OnAppearing()
    {
        base.OnAppearing();

    }
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        System.Diagnostics.Debug.WriteLine("[PlaylistDetailPage] OnDisappearing CALLED");

        // ТОЛЬКО сворачиваем, не трогаем сам плеер
        //GlobalPlayer?.CollapseFullPlayer();

        // Важно: НЕ вызываем Stop или что-то еще
    }


}