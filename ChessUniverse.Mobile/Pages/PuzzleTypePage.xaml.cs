using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Lichess;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using ChessUniverse.Mobile.Universe;
using ChessUniverse.Mobile.Views;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Pages;

// Մեկ տեսակի խնդիրները՝ ցանկով (տարբերակ C).
//   [փոքր տախտակ]  №13                     !!
//                  ● Սպիտակները քայլում են  1 փորձ
//                  ▬▬▬▭▭  (դժվարությունը աշխարհում)
// Հաջորդ չլուծված խնդիրը ոսկե եզրով է, իսկ էջը բացվելիս ցանկը ոլորվում է դեպի այն։
// Զինվորի դեռ չհասած աշխարհների խնդիրները մգացած են՝ կողպեքով։
public partial class PuzzleTypePage : ContentPage
{
    private const double BoardSize = 66;
    private const int DifficultySteps = 5;

    private static readonly Color Gold = Color.FromArgb("#FAC775");
    private static readonly Color Flame = Color.FromArgb("#F0A050");

    private readonly PuzzleType _type;
    private readonly BoardTheme _theme = SettingsService.Instance.BoardTheme;
    private bool _scrolled;

    // Աշխարհի խումբը (խմբի վերնագրի տեքստերով)։ CollectionView-ի IsGrouped-ը պահանջում է, որ
    // խումբը ինքը լինի տողերի ցուցակ։
    public sealed class WorldGroup(string title, string info, IEnumerable<PuzzleRow> rows) : List<PuzzleRow>(rows)
    {
        public string Title { get; } = title;

        public string Info { get; } = info;
    }

    // Ցանկի մեկ տողը. ձևանմուշը կապվում է այս հատկություններին։
    public sealed record PuzzleRow(
        ChessPuzzle Puzzle,
        int World,
        string Number,
        string Turn,
        Color TurnColor,
        IDrawable Board,
        IDrawable Difficulty,
        string Badge,
        Color BadgeColor,
        Color Frame,
        double Opacity);

    public PuzzleTypePage(PuzzleType type)
    {
        InitializeComponent();
        _type = type;

        BackButton.Content = AppIcons.Back(_theme.Palette.Text, 24);
        TitleLabel.Text = PuzzleTypesView.TypeName(type);
        PuzzleList.ItemTemplate = new DataTemplate(CreateRowView);
        PuzzleList.GroupHeaderTemplate = new DataTemplate(CreateGroupHeader);
    }

