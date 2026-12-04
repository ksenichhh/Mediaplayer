#if ANDROID
using Microsoft.Maui.Platform;
using Android.Views;
using Android.OS;
#endif

namespace Mediaplayerr.Services;

public static class ThemeService
{
    public static event Action ThemeChanged;

    public static void ApplyTheme(string colorName, bool isDark)
    {
        if (colorName != "Системная")
            isDark = true;
        var palette = GetPalette(colorName, isDark);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (Application.Current != null)
                Application.Current.UserAppTheme = isDark ? AppTheme.Dark : AppTheme.Light;

            var res = Application.Current?.Resources;
            if (res == null)
                return;

            res["PrimaryColor"] = palette.Primary;
            res["AppBackgroundColor"] = palette.Background;
            res["SurfaceColor"] = palette.Surface;
            res["CardColor"] = palette.Card;

            res["MainTextColor"] = palette.MainText;
            res["SubTextColor"] = palette.SubText;
            res["MutedTextColor"] = palette.MutedText;

            res["PrimaryButtonTextColor"] = palette.PrimaryButtonText;

            res["ShellBarColor"] = palette.Background;
            res["ShellUnselectedColor"] = palette.SubText;

            res["PopupBackgroundColor"] = palette.PopupBackground;
            res["PopupTextColor"] = palette.PopupText;
            res["PopupDividerColor"] = palette.PopupDivider;
            res["PopupPressedColor"] = palette.PopupPressed;

            // Если есть чёрные версии иконок — используйте их для светлой темы.
            // Если их нет, оставьте menu.png / arrow_l_90.png.
            res["MenuIconSource"] = ImageSource.FromFile(isDark ? "menu.png" : "menub.png");
            res["BackIconSource"] = ImageSource.FromFile(isDark ? "arrow_l_90.png" : "arrow_l_90b.png");
            res["DotsIconSource"] = ImageSource.FromFile(isDark ? "menu.png" : "menub.png");
            res["ShareIconSource"] = ImageSource.FromFile(isDark ? "share.png" : "shareb.png");
            res["AddIconSource"] = ImageSource.FromFile(isDark ? "add.png" : "addb.png");
            
            res["CloseIconSource"] = ImageSource.FromFile(isDark ? "close.png" : "closeb.png");
            res["PlayIconSource"] = ImageSource.FromFile(isDark ? "play.png" : "playb.png");
            res["PauseIconSource"] = ImageSource.FromFile(isDark ? "pause.png" : "pauseb.png");

            if (Shell.Current != null)
            {
                Shell.Current.BackgroundColor = palette.Background;

                Shell.SetTabBarBackgroundColor(Shell.Current, palette.Background);
                Shell.SetTabBarForegroundColor(Shell.Current, palette.Primary);
                Shell.SetTabBarTitleColor(Shell.Current, palette.Primary);
                Shell.SetTabBarUnselectedColor(Shell.Current, palette.SubText);
            }

#if ANDROID
            ApplyAndroidSystemBars(palette.Background, isDark);
#endif

            ThemeChanged?.Invoke();
        });

        Preferences.Set("SelectedThemeColor", colorName);
        Preferences.Set("IsDarkMode", isDark);
    }

    public static void ApplySavedTheme()
    {
        string color = Preferences.Get("SelectedThemeColor", "Системная");
        bool isDark = Preferences.Get("IsDarkMode", true);

        ApplyTheme(color, isDark);
    }

    private static ThemePalette GetPalette(string colorName, bool isDark)
    {
        if (isDark)
        {
            return colorName switch
            {
                "Зеленая" => new ThemePalette
                {
                    Primary = Color.FromArgb("#4CAF50"),
                    Background = Color.FromArgb("#07140B"),
                    Surface = Color.FromArgb("#102317"),
                    Card = Color.FromArgb("#16351F"),
                    MainText = Colors.White,
                    SubText = Color.FromArgb("#A9B4C8"),
                    MutedText = Color.FromArgb("#6F7D8F"),
                    PrimaryButtonText = Color.FromArgb("#07140B"),
                    PopupBackground = Color.FromArgb("#102317"),
                    PopupText = Colors.White,
                    PopupDivider = Color.FromArgb("#274B30"),
                    PopupPressed = Color.FromArgb("#1D3E25")
                },

                "Желтая" => new ThemePalette
                {
                    Primary = Color.FromArgb("#FBC02D"),
                    Background = Color.FromArgb("#151200"),
                    Surface = Color.FromArgb("#282300"),
                    Card = Color.FromArgb("#3A3200"),
                    MainText = Colors.White,
                    SubText = Color.FromArgb("#CFC7A0"),
                    MutedText = Color.FromArgb("#8F8766"),
                    PrimaryButtonText = Color.FromArgb("#151200"),
                    PopupBackground = Color.FromArgb("#282300"),
                    PopupText = Colors.White,
                    PopupDivider = Color.FromArgb("#4A4100"),
                    PopupPressed = Color.FromArgb("#3A3200")
                },

                "Фиолетовая" => new ThemePalette
                {
                    Primary = Color.FromArgb("#AB47BC"),
                    Background = Color.FromArgb("#12001A"),
                    Surface = Color.FromArgb("#241033"),
                    Card = Color.FromArgb("#321447"),
                    MainText = Colors.White,
                    SubText = Color.FromArgb("#C2AECF"),
                    MutedText = Color.FromArgb("#8A7399"),
                    PrimaryButtonText = Colors.White,
                    PopupBackground = Color.FromArgb("#241033"),
                    PopupText = Colors.White,
                    PopupDivider = Color.FromArgb("#46305A"),
                    PopupPressed = Color.FromArgb("#321447")
                },

                "Бордовая" => new ThemePalette
                {
                    Primary = Color.FromArgb("#D04662"),
                    Background = Color.FromArgb("#16070D"),
                    Surface = Color.FromArgb("#2A0D18"),
                    Card = Color.FromArgb("#3A1222"),
                    MainText = Colors.White,
                    SubText = Color.FromArgb("#D0AEB9"),
                    MutedText = Color.FromArgb("#967380"),
                    PrimaryButtonText = Colors.White,
                    PopupBackground = Color.FromArgb("#2A0D18"),
                    PopupText = Colors.White,
                    PopupDivider = Color.FromArgb("#4A2430"),
                    PopupPressed = Color.FromArgb("#3A1222")
                },

                _ => new ThemePalette
                {
                    Primary = Color.FromArgb("#4DA3FF"),
                    Background = Color.FromArgb("#0B1220"),
                    Surface = Color.FromArgb("#111A2E"),
                    Card = Color.FromArgb("#16213A"),
                    MainText = Colors.White,
                    SubText = Color.FromArgb("#A9B4C8"),
                    MutedText = Color.FromArgb("#5E6B84"),
                    PrimaryButtonText = Color.FromArgb("#0B1220"),
                    PopupBackground = Color.FromArgb("#1C1C1E"),
                    PopupText = Colors.White,
                    PopupDivider = Color.FromArgb("#3A3A3C"),
                    PopupPressed = Color.FromArgb("#3A3A3C")
                }
            };
        }

        // Светлые темы — более насыщенные, не бледные
        return colorName switch
        {
            "Зеленая" => new ThemePalette
            {
                Primary = Color.FromArgb("#2E7D32"),
                Background = Color.FromArgb("#D7F0DC"),
                Surface = Color.FromArgb("#B7E0C0"),
                Card = Color.FromArgb("#A4D4AF"),
                MainText = Color.FromArgb("#07140B"),
                SubText = Color.FromArgb("#2F5A38"),
                MutedText = Color.FromArgb("#5C7A62"),
                PrimaryButtonText = Colors.White,
                PopupBackground = Color.FromArgb("#E8F7EB"),
                PopupText = Color.FromArgb("#07140B"),
                PopupDivider = Color.FromArgb("#A4D4AF"),
                PopupPressed = Color.FromArgb("#C6E8CE")
            },

            "Желтая" => new ThemePalette
            {
                Primary = Color.FromArgb("#F9A825"),
                Background = Color.FromArgb("#FFF1A8"),
                Surface = Color.FromArgb("#FFE27A"),
                Card = Color.FromArgb("#FFD45A"),
                MainText = Color.FromArgb("#1A1400"),
                SubText = Color.FromArgb("#6B5500"),
                MutedText = Color.FromArgb("#8A740F"),
                PrimaryButtonText = Color.FromArgb("#1A1400"),
                PopupBackground = Color.FromArgb("#FFF6C7"),
                PopupText = Color.FromArgb("#1A1400"),
                PopupDivider = Color.FromArgb("#E8C94A"),
                PopupPressed = Color.FromArgb("#FFE88F")
            },

            "Фиолетовая" => new ThemePalette
            {
                Primary = Color.FromArgb("#8E24AA"),
                Background = Color.FromArgb("#E8D0F3"),
                Surface = Color.FromArgb("#D4A9E8"),
                Card = Color.FromArgb("#C794DF"),
                MainText = Color.FromArgb("#16001F"),
                SubText = Color.FromArgb("#5A2A70"),
                MutedText = Color.FromArgb("#7A5A8A"),
                PrimaryButtonText = Colors.White,
                PopupBackground = Color.FromArgb("#F0DDF7"),
                PopupText = Color.FromArgb("#16001F"),
                PopupDivider = Color.FromArgb("#C794DF"),
                PopupPressed = Color.FromArgb("#DFC1EE")
            },

            "Бордовая" => new ThemePalette
            {
                Primary = Color.FromArgb("#B71C46"),
                Background = Color.FromArgb("#F2CFDA"),
                Surface = Color.FromArgb("#E7AFC1"),
                Card = Color.FromArgb("#DB91AA"),
                MainText = Color.FromArgb("#1F050D"),
                SubText = Color.FromArgb("#6E2A3D"),
                MutedText = Color.FromArgb("#8C6470"),
                PrimaryButtonText = Colors.White,
                PopupBackground = Color.FromArgb("#F7DDE6"),
                PopupText = Color.FromArgb("#1F050D"),
                PopupDivider = Color.FromArgb("#DB91AA"),
                PopupPressed = Color.FromArgb("#EDC1CF")
            },

            _ => new ThemePalette
            {
                Primary = Color.FromArgb("#1976D2"),
                Background = Color.FromArgb("#D8EAFF"),
                Surface = Color.FromArgb("#BBD7F6"),
                Card = Color.FromArgb("#A7CAEF"),
                MainText = Color.FromArgb("#07111F"),
                SubText = Color.FromArgb("#344B66"),
                MutedText = Color.FromArgb("#64788F"),
                PrimaryButtonText = Colors.White,
                PopupBackground = Color.FromArgb("#EAF4FF"),
                PopupText = Color.FromArgb("#07111F"),
                PopupDivider = Color.FromArgb("#A7CAEF"),
                PopupPressed = Color.FromArgb("#C8E0FA")
            }
        };
    }

