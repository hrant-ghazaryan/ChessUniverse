using ChessUniverse.Library.Daily;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Daily;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Pages;

// Կնիքների էջը. տարվա 12 ամիսը։
//   ստացված կնիք   — մետաղի գույնով (պղինձ, արծաթ, ոսկի) և ամսվա խաղաքարով;
//   ընթացիկ ամիսը  — կրակի գույնի կետագծով (դեռ ավարտված չէ);
//   առանց կնիքի    — թույլ կետագծով։
public partial class SealsPage : ContentPage
{
    private const double SealSize = 58;

    private readonly ProgressService _progress = ProgressService.Instance;
    private int _year = ProgressService.Today.Year;
    private int _selectedMonth = ProgressService.Today.Month;

    private static LocalizationService Loc => LocalizationService.Instance;

    private static AppPalette Palette => SettingsService.Instance.BoardTheme.Palette;

    public SealsPage()
    {
        InitializeComponent();
        BackButton.Content = AppIcons.Back(Palette.Text, 24);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Refresh();
    }

    private async void OnBackTapped(object? sender, TappedEventArgs e) => await Navigation.PopAsync();

    private int FirstYear => _progress.Daily.Days.Keys.Select(day => day.Year).DefaultIfEmpty(ProgressService.Today.Year).Min();

    private void OnPrevYearTapped(object? sender, TappedEventArgs e)
    {
        if (_year <= FirstYear)
            return;

        _year--;
        _selectedMonth = 12;
        Refresh();
    }

    private void OnNextYearTapped(object? sender, TappedEventArgs e)
    {
        if (_year >= ProgressService.Today.Year)
            return;

        _year++;
        _selectedMonth = _year == ProgressService.Today.Year ? ProgressService.Today.Month : 1;
        Refresh();
    }

    private void Refresh()
    {
        AppPalette palette = Palette;
        DateOnly today = ProgressService.Today;

        YearLabel.Text = _year.ToString();
        PrevYearButton.Content = Centered(AppIcons.ChevronLeft(_year > FirstYear ? palette.Text : palette.TextMuted.WithAlpha(0.3f), 20));
        NextYearButton.Content = Centered(AppIcons.ChevronRight(_year < today.Year ? palette.Text : palette.TextMuted.WithAlpha(0.3f), 20));

        int earned = Enumerable.Range(1, 12).Count(month => _progress.Daily.Seal(_year, month).Tier > SealTier.None);
        YearCount.Text = Loc.Format("Seals_YearCount", earned);

        SealGrid.Children.Clear();
        SealGrid.RowDefinitions.Clear();
        for (int row = 0; row < 4; row++)
            SealGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        for (int month = 1; month <= 12; month++)
        {
            int m = month;
            View cell = SealCell(m, today, palette);
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                _selectedMonth = m;
                Refresh();
            };
            cell.GestureRecognizers.Add(tap);
            SealGrid.Add(cell, (month - 1) % 3, (month - 1) / 3);
        }

        ShowDetail(today);
    }

    private View SealCell(int month, DateOnly today, AppPalette palette)
    {
        MonthSeal seal = _progress.Daily.Seal(_year, month);
        bool current = _year == today.Year && month == today.Month;
        bool selected = month == _selectedMonth;

        View medal = seal.Tier > SealTier.None
            ? DailyStreakPage.Seal(seal.Tier, month, SealSize)
            : new Border
            {
                WidthRequest = SealSize,
                HeightRequest = SealSize,
                StrokeShape = new Ellipse(),
                StrokeThickness = 1.5,
                Stroke = current ? DailyStyle.Flame : palette.TextMuted.WithAlpha(0.4f),
                StrokeDashArray = [4, 3],
                BackgroundColor = Colors.Transparent,
                Content = new Label
                {
                    Text = DailyStyle.SealGlyph(month),
                    FontSize = SealSize * 0.45,
                    TextColor = current ? DailyStyle.Flame : palette.TextMuted.WithAlpha(0.35f),
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                },
            };

        return new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                new Border
                {
                    Padding = 3,
                    StrokeShape = new Ellipse(),
                    // Եզրի հաստությունը միշտ նույնն է (ընտրված չէ → թափանցիկ), որ ընտրելիս չափը չփոխվի։
                    StrokeThickness = 2,
                    Stroke = selected ? palette.Accent : Colors.Transparent,
                    HorizontalOptions = LayoutOptions.Center,
                    Content = medal,
                },
                new Label
                {
                    Text = DailyStyle.MonthShort(month),
                    FontSize = 12,
                    FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None,
                    TextColor = selected ? palette.Text : palette.TextMuted,
                    HorizontalTextAlignment = TextAlignment.Center,
                },
            },
        };
    }

    // Ընտրված ամսվա քարտը. արդյունքը և ինչ է այն տվել (կամ ինչ կտա)։
    private void ShowDetail(DateOnly today)
    {
        MonthSeal seal = _progress.Daily.Seal(_year, _selectedMonth);
        BoardTheme theme = ThemeUnlocks.ForMonth(_selectedMonth);
        string themeName = Loc[theme.NameKey];
        bool future = new DateOnly(_year, _selectedMonth, 1) > today;

        DetailSeal.Content = seal.Tier > SealTier.None
            ? DailyStreakPage.Seal(seal.Tier, _selectedMonth, 46)
            : DailyStreakPage.ThemeBoard(theme, 46, gold: false);

        DetailTitle.Text = seal.Tier > SealTier.None
            ? $"{DailyStyle.MonthName(_selectedMonth)} · {DailyStyle.TierName(seal.Tier)}"
            : DailyStyle.MonthName(_selectedMonth);

        DetailText.Text = future
            ? Loc.Format("Seals_Future", themeName)
            : seal.Tier switch
            {
                SealTier.Gold => Loc.Format("Seals_DetailGold", seal.SolvedDays, themeName),
                SealTier.Silver => Loc.Format("Seals_DetailSilver", seal.SolvedDays, themeName),
                SealTier.Bronze => Loc.Format("Seals_DetailBronze", seal.SolvedDays),
                _ => Loc.Format("Seals_DetailNone", seal.SolvedDays, themeName),
            };
    }

    private static ContentView Centered(View view) => new()
    {
        Content = view,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center,
    };
}