    // Ամեն անգամ երևալիս թարմացնում ենք (խնդիր լուծելուց հետո նշանները փոխվում են)։
    protected override void OnAppearing()
    {
        base.OnAppearing();

        List<WorldGroup> groups = BuildGroups(out PuzzleRow? next, out int done, out int total);
        CountLabel.Text = $"{done} / {total}";
        PuzzleList.ItemsSource = groups;

        // Առաջին անգամ ոլորում ենք դեպի հաջորդ խնդիրը (երկար տեսակներում այն կարող է լինել ներքևում)։
        if (!_scrolled && next is not null)
        {
            _scrolled = true;
            WorldGroup group = groups.First(g => g.Contains(next));

            // Մի փոքր սպասում ենք, որ ցանկը նախ դասավորվի (Android-ում անմիջապես ScrollTo-ն անտեսվում է)։
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(200),
                () => PuzzleList.ScrollTo(next, group, ScrollToPosition.Center, animate: false));
        }
    }

    private async void OnBackTapped(object? sender, TappedEventArgs e) => await Navigation.PopAsync();

    private List<WorldGroup> BuildGroups(out PuzzleRow? next, out int done, out int total)
    {
        LocalizationService loc = LocalizationService.Instance;
        PawnJourney journey = ProgressService.Instance.Journey;
        PuzzleResults results = PuzzleResults.Replay(ProgressService.Instance.Events);

        next = null;
        done = 0;
        total = 0;
        var groups = new List<WorldGroup>();

        foreach (int world in _type.Worlds)
        {
            bool locked = world > journey.World;
            IReadOnlyList<ChessPuzzle> puzzles = UniversePuzzles.ForWorld(world);
            var rows = new List<PuzzleRow>(puzzles.Count);
            int solvedInWorld = 0;

            foreach (ChessPuzzle puzzle in puzzles)
            {
                bool isDone = journey.IsSolved(puzzle.Id) || results.IsDone(puzzle.Id);
                bool isNext = !locked && !isDone && next is null;

                if (isDone)
                    solvedInWorld++;

                var (badge, badgeColor) = Badge(puzzle, results, isNext, locked, loc);
                var row = new PuzzleRow(
                    puzzle,
                    world,
                    $"№{puzzle.LevelNumber}",
                    loc[puzzle.ActiveTurn == PieceColor.White ? "Puzzle_WhiteToMove" : "Puzzle_BlackToMove"],
                    puzzle.ActiveTurn == PieceColor.White ? Colors.White : Color.FromArgb("#14122B"),
                    MiniBoardView.Drawable(puzzle, _theme),
                    new DifficultyDrawable(Difficulty(puzzle.LevelNumber, puzzles.Count), _theme.Palette),
                    badge,
                    badgeColor,
                    isNext ? Gold : Colors.Transparent,
                    locked ? 0.45 : 1);

                if (isNext)
                    next = row;

                rows.Add(row);
            }

            done += solvedInWorld;
            total += puzzles.Count;

            string title = $"{UniverseMap.SquareOf(world)} · {WorldThemes.ForWorld(world).Name}";
            string info = locked
                ? loc.Format("Types_LockedShort", UniverseMap.SquareOf(world))
                : loc.Format("AllPuzzles_Solved", solvedInWorld, puzzles.Count);
            groups.Add(new WorldGroup(title, info, rows));
        }

        return groups;
    }

    // Աջ կողմի նշանը. «!!» առանց սխալի, «!» սխալներով, «✓» օգնությամբ կամ բաց թողած,
    // «Հաջորդը» հաջորդ խնդրի վրա, դատարկ՝ չլուծածների վրա։
    private static (string Text, Color Color) Badge(ChessPuzzle puzzle, PuzzleResults results, bool isNext, bool locked, LocalizationService loc)
    {
        if (isNext)
            return (loc["Types_Next"], Gold);

        if (locked)
            return (string.Empty, Colors.Transparent);

        return results.BestGradeOf(puzzle.Id) switch
        {
            SolveGrade.Brilliant => ("!!", Gold),
            SolveGrade.Good => ("!", Flame),
            SolveGrade.Assisted => ("✓", SettingsService.Instance.BoardTheme.Palette.TextMuted),
            _ when results.IsSkipped(puzzle.Id) => ("✓", SettingsService.Instance.BoardTheme.Palette.TextMuted),
            _ => (string.Empty, Colors.Transparent),
        };
    }

    // Դժվարությունը աշխարհի ներսում (խնդիրները դասավորված են հեշտից դժվար). 1…5 գիծ։
    private static int Difficulty(int level, int count) =>
        Math.Clamp((int)Math.Ceiling(level * (double)DifficultySteps / Math.Max(count, 1)), 1, DifficultySteps);

    private async void OnPuzzleSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not PuzzleRow row)
            return;

        PuzzleList.SelectedItem = null;
        LocalizationService loc = LocalizationService.Instance;

        if (row.World > ProgressService.Instance.Journey.World)
        {
            await DisplayAlertAsync(TitleLabel.Text,
                loc.Format("Types_LockedText", UniverseMap.SquareOf(row.World)), loc["Common_Ok"]);
            return;
        }

        await Navigation.PushAsync(new PuzzleBoardPage(row.Puzzle));
    }

    // ---------------------------------------------------------------
    // Ձևանմուշներ
    // ---------------------------------------------------------------

    private View CreateGroupHeader()
    {
        AppPalette palette = _theme.Palette;

        var title = new Label { FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = palette.Text };
        title.SetBinding(Label.TextProperty, nameof(WorldGroup.Title));

        var info = new Label { FontSize = 12, TextColor = palette.TextMuted };
        info.SetBinding(Label.TextProperty, nameof(WorldGroup.Info));

        return new VerticalStackLayout { Padding = new Thickness(2, 14, 2, 6), Children = { title, info } };
    }

    private View CreateRowView()
    {
        AppPalette palette = _theme.Palette;

        var board = new GraphicsView { WidthRequest = BoardSize, HeightRequest = BoardSize, InputTransparent = true };
        board.SetBinding(GraphicsView.DrawableProperty, nameof(PuzzleRow.Board));

        var number = new Label { FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = palette.Text };
        number.SetBinding(Label.TextProperty, nameof(PuzzleRow.Number));

        var dot = new Border
        {
            WidthRequest = 10,
            HeightRequest = 10,
            StrokeShape = new Ellipse(),
            StrokeThickness = 1,
            Stroke = palette.TextMuted,
            VerticalOptions = LayoutOptions.Center,
        };
        dot.SetBinding(BackgroundColorProperty, nameof(PuzzleRow.TurnColor));

        var turn = new Label { FontSize = 12, TextColor = palette.TextMuted, VerticalOptions = LayoutOptions.Center };
        turn.SetBinding(Label.TextProperty, nameof(PuzzleRow.Turn));

        var difficulty = new GraphicsView { WidthRequest = 72, HeightRequest = 5, HorizontalOptions = LayoutOptions.Start, InputTransparent = true };
        difficulty.SetBinding(GraphicsView.DrawableProperty, nameof(PuzzleRow.Difficulty));

        var badge = new Label { FontSize = 14, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center };
        badge.SetBinding(Label.TextProperty, nameof(PuzzleRow.Badge));
        badge.SetBinding(Label.TextColorProperty, nameof(PuzzleRow.BadgeColor));

        var info = new VerticalStackLayout
        {
            Spacing = 4,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                number,
                new HorizontalStackLayout { Spacing = 6, Children = { dot, turn } },
                difficulty,
            },
        };

        var row = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = 12,
        };
        row.Add(new Border { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 5 }, Content = board }, 0, 0);
        row.Add(info, 1, 0);
        row.Add(badge, 2, 0);

        var card = new Border
        {
            BackgroundColor = palette.Surface,
            StrokeThickness = 1.5,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(8),
            Margin = new Thickness(0, 4),
            Content = row,
        };
        card.SetBinding(Border.StrokeProperty, nameof(PuzzleRow.Frame));
        card.SetBinding(OpacityProperty, nameof(PuzzleRow.Opacity));

        return card;
    }

    // 5 կարճ գիծ. լցվածները կրակի գույնով, մնացածը՝ թույլ։
    private sealed class DifficultyDrawable(int value, AppPalette palette) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            const float gap = 3;
            float width = (rect.Width - gap * (DifficultySteps - 1)) / DifficultySteps;

            for (int i = 0; i < DifficultySteps; i++)
            {
                canvas.FillColor = i < value ? Flame : palette.TextMuted.WithAlpha(0.25f);
                canvas.FillRoundedRectangle(rect.X + i * (width + gap), rect.Y, width, rect.Height, rect.Height / 2);
            }
        }
    }
}
