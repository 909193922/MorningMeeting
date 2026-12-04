using Android.App;
using Android.Content.PM;
using Android.OS;

namespace MorningMeetingV2.Mobile.Leader;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        StartupTrace.Write("H1", "MainActivity.OnCreate", "enter", "saved=" + (savedInstanceState != null));
        try
        {
            base.OnCreate(savedInstanceState);
            StartupTrace.Write("H3", "MainActivity.OnCreate", "after base.OnCreate");
            RequestedOrientation = ScreenOrientation.Landscape;
            StartupTrace.Write("H3", "MainActivity.OnCreate", "after RequestedOrientation", RequestedOrientation.ToString());
            CrashReport.ShowIfPending(this);
        }
        catch (Exception ex)
        {
            StartupTrace.Write("H2", "MainActivity.OnCreate", "threw", ex.ToString());
            CrashReport.Remember(ex);
            CrashReport.Show(this, ex.ToString());
        }
    }
}
