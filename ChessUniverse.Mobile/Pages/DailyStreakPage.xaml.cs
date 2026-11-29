using ChessUniverse.Library;
using ChessUniverse.Library.Daily;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Daily;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Pages;

// Օրվա շարքի էջը։
//
// Ամսվա տախտակը. ամեն օր մեկ վանդակ է (շաբաթը սկսվում է երկուշաբթիով).
//   «!!» ոսկեգույն — լուծված առանց սխալի;
//   ✓ կրակի գույն  — լուծված;
//   փոքր կետ       — խաղացել է, բայց չի լուծել (շարքը պահվում է, կնիքի համար չի հաշվվում);
//   ❄ սառույց      — բաց թողած օր, որը փրկեց սառեցումը;
//   եզրագիծ        — այսօր; թույլ թիվ — առջևի օրերը։
// Անցած օրվա կամ այսօրվա վրա սեղմելիս ներքևից բացվում է այդ օրվա պանելը։
//
// Էջին կարելի է փոխանցել կնիքի նոր մակարդակը (newSeal). այդ դեպքում առաջին անգամ երևալիս
// ցույց է տրվում նվերի քարտը (պահեստային սառեցում, նոր ոճ կամ ոսկե շրջանակ)։
public partial class DailyStreakPage : ContentPage
{
    private const double CellHeight = 46;
    private const double DotSize = 22;

    private readonly ProgressService _progress = ProgressService.Instance;
    private readonly SealTier? _newSeal;
    private readonly DateOnly _sealDay;
    private bool _rewardShown;
    private IDispatcherTimer? _timer;
    private DateOnly _month;            // ցուցադրվող ամսվա առաջին օրը
    private DateOnly? _openDay;         // օրը, որի պանելը բաց է

    // Թեման ամեն անգամ վերցնում ենք կարգավորումներից, որովհետև նվերի քարտից «Դնել հիմա»-ն այն փոխում է
    // հենց այս էջում (DynamicResource-ները փոխվում են ինքնաբերաբար, իսկ կոդով ստեղծվածը վերակառուցում ենք)։
    private static BoardTheme Theme => SettingsService.Instance.BoardTheme;

    private static LocalizationService Loc => LocalizationService.Instance;

