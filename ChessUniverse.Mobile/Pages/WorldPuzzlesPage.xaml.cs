using ChessUniverse.Library;
using ChessUniverse.Library.Lichess;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using ChessUniverse.Mobile.Universe;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Pages;

// «Բոլոր խնդիրները». բացված աշխարհների (1 … ընթացիկ) իրական խնդիրները։
//   [A2] [A3] [A4] …                 ← աշխարհների պիտակներ՝ գլխի գույնով
//   A4 · Back-rank mate
//   Solved 12 / 48
//   [տախտակ]  #1 · Mate in 1      ✓
//   [տախտակ]  #2 · Mate in 1
// Տողին հպելը բացում է խնդիրը (լուծվածը՝ որպես վարժություն)։
public partial class WorldPuzzlesPage : ContentPage
{
    private const double BoardSize = 56;

    private readonly BoardTheme _theme = SettingsService.Instance.BoardTheme;
    private int _world;

    // Ցանկի մեկ տողը. CollectionView-ի ձևանմուշը կապվում է (binding) այս հատկություններին։
    public sealed record PuzzleRow(ChessPuzzle Puzzle, string Title, string Kind, IDrawable Board, bool Solved);

    // world. որ աշխարհով բացել (օր. Ուսուցման «Վարժվիր C4-ում»). եթե չկա կամ դեռ փակ է՝ ընթացիկ աշխարհով։
    public WorldPuzzlesPage(int? world = null)
    {
        InitializeComponent();
        BackButton.Content = AppIcons.Back(_theme.Palette.Text, 24);
        PuzzleList.ItemTemplate = new DataTemplate(CreateRowView);
        int reached = Math.Clamp(ProgressService.Instance.Journey.World, 1, UniverseMap.WorldCount);
        _world = world is { } chosen && chosen >= 1 && chosen <= reached ? chosen : reached;
    }

    public static bool IsOpen(int world) => world >= 1 && world <= ProgressService.Instance.Journey.World;

    // Ամեն անգամ երևալիս թարմացնում ենք (խնդիր լուծելուց հետո ✓-երը փոխվում են)։
    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Ցանկը վերակառուցում ենք միայն եթե առաջընթացը փոխվել է (օր. խնդիր լուծելուց հետո «հետ»).
        // Այլապես «հետ» գալիս ամբողջ ցանկն ու պիտակները նորից էին ստեղծվում, և անցումը կմկմում էր։
        int version = ProgressService.Instance.Events.Count;
        if (version == _shownVersion)
            return;

        _shownVersion = version;
        BuildChips();
        ShowWorld(_world);
    }

    private int _shownVersion = -1;

    private async void OnBackTapped(object? sender, TappedEventArgs e) => await Navigation.PopAsync();

    private void BuildChips()
    {
        WorldChips.Children.Clear();
        int reached = Math.Clamp(ProgressService.Instance.Journey.World, 1, UniverseMap.WorldCount);

        for (int world = 1; world <= reached; world++)
        {
            int target = world;
            int file = UniverseMap.SquareOf(world).Col;

            var chip = new Border
            {
                BackgroundColor = ChapterColors.Background(file),
                StrokeShape = new RoundRectangle { CornerRadius = 14 },
                // Եզրագծի հաստությունը միշտ նույնն է (միայն գույնն է փոխվում), որ ընտրված և չընտրված
                // պիտակները նույն չափն ունենան, և տառերը նույն բարձրության վրա լինեն։
                Stroke = world == _world ? _theme.Palette.Text : Colors.Transparent,
                StrokeThickness = 2,
                Padding = new Thickness(14, 6),
                Content = new Label
                {
                    Text = UniverseMap.SquareOf(world).ToString(),
                    FontSize = 13,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = ChapterColors.Ink(file),
                },
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                ShowWorld(target);
                BuildChips();
            };
            chip.GestureRecognizers.Add(tap);
            WorldChips.Add(chip);
        }
    }

    private void ShowWorld(int world)
    {
        _world = world;
        LocalizationService loc = LocalizationService.Instance;
        PawnJourney journey = ProgressService.Instance.Journey;
        WorldTheme worldTheme = WorldThemes.ForWorld(world);

        List<PuzzleRow> rows =
        [
            .. UniversePuzzles.ForWorld(world).Select(puzzle => new PuzzleRow(
                puzzle,
                $"#{puzzle.LevelNumber}",
                PuzzleTexts.Category(puzzle.Category),
                MiniBoardView.Drawable(puzzle, _theme),
                journey.IsSolved(puzzle.Id))),
        ];

        WorldTitle.Text = $"{UniverseMap.SquareOf(world)} · {worldTheme.Name}";
        WorldInfo.Text = loc.Format("AllPuzzles_Solved", rows.Count(row => row.Solved), rows.Count);
        PuzzleList.ItemsSource = rows;
    }

    private async void OnPuzzleSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not PuzzleRow row)
            return;

        PuzzleList.SelectedItem = null;
        await AppNavigation.PushAsync(() => new PuzzleBoardPage(row.Puzzle));
    }

    // Տողի ձևանմուշը. [փոքր տախտակ] [#n, տեսակ] [✓]
    private View CreateRowView()
    {
        AppPalette palette = _theme.Palette;

        var board = new GraphicsView { WidthRequest = BoardSize, HeightRequest = BoardSize, InputTransparent = true };
        board.SetBinding(GraphicsView.DrawableProperty, nameof(PuzzleRow.Board));

        var title = new Label { FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = palette.Text };
        title.SetBinding(Label.TextProperty, nameof(PuzzleRow.Title));

        var kind = new Label { FontSize = 12, TextColor = palette.TextMuted };
        kind.SetBinding(Label.TextProperty, nameof(PuzzleRow.Kind));

        var check = new ContentView { Content = AppIcons.Check(Color.FromArgb("#5DCAA5"), 22), VerticalOptions = LayoutOptions.Center };
        check.SetBinding(IsVisibleProperty, nameof(PuzzleRow.Solved));

        var row = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = 12,
        };
        row.Add(board, 0, 0);   // անկյունները կլորացնում է հենց տախտակի նկարիչը (MiniBoardView)
        row.Add(new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { title, kind } }, 1, 0);
        row.Add(check, 2, 0);

        return new Border
        {
            BackgroundColor = palette.Surface,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(8),
            Margin = new Thickness(0, 4),
            Content = row,
        };
    }
}
