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
            () => new ShopView(),
            CreateWorldsView,
            () => HomeTab,
            () => new StudyView(),
            () => new SettingsView(),
        ];

        _tabs[BottomTabBar.HomeTab] = HomeTab;   // գլխավորը XAML-ում է. այն երևում է առաջինը

        // Մեկնարկային շերտի ժամանակ էջի ֆոնն էլ է նրա գույնով. էջի ֆոնը երևում է նաև կարգավիճակի և
        // նավիգացիայի գոտիների տակ, և առանց սրա մուգ տեսարանի շուրջ թեմայի բաց «շրջանակ» կերևար։
        // Մինչ մեկնարկային կտավը կնկարի իր առաջին կադրը, երևում է հենց այս գույնը (ինչպես համակարգի էկրանին)։
        BackgroundColor = SplashView.LaunchBackground;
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

    // Մեկնարկային աստղերը ավարտվեցին (տվյալներն էլ բեռնված են). զինվորը թռչում է գլխավոր էջի օղակի մեջ,
    // իսկ դրա տակ երևում է արդեն կառուցված ու դասավորված գլխավոր էջը։ Էջի փոխարինում չկա, դրա համար դատարկ
    // (սպիտակ) էկրանի պահ չի կարող լինել, որքան էլ սարքը դանդաղ լինի։
    // Առաջին անգամ (ուղեցույցը դեռ չի անցել) ուղեցույցը բացվում է շերտի վրա, իսկ ավարտին փակվում է՝
    // բացելով նույն գլխավոր էջը։
    private async void OnSplashIntroFinished(object? sender, EventArgs e)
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

        // Էջի ֆոնը (երևում է նաև կարգավիճակի և նավիգացիայի գոտիների տակ) մեկնարկային գույնից անցնում է
        // թեմայի ֆոնին ՆՈՒՅՆ կադրերում, ինչ շերտի ֆոնը, որ գլխավոր էջը բացվի մեկ միասնական մարմամբ։
        Settings.BoardTheme theme = Settings.SettingsService.Instance.BoardTheme;
        Color themeBackground = theme.Palette.Background;
        Color launch = SplashView.LaunchBackground;

        // Զինվորի կենտրոնը Root-ի կոորդինատներով, հետո՝ մեկնարկային շերտի։ Դրանք նույնը չեն. ներդիրները
        // Root-ում սկսվում են կարգավիճակի գոտուց ներքև (անվտանգ գոտի), իսկ շերտը ունի իր սեփական սկիզբը։
        Point pawn = HomeTab.PawnCenterIn(Root);

        await Splash.FlyToAsync(
            new Point(pawn.X - Splash.X, pawn.Y - Splash.Y),
            HomeView.PawnHeight,
            HomeTab.PawnDiscRadius,
            theme.Light,
            fadePawn: theme.Pieces != PieceStyle.Classic,
            alpha => BackgroundColor = new Color(
                themeBackground.Red + (launch.Red - themeBackground.Red) * alpha,
                themeBackground.Green + (launch.Green - themeBackground.Green) * alpha,
                themeBackground.Blue + (launch.Blue - themeBackground.Blue) * alpha));

        RemoveSplash();
    }

    // Շերտը այլևս պետք չէ. հանում ենք էջից, իսկ էջի ֆոնը նորից կապում ենք թեմային (DynamicResource),
    // որ թեման փոխելիս այն էլ փոխվի։
    private void RemoveSplash()
    {
        Splash.Stop();
        Root.Remove(Splash);

        // Կոդով դրված գույնը (BackgroundColor = …) ավելի բարձր առաջնահերթություն ունի, քան XAML-ի
        // DynamicResource-ը, և միայն SetDynamicResource-ը բավարար չէ. նախ հանում ենք կոդով դրվածը։
        ClearValue(BackgroundColorProperty);
        SetDynamicResource(BackgroundColorProperty, Settings.ThemeResources.Background);
    }

    private bool _entering;

    // Տիեզերքի քարտեզում «Մտնել» → գլխավոր ներդիր՝ «Համաստեղություն» անցումով (ConstellationTransition).
    //   - անցման կտավը նկարում է տախտակի ճշգրիտ պատճենը նույն տեղում (իսկականը թաքցվում է), և
    //     Տիեզերքի մնացած էջը մարում է. այլևս ոչինչ չի նկարվում կտավի վրայից (նախկինում վարկանիշի
    //     սանդղակը կտրում էր մեծացող տախտակը);
    //   - գլխավոր էջը արդեն կառուցված է Տիեզերքի տակ (Opacity 0). երբ կետերը հասնում են օղակին, այն
    //     հայտնվում է, իսկ աղեղը լցվում է 0-ից;
    //   - վերջում կտավի զինվորը ճիշտ իսկականի տեղում և չափով է, դրա համար փոխարինումը չի երևում։
    private async void OnEnterWorld(object? sender, EventArgs e)
    {
        if (_entering)
            return;

        if (_tabs[BottomTabBar.WorldsTab] is not WorldsView worlds || worlds.Width <= 0 || HomeTab.Width <= 0)
        {
            TabBar.Select(BottomTabBar.HomeTab);
            await ShowTabAsync(BottomTabBar.HomeTab);
            return;
        }

        _entering = true;
        try
        {
            TabBar.Select(BottomTabBar.HomeTab);

            HomeTab.Opacity = 0;
            HomeTab.IsVisible = true;
            HomeTab.SetPawnHidden(true);
            HomeTab.PrepareRingReveal();
            EnterTransition.Prepare();

            // Գլխավոր էջը և կտավը նոր են տեսանելի դարձել. թողնում ենք, որ դասավորվեն։
            for (int frame = 0; frame < 5 && (frame == 0 || EnterTransition.Width <= 0); frame++)
                await Task.Delay(FrameMs);

            // Բոլոր դիրքերը հաշվում ենք Root-ի նկատմամբ, հետո անցնում կտավի կոորդինատներին. ներդիրները
            // սկսվում են կարգավիճակի գոտուց ներքև (անվտանգ գոտի), իսկ կտավը՝ իր սեփական տեղից։
            float dx = -(float)EnterTransition.X, dy = -(float)EnterTransition.Y;
            EnterScene scene = worlds.EnterGeometry(Root).Shift(dx, dy);
            Point pawn = HomeTab.PawnCenterIn(Root);
            worlds.HideBoardForEnter();

            Task transition = EnterTransition.PlayAsync(scene,
                new PointF((float)pawn.X + dx, (float)pawn.Y + dy),
                (float)HomeTab.RingRadius,
                (float)HomeView.PawnSquare,
                HomeTab.RingColor);
            _ = worlds.FadeToAsync(0, 260, Easing.CubicOut);

            await Task.Delay(ConstellationTransition.HomeRevealMs);
            _ = HomeTab.FadeToAsync(1, 320, Easing.CubicOut);
            _ = HomeTab.ShowAsync();   // տվյալները և աղեղը (0 → առաջընթաց)

            await transition;

            HomeTab.SetPawnHidden(false);
            EnterTransition.Clear();
            worlds.IsVisible = false;
            worlds.Opacity = 1;   // տախտակը նորից կերևա Տիեզերքը բացելիս (WorldsView.ShowAsync)
        }
        finally
        {
            _entering = false;
        }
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
