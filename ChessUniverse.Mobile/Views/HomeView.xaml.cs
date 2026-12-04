using ChessUniverse.Library;
using ChessUniverse.Library.Daily;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;
using ChessUniverse.Library.Timed;
using ChessUniverse.Mobile.Timed;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Daily;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Pages;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using ChessUniverse.Mobile.Universe;

namespace ChessUniverse.Mobile.Views;

// Գլխավոր ներդիր. կենտրոնում խաղացողի զինվորն է առաջընթացի օղակի մեջ (օղակը լցվում է
// փոխակերպմանը մոտենալուն զուգընթաց), տակը՝ դիրքը («A3 · A2») և «Շարունակել»-ը,
// ներքևում՝ օրվա խնդրի և «Ժամի դեմ»-ի սալիկները։ Վիճակագրությունը բացվում է շարքի էջից։
//
// Սա ContentView է, ոչ թե էջ. այն ապրում է MainTabsPage-ի մեջ։ ContentView-ն չունի OnAppearing,
// դրա համար MainTabsPage-ը ինքն է կանչում ShowAsync()-ը, երբ ներդիրը երևում է։
public partial class HomeView : ContentView, ITabView
{
    private static readonly PieceType[] PromotionPieces =
        [PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight];

    private readonly ProgressService _progress = ProgressService.Instance;
    private readonly List<(PieceType Piece, Border View)> _promotionChoices = [];
    private bool _busy;
    private ChessPuzzle? _dailyPuzzle;

    public HomeView()
    {
        InitializeComponent();
        BuildPromotionChoices();
    }

    public async Task ShowAsync()
    {
        await _progress.LoadAsync();
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        LocalizationService loc = LocalizationService.Instance;
        PawnJourney journey = _progress.Journey;
        bool awaitingPromotion = journey.IsAwaitingPromotion;
        bool hasNextPuzzle = _progress.NextPuzzle() is not null;

        // Դիրքը երկու վանդակով. աշխարհը Տիեզերքում · զինվորը աշխարհում (օր. A2 · B4)։
        PositionLabel.Text = UniverseMap.IsWorld(journey.World)
            ? $"{UniverseMap.SquareOf(journey.World)} · {journey.SquareName}"
            : journey.SquareName;
        StepsLabel.Text = awaitingPromotion
            ? loc["Home_PromotionReady"]
            : journey.StepsToPromotion == 1
                ? loc["Home_OneStepToPromotion"]
                : loc.Format("Home_StepsToPromotion", journey.StepsToPromotion);

        PromotionPanel.IsVisible = awaitingPromotion;
        ContinueButton.IsVisible = !awaitingPromotion && hasNextPuzzle;
        NoPuzzlesLabel.IsVisible = !awaitingPromotion && !hasNextPuzzle;

        // Փոխակերպման կոճակները թեմայի բաց վանդակի գույնով են, որ սպիտակ խաղաքարը երևա։
        // Արգելվածները (օգնությունների պատճառով) թույլ են երևում և չեն սեղմվում։
        BoardTheme theme = SettingsService.Instance.BoardTheme;
        IReadOnlyList<PieceType> allowed = journey.AllowedPromotions;
        bool random = IsRandomPromotion(allowed);

        foreach (var (piece, choice) in _promotionChoices)
        {
            choice.BackgroundColor = theme.Light;
            choice.Stroke = theme.Highlight;
            choice.StrokeThickness = 0;
            choice.Scale = 1;
            choice.Opacity = allowed.Contains(piece) ? 1 : 0.25;
        }

        RandomPromotionLabel.IsVisible = awaitingPromotion && random;
        SpinButton.IsVisible = awaitingPromotion && random;
        SpinButton.IsEnabled = true;

        // Վերևի տողը. «Աշխարհ A3 · Rook mate»
        WorldLabel.Text = UniverseMap.IsWorld(journey.World)
            ? loc.Format("Home_WorldLine", UniverseMap.SquareOf(journey.World), WorldThemes.ForWorld(journey.World).Name)
            : string.Empty;

        RefreshPawn(journey, theme);
        RefreshStreak(theme.Palette);
        RefreshDaily(theme);
        RefreshTimed(theme);

        // Օղակը լցվում է անիմացիայով (օր. խնդիր լուծելուց հետո վերադառնալիս աղեղը մի քայլ երկարում է)։
        await Ring.AnimateToAsync(RingProgress(journey));
    }

