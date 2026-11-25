using ChessUniverse.Library.Progress;
using ChessUniverse.Library.Timed;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Daily;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using ChessUniverse.Mobile.Timed;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Pages;

// Վիճակագրություն մեկ էջում.
//   Լուծված        «!!»
//   Ընթացիկ շարք   Ամենաերկար շարք
//   Օրվա խնդիրներ  Առանց սխալի
//   «Ժամի դեմ» · ռեկորդներ — վեց աշխարհը՝ իրենց պատկերակներով
public partial class StatsPage : ContentPage
{
    private readonly BoardTheme _theme = SettingsService.Instance.BoardTheme;

    public StatsPage()
    {
        InitializeComponent();
        BackButton.Content = AppIcons.Back(_theme.Palette.Text, 24);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ProgressService.Instance.LoadAsync();

        BuildTiles(ProgressService.Instance.Stats());
        BuildTimed();
    }

    private async void OnBackTapped(object? sender, TappedEventArgs e) => await Navigation.PopAsync();

    private void BuildTiles(ProgressStats stats)
    {
        LocalizationService loc = LocalizationService.Instance;
        AppPalette palette = _theme.Palette;
        bool lit = stats.Streak.Current > 0;

        (string Label, string Value, Color Color, View? Icon)[] tiles =
        [
            (loc["Stats_Solved"], stats.Solved.ToString(), palette.Text, null),
            (loc["Stats_Brilliant"], $"{stats.Brilliant} !!", DailyStyle.Gold, null),
            (loc["Stats_StreakNow"], stats.Streak.Current.ToString(), lit ? DailyStyle.Flame : palette.Text,
                AppIcons.Flame(lit ? DailyStyle.Flame : palette.TextMuted, lit ? DailyStyle.FlameCore : null, 20)),
            (loc["Stats_Longest"], DailyStyle.Days(Math.Max(stats.Streak.Longest, stats.Streak.Current)), palette.Text, null),
            (loc["Stats_DailyDays"], stats.DailyDays.ToString(), palette.Text, null),
            (loc["Stats_DailyFlawless"], stats.DailyFlawless.ToString(), palette.Text, null),
        ];

        Tiles.Children.Clear();
        Tiles.RowDefinitions.Clear();

        for (int i = 0; i < tiles.Length; i++)
        {
            var (label, value, color, icon) = tiles[i];

            var valueRow = new HorizontalStackLayout { Spacing = 6 };
            if (icon is not null)
                valueRow.Add(new ContentView { Content = icon, VerticalOptions = LayoutOptions.Center });
            valueRow.Add(new Label { Text = value, FontSize = 24, FontAttributes = FontAttributes.Bold, TextColor = color, VerticalOptions = LayoutOptions.Center });

            var tile = new Border
            {
                BackgroundColor = palette.Surface,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 14 },
                Padding = new Thickness(14, 12),
                Content = new VerticalStackLayout
                {
                    Spacing = 4,
                    Children =
                    {
                        new Label { Text = label, FontSize = 12, TextColor = palette.TextMuted },
                        valueRow,
                    },
                },
            };

            if (i % 2 == 0)
                Tiles.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            Tiles.Add(tile, i % 2, i / 2);
        }
    }

    private void BuildTimed()
    {
        AppPalette palette = _theme.Palette;
        TimedList.Children.Clear();

        for (int i = 0; i < TimedModes.All.Count; i++)
        {
            TimedMode mode = TimedModes.All[i];
            var (tileColor, _) = TimedModeStyle.TileColors(mode);
            int? best = TimedRecordStore.Best(mode);

            var row = new Grid
            {
                ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
                ColumnSpacing = 12,
                Padding = new Thickness(0, 10),
            };

            row.Add(new Border
            {
                WidthRequest = 34,
                HeightRequest = 34,
                BackgroundColor = tileColor,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 9 },
                Content = new ContentView
                {
                    Content = TimedModeStyle.Icon(mode, 18),
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                },
            }, 0, 0);
            row.Add(new Label { Text = TimedModeStyle.Name(mode), FontSize = 15, TextColor = palette.Text, VerticalOptions = LayoutOptions.Center }, 1, 0);
            row.Add(new Label
            {
                Text = best?.ToString() ?? "—",
                FontSize = 18,
                FontAttributes = FontAttributes.Bold,
                TextColor = best is null ? palette.TextMuted : DailyStyle.Gold,
                VerticalOptions = LayoutOptions.Center,
            }, 2, 0);

            if (i > 0)
                TimedList.Add(new BoxView { HeightRequest = 1, Color = palette.Background });

            TimedList.Add(row);
        }
    }
}
