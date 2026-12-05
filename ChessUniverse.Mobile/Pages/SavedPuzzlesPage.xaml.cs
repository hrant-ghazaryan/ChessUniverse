using ChessUniverse.Library;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Pages;

// Պահված խնդիրների ընդհանուր ցանկը (Տիեզերքի վերևի էջանիշից)։
//   A2
//   [փոքր տախտակ]  Մատ 1 քայլում · #3        ★
//   B5
//   [փոքր տախտակ]  ...
// Տողին հպելը բացում է խնդիրը, իսկ աջի էջանիշին հպելը հանում է այն պահվածներից։
public partial class SavedPuzzlesPage : ContentPage
{
    private const double BoardSize = 60;

    private static readonly Color SavedGold = Color.FromArgb("#FAC775");

    private readonly BoardTheme _theme = SettingsService.Instance.BoardTheme;

    public SavedPuzzlesPage()
    {
        InitializeComponent();
        BackButton.Content = AppIcons.Back(_theme.Palette.Text, 24);
    }

    // Խնդրից վերադառնալիս ցանկը թարմանում է (խնդրի էջում էլ կարելի է հանել պահվածներից)։
    protected override void OnAppearing()
    {
        base.OnAppearing();
        BuildList();
    }

    private async void OnBackTapped(object? sender, TappedEventArgs e) => await Navigation.PopAsync();

    private void BuildList()
    {
        AppPalette palette = _theme.Palette;
        LocalizationService loc = LocalizationService.Instance;

        SavedList.Children.Clear();

        var groups = SavedPuzzlesStore.All
            .Select(pair => (Puzzle: PuzzleCatalog.GetPuzzle(pair.Key), World: pair.Value))
            .Where(item => item.Puzzle is not null)
            .GroupBy(item => item.World)
            .OrderBy(group => group.Key);

        bool any = false;
        foreach (var group in groups)
        {
            any = true;
            SavedList.Add(new Label
            {
                Text = UniverseMap.IsWorld(group.Key) ? UniverseMap.SquareOf(group.Key).ToString() : group.Key.ToString(),
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                TextColor = palette.TextMuted,
                Margin = new Thickness(2, 10, 0, 0),
            });

            // Համարը աշխարհի պահվածների մեջ հերթական է (#1, #2, …), ինչպես աշխարհի վահանակում։
            int number = 1;
            foreach (var (puzzle, _) in group.OrderBy(item => item.Puzzle!.Id))
                SavedList.Add(CreateRow(puzzle!, number++, palette, loc));
        }

        if (!any)
        {
            SavedList.Add(new Label
            {
                Text = loc["Saved_Empty"],
                FontSize = 14,
                TextColor = palette.TextMuted,
                HorizontalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 40, 0, 0),
            });
        }
    }

    // Հպման արձագանք. քարտը մի պահ փոքրանում և վերադառնում է, հետո նոր բացվում է խնդիրը։
    internal static async Task PressAsync(VisualElement view)
    {
        await view.ScaleToAsync(0.96, 80, Easing.CubicOut);
        await view.ScaleToAsync(1, 110, Easing.CubicOut);
    }

    private View CreateRow(ChessPuzzle puzzle, int number, AppPalette palette, LocalizationService loc)
    {
        var bookmark = new ContentView
        {
            Content = AppIcons.Bookmark(SavedGold, 22, filled: true),
            Padding = new Thickness(8),
            VerticalOptions = LayoutOptions.Center,
        };
        var removeTap = new TapGestureRecognizer();
        removeTap.Tapped += (_, _) =>
        {
            SavedPuzzlesStore.Remove(puzzle.Id);
            BuildList();
        };
        bookmark.GestureRecognizers.Add(removeTap);

        var row = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = 12,
        };
        row.Add(MiniBoardView.Create(puzzle, _theme, BoardSize), 0, 0);
        row.Add(new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = loc.Format("Puzzle_TitleFormat", PuzzleTexts.Category(puzzle.Category), number), FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = palette.Text },
                new Label { Text = loc["Saved_TapToSolve"], FontSize = 12, TextColor = palette.TextMuted },
            },
        }, 1, 0);
        row.Add(bookmark, 2, 0);

        var card = new Border
        {
            BackgroundColor = palette.Surface,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(8),
            Content = row,
        };

        var openTap = new TapGestureRecognizer();
        openTap.Tapped += async (_, _) =>
        {
            await PressAsync(card);
            await AppNavigation.PushAsync(() => new PuzzleBoardPage(puzzle, savedQueue: SavedPuzzlesStore.InListOrder()));
        };
        card.GestureRecognizers.Add(openTap);

        return card;
    }
}
