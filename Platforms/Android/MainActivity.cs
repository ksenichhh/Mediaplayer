using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Activity.Result;
using AndroidX.Activity.Result.Contract;

namespace Mediaplayerr;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges =
        ConfigChanges.ScreenSize |
        ConfigChanges.Orientation |
        ConfigChanges.UiMode |
        ConfigChanges.ScreenLayout |
        ConfigChanges.SmallestScreenSize |
        ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    private ActivityResultLauncher _deleteLauncher;
    private Action<bool> _deleteCallback;
    protected override void OnCreate(Bundle savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        _deleteLauncher = RegisterForActivityResult(
                new ActivityResultContracts.StartIntentSenderForResult(),
                new ActivityResultCallback(result =>
                {
                    bool granted = result.ResultCode == (int)Result.Ok;
                    _deleteCallback?.Invoke(granted);
                    _deleteCallback = null;
                }));

        Window?.SetNavigationBarColor(
            Android.Graphics.Color.ParseColor("#0B1220"));

        Window?.SetStatusBarColor(
            Android.Graphics.Color.ParseColor("#0B1220"));
    }
        public void LaunchDeleteRequest(IntentSenderRequest request, Action<bool> callback)
    {
        _deleteCallback = callback;
        _deleteLauncher.Launch(request);
    }

    private class ActivityResultCallback : Java.Lang.Object, IActivityResultCallback
    {
        private readonly Action<ActivityResult> _action;
        public ActivityResultCallback(Action<ActivityResult> action) => _action = action;
        public void OnActivityResult(Java.Lang.Object result) => _action((ActivityResult)result);
    }


}
