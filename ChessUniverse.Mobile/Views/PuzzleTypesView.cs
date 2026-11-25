using ChessUniverse.Library.Lichess;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Pages;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using ChessUniverse.Mobile.Universe;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Views;

// «Տեսակներ» (Տիեզերք ներդիրում, քարտեզի կողքին)։ Նույն խնդիրները, բայց դասավորված ըստ տեսակի.
//
//   Մատ ըստ քայլերի   [1] [2] [3] [4+]          ← չորս սալիկ, ամեն մեկը՝ ամբողջ գլուխ
//   Մատի ձևեր
//     [A] Առաջին մատեր · 600–840 · 5 թեմա   ⌄  ← խումբ = Տիեզերքի գլուխ, բացվող-փակվող
//         [դիագրամ] Թագուհով մատ      12/48
//   Տակտիկա · Վերջնախաղ                       ← նույն ձևով
//
// Թեման բացվում է, երբ զինվորը հասել է նրա աշխարհին (նույն կանոնը, ինչ «Բոլոր խնդիրները»-ում)։
// Ամեն ինչ կառուցվում է կոդում, որովհետև ցանկը կախված է առաջընթացից։
public sealed class PuzzleTypesView : ContentView
{
    private const double MotifSize = 40;

    private static readonly Color DoneColor = Color.FromArgb("#5DCAA5");

    // Բացված խմբերը («բաժին:գլուխ»). մնում են բաց, մինչև ծրագիրը փակվի։
    private readonly HashSet<string> _expanded = [];
    private bool _expandedDefault;

    private static LocalizationService Loc => LocalizationService.Instance;

    public void Refresh()
    {
        BoardTheme theme = SettingsService.Instance.BoardTheme;
        PawnJourney journey = ProgressService.Instance.Journey;

        // Առաջին անգամ բացում ենք զինվորի ընթացիկ գլխի խումբը։
        if (!_expandedDefault)
        {
            _expandedDefault = true;
            char chapter = UniversePlan.ForWorld(Math.Clamp(journey.World, 1, UniverseMap.WorldCount)).Chapter;
            foreach (var (section, groups) in PuzzleTypes.Sections)
                foreach (PuzzleTypeGroup group in groups.Where(group => group.Chapter == chapter))
                    _expanded.Add(GroupId(section, group));
        }

        var root = new VerticalStackLayout { Spacing = 10 };

        root.Add(SectionTitle("Types_MatesByMoves", theme.Palette));
        root.Add(MateTiles(theme, journey));

        foreach (var (section, groups) in PuzzleTypes.Sections)
        {
            root.Add(SectionTitle(SectionKey(section), theme.Palette));
            foreach (PuzzleTypeGroup group in groups)
                root.Add(GroupCard(section, group, theme, journey));
        }

        Content = root;
    }

    // ---------------------------------------------------------------
    // Մատ ըստ քայլերի
    // ---------------------------------------------------------------

    private View MateTiles(BoardTheme theme, PawnJourney journey)
    {
        AppPalette palette = theme.Palette;
        var grid = new Grid { ColumnSpacing = 8 };
        string[] numbers = ["1", "2", "3", "4+"];

        for (int i = 0; i < PuzzleTypes.MatesByMoves.Count; i++)
        {
            PuzzleType type = PuzzleTypes.MatesByMoves[i];
            var (done, total) = Count(type, journey);
            bool locked = IsLocked(type, journey);

            var tile = new Border
            {
                BackgroundColor = palette.Surface,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Padding = new Thickness(6, 10, 6, 10),
                Opacity = locked ? 0.5 : 1,
                Content = new VerticalStackLayout
                {
                    Spacing = 2,
                    Children =
                    {
                        new Label { Text = numbers[i], FontSize = 24, FontAttributes = FontAttributes.Bold, TextColor = palette.Text, HorizontalTextAlignment = TextAlignment.Center },
                        new Label { Text = locked ? Loc.Format("Types_Puzzles", total) : $"{done}/{total}", FontSize = 11, TextColor = palette.TextMuted, HorizontalTextAlignment = TextAlignment.Center },
                        Bar((double)done / total, palette, done == total ? DoneColor : palette.Accent, new Thickness(4, 6, 4, 0)),
                    },
                },
            };

            AddTap(tile, () => OpenAsync(type, journey));
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            grid.Add(tile, i, 0);
        }

        return grid;
    }