    // 2-րդ շարք → 0, 8-րդ շարք → 1 (6 քայլ)։
    private static double RingProgress(PawnJourney journey) =>
        (double)(journey.Rank - PawnJourney.StartRank) / (PawnJourney.PromotionRank - PawnJourney.StartRank);

    // Զինվորի չափերը։ Մեկնարկային անիմացիան (SplashView) իր զինվորին բերում է ճիշտ այստեղ և այս չափով,
    // դրա համար, երբ մեկնարկային շերտը մարում է, տարբերություն չի երևում։
    private const double PawnCell = 96;
    private PieceStyle? _pawnStyle;   // որ հավաքածուով է ստեղծված PawnView-ի զինվորը
    public static double PawnHeight => PawnCell * PieceViews.PawnFill;
    public double PawnDiscRadius => PawnDisc.WidthRequest / 2;

    // Զինվորի քառակուսին (PieceViews.Draw-ի համար). Տիեզերքից «Մտնել»-ի անցումը զինվորին բերում է այս չափով։
    public static double PawnSquare => PawnCell;

    // Օղակի գծի կենտրոնական շառավիղը (նույն կենտրոնն ունի, ինչ զինվորը)։
    public double RingRadius => (Math.Min(Ring.Width, Ring.Height) - ProgressRingView.StrokeThickness) / 2;

    // Անցման ժամանակ զինվորը նկարում է անցման կտավը. իսկականը թաքցված է, որ երկուսը միաժամանակ չերևան։
    public void SetPawnHidden(bool hidden) => PawnView.Opacity = hidden ? 0 : 1;

    // Օղակի աղեղի գույնը (թեմայի հիմնական, իսկ 8-րդ շարքում՝ ոսկեգույն). անցման կետերը այս գույնն են ստանում։
    public Color RingColor => Ring.ArcColor;

    // Աղեղը 0-ից. հաջորդ ShowAsync-ը այն կլցնի անիմացիայով (կետերը «դառնում են» օղակ)։
    public void PrepareRingReveal() => Ring.SetProgress(0);

    // Զինվորի կենտրոնը տրված ծնողի կոորդինատներով։ Ամեն View-ի X/Y-ը իր ծնողի նկատմամբ է, դրա համար
    // գումարում ենք դեպի վեր՝ մինչև ancestor։ ScrollView-ի դեպքում հանում ենք նաև ոլորված չափը։
    public Point PawnCenterIn(VisualElement ancestor)
    {
        double x = PawnDisc.Width / 2, y = PawnDisc.Height / 2;

        for (Element? element = PawnDisc; element is VisualElement view && !ReferenceEquals(view, ancestor); element = view.Parent)
        {
            x += view.X + view.TranslationX;
            y += view.Y + view.TranslationY;

            if (view.Parent is ScrollView scroll)
            {
                x -= scroll.ScrollX;
                y -= scroll.ScrollY;
            }
        }

        return new Point(x, y);
    }

    // Զինվորը բաց շրջանի մեջ (թեմայի բաց վանդակի գույնով), օղակը՝ թեմայի մուգ գույնով ուղու վրա։
    // 8-րդ շարքում օղակը ոսկեգույն է. փոխակերպումը պատրաստ է։
    private void RefreshPawn(PawnJourney journey, BoardTheme theme)
    {
        PawnDisc.BackgroundColor = theme.Light;

        // Զինվորը նորից ենք ստեղծում միայն, երբ թեմայի խաղաքարերի հավաքածուն փոխվել է (օր. «Գրաֆիտ»)։
        if (PawnView.Content is null || _pawnStyle != theme.Pieces)
        {
            _pawnStyle = theme.Pieces;
            PawnView.Content = PieceViews.Create(PieceType.Pawn, PieceColor.White, PawnCell);
        }
        Ring.SetColors(theme.Palette.Surface, journey.IsAwaitingPromotion ? DailyStyle.Gold : theme.Palette.Accent);
    }

    // Շարքի պիտակը։ Կրակը «վառ» է, երբ շարք կա. 0-ի դեպքում՝ մարած (մոխրագույն, առանց միջուկի)։
    private void RefreshStreak(AppPalette palette)
    {
        DailyStreak streak = _progress.Streak;
        bool lit = streak.Current > 0;

        StreakChip.BackgroundColor = lit ? DailyStyle.ChipBackground : palette.Surface;
        StreakFlame.Content = AppIcons.Flame(lit ? DailyStyle.Flame : palette.TextMuted, lit ? DailyStyle.FlameCore : null, 18);
        StreakLabel.Text = streak.Current.ToString();
        StreakLabel.TextColor = lit ? DailyStyle.Flame : palette.TextMuted;
    }

    // Օրվա խնդրի սալիկը. տակի տողը՝
    //   դեռ չի խաղացել          → նպատակը («Մատ 1 քայլից»), ոսկեգույն
    //   մտել է, բայց չի լուծել  → «Շարունակել»
    //   լուծել է                → «Լուծված !!» / «Լուծված», կրակի գույնով
    private void RefreshDaily(BoardTheme theme)
    {
        LocalizationService loc = LocalizationService.Instance;
        DailyResult? result = _progress.Daily.ResultOn(ProgressService.Today);

        _dailyPuzzle = _progress.DailyPuzzle(ProgressService.Today);
        DailyTile.IsVisible = _dailyPuzzle is not null;
        if (_dailyPuzzle is null)
            return;

        DailyBoard.Drawable = MiniBoardView.Drawable(_dailyPuzzle, theme);
        DailyBoard.Invalidate();

        (DailyStatusLabel.Text, DailyStatusLabel.TextColor) = result switch
        {
            DailyResult.Flawless => (loc["Home_DailySolvedFlawless"], DailyStyle.Flame),
            DailyResult.Solved => (loc["Home_DailySolved"], DailyStyle.Flame),
            DailyResult.Played => (loc["Daily_Continue"], theme.Palette.TextMuted),
            _ => (PuzzleTexts.Goal(_dailyPuzzle.Category), DailyStyle.Gold),
        };
    }

    // «Ժամի դեմ» սալիկը. լավագույն ռեկորդը բոլոր աշխարհներից, կամ աշխարհների քանակը, եթե ռեկորդ դեռ չկա։
    private void RefreshTimed(BoardTheme theme)
    {
        LocalizationService loc = LocalizationService.Instance;
        int? best = TimedModes.All.Select(TimedRecordStore.Best).Max();

        TimedIcon.BackgroundColor = theme.Palette.Accent.WithAlpha(0.3f);
        TimedIcon.Content = new ContentView
        {
            Content = AppIcons.Clock(theme.Palette.Text, 18),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
        };
        TimedStatusLabel.Text = best is int score
            ? loc.Format("Home_TimedBest", score)
            : loc.Format("Timed_WorldsCount", TimedModes.All.Count);
    }

    private async void OnTimedTapped(object? sender, TappedEventArgs e) =>
        await AppNavigation.PushAsync(() => new TimedWorldsPage());

    private async void OnDailyTapped(object? sender, TappedEventArgs e)
    {
        DailyResult? result = _progress.Daily.ResultOn(ProgressService.Today);

        if (result is DailyResult.Solved or DailyResult.Flawless)
            await AppNavigation.PushAsync(() => new DailyStreakPage());
        else if (_dailyPuzzle is not null)
            await AppNavigation.PushAsync(() => new PuzzleBoardPage(_dailyPuzzle, ProgressService.Today));
    }

    private async void OnStreakTapped(object? sender, TappedEventArgs e) =>
        await AppNavigation.PushAsync(() => new DailyStreakPage());

    private void BuildPromotionChoices()
    {
        foreach (PieceType piece in PromotionPieces)
        {
            var choice = new Border
            {
                WidthRequest = 60,
                HeightRequest = 60,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                Content = PieceViews.Create(piece, PieceColor.White, 60),
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await PromoteAsync(piece);
            choice.GestureRecognizers.Add(tap);

            PromotionChoices.Add(choice);
            _promotionChoices.Add((piece, choice));
        }
    }

    // 2 և ավելի օգնություն. մնացել են միայն փիղն ու ձին, և ընտրությունը պատահական է։
    private static bool IsRandomPromotion(IReadOnlyList<PieceType> allowed) =>
        allowed.Count == 2 && allowed.Contains(PieceType.Bishop) && allowed.Contains(PieceType.Knight);

    // «Ռուլետկա». ընդգծումը թռչում է փղի և ձիու միջև՝ սկզբում արագ, հետո ավելի ու ավելի դանդաղ
    // (ամեն հաջորդ դադարը երկար է), և կանգնում է պատահականորեն ընտրվածի վրա։
    private async void OnSpinClicked(object? sender, EventArgs e)
    {
        if (_busy)
            return;

        _busy = true;
        SpinButton.IsEnabled = false;
        PieceType result = Random.Shared.Next(2) == 0 ? PieceType.Bishop : PieceType.Knight;

        try
        {
            Border bishop = _promotionChoices.First(c => c.Piece == PieceType.Bishop).View;
            Border knight = _promotionChoices.First(c => c.Piece == PieceType.Knight).View;

            // Թռիչքների քանակը ընտրում ենք այնպես, որ վերջինը ընկնի արդյունքի վրա. զույգ քանակը
            // ավարտվում է փղի վրա (սկսում ենք ձիուց), կենտը՝ ձիու։
            int flips = 14 + (result == PieceType.Bishop ? 0 : 1);

            for (int i = 0; i < flips; i++)
            {
                bool onBishop = i % 2 == 1;
                Highlight(onBishop ? bishop : knight, on: true);
                Highlight(onBishop ? knight : bishop, on: false);
                await Task.Delay(50 + i * i * 2);
            }

            Border chosen = result == PieceType.Bishop ? bishop : knight;
            await chosen.ScaleToAsync(1.3, 180, Easing.CubicOut);
            await chosen.ScaleToAsync(1.15, 160, Easing.CubicIn);
            await Task.Delay(500);
        }
        finally
        {
            _busy = false;
        }

        await PromoteAsync(result);
    }

    private static void Highlight(Border choice, bool on)
    {
        choice.StrokeThickness = on ? 4 : 0;
        choice.Scale = on ? 1.15 : 1;
    }

    private async Task PromoteAsync(PieceType piece)
    {
        // Արգելված խաղաքարի վրա հպումը (և ռուլետկայի ընթացքում հպումը) անտեսվում է։
        IReadOnlyList<PieceType> allowed = _progress.Journey.AllowedPromotions;
        if (_busy || !allowed.Contains(piece))
            return;

        _busy = true;
        try
        {
            await _progress.PromoteAsync(piece);
            await RefreshAsync();
        }
        finally
        {
            _busy = false;
        }
    }

    // ContentView-ն ինքը նավիգացիայի ստեկ չունի, դրա համար էջերը բացում ենք Shell-ի միջոցով։
    private async void OnContinueClicked(object? sender, EventArgs e)
    {
        if (_progress.NextPuzzle() is ChessPuzzle next)
            await AppNavigation.PushAsync(() => new PuzzleBoardPage(next));
    }

    // Հին «տեսակ → բարդություն → ցուցակ» ճանապարհը մնում է հասանելի։
    private async void OnAllPuzzlesClicked(object? sender, EventArgs e) =>
        await AppNavigation.PushAsync(() => new WorldPuzzlesPage());
}
