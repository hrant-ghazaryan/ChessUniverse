using Microsoft.Extensions.DependencyInjection;

namespace ChessUniverse.Mobile
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            // Առաջինը ցույց ենք տալիս մեկնարկային էջը. «Սկսել»-ից հետո այն փոխարինվում է AppShell-ով։
            return new Window(new Pages.SplashPage());
        }
    }
}