    // ---------------------------------------------------------------
    // Խմբեր (գլուխներ)
    // ---------------------------------------------------------------

    private View GroupCard(PuzzleTypeSection section, PuzzleTypeGroup group, BoardTheme theme, PawnJourney journey)
    {
        AppPalette palette = theme.Palette;
        string id = GroupId(section, group);
        bool open = _expanded.Contains(id);
        int file = group.Chapter - 'A';

        int done = 0, total = 0;
        foreach (PuzzleType type in group.Types)
        {
            var (typeDone, typeTotal) = Count(type, journey);
            done += typeDone;
            total += typeTotal;
        }

        var header = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)],
            ColumnSpacing = 10,
        };
        header.Add(new Border
        {
            WidthRequest = 32,
            HeightRequest = 32,
            BackgroundColor = ChapterColors.Background(file),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 9 },
            VerticalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = group.Chapter.ToString(),
                FontSize = 15,
                FontAttributes = FontAttributes.Bold,
                TextColor = ChapterColors.Ink(file),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
            },
        }, 0, 0);
        header.Add(new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = Loc[$"Chapter_{group.Chapter}"], FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = palette.Text },
                new Label { Text = Loc.Format("Types_GroupInfo", group.RatingFrom, group.RatingTo, group.Types.Count), FontSize = 11, TextColor = palette.TextMuted },
            },
        }, 1, 0);
        header.Add(new Label { Text = $"{done}/{total}", FontSize = 12, TextColor = palette.TextMuted, VerticalOptions = LayoutOptions.Center }, 2, 0);
        header.Add(new ContentView
        {
            Content = open ? AppIcons.ChevronUp(palette.TextMuted, 18) : AppIcons.ChevronDown(palette.TextMuted, 18),
            VerticalOptions = LayoutOptions.Center,
        }, 3, 0);

        var body = new VerticalStackLayout { Spacing = 10 };
        body.Add(header);

        if (open)
        {
            var rows = new VerticalStackLayout { Spacing = 10, Margin = new Thickness(0, 4, 0, 0) };
            foreach (PuzzleType type in group.Types)
                rows.Add(TypeRow(type, theme, journey));
            body.Add(rows);
        }

        var card = new Border
        {
            BackgroundColor = palette.Surface,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Padding = new Thickness(12),
            Content = body,
        };

        // Վերնագրին հպելը բացում/փակում է խումբը (միայն այս քարտը կառուցվում է նորից)։
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            if (!_expanded.Remove(id))
                _expanded.Add(id);

            if (card.Parent is Layout parent)
            {
                int index = parent.IndexOf(card);
                parent.RemoveAt(index);
                parent.Insert(index, GroupCard(section, group, SettingsService.Instance.BoardTheme, ProgressService.Instance.Journey));
            }
        };
        header.GestureRecognizers.Add(tap);

        return card;
    }

    // [դիագրամ] Պատառաքաղ          31/48
    //           ━━━━━━━━━━━──────
    private View TypeRow(PuzzleType type, BoardTheme theme, PawnJourney journey)
    {
        AppPalette palette = theme.Palette;
        var (done, total) = Count(type, journey);
        bool locked = IsLocked(type, journey);
        bool complete = done == total;

        View right = locked
            ? new HorizontalStackLayout
            {
                Spacing = 3,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    AppIcons.Lock(palette.TextMuted, 12),
                    new Label { Text = UniverseMap.SquareOf(type.Worlds[0]).ToString(), FontSize = 11, TextColor = palette.TextMuted },
                },
            }
            : new Label
            {
                Text = complete ? $"✓ {total}" : $"{done}/{total}",
                FontSize = 12,
                TextColor = complete ? DoneColor : palette.TextMuted,
                VerticalOptions = LayoutOptions.Center,
            };

        var row = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = 10,
            Opacity = locked ? 0.5 : 1,
        };
        row.Add(MotifView.Create(type.Key, theme, MotifSize), 0, 0);
        row.Add(new VerticalStackLayout
        {
            Spacing = 5,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = TypeName(type), FontSize = 14, TextColor = palette.Text, LineBreakMode = LineBreakMode.TailTruncation },
                Bar((double)done / total, palette, complete ? DoneColor : palette.Accent),
            },
        }, 1, 0);
        row.Add(right, 2, 0);

        AddTap(row, () => OpenAsync(type, journey));
        return row;
    }

    // ---------------------------------------------------------------
    // Օգնականներ
    // ---------------------------------------------------------------

    public static string TypeName(PuzzleType type) =>
        type.Key.StartsWith("Mate", StringComparison.Ordinal) ? Loc[$"Types_{type.Key}"] : Loc[$"World_{type.Key}"];

    // Ամբողջ տեսակը փակ է, եթե զինվորը դեռ չի հասել նրա առաջին աշխարհին։
    public static bool IsLocked(PuzzleType type, PawnJourney journey) => type.Worlds.Min() > journey.World;

    private static (int Done, int Total) Count(PuzzleType type, PawnJourney journey)
    {
        int done = 0, total = 0;
        foreach (int world in type.Worlds)
        {
            IReadOnlyList<Library.ChessPuzzle> puzzles = UniversePuzzles.ForWorld(world);
            total += puzzles.Count;
            done += puzzles.Count(puzzle => journey.IsSolved(puzzle.Id));
        }

        return (done, Math.Max(total, 1));
    }

    private static async Task OpenAsync(PuzzleType type, PawnJourney journey)
    {
        if (IsLocked(type, journey))
        {
            await Shell.Current.DisplayAlertAsync(TypeName(type),
                Loc.Format("Types_LockedText", UniverseMap.SquareOf(type.Worlds.Min())), Loc["Common_Ok"]);
            return;
        }

        await Shell.Current.Navigation.PushAsync(new PuzzleTypePage(type));
    }

    private static void AddTap(View view, Func<Task> action)
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await action();
        view.GestureRecognizers.Add(tap);
    }

    private static string GroupId(PuzzleTypeSection section, PuzzleTypeGroup group) => $"{section}:{group.Chapter}";

    private static string SectionKey(PuzzleTypeSection section) => section switch
    {
        PuzzleTypeSection.MatePatterns => "Types_MatePatterns",
        PuzzleTypeSection.Tactics => "Types_Tactics",
        _ => "Types_Endgame",
    };

    private static Label SectionTitle(string key, AppPalette palette) => new()
    {
        Text = Loc[key],
        FontSize = 14,
        TextColor = palette.TextMuted,
        Margin = new Thickness(2, 8, 0, 0),
    };

    // Բարակ առաջընթացի գիծ (երկու սյունակ՝ «արված» և «մնացած», աստղային կշիռներով)։
    private static View Bar(double value, AppPalette palette, Color fill, Thickness? margin = null)
    {
        value = Math.Clamp(value, 0, 1);
        var bar = new Grid
        {
            HeightRequest = 4,
            ColumnSpacing = 0,
            ColumnDefinitions =
            [
                new ColumnDefinition(new GridLength(Math.Max(value, 0.001), GridUnitType.Star)),
                new ColumnDefinition(new GridLength(Math.Max(1 - value, 0.001), GridUnitType.Star)),
            ],
        };
        bar.Add(new BoxView { Color = value > 0 ? fill : Colors.Transparent }, 0, 0);

        return new Border
        {
            BackgroundColor = palette.TextMuted.WithAlpha(0.2f),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 2 },
            Margin = margin ?? new Thickness(0),
            Content = bar,
        };
    }
}
