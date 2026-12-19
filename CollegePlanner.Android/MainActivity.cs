using Android.App;
using Android.Content.PM;
using Android.OS;
using Avalonia.Android;

namespace CollegePlanner.Android;

[Activity(
    Label = "Планировщик",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Data.Schedule = Notifier.Schedule;
        Data.ShowNow = (title, text) => Notifier.Show(this, title, text, 1);

        base.OnCreate(savedInstanceState);

        if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu)
        {
            var perm = global::Android.Manifest.Permission.PostNotifications;
            if (CheckSelfPermission(perm) != Permission.Granted)
            {
                RequestPermissions(new[] { perm }, 1);
            }
        }
    }
}
