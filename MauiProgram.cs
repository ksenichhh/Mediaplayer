using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Core;
using Mediaplayerr;
#if ANDROID
using Mediaplayerr.Platforms.Android.Services;
#endif
#if ANDROID
using AColor = Android.Graphics.Color;
#endif
using Mediaplayerr.Services;
using Mediaplayerr.ViewModels;
using Mediaplayerr.Views;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Handlers;
#if ANDROID
using Android.OS;
using Android.Graphics;
using Microsoft.Maui.Platform;
#endif


namespace Mediaplayerr
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkitMediaElement()
                .UseMauiCommunityToolkit()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            builder.ConfigureMauiHandlers(handlers =>
            {
#if ANDROID
                EntryHandler.Mapper.AppendToMapping("CursorColor", (handler, view) =>
                {
                    var editText = handler.PlatformView;
                    if (editText == null)
                        return;

                    // Ваш цвет (под стиль)
                    var cursorColor = Microsoft.Maui.Graphics.Color.FromArgb("#2B2B2B").ToPlatform();

                    // Android 10+ (API 29+) — самый надёжный способ
                    if (Build.VERSION.SdkInt >= BuildVersionCodes.Q)
                    {
                        var cursor = editText.TextCursorDrawable;
                        if (cursor != null)
                        {
                            cursor.SetTint(cursorColor);
                            editText.TextCursorDrawable = cursor;
                        }
                    }

                    // Дополнительно: на некоторых устройствах помогает ещё tint у background (underline)
                    if (editText.Background != null)
                        editText.Background.SetTint(cursorColor);
                });
#endif
            });

            builder.ConfigureMauiHandlers(handlers =>
            {
#if ANDROID
                EntryHandler.Mapper.AppendToMapping("UnderlineColor", (handler, view) =>
                {
                    if (handler.PlatformView?.Background != null)
                    {
                        handler.PlatformView.Background.SetTint(AColor.ParseColor("#2B2B2B"));
                    }
                });
#endif
            });

            builder.ConfigureMauiHandlers(handlers =>
            {
#if ANDROID
                // Используем маппер для базового ElementHandler, чтобы не искать специфичный PopupHandler
                Microsoft.Maui.Handlers.ElementHandler.ElementMapper.AppendToMapping("NoBackgroundPopup", (handler, view) =>
                {
                    // Проверяем, что текущий элемент — это Popup из Toolkit
                    if (view is CommunityToolkit.Maui.Views.Popup)
                    {
                        // Приводим нативное представление к типу Android.Views.View
                        var androidView = handler.PlatformView as Android.Views.View;

                        if (androidView != null)
                        {
                            // Убираем фон у самого View
                            androidView.SetBackgroundColor(Android.Graphics.Color.Transparent);

                            // Теперь безопасно проверяем Parent, так как мы работаем с Android.Views.View
                            if (androidView.Parent is Android.Views.View nativeParent)
                            {
                                nativeParent.SetBackgroundColor(Android.Graphics.Color.Transparent);
                            }
                        }
                    }
                });
#endif
            });

            // Регистрация сервисов
#if ANDROID
            builder.Services.AddSingleton<IVideoScannerService,VideoScannerService>();
            builder.Services.AddSingleton<IAudioService, AndroidAudioService>(); 
            builder.Services.AddSingleton<IPlaylistService, PlaylistService>();
            builder.Services.AddSingleton<IPlaylistService, PlaylistService>();
            builder.Services.AddTransient<PlaylistPage>();
            builder.Services.AddTransient<PlaylistViewModel>();
            builder.Services.AddSingleton<PlaybackService>();

#endif

            // Регистрация ViewModel
            builder.Services.AddTransient<VideoViewModel>();

            // Регистрация страниц
            builder.Services.AddTransient<VideoPage>();

#if DEBUG
            builder.Logging.AddDebug();
            // В методе CreateMauiApp()
            
            builder.Services.AddSingleton<AudioViewModel>(); 
            builder.Services.AddTransient<MusicPage>();
#endif

#if ANDROID
            builder.Services.AddSingleton<IFileDeleteService, Mediaplayerr.Platforms.Android.FileDeleteService>();
#endif

#if ANDROID
            builder.Services.AddSingleton<IMediaNotificationService, Mediaplayerr.Platforms.Android.AndroidMediaNotificationService>();
#endif
#if ANDROID
            builder.Services.AddSingleton<IMediaNotificationService, Mediaplayerr.Platforms.Android.AndroidMediaNotificationService>();
#endif

            return builder.Build();


        }
    }
}