using Android.App;
using Android.Content.PM;
using Android.OS;
using ChessUniverse.Mobile.Settings;

namespace ChessUniverse.Mobile
{
    // Theme. մեկնարկային թեման Android 12+-ում ցույց է տալիս շարժվող «Համաստեղությունը» (Resources/values-v31)։
    [Activity(Theme = "@style/ChessUniverse.LaunchTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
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
