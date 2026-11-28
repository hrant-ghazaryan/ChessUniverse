using Android.App;
using Android.Content.PM;
using Android.OS;
using ChessUniverse.Mobile.Settings;

namespace ChessUniverse.Mobile
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            // Պատուհանի ֆոնը՝ ընտրված թեմայի ֆոնով, ոչ թե սպիտակ (տես ThemeResources.ApplyWindowBackground)։
            ThemeResources.ApplyWindowBackground(SettingsService.Instance.BoardTheme.Palette.Background);
        }
    }
}
