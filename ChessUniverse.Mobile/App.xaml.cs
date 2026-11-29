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
            // Պատուհանի էջը միանգամից հիմնական նավիգացիան է (AppShell)։ Մեկնարկային անիմացիան առանձին էջ
            // չէ, այլ շերտ գլխավոր էջի վրա (SplashView). այդպես գլխավոր էջը կառուցվում է դրա տակ, և
            // անիմացիայից հետո էջի փոխարինում (և դատարկ էկրանի պահ) չկա։ Տես MainTabsPage-ը։
            var window = new Window(new AppShell());

            // Ծրագիրը նորից առջևում է (օր. երկար ֆոնում մնալուց հետո, երբ օրը արդեն փոխվել է). հիշեցումը
            // նորից ենք պլանավորում, որ այն համապատասխանի այսօրվա վիճակին։
            window.Resumed += async (_, _) => await Daily.ReminderService.Instance.RescheduleAsync();

            return window;
        }
    }
}