#if ANDROID
    private static void ApplyAndroidSystemBars(Color background, bool isDark)
    {
        try
        {
            var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
            var window = activity?.Window;

            if (window == null)
                return;

            var androidColor = background.ToPlatform();

            window.SetStatusBarColor(androidColor);
            window.SetNavigationBarColor(androidColor);

            window.DecorView?.SetBackgroundColor(androidColor);

            if (Build.VERSION.SdkInt >= BuildVersionCodes.M && window.DecorView != null)
            {
                var flags = SystemUiFlags.LayoutStable;

                if (!isDark)
                    flags |= SystemUiFlags.LightStatusBar;

                if (!isDark && Build.VERSION.SdkInt >= BuildVersionCodes.O)
                    flags |= SystemUiFlags.LightNavigationBar;

                window.DecorView.SystemUiVisibility = (StatusBarVisibility)flags;
            }

            if (Build.VERSION.SdkInt >= BuildVersionCodes.P)
            {
                window.NavigationBarDividerColor = androidColor;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ThemeService] Android bars error: {ex.Message}");
        }
    }
#endif

    private class ThemePalette
    {
        public Color Primary { get; set; }
        public Color Background { get; set; }
        public Color Surface { get; set; }
        public Color Card { get; set; }

        public Color MainText { get; set; }
        public Color SubText { get; set; }
        public Color MutedText { get; set; }
        public Color PrimaryButtonText { get; set; }

        public Color PopupBackground { get; set; }
        public Color PopupText { get; set; }
        public Color PopupDivider { get; set; }
        public Color PopupPressed { get; set; }
    }
}