    public DailyStreakPage(SealTier? newSeal = null, DateOnly? sealDay = null)
    {
        InitializeComponent();

        _newSeal = newSeal;
        _sealDay = sealDay ?? ProgressService.Today;
        _month = FirstOfMonth(ProgressService.Today);

        var calendarTap = new TapGestureRecognizer();
        calendarTap.Tapped += OnCalendarTapped;
        CalendarView.GestureRecognizers.Add(calendarTap);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Refresh();

        // Մինչև նոր խնդիրը մնացած ժամանակը թարմացվում է 30 վայրկյանը մեկ։ Ամբողջ էջը վերակառուցում ենք
        // միայն այն դեպքում, երբ օրը փոխվել է (կեսգիշերին), այլապես թարմացնում ենք միայն ժամացույցը։
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(30);
        _timer.Tick += (_, _) =>
        {
            if (ProgressService.Today != _refreshedOn)
                Refresh();
            else
                UpdateCountdown();
        };
        _timer.Start();

        if (_newSeal is { } tier && !_rewardShown)
        {
            _rewardShown = true;
            await ShowRewardAsync(tier);
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _timer?.Stop();
        _timer = null;
    }

    // Android-ի «հետ» կոճակը նախ փակում է բաց պանելը կամ նվերի քարտը։
    protected override bool OnBackButtonPressed()
    {
        if (RewardOverlay.IsVisible)
        {
            RewardOverlay.IsVisible = false;
            return true;
        }

        if (DayOverlay.IsVisible)
        {
            _ = CloseDayAsync();
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private async void OnBackTapped(object? sender, TappedEventArgs e) => await Navigation.PopAsync();

    private void Refresh()
    {
        AppPalette palette = Theme.Palette;
        DateOnly today = ProgressService.Today;
        DailyStreak streak = _progress.Streak;
        bool lit = streak.Current > 0;

        BackButton.Content = AppIcons.Back(palette.Text, 24);
        FlameView.Content = AppIcons.Flame(lit ? DailyStyle.Flame : palette.TextMuted, lit ? DailyStyle.FlameCore : null, 56);
        DaysLabel.Text = DailyStyle.Days(streak.Current);
        BestLabel.Text = Loc.Format("Daily_Best", DailyStyle.Days(Math.Max(streak.Longest, streak.Current)));

        BuildMonth(today, streak);
        ShowSeal(today);
        ShowFreeze(today, streak);

        DailyResult? result = _progress.Daily.ResultOn(today);
        bool solvedToday = result is { } r && DailyLog.IsSolved(r);
        SolveButton.IsVisible = !solvedToday && _progress.DailyPuzzle(today) is not null;
        SolveButton.Text = Loc[result is null ? "Daily_SolveToday" : "Daily_Continue"];

        NextLabel.IsVisible = solvedToday;
        UpdateCountdown();
        _refreshedOn = today;
    }

    private DateOnly _refreshedOn;

    // «Նոր խնդիրը՝ X ժ Y ր հետո»։
    private void UpdateCountdown()
    {
        TimeSpan left = DateTime.Today.AddDays(1) - DateTime.Now;
        NextLabel.Text = Loc.Format("Daily_NextIn", (int)left.TotalHours, left.Minutes);
    }

    // ---------------------------------------------------------------
    // Ամսվա տախտակ
    // ---------------------------------------------------------------

    private void BuildMonth(DateOnly today, DailyStreak streak)
    {
        AppPalette palette = Theme.Palette;
        DateOnly first = _month;
        int days = DateTime.DaysInMonth(first.Year, first.Month);
        int offset = ((int)first.DayOfWeek + 6) % 7;   // երկուշաբթի = 0
        int rows = (offset + days + 6) / 7;

        MonthLabel.Text = DailyStyle.MonthYear(first.Year, first.Month);
        PrevMonthButton.Content = Centered(AppIcons.ChevronLeft(CanGoBack ? palette.Text : palette.TextMuted.WithAlpha(0.3f), 20));
        NextMonthButton.Content = Centered(AppIcons.ChevronRight(CanGoForward ? palette.Text : palette.TextMuted.WithAlpha(0.3f), 20));

        // Շաբաթվա օրերի տառերը (երկուշաբթիից)
        WeekdayRow.Children.Clear();
        DateOnly monday = DailyStreak.WeekStart(today);
        for (int i = 0; i < 7; i++)
        {
            WeekdayRow.Add(new Label
            {
                Text = DailyStyle.DayLetter(monday.AddDays(i)),
                FontSize = 11,
                TextColor = palette.TextMuted,
                HorizontalTextAlignment = TextAlignment.Center,
            }, i, 0);
        }

        // Ամսվա տախտակը մեկ կտավ է։ Նախկինում ամեն օր առանձին Grid էր՝ թվով, նշանով (պատկերակ) և
        // հպման ժեստով (~130 native View), և էջի բացումն ու ամիս փոխելը դրանից էին դանդաղում։
        _calendar.Month = first;
        _calendar.Days = days;
        _calendar.Offset = offset;
        _calendar.Rows = rows;
        _calendar.Today = today;
        _calendar.Frozen = streak.FrozenDays;
        _calendar.ResultOn = _progress.Daily.ResultOn;
        _calendar.Palette = palette;

        CalendarView.Drawable ??= _calendar;
        CalendarView.HeightRequest = rows * CellHeight;
        CalendarView.Invalidate();

        BuildLegend(palette);
    }

    private readonly CalendarDrawable _calendar = new();

    // Օրվա հպում. մեկ ժեստ ամբողջ տախտակի վրա, իսկ օրը հաշվում ենք հպման կետից։
    private async void OnCalendarTapped(object? sender, TappedEventArgs e)
    {
        if (CalendarView.Width <= 0 || e.GetPosition(CalendarView) is not Point point)
            return;

        int col = Math.Clamp((int)(point.X / (CalendarView.Width / 7)), 0, 6);
        int row = Math.Clamp((int)(point.Y / CellHeight), 0, _calendar.Rows - 1);
        int number = row * 7 + col - _calendar.Offset + 1;

        if (number < 1 || number > _calendar.Days)
            return;

        var day = new DateOnly(_calendar.Month.Year, _calendar.Month.Month, number);
        if (day <= _calendar.Today)
            await OpenDayAsync(day);
    }

    // Ամսվա տախտակի նկարիչը.
    //   վանդակներ (երկու գույն), օրվա թիվը (ձախ վերևում), նշանը (մեջտեղում), այսօրվա եզրագիծը։
    private sealed class CalendarDrawable : IDrawable
    {
        public DateOnly Month { get; set; }
        public int Days { get; set; }
        public int Offset { get; set; }
        public int Rows { get; set; }
        public DateOnly Today { get; set; }
        public IReadOnlySet<DateOnly> Frozen { get; set; } = new HashSet<DateOnly>();
        public Func<DateOnly, DailyResult?> ResultOn { get; set; } = _ => null;
        public AppPalette Palette { get; set; } = BoardThemes.Default.Palette;

        public void Draw(ICanvas canvas, RectF rect)
        {
            float cellWidth = rect.Width / 7;
            float cellHeight = (float)CellHeight;

            // Վանդակների երկու գույնը. քարտի ֆոնից մի քիչ մուգ, որ տախտակը «նստի» քարտի մեջ։
            Color cellA = Blend(Palette.Surface, Palette.Background, 0.35f);
            Color cellB = Blend(Palette.Surface, Palette.Background, 0.75f);

            for (int i = 0; i < Rows * 7; i++)
            {
                int row = i / 7, col = i % 7;
                var cell = new RectF(rect.X + col * cellWidth, rect.Y + row * cellHeight, cellWidth, cellHeight);

                canvas.FillColor = (row + col) % 2 == 0 ? cellA : cellB;
                canvas.FillRectangle(cell);

                int number = i - Offset + 1;
                if (number >= 1 && number <= Days)
                    DrawDay(canvas, cell, new DateOnly(Month.Year, Month.Month, number));
            }
        }

        private void DrawDay(ICanvas canvas, RectF cell, DateOnly day)
        {
            bool future = day > Today;

            canvas.Font = Microsoft.Maui.Graphics.Font.Default;
            canvas.FontSize = 10;
            canvas.FontColor = future ? Palette.TextMuted.WithAlpha(0.35f) : Palette.TextMuted;
            canvas.DrawString(day.Day.ToString(), new RectF(cell.X + 4, cell.Y + 2, cell.Width - 4, 14),
                HorizontalAlignment.Left, VerticalAlignment.Top);

            // Նշանը մեջտեղում, մի քիչ ներքև (թվի տակ)։
            var center = new PointF(cell.Center.X, cell.Center.Y + 3);
            switch (ResultOn(day))
            {
                case DailyResult.Flawless:
                    canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
                    canvas.FontSize = 15;
                    canvas.FontColor = DailyStyle.Gold;
                    canvas.DrawString("!!", new RectF(center.X - 20, center.Y - 12, 40, 24),
                        HorizontalAlignment.Center, VerticalAlignment.Center);
                    break;
                case DailyResult.Solved:
                    AppIcons.DrawCheck(canvas, DailyStyle.Flame, center, 17);
                    break;
                case DailyResult.Played:
                    canvas.FillColor = DailyStyle.Flame.WithAlpha(0.7f);
                    canvas.FillCircle(center, 3.5f);
                    break;
                default:
                    if (Frozen.Contains(day))
                        AppIcons.DrawSnowflake(canvas, DailyStyle.Ice, center, 16);
                    break;
            }

            if (day == Today)
            {
                canvas.StrokeColor = Palette.Accent;
                canvas.StrokeSize = 2;
                canvas.DrawRoundedRectangle(new RectF(cell.X + 3, cell.Y + 3, cell.Width - 6, cell.Height - 6), 4);
            }
        }
    }

    private void BuildLegend(AppPalette palette)
    {
        Legend.Children.Clear();
        Legend.Add(LegendItem(new Label { Text = "!!", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = DailyStyle.Gold },
            "Legend_Flawless", palette));
        Legend.Add(LegendItem(AppIcons.Check(DailyStyle.Flame, 13), "Legend_Solved", palette));
        Legend.Add(LegendItem(AppIcons.Snowflake(DailyStyle.Ice, 13), "Legend_Frozen", palette));
    }

    private static HorizontalStackLayout LegendItem(View mark, string key, AppPalette palette)
    {
        mark.VerticalOptions = LayoutOptions.Center;
        return new HorizontalStackLayout
        {
            Spacing = 4,
            Children =
            {
                mark,
                new Label { Text = Loc[key], FontSize = 11, TextColor = palette.TextMuted, VerticalOptions = LayoutOptions.Center },
            },
        };
    }

    // Ամենավաղ ամիսը, որ կարելի է բացել՝ առաջին խաղացած օրվա ամիսը (կամ ընթացիկը)։
    private DateOnly EarliestMonth =>
        FirstOfMonth(_progress.Daily.Days.Keys.DefaultIfEmpty(ProgressService.Today).Min());

    private bool CanGoBack => _month > EarliestMonth;

    private bool CanGoForward => _month < FirstOfMonth(ProgressService.Today);

    private void OnPrevMonthTapped(object? sender, TappedEventArgs e)
    {
        if (!CanGoBack)
            return;

        _month = _month.AddMonths(-1);
        Refresh();
    }

    private void OnNextMonthTapped(object? sender, TappedEventArgs e)
    {
        if (!CanGoForward)
            return;

        _month = _month.AddMonths(1);
        Refresh();
    }

    private static DateOnly FirstOfMonth(DateOnly day) => new(day.Year, day.Month, 1);

    // ---------------------------------------------------------------
    // Կնիք և սառեցումներ
    // ---------------------------------------------------------------

    private void ShowSeal(DateOnly today)
    {
        AppPalette palette = Theme.Palette;
        MonthSeal seal = _progress.Daily.Seal(_month.Year, _month.Month);
        bool past = _month < FirstOfMonth(today);

        SealTitle.Text = Loc["Seal_Title"];
        SealCount.Text = $"{seal.SolvedDays} / {seal.DaysInMonth}";
        SealProgress.Show(seal, Blend(palette.Surface, palette.Background, 0.6f), palette.Surface);

        if (past)
        {
            SealHint.Text = seal.Tier == SealTier.None
                ? Loc["Seal_PastNone"]
                : Loc.Format("Seal_Past", DailyStyle.TierName(seal.Tier));
            return;
        }

        if (seal.NextGoal is not int goal)
        {
            SealHint.Text = Loc["Seal_AllGold"];
            return;
        }

        SealTier next = seal.Tier + 1;
        string reward = next switch
        {
            SealTier.Bronze => Loc["Seal_RewardBronze"],
            SealTier.Silver => Loc.Format("Seal_RewardSilver", Loc[ThemeUnlocks.ForMonth(_month.Month).NameKey]),
            _ => Loc["Seal_RewardGold"],
        };

        // «1 օր» / «1 day», «2 days» — թիվը միշտ DailyStyle.Days-ով, որ եզակի/հոգնակին ճիշտ լինի։
        SealHint.Text = Loc.Format("Seal_Next", DailyStyle.Days(goal - seal.SolvedDays), DailyStyle.TierName(next), reward);
    }

    // Շաբաթվա սառեցում. եթե այս շաբաթ արդեն օգտագործվել է՝ որ օրն է փրկվել, այլապես՝ որ այն պատրաստ է։
    // Պահեստայինները ցույց են տրվում առանձին՝ MaxReserves շրջանակով (լցվածը՝ առկա)։
    private void ShowFreeze(DateOnly today, DailyStreak streak)
    {
        AppPalette palette = Theme.Palette;
        DateOnly monday = DailyStreak.WeekStart(today);
        IReadOnlySet<DateOnly> reserveDays = streak.ReserveDays ?? new HashSet<DateOnly>();
        DateOnly? savedDay = streak.FrozenDays
            .Where(day => day >= monday && !reserveDays.Contains(day))
            .Order()
            .Cast<DateOnly?>()
            .FirstOrDefault();

        FreezeIcon.Content = AppIcons.Snowflake(streak.FreezeAvailable ? DailyStyle.Ice : palette.TextMuted, 26);

        if (savedDay is { } day)
        {
            FreezeTitle.Text = Loc["Daily_FreezeUsed"];
            FreezeText.Text = Loc.Format("Daily_FreezeUsedText", DailyStyle.DayName(day));
        }
        else if (streak.FreezeAvailable)
        {
            FreezeTitle.Text = Loc["Daily_FreezeReady"];
            FreezeText.Text = Loc["Daily_FreezeReadyText"];
        }
        else
        {
            FreezeTitle.Text = Loc["Daily_FreezeUsed"];
            FreezeText.Text = Loc["Daily_FreezeNextMonday"];
        }

        ReserveTitle.Text = Loc.Format("Reserve_Title", streak.Reserves, DailyStreak.MaxReserves);
        ReserveDots.Children.Clear();
        for (int i = 0; i < DailyStreak.MaxReserves; i++)
        {
            bool have = i < streak.Reserves;
            ReserveDots.Add(new Border
            {
                WidthRequest = DotSize,
                HeightRequest = DotSize,
                StrokeShape = new Ellipse(),
                StrokeThickness = have ? 2 : 1,
                Stroke = have ? DailyStyle.Bronze : palette.TextMuted.WithAlpha(0.5f),
                StrokeDashArray = have ? null : [3, 2],
                BackgroundColor = have ? DailyStyle.IceBackground : Colors.Transparent,
                Content = have ? Centered(AppIcons.Snowflake(DailyStyle.Ice, 12)) : null,
            });
        }
    }

    // ---------------------------------------------------------------
    // Օրվա պանել
    // ---------------------------------------------------------------

    private async Task OpenDayAsync(DateOnly day)
    {
        DateOnly today = ProgressService.Today;
        DailyResult? result = _progress.Daily.ResultOn(day);
        bool frozen = _progress.Streak.FrozenDays.Contains(day);
        ChessPuzzle? puzzle = _progress.DailyPuzzle(day);

        _openDay = day;
        DayTitle.Text = DailyStyle.Capitalize(day.ToString("dddd, d MMMM", Loc.Culture));
        DayBadge.Text = result switch
        {
            DailyResult.Flawless => "!!",
            DailyResult.Solved => "✓",
            _ => string.Empty,
        };
        DayBadge.TextColor = result == DailyResult.Flawless ? DailyStyle.Gold : DailyStyle.Flame;

        DayBoard.Content = puzzle is null ? null : MiniBoardView.Create(puzzle, Theme, 96);
        DayGoal.Text = puzzle is null ? string.Empty : PuzzleTexts.Goal(puzzle.Category);
        DayResult.Text = Loc[result switch
        {
            DailyResult.Flawless => "DayResult_Flawless",
            DailyResult.Solved => "DayResult_Solved",
            DailyResult.Played => "DayResult_Played",
            _ when frozen => "DayResult_Frozen",
            _ when day == today => "DayResult_Today",
            _ => "DayResult_Missed",
        }];

        bool isToday = day == today;
        bool solved = result is { } r && DailyLog.IsSolved(r);
        DayPlayButton.IsVisible = puzzle is not null;
        DayPlayButton.Text = Loc[isToday && !solved
            ? (result is null ? "Daily_SolveToday" : "Daily_Continue")
            : result is null ? "Archive_Play" : "Archive_Replay"];

        // Արխիվի նշումը միայն այն ժամանակ, երբ խաղը իրականում չի հաշվվի։
        DayNote.IsVisible = !isToday || solved;
        DayNote.Text = Loc["Archive_Note"];

        DayOverlay.IsVisible = true;
        DaySheet.TranslationY = 600;
        await Task.WhenAll(
            DayDim.FadeToAsync(0.5, 200),
            DaySheet.TranslateToAsync(0, 0, 260, Easing.CubicOut));
    }

    private async Task CloseDayAsync()
    {
        await Task.WhenAll(
            DayDim.FadeToAsync(0, 160),
            DaySheet.TranslateToAsync(0, DaySheet.Height + 40, 200, Easing.CubicIn));
        DayOverlay.IsVisible = false;
        _openDay = null;
    }

    private async void OnDayDimTapped(object? sender, TappedEventArgs e) => await CloseDayAsync();

    private async void OnDayPlayClicked(object? sender, EventArgs e)
    {
        if (_openDay is not { } day || _progress.DailyPuzzle(day) is not ChessPuzzle puzzle)
            return;

        DateOnly today = ProgressService.Today;
        bool solvedToday = _progress.Daily.ResultOn(today) is { } r && DailyLog.IsSolved(r);
        bool archive = day != today || solvedToday;

        await CloseDayAsync();

        if (archive)
        {
            // Արխիվ. վերադառնում ենք այս էջին (խնդրի էջը չի փոխարինում շարքի էջը)։
            await AppNavigation.PushAsync(() => new PuzzleBoardPage(puzzle, day, archive: true));
            return;
        }

        if (await AppNavigation.PushAsync(() => new PuzzleBoardPage(puzzle, today)))
            Navigation.RemovePage(this);
    }

    // ---------------------------------------------------------------
    // Նվերի քարտը
    // ---------------------------------------------------------------

    private async Task ShowRewardAsync(SealTier tier)
    {
        BoardTheme monthTheme = ThemeUnlocks.ForMonth(_sealDay.Month);
        string monthName = DailyStyle.MonthName(_sealDay.Month);

        RewardSubtitle.Text = Loc.Format("Reward_Subtitle", DailyStyle.TierName(tier), monthName);
        RewardApplyButton.IsVisible = false;
        RewardLaterButton.Text = Loc["Common_Ok"];
        RewardName.IsVisible = true;

        switch (tier)
        {
            case SealTier.Bronze:
                RewardTitle.Text = Loc["Reward_ReserveTitle"];
                RewardVisual.Content = Seal(tier, _sealDay.Month, 84);
                RewardName.Text = Loc.Format("Reserve_Title", _progress.Streak.Reserves, DailyStreak.MaxReserves);
                RewardText.Text = Loc["Reward_ReserveText"];
                break;

            case SealTier.Silver:
                RewardTitle.Text = Loc["Reward_ThemeTitle"];
                RewardVisual.Content = ThemeBoard(monthTheme, 132, gold: false);
                RewardName.Text = Loc[monthTheme.NameKey];
                RewardText.Text = Loc["Reward_ThemeText"];
                RewardApplyButton.IsVisible = Theme != monthTheme;
                RewardLaterButton.Text = Loc["Reward_Later"];
                break;

            default:
                RewardTitle.Text = Loc["Reward_GoldTitle"];
                RewardVisual.Content = ThemeBoard(monthTheme, 132, gold: true);
                RewardName.Text = Loc[monthTheme.NameKey];
                RewardText.Text = Loc["Reward_GoldText"];
                RewardApplyButton.IsVisible = Theme != monthTheme;
                RewardLaterButton.Text = RewardApplyButton.IsVisible ? Loc["Reward_Later"] : Loc["Common_Ok"];
                break;
        }

        RewardOverlay.IsVisible = true;
        RewardCard.Scale = 0.85;
        RewardCard.Opacity = 0;
        await Task.WhenAll(
            RewardCard.ScaleToAsync(1, 320, Easing.CubicOut),
            RewardCard.FadeToAsync(1, 220));
    }

    private void OnRewardApplyClicked(object? sender, EventArgs e)
    {
        SettingsService.Instance.BoardTheme = ThemeUnlocks.ForMonth(_sealDay.Month);
        RewardOverlay.IsVisible = false;
        Refresh();
    }

    private void OnRewardLaterClicked(object? sender, EventArgs e) => RewardOverlay.IsVisible = false;

    // Կնիք. կլոր մետաղե շրջանակ և ամսվա խաղաքարը (նույնը, ինչ կնիքների էջում)։
    public static Border Seal(SealTier tier, int month, double size) => new()
    {
        WidthRequest = size,
        HeightRequest = size,
        StrokeShape = new Ellipse(),
        StrokeThickness = Math.Max(2, size / 28),
        Stroke = DailyStyle.SealColor(tier),
        BackgroundColor = DailyStyle.SealBackground(tier),
        Content = new Label
        {
            Text = DailyStyle.SealGlyph(month),
            FontSize = size * 0.5,
            TextColor = DailyStyle.SealColor(tier),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
        },
    };

    // Ոճի նախադիտում. 6×6 տախտակ (ոսկու դեպքում՝ ոսկե շրջանակով)։
    public static Border ThemeBoard(BoardTheme theme, double size, bool gold)
    {
        var grid = new Grid { RowSpacing = 0, ColumnSpacing = 0, WidthRequest = size, HeightRequest = size };
        for (int i = 0; i < 6; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        for (int row = 0; row < 6; row++)
            for (int col = 0; col < 6; col++)
                grid.Add(new BoxView { Color = (row + col) % 2 == 0 ? theme.Light : theme.Dark }, col, row);

        return new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = gold ? 3 : 0,
            Stroke = DailyStyle.Gold,
            Padding = gold ? 3 : 0,
            BackgroundColor = Colors.Transparent,
            Content = new Border { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 8 }, Content = grid },
        };
    }

    private static ContentView Centered(View view) => new()
    {
        Content = view,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center,
    };

    private static Color Blend(Color from, Color to, float amount) => new(
        from.Red + (to.Red - from.Red) * amount,
        from.Green + (to.Green - from.Green) * amount,
        from.Blue + (to.Blue - from.Blue) * amount);

    private async void OnSolveClicked(object? sender, EventArgs e)
    {
        if (_progress.DailyPuzzle(ProgressService.Today) is ChessPuzzle puzzle)
        {
            if (await AppNavigation.PushAsync(() => new PuzzleBoardPage(puzzle, ProgressService.Today)))
                Navigation.RemovePage(this);
        }
    }

    private async void OnSealsClicked(object? sender, EventArgs e) => await AppNavigation.PushAsync(() => new SealsPage());

    private async void OnStatsClicked(object? sender, EventArgs e) => await AppNavigation.PushAsync(() => new StatsPage());
}
