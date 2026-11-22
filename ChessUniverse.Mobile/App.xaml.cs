using ChessUniverse.Mobile.Settings;

namespace ChessUniverse.Mobile
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();

            // Լեզուն կիրառում ենք ամենասկզբում, մինչև առաջին էջի ստեղծումը,
            // որ բոլոր տեքստերը միանգամից լինեն ճիշտ լեզվով։
            SettingsService.Instance.ApplyLanguage();

            // Նույն կերպ՝ ընտրված թեմայի գույները, մինչև էջերը կկարդան DynamicResource-ները։
            ThemeResources.Apply(SettingsService.Instance.BoardTheme);
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            // Առաջինը ցույց ենք տալիս մեկնարկային էջը. «Սկսել»-ից հետո այն փոխարինվում է AppShell-ով։
            return new Window(new Pages.SplashPage());
        }
    }
}
