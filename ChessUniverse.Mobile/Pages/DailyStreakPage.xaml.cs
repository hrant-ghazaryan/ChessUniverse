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
//   շաբաթվա օրերը (երկուշաբթի–կիրակի).
//     կրակի գույն ✓ — խաղացած օր (ոսկե եզրով՝ առանց սխալի, այսինքն «նվերով»);
//     սառույց ❄     — բաց թողած օր, որը փրկեց շաբաթվա սառեցումը;
//     եզրագիծ        — այսօր (դեռ չխաղացած); թույլ եզրագիծ — առջևի օրերը; դատարկ — կորած օր։
public partial class DailyStreakPage : ContentPage
{
    private const double DotSize = 32;

    private readonly BoardTheme _theme = SettingsService.Instance.BoardTheme;
    private readonly ProgressService _progress = ProgressService.Instance;
    private IDispatcherTimer? _timer;

    public DailyStreakPage()
    {
        InitializeComponent();
        BackButton.Content = AppIcons.Back(_theme.Palette.Text, 24);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Refresh();

        // Մինչև նոր խնդիրը մնացած ժամանակը թարմացվում է րոպեն մեկ (և կեսգիշերին էջը նորից է կառուցվում)։
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(30);
        _timer.Tick += (_, _) => Refresh();
        _timer.Start();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _timer?.Stop();
        _timer = null;
    }

    private async void OnBackTapped(object? sender, TappedEventArgs e) => await Navigation.PopAsync();

    private void Refresh()
    {
        LocalizationService loc = LocalizationService.Instance;
        AppPalette palette = _theme.Palette;
        DateOnly today = ProgressService.Today;
        DailyStreak streak = _progress.Streak;
        bool lit = streak.Current > 0;

        FlameView.Content = AppIcons.Flame(lit ? DailyStyle.Flame : palette.TextMuted, lit ? DailyStyle.FlameCore : null, 64);
        DaysLabel.Text = DailyStyle.Days(streak.Current);
        BestLabel.Text = loc.Format("Daily_Best", DailyStyle.Days(Math.Max(streak.Longest, streak.Current)));

        BuildWeek(today, streak);
        ShowFreeze(today, streak);

        DailyResult? result = _progress.Daily.ResultOn(today);
        bool solvedToday = result is DailyResult.Solved or DailyResult.Flawless;
        SolveButton.IsVisible = !solvedToday && _progress.DailyPuzzle(today) is not null;
        SolveButton.Text = loc[result is null ? "Daily_SolveToday" : "Daily_Continue"];

        TimeSpan left = DateTime.Today.AddDays(1) - DateTime.Now;
        NextLabel.IsVisible = solvedToday;
        NextLabel.Text = loc.Format("Daily_NextIn", (int)left.TotalHours, left.Minutes);
    }

    private void BuildWeek(DateOnly today, DailyStreak streak)
    {
        AppPalette palette = _theme.Palette;
        DateOnly monday = DailyStreak.WeekStart(today);

        WeekGrid.Children.Clear();

        for (int i = 0; i < 7; i++)
        {
            DateOnly day = monday.AddDays(i);
            DailyResult? result = _progress.Daily.ResultOn(day);
            bool frozen = streak.FrozenDays.Contains(day);

            var dot = new Border
            {
                WidthRequest = DotSize,
                HeightRequest = DotSize,
                StrokeShape = new Ellipse(),
                StrokeThickness = 0,
                HorizontalOptions = LayoutOptions.Center,
            };

            if (result is { } played)
            {
                dot.BackgroundColor = DailyStyle.Flame;
                dot.Content = Centered(AppIcons.Check(DailyStyle.FlameInk, 16));
                if (played == DailyResult.Flawless)
                {
                    dot.Stroke = DailyStyle.Gold;
                    dot.StrokeThickness = 2.5;
                }
            }
            else if (frozen)
            {
                dot.BackgroundColor = DailyStyle.IceBackground;
                dot.Content = Centered(AppIcons.Snowflake(DailyStyle.Ice, 17));
            }
            else if (day == today)
            {
                dot.Stroke = DailyStyle.Flame;
                dot.StrokeThickness = 1.5;
            }
            else if (day > today)
            {
                dot.Stroke = palette.TextMuted.WithAlpha(0.5f);
                dot.StrokeThickness = 1;
            }
            else
            {
                dot.BackgroundColor = palette.Background;   // կորած օր
            }

            var letter = new Label
            {
                Text = DailyStyle.DayLetter(day),
                FontSize = 12,
                FontAttributes = day == today ? FontAttributes.Bold : FontAttributes.None,
                TextColor = day == today ? palette.Text : palette.TextMuted,
                HorizontalTextAlignment = TextAlignment.Center,
            };

            WeekGrid.Add(new VerticalStackLayout { Spacing = 6, Children = { dot, letter } }, i, 0);
        }
    }

    // Սառեցում. եթե այս շաբաթ արդեն օգտագործվել է՝ որ օրն է փրկվել, այլապես՝ որ այն պատրաստ է։
    private void ShowFreeze(DateOnly today, DailyStreak streak)
    {
        LocalizationService loc = LocalizationService.Instance;
        DateOnly monday = DailyStreak.WeekStart(today);
        DateOnly? savedDay = streak.FrozenDays.Where(day => day >= monday).Order().Cast<DateOnly?>().FirstOrDefault();

        FreezeIcon.Content = AppIcons.Snowflake(streak.FreezeAvailable ? DailyStyle.Ice : _theme.Palette.TextMuted, 26);

        if (savedDay is { } day)
        {
            FreezeTitle.Text = loc["Daily_FreezeUsed"];
            FreezeText.Text = loc.Format("Daily_FreezeUsedText", DailyStyle.DayName(day));
        }
        else if (streak.FreezeAvailable)
        {
            FreezeTitle.Text = loc["Daily_FreezeReady"];
            FreezeText.Text = loc["Daily_FreezeReadyText"];
        }
        else
        {
            // շաբաթվա սառեցումը ծախսվել է, բայց փրկված օրը այս շաբաթում չէ (չպետք է լինի, ապահովության համար)
            FreezeTitle.Text = loc["Daily_FreezeUsed"];
            FreezeText.Text = loc["Daily_FreezeNextMonday"];
        }
    }

    private static ContentView Centered(View view) => new()
    {
        Content = view,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center,
    };

    private async void OnSolveClicked(object? sender, EventArgs e)
    {
        if (_progress.DailyPuzzle(ProgressService.Today) is ChessPuzzle puzzle)
        {
            await Navigation.PushAsync(new PuzzleBoardPage(puzzle, ProgressService.Today));
            Navigation.RemovePage(this);
        }
    }

    private async void OnStatsClicked(object? sender, EventArgs e) => await Navigation.PushAsync(new StatsPage());
}
