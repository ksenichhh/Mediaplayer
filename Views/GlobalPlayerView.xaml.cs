using CommunityToolkit.Maui.Views;
using Mediaplayerr.Services;
using System.ComponentModel;

namespace Mediaplayerr.Views;

public partial class GlobalPlayerView : ContentView
{
    private static GlobalPlayerView _activeInstance;
    private readonly IDispatcherTimer _timer;
    private bool _dragMini;
    private bool _dragFull;
    private bool _isActive;
    private bool _isBeingRemoved;
    private object _lastCoverTrack;


    public GlobalPlayerView()
    {
        InitializeComponent();

        PlaybackService.Instance.PropertyChanged += OnServicePropertyChanged;
        ThemeService.ThemeChanged += OnThemeChanged;
        BindingContext = PlaybackService.Instance;

        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(500);
        _timer.Tick += (s, e) => UpdateProgress();
        _timer.Start();

        Loaded += OnViewLoaded;
        Unloaded += OnViewUnloaded;

        UpdateUI();
    }

    private void OnThemeChanged()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            UpdateUI();
        });
    }
    private void OnViewLoaded(object sender, EventArgs e)
    {
        

        if (InternalPlayer == null)
            return;

        var service = PlaybackService.Instance;

        InternalPlayer.StateChanged -= OnPlayerStateChanged;
        InternalPlayer.StateChanged += OnPlayerStateChanged;

        // Если уже есть активный экземпляр на другой странице
        if (_activeInstance != null && _activeInstance != this && _activeInstance._isActive)
        {
            // Если сейчас играет музыка/видео — НЕ деактивируем старый экземпляр.
            // Именно он держит живой MediaElement.
            if (service.IsPlaying)
            {
                
            }
            else
            {
                _activeInstance.Deactivate();
            }
        }

        _activeInstance = this;
        _isActive = true;
        _isBeingRemoved = false;

        // Если трека нет — просто регистрируем локальный плеер
        if (service.CurrentTrack == null)
        {
            if (service.Player == null)
                service.Player = InternalPlayer;

            UpdateUI();
            RefreshCovers();
            return;
        }

        // Если уже играет другой MediaElement — НЕ переключаемся.
        // Новый UI будет управлять старым плеером через PlaybackService.Instance.Player.
        if (service.Player != null &&
            service.Player != InternalPlayer &&
            service.IsPlaying &&
            service.Player.Handler != null)
        {
            

            UpdateUI();
            RefreshCovers();
            return;
        }

        // Если не играет или текущего плеера нет — можно прикрепиться
        if (service.Player != InternalPlayer)
        {
          
            service.AttachPlayer(InternalPlayer);
        }

        UpdateUI();
        RefreshCovers();
        if (!_timer.IsRunning)
            _timer.Start();
    }


    private void OnViewUnloaded(object sender, EventArgs e)
    {
        
       
        if (InternalPlayer != null)
            InternalPlayer.StateChanged -= OnPlayerStateChanged;

        // Сразу сохраняем позицию при выгрузке
        if (_activeInstance == this && _isActive && InternalPlayer != null)
        {
            var service = PlaybackService.Instance;
            if (service.Player == InternalPlayer)
            {
                // Сохраняем позицию ДО того, как Handler разрушится
                try
                {
                    service.SaveCurrentPosition();
                }
                catch { }
            }
        }
        
    }
    private void OnPlayerStateChanged(object sender, CommunityToolkit.Maui.Core.MediaStateChangedEventArgs e)
    {
        

        MainThread.BeginInvokeOnMainThread(() =>
        {
            var service = PlaybackService.Instance;

            switch (e.NewState)
            {
                case CommunityToolkit.Maui.Core.MediaElementState.Playing:
                    service.IsPlaying = true;
                    break;

                case CommunityToolkit.Maui.Core.MediaElementState.Paused:
                case CommunityToolkit.Maui.Core.MediaElementState.Stopped:
                    service.IsPlaying = false;
                    break;
            }

            service.ForceUpdateSystemNotification();
            UpdateUI();
        });
    }
    private void Deactivate()
    {
        if (!_isActive)
            return;

        
        _isActive = false;

        var service = PlaybackService.Instance;

        // Если этот InternalPlayer сейчас реально играет — НЕ отсоединяем.
        // Иначе при переходе между вкладками будет пауза/перезагрузка Source.
        if (InternalPlayer != null && service.Player == InternalPlayer && service.IsPlaying)
        {
            

            try
            {
                service.SaveCurrentPosition();
            }
            catch { }

            return;
        }

        // Отсоединяем только если это действительно текущий плеер
        if (InternalPlayer != null && service.Player == InternalPlayer)
        {
            service.DetachPlayer(InternalPlayer);
        }
    }

    protected override void OnHandlerChanging(HandlerChangingEventArgs args)
    {
        base.OnHandlerChanging(args);

        if (args.NewHandler == null && args.OldHandler != null)
        {
            
            _isBeingRemoved = true;

            try
            {
                PlaybackService.Instance.PropertyChanged -= OnServicePropertyChanged;
                _timer?.Stop();
                Loaded -= OnViewLoaded;
                Unloaded -= OnViewUnloaded;

                if (_activeInstance == this && Window == null && Parent == null)
                {
                    var service = PlaybackService.Instance;

                    // Если играет — не деактивируем текущий плеер
                    if (!service.IsPlaying)
                    {
                        Deactivate();
                        _activeInstance = null;
                    }
                    else
                    {
                        
                    }
                }
            }
            catch { }
        }
    }

    private void OnServicePropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            // ✅ Обновляем UI только на важные изменения
            switch (e.PropertyName)
            {
                case nameof(PlaybackService.CurrentTrack):
                    UpdateUI();
                    RefreshCovers();
                    break;

                case nameof(PlaybackService.IsPlaying):
                case nameof(PlaybackService.IsPlayerVisible):
                case nameof(PlaybackService.IsVideo):
                    UpdateUI();
                    break;
            }
        });
    }

    void UpdateUI()
    {
        var service = PlaybackService.Instance;
        var track = service.CurrentTrack;

        if (track == null)
        {
            MiniPlayerFrame.IsVisible = false;
            FullPlayerOverlay.IsVisible = false;
            HeightRequest = 0;
            MiniCoverImage.Source = null;
            FullCoverImage.Source = null;
            
            return;
        }

        if (FullPlayerOverlay.IsVisible)
        {
            HeightRequest = -1;
            VerticalOptions = LayoutOptions.Fill;
        }
        else
        {
            HeightRequest = 110;
            VerticalOptions = LayoutOptions.End;
        }

        MiniPlayerFrame.IsVisible = !FullPlayerOverlay.IsVisible;

        MiniTitleLabel.Text = service.CurrentTitle;
        MiniArtistLabel.Text = service.CurrentSubtitle;

        FullTitleLabel.Text = service.CurrentTitle;
        FullArtistLabel.Text = service.CurrentSubtitle;
        FullHeaderTitleLabel.Text = service.CurrentTitle;

        

        if (service.IsVideo)
        {
            FullCoverBorder.IsVisible = false;
            FullVideoBorder.IsVisible = true;
        }
        else
        {
            FullCoverBorder.IsVisible = true;
            FullVideoBorder.IsVisible = false;
        }

        bool playing = service.IsPlaying;

        PlayPauseBtn.Source = playing ? "pause.png" : "play.png";
        FullPlayPauseButton.Source = playing ? "pause_b.png" : "play_b.png";

    }


    private void RefreshCovers()
    {
        try
        {
            var service = PlaybackService.Instance;
            var currentTrack = service.CurrentTrack;

            // ✅ Не обновляем если трек тот же
            if (_lastCoverTrack == currentTrack)
                return;

            _lastCoverTrack = currentTrack;

            var newCover = service.CreateCurrentCoverSource();
            MiniCoverImage.Source = newCover;
            FullCoverImage.Source = newCover;
        }
        catch (Exception ex)
        {
            
        }
    }

    void UpdateProgress()
    {
        var player = PlaybackService.Instance.Player;
        if (player == null || PlaybackService.Instance.CurrentTrack == null) return;

        try
        {
            var dur = player.Duration;
            var pos = player.Position;

            if (dur.TotalSeconds <= 0) return;

            // ✅ Уже в UI потоке (таймер диспетчера)
            if (!_dragMini)
            {
                MiniProgressSlider.Maximum = dur.TotalSeconds;
                MiniProgressSlider.Value = pos.TotalSeconds;
                MiniCurrentTimeLabel.Text = pos.ToString(@"mm\:ss");
                MiniTotalTimeLabel.Text = dur.ToString(@"mm\:ss");
            }

            if (!_dragFull)
            {
                FullProgressSlider.Maximum = dur.TotalSeconds;
                FullProgressSlider.Value = pos.TotalSeconds;
                FullCurrentTimeLabel.Text = pos.ToString(@"mm\:ss");
                FullTotalTimeLabel.Text = dur.ToString(@"mm\:ss");
            }
        }
        catch { }
    }

    private void OnMiniPlayerTapped(object sender, TappedEventArgs e)
    {
        FullPlayerOverlay.IsVisible = true;
        UpdateUI();
    }

    private void OnCloseFullPlayerClicked(object sender, EventArgs e)
    {
        FullPlayerOverlay.IsVisible = false;
        UpdateUI();
    }

    private void OnPlayPauseClicked(object sender, EventArgs e)
        => PlaybackService.Instance.TogglePlay();

    private void OnCloseMiniPlayerClicked(object sender, EventArgs e)
        => PlaybackService.Instance.Stop();

    private void OnMiniSliderDragStarted(object sender, EventArgs e) => _dragMini = true;

    private void OnMiniSliderDragCompleted(object sender, EventArgs e)
    {
        _dragMini = false;
        PlaybackService.Instance.Player?.SeekTo(TimeSpan.FromSeconds(MiniProgressSlider.Value));
    }

    private void OnFullSliderDragStarted(object sender, EventArgs e) => _dragFull = true;

    private void OnFullSliderDragCompleted(object sender, EventArgs e)
    {
        _dragFull = false;
        PlaybackService.Instance.Player?.SeekTo(TimeSpan.FromSeconds(FullProgressSlider.Value));
    }

    private void OnFullSliderValueChanged(object sender, ValueChangedEventArgs e)
    {
        if (_dragFull)
            FullCurrentTimeLabel.Text = TimeSpan.FromSeconds(e.NewValue).ToString(@"mm\:ss");
    }

    private void OnPrevTapped(object sender, EventArgs e) => PlaybackService.Instance.Prev();
    private void OnNextTapped(object sender, EventArgs e) => PlaybackService.Instance.Next();

    private void OnMediaOpened(object sender, EventArgs e)
    {
        UpdateProgress();
        UpdateUI();
        PlaybackService.Instance.ForceUpdateSystemNotification();
    }

    private void OnMediaEnded(object sender, EventArgs e)
    {
        if (sender == PlaybackService.Instance.Player)
        {
            PlaybackService.Instance.HandleMediaEnded();
        }
    }
    private void OnFullPlayerBackgroundTapped(object sender, EventArgs e) { }

    public bool CollapseFullPlayerIfNeeded()
    {
        if (FullPlayerOverlay.IsVisible)
        {
            FullPlayerOverlay.IsVisible = false;
            UpdateUI();
            return true;
        }
        return false;
    }

    public void CollapseFullPlayer()
    {
        if (FullPlayerOverlay.IsVisible)
        {
            FullPlayerOverlay.IsVisible = false;
            UpdateUI();
        }
    }

    public MediaElement GetInternalPlayer() => InternalPlayer;
}

// Extension method для отложенного выполнения
public static class DispatcherExtensions
{
    public static void DispatchDelayed(this IDispatcher dispatcher, TimeSpan delay, Action action)
    {
        var timer = Application.Current.Dispatcher.CreateTimer();
        timer.Interval = delay;
        timer.Tick += (s, e) =>
        {
            timer.Stop();
            action?.Invoke();
        };
        timer.Start();
    }
}