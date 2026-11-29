using ChessUniverse.Library.Timed;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Settings;
using ChessUniverse.Mobile.Timed;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Pages;

// «Ժամի դեմ» աշխարհների ցանկը։ Ամեն քարտ.
//   [պատկերակ]  Անուն                         Best
//               ժամանակ   կյանքեր   աստիճան      7
// Ժամանակը, կյանքերը և աստիճանը ֆիքսված լայնության սյունակներում են, որ բոլոր քարտերում
// իրար տակ լինեն։ Քարտին հպելը բացում է այդ աշխարհի փորձը (TimedRunPage)։
public partial class TimedWorldsPage : ContentPage
{
    private static readonly Color BestGold = Color.FromArgb("#FAC775");
    private static readonly Color StepGold = Color.FromArgb("#C9A961");

    private readonly BoardTheme _theme = SettingsService.Instance.BoardTheme;

    public TimedWorldsPage()
    {
        InitializeComponent();
        BackButton.Content = AppIcons.Back(_theme.Palette.Text, 24);
    }

    // Ամեն անգամ, երբ էջը երևում է (նաև փորձից վերադառնալիս), ռեկորդները թարմացվում են։
    protected override void OnAppearing()
    {
        base.OnAppearing();
        BuildWorlds();
    }

    private async void OnBackTapped(object? sender, TappedEventArgs e) => await Navigation.PopAsync();

    private void BuildWorlds()
    {
        WorldList.Children.Clear();

        foreach (TimedMode mode in TimedModes.All)
            WorldList.Add(CreateCard(mode));
    }

    private View CreateCard(TimedMode mode)
    {
        AppPalette palette = _theme.Palette;
        LocalizationService loc = LocalizationService.Instance;
        var (tileColor, _) = TimedModeStyle.TileColors(mode);

        var tile = new Border
        {
            WidthRequest = 48,
            HeightRequest = 48,
            BackgroundColor = tileColor,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = new ContentView
            {
                Content = TimedModeStyle.Icon(mode, 24),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
            },
        };

        // Կանոնների տողը՝ երեք ֆիքսված սյունակ
        var rules = new Grid
        {
            ColumnDefinitions = [new(new GridLength(50)), new(new GridLength(44)), new(new GridLength(20))],
            HeightRequest = 18,
        };
        rules.Add(Small(TimedModeStyle.TimeText(mode), palette), 0, 0);
        rules.Add(Lives(mode, palette), 1, 0);
        if (mode.Escalating)
            rules.Add(new ContentView { Content = AppIcons.Step(StepGold, 15), VerticalOptions = LayoutOptions.Center }, 2, 0);

        var middle = new VerticalStackLayout
        {
            Spacing = 4,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = TimedModeStyle.Name(mode), FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = palette.Text },
                rules,
            },
        };

        int? best = TimedRecordStore.Best(mode);
        var bestBox = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = loc["Timed_Best"], FontSize = 11, TextColor = palette.TextMuted, HorizontalTextAlignment = TextAlignment.End },
                new Label
                {
                    Text = best?.ToString() ?? "—",
                    FontSize = 21,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = best is null ? palette.TextMuted : BestGold,
                    HorizontalTextAlignment = TextAlignment.End,
                },
            },
        };

        var row = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = 14,
        };
        row.Add(tile, 0, 0);
        row.Add(middle, 1, 0);
        row.Add(bestBox, 2, 0);

        var card = new Border
        {
            BackgroundColor = palette.Surface,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Padding = new Thickness(12),
            Content = row,
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            await card.ScaleToAsync(0.97, 70);
            await card.ScaleToAsync(1, 90);
            await AppNavigation.PushAsync(() => new TimedRunPage(mode));
        };
        card.GestureRecognizers.Add(tap);

        return card;
    }

    // «∞» (անսահմանափակ սխալ) կամ «2 ♥» (թիվ + մարդու սիրտ)
    private static View Lives(TimedMode mode, AppPalette palette)
    {
        if (mode.MaxMistakes is not int lives)
            return new Label { Text = "∞", FontSize = 17, TextColor = palette.TextMuted, VerticalOptions = LayoutOptions.Center };

        return new HorizontalStackLayout
        {
            Spacing = 3,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                Small(lives.ToString(), palette),
                new ContentView { Content = AppIcons.AnatomicalHeart(16), VerticalOptions = LayoutOptions.Center },
            },
        };
    }

    private static Label Small(string text, AppPalette palette) => new()
    {
        Text = text,
        FontSize = 13,
        TextColor = palette.TextMuted,
        VerticalOptions = LayoutOptions.Center,
    };
}
