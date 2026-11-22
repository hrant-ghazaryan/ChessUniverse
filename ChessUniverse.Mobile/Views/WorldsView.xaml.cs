using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Views;

// Աշխարհների ներդիր. ամեն աշխարհ քարտ է, որի վրա երևում է այդ աշխարհի 8-րդ շարքը.
//   ավարտված — բոլոր փոխակերպված խաղաքարերը և ✓;
//   ընթացիկ  — արդեն փոխակերպվածները, թափանցիկ զինվոր իր ֆայլում և առաջընթացի գիծ;
//   փակված   — թափանցիկ քարտ կողպեքով (ցույց ենք տալիս հաջորդ երկուսը)։
// Ամեն ինչ հաշվվում է PawnJourney-ից. այս էջը ոչինչ չի պահում։
public partial class WorldsView : ContentView, ITabView
{
    private const int LockedWorldsShown = 2;
    private const double StripHeight = 30;

    public WorldsView()
    {
        InitializeComponent();
    }

    public async Task ShowAsync()
    {
        await ProgressService.Instance.LoadAsync();
        Refresh();
    }

    private void Refresh()
    {
        PawnJourney journey = ProgressService.Instance.Journey;
        BoardTheme theme = SettingsService.Instance.BoardTheme;
        LocalizationService loc = LocalizationService.Instance;

        WorldsList.Children.Clear();

        for (int i = 0; i < journey.CompletedWorlds.Count; i++)
        {
            WorldsList.Add(WorldCard(
                loc.Format("World_Name", i + 1),
                loc["World_Completed"],
                theme,
                strip: Strip(theme, journey.CompletedWorlds[i], pawnFile: null),
                badge: AppIcons.Check(Color.FromArgb("#FAC775"), 20)));
        }

        WorldsList.Add(WorldCard(
            loc.Format("World_Name", journey.World),
            loc.Format("World_Current", journey.SquareName),
            theme,
            strip: Strip(theme, journey.Promotions, pawnFile: journey.File),
            badge: CurrentBadge(theme, loc["World_CurrentBadge"]),
            progress: Progress(journey)));

        for (int world = journey.World + 1; world <= journey.World + LockedWorldsShown; world++)
        {
            View card = WorldCard(
                loc.Format("World_Name", world),
                loc.Format("World_LockedAfter", world - 1),
                theme,
                badge: AppIcons.Lock(theme.Palette.TextMuted, 18));
            card.Opacity = 0.55;
            WorldsList.Add(card);
        }
    }

    // Աշխարհի առաջընթացը 0-ից 1. ամեն ֆայլ 6 քայլ է (2-րդ շարքից 8-րդ), ընդհանուր 8 ֆայլ։
    private static double Progress(PawnJourney journey)
    {
        const double stepsPerFile = PawnJourney.PromotionRank - PawnJourney.StartRank;
        double done = journey.File * stepsPerFile + (journey.Rank - PawnJourney.StartRank);
        return done / (stepsPerFile * PawnJourney.FileCount);
    }

    private static View WorldCard(string title, string subtitle, BoardTheme theme,
        View? strip = null, View? badge = null, double? progress = null)
    {
        AppPalette palette = theme.Palette;

        var header = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)] };
        header.Add(new Label { Text = title, FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = palette.Text }, 0, 0);
        if (badge is not null)
        {
            badge.VerticalOptions = LayoutOptions.Center;
            header.Add(badge, 1, 0);
        }

        var content = new VerticalStackLayout
        {
            Spacing = 6,
            Children =
            {
                header,
                new Label { Text = subtitle, FontSize = 13, TextColor = palette.TextMuted },
            },
        };

        if (strip is not null)
            content.Add(strip);

        if (progress is double value)
            content.Add(ProgressBar(value, palette));

        return new Border
        {
            BackgroundColor = palette.Surface,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Padding = 12,
            Content = content,
        };
    }

    // Աշխարհի 8-րդ շարքը. փոխակերպված խաղաքարերը իրենց ֆայլերում, իսկ ընթացիկ ֆայլում՝ թափանցիկ զինվոր։
    private static View Strip(BoardTheme theme, IReadOnlyList<PieceType> promotions, int? pawnFile)
    {
        var grid = new Grid { HeightRequest = StripHeight, ColumnSpacing = 0 };

        for (int file = 0; file < 8; file++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            grid.Add(new BoxView { Color = file % 2 == 0 ? theme.Light : theme.Dark }, file, 0);

            if (file < promotions.Count)
            {
                grid.Add(PieceViews.Create(promotions[file], PieceColor.White, StripHeight), file, 0);
            }
            else if (file == pawnFile)
            {
                View pawn = PieceViews.Create(PieceType.Pawn, PieceColor.White, StripHeight);
                pawn.Opacity = 0.5;
                grid.Add(pawn, file, 0);
            }
        }

        return new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 4 },
            Content = grid,
        };
    }

    // Առաջընթացի գիծ. երկու սյունակ՝ «արված» և «մնացած», աստղային (Star) կշիռներով։
    private static View ProgressBar(double value, AppPalette palette)
    {
        value = Math.Clamp(value, 0, 1);

        var bar = new Grid
        {
            HeightRequest = 5,
            ColumnSpacing = 0,
            ColumnDefinitions =
            [
                new ColumnDefinition(new GridLength(Math.Max(value, 0.001), GridUnitType.Star)),
                new ColumnDefinition(new GridLength(Math.Max(1 - value, 0.001), GridUnitType.Star)),
            ],
        };
        bar.Add(new BoxView { Color = palette.Accent }, 0, 0);

        return new Border
        {
            BackgroundColor = palette.TextMuted.WithAlpha(0.25f),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 3 },
            Content = bar,
        };
    }

    private static View CurrentBadge(BoardTheme theme, string text) => new Border
    {
        BackgroundColor = theme.Palette.Accent,
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = 8 },
        Padding = new Thickness(8, 2),
        Content = new Label { Text = text, FontSize = 11, TextColor = Colors.White },
    };
}
