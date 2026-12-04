using Mediaplayerr.Services;

namespace Mediaplayerr;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        MainPage = new AppShell();

        
    }
    protected override void OnStart()
    {
        string savedColor = Preferences.Get("SelectedThemeColor", "Системная");
        bool isDark = Preferences.Get("IsDarkMode", true);
        ThemeService.ApplyTheme(savedColor, isDark);
    }
}