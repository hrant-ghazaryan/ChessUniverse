using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Views;

namespace ChessUniverse.Mobile.Pages;

// Ծրագրի հիմնական էջը «Սկսել»-ից հետո. հինգ ներդիր և ներքևի գոտի։
//
// Ներդիրները ContentView-ներ են (WorldsView, HomeView, SettingsView, …), որոնք իրականացնում են
// ITabView ինտերֆեյսը։ Այս էջը միայն որոշում է, թե որն է տեսանելի, և կանչում ShowAsync()-ը,
// որ ներդիրը թարմացնի տվյալները։ Ինտերֆեյսի շնորհիվ էջը չգիտի, թե ինչ կա ներդիրների ներսում։
//
// Ներդիրները ստեղծվում են ԱՌԱՋԻՆ ԱՆԳԱՄ ԲԱՑԵԼԻՍ (բացի գլխավորից)։ Նախկինում բոլոր հինգը ստեղծվում էին
// միանգամից, «Սկսել»-ից անմիջապես հետո. MAUI-ն native View-եր է ստեղծում նաև անտեսանելի տարրերի համար,
// և Տիեզերքի քարտեզի, Կարգավորումների (15 թեմայի քարտ, նախադիտման տախտակ) ստեղծումն ու դասավորությունը
// մի քանի վայրկյան սպիտակ էկրան էր տալիս։ Հիմա մեկնարկին ստեղծվում է միայն այն, ինչ երևում է։
// Մեկ անգամ ստեղծված ներդիրը մնում է էջում (միայն թաքցվում է), դրա համար պահպանում է իր վիճակը։
public partial class MainTabsPage : ContentPage
{
    private const uint FirstShowFadeMs = 160;
    private const uint SplashFadeMs = 280;
    private const int FrameMs = 16;

    // Հերթականությունը համապատասխանում է BottomTabBar-ի ինդեքսներին.
    // 0 Խանութ, 1 Տիեզերք, 2 Գլխավոր, 3 Ուսուցում, 4 Կարգավորումներ։
    private readonly View?[] _tabs = new View?[5];
    private readonly Func<View>[] _factories;

    public MainTabsPage()
    {
        InitializeComponent();

        _factories =
        [
            () => new ComingSoonView((color, size) => AppIcons.Cart(color, size), "Tab_Shop", "Shop_Soon"),
            CreateWorldsView,
            () => HomeTab,
            () => new ComingSoonView((color, size) => AppIcons.Study(color, size), "Tab_Study", "Study_Soon"),
            () => new SettingsView(),
        ];

        _tabs[BottomTabBar.HomeTab] = HomeTab;   // գլխավորը XAML-ում է. այն երևում է առաջինը

        // Մեկնարկային շերտի ժամանակ էջի ֆոնն էլ է նրա գույնով. էջի ֆոնը երևում է նաև կարգավիճակի և
        // նավիգացիայի գոտիների տակ, և առանց սրա մուգ տեսարանի շուրջ թեմայի բաց «շրջանակ» կերևար։
        BackgroundColor = Splash.BackgroundColor;
    }

    private WorldsView CreateWorldsView()
    {
        var worlds = new WorldsView();
        worlds.EnterWorldRequested += OnEnterWorld;
        return worlds;
    }

    // Էջը երևում է առաջին անգամ կամ նորից (օր. խնդրից վերադառնալիս). թարմացնում ենք ընթացիկ ներդիրը,
    // որ գլխավոր էջի զինվորը քայլի նոր վանդակ։
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ShowTabAsync(TabBar.Selected);
    }

    private async void OnTabSelected(object? sender, int tab) => await ShowTabAsync(tab);

    // «Սկսել». մեկնարկային շերտը մարում է, և դրա տակ երևում է արդեն կառուցված ու դասավորված գլխավոր էջը։
    // Էջի փոխարինում չկա, դրա համար դատարկ (սպիտակ) էկրանի պահ չի կարող լինել, որքան էլ սարքը դանդաղ լինի։
    // Առաջին անգամ (ուղեցույցը դեռ չի անցել) ուղեցույցը բացվում է շերտի վրա, իսկ ավարտին փակվում է՝
    // բացելով նույն գլխավոր էջը։
    private async void OnSplashStartRequested(object? sender, EventArgs e)
    {
        // Գոտին և ներդիրը արդեն դասավորված են. միայն տեսանելի ենք դարձնում (layout չի պահանջում)։
        TabHost.Opacity = 1;
        TabBar.Opacity = 1;

        if (!OnboardingPage.IsDone)
        {
            await Navigation.PushModalAsync(new OnboardingPage(), animated: false);
            RemoveSplash();
            return;
        }

        await Task.WhenAll(
            Splash.FadeToAsync(0, SplashFadeMs, Easing.CubicInOut),
            Splash.ScaleToAsync(1.04, SplashFadeMs, Easing.CubicIn),
            FadePageBackgroundAsync());
        RemoveSplash();
    }

    // Էջի ֆոնը (կարգավիճակի և նավիգացիայի գոտիների տակ) մեկնարկային գույնից սահուն անցնում է թեմայի
    // ֆոնին՝ շերտի մարման հետ միաժամանակ։ Միայն ֆոնի գույն է. layout չի պահանջում։
    private Task FadePageBackgroundAsync()
    {
        Color from = Splash.BackgroundColor;
        Color to = Settings.SettingsService.Instance.BoardTheme.Palette.Background;
        var done = new TaskCompletionSource();

        new Animation(t => BackgroundColor = new Color(
                from.Red + (to.Red - from.Red) * (float)t,
                from.Green + (to.Green - from.Green) * (float)t,
                from.Blue + (to.Blue - from.Blue) * (float)t))
            .Commit(this, "PageBackground", 16, SplashFadeMs, Easing.CubicInOut, finished: (_, _) => done.TrySetResult());

        return done.Task;
    }

    // Շերտը այլևս պետք չէ. հանում ենք էջից, որ նրա View-երը (տախտակներ, հեծյալներ) ազատվեն, իսկ էջի
    // ֆոնը նորից կապում ենք թեմային (DynamicResource), որ թեման փոխելիս այն էլ փոխվի։
    private void RemoveSplash()
    {
        if (Splash.Parent is Grid root)
            root.Remove(Splash);

        // Կոդով դրված գույնը (BackgroundColor = …) ավելի բարձր առաջնահերթություն ունի, քան XAML-ի
        // DynamicResource-ը, և միայն SetDynamicResource-ը բավարար չէ. նախ հանում ենք կոդով դրվածը։
        this.AbortAnimation("PageBackground");
        ClearValue(BackgroundColorProperty);
        SetDynamicResource(BackgroundColorProperty, Settings.ThemeResources.Background);
    }

    // Տիեզերքի քարտեզում «Մտնել» → գլխավոր ներդիր, որտեղ ընթացիկ աշխարհի տախտակն է։
    private async void OnEnterWorld(object? sender, EventArgs e)
    {
        TabBar.Select(BottomTabBar.HomeTab);
        await ShowTabAsync(BottomTabBar.HomeTab);
    }

    private async Task ShowTabAsync(int tab)
    {
        bool firstTime = _tabs[tab] is null;

        if (firstTime)
        {
            // Նախ թողնում ենք, որ ներքևի գոտին նկարի նոր ընտրությունը (հպման արձագանքը անմիջական լինի),
            // և միայն հետո ստեղծում ենք ներդիրը։
            await Task.Delay(FrameMs);

            // Մինչ սպասում էինք, խաղացողը կարող էր արդեն այլ ներդիր ընտրել։
            if (TabBar.Selected != tab || _tabs[tab] is not null)
                return;

            View created = _factories[tab]();
            created.Opacity = 0;
            TabHost.Add(created);
            _tabs[tab] = created;
        }

        for (int i = 0; i < _tabs.Length; i++)
        {
            if (_tabs[i] is View view)
                view.IsVisible = i == tab;
        }

        View shown = _tabs[tab]!;
        if (shown is ITabView tabView)
            await tabView.ShowAsync();

        // Առաջին անգամ ներդիրը մեղմ հայտնվում է (պարունակությունն արդեն լցված է ShowAsync-ով)։
        if (firstTime)
            await shown.FadeToAsync(1, FirstShowFadeMs, Easing.CubicOut);
    }

    // Android-ի «հետ» կոճակը ոչ գլխավոր ներդիրում նախ վերադարձնում է գլխավոր ներդիր,
    // և միայն գլխավորից է փակում ծրագիրը։
    protected override bool OnBackButtonPressed()
    {
        if (TabBar.Selected == BottomTabBar.HomeTab)
            return base.OnBackButtonPressed();

        TabBar.Select(BottomTabBar.HomeTab);
        _ = ShowTabAsync(BottomTabBar.HomeTab);
        return true;
    }
}
