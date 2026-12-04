using CommunityToolkit.Maui.Core.Primitives;
using CommunityToolkit.Maui.Views;
using Mediaplayerr.Models;
using Mediaplayerr.Services;

namespace Mediaplayerr.Views;

public partial class VideoPlayerPage : ContentPage
{
    private string _videoTitle;
    private string _fileSize;
    private VideoFileInfo _currentVideo;

    public VideoPlayerPage(string filePath, string title, string fileSize)
    {
        InitializeComponent();

        _videoTitle = title;
        _fileSize = fileSize;

        VideoTitleLabel.Text = _videoTitle;
        

        Player.Source = MediaSource.FromFile(filePath);
    }

    private void OnMediaOpened(object sender, EventArgs e)
    {
        UpdateTimeLabel();
    }

    /// <summary>
    /// Обновление времени — используем простой EventArgs
    /// </summary>
    private void OnPositionChanged(object sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            UpdateTimeLabel();
        });
    }

    private void UpdateTimeLabel()
    {
        var current = Player.Position;
        var total = Player.Duration;

        string currentStr = current.TotalHours >= 1
            ? current.ToString(@"hh\:mm\:ss")
            : current.ToString(@"mm\:ss");

        string totalStr = total.TotalHours >= 1
            ? total.ToString(@"hh\:mm\:ss")
            : total.ToString(@"mm\:ss");

        
    }

    private async void OnMediaEnded(object sender, EventArgs e)
    {
        //await Shell.Current.DisplayAlert(
        //    "Воспроизведение",
        //    "Видео завершено",
        //    "ОК");
    }

    private async void OnMediaFailed(object sender, EventArgs e)
    {
        await Shell.Current.DisplayAlert(
            "Ошибка",
            "Не удалось воспроизвести видео",
            "ОК");

        await Shell.Current.GoToAsync("..");
    }

    private void OnRewind10Clicked(object sender, EventArgs e)
    {
        var newPosition = Player.Position - TimeSpan.FromSeconds(10);
        if (newPosition < TimeSpan.Zero)
            newPosition = TimeSpan.Zero;

        Player.SeekTo(newPosition);
    }

    private void OnForward10Clicked(object sender, EventArgs e)
    {
        var newPosition = Player.Position + TimeSpan.FromSeconds(10);
        if (newPosition > Player.Duration)
            newPosition = Player.Duration;

        Player.SeekTo(newPosition);
    }

    private void OnStopClicked(object sender, EventArgs e)
    {
        Player.Stop();
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        Player.Stop();
        Player.Handler?.DisconnectHandler();
        await Shell.Current.GoToAsync("..");
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Player.Stop();
        Player.Handler?.DisconnectHandler();
    }
    
}