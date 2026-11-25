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
            var window = new Window(new Pages.SplashPage());

            // Ծրագիրը նորից առջևում է (օր. վերադարձ համակարգի կարգավորումներից). հիշեցումը նորից
            // պլանավորվում է, որ նոր թույլտվությունները (ճշգրիտ ժամ, ծանուցումներ) անմիջապես կիրառվեն։
            window.Resumed += async (_, _) => await Daily.ReminderService.Instance.OnResumedAsync();

            return window;
        }
    }
}
