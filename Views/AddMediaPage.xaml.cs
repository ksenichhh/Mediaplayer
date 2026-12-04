using Mediaplayerr.Services;
using Mediaplayerr.ViewModels;

namespace Mediaplayerr.Views;

[QueryProperty(nameof(PlaylistId), "playlistId")]
public partial class AddMediaPage : ContentPage
{
    private AddMediaViewModel _vm;
    public string PlaylistId { get; set; }

    public AddMediaPage()
    {
        InitializeComponent();

        IAudioService audioSvc = null;
        IVideoScannerService videoSvc = null;
        try
        {
            var services = Application.Current?.Handler?.MauiContext?.Services
                        ?? Application.Current?.MainPage?.Handler?.MauiContext?.Services;
            audioSvc = services?.GetService<IAudioService>();
            videoSvc = services?.GetService<IVideoScannerService>();
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }

        _vm = new AddMediaViewModel(audioSvc, videoSvc);
        BindingContext = _vm;
    }

    protected override async void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (_vm != null)
        {
            _vm.PlaylistId = PlaylistId;
            await _vm.LoadItems();
        }
    }

    private async void OnAudioTabTapped(object sender, TappedEventArgs e)
    {
        _vm.SelectedTypeIndex = 0;
        // ИСПРАВЛЕНО: Цвета теперь соответствуют вашей XAML теме приложения
        AudioTab.SetDynamicResource(Button.BackgroundColorProperty, "PrimaryColor");  // Активный голубой
        VideoTab.SetDynamicResource(Button.BackgroundColorProperty, "DynamicResource SurfaceColor"); // Неактивный темно-синий
        AudioTabLabel.SetDynamicResource(Button.BackgroundColorProperty, "DynamicResource AppBackgroundColor");  // Темный текст на голубом
        VideoTabLabel.SetDynamicResource(Button.BackgroundColorProperty, "DynamicResource MainTextColor");  // Белый текст
        await _vm.LoadItems();
    }

    private async void OnVideoTabTapped(object sender, TappedEventArgs e)
    {
        _vm.SelectedTypeIndex = 1;
        // ИСПРАВЛЕНО: Цвета теперь соответствуют вашей XAML теме приложения
        AudioTab.SetDynamicResource(Button.BackgroundColorProperty, "SurfaceColor"); // Неактивный темно-синий
        VideoTab.SetDynamicResource(Button.BackgroundColorProperty, "PrimaryColor"); // Активный голубой
        AudioTabLabel.SetDynamicResource(Button.BackgroundColorProperty, "DynamicResource MainTextColor");  // Белый текст
        VideoTabLabel.SetDynamicResource(Button.BackgroundColorProperty, "DynamicResource AppBackgroundColor");  // Темный текст на голубом
        await _vm.LoadItems();
    }

    private async void OnBackTapped(object sender, TappedEventArgs e)
        => await Shell.Current.GoToAsync("..");
}