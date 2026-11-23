using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Settings;

namespace ChessUniverse.Mobile.Controls;

// Գլխավոր էջի տախտակը. ցույց է տալիս խաղացողի զինվորը, նրա անցած ճանապարհը
// ընթացիկ ֆայլում և այս աշխարհում արդեն փոխակերպված խաղաքարերը 8-րդ շարքում։
//
// Եթե զինվորը նույն ֆայլում քայլել է (օր. խնդիր լուծելուց հետո վերադարձանք),
// ShowAsync-ը նախ անիմացիայով տեղափոխում է այն, հետո նոր վերանկարում։
public sealed class PawnBoardView : ContentView
{
    private const uint StepMs = 420;
    private const float TrailStrength = 0.35f;   // անցած վանդակների «լուսավորության» ուժը (0 — չկա, 1 — սպիտակ)

    private readonly Grid _grid = new() { RowSpacing = 0, ColumnSpacing = 0 };

    private PawnJourney? _journey;
    private BoardTheme _theme = BoardThemes.Default;
    private View? _pawn;
    private (int World, int File, int Rank)? _shown;
    private double _drawnWidth;

    public PawnBoardView()
    {
        for (int i = 0; i < 8; i++)
        {
            _grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        Content = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 6 },
            Content = _grid,
            InputTransparent = true,
        };
    }

    public async Task ShowAsync(PawnJourney journey, BoardTheme theme)
    {
        _journey = journey;

        bool sameFile = _shown is { } shown
            && shown.World == journey.World
            && shown.File == journey.File
            && theme == _theme;

        // Անիմացիա. զինվորը «քայլում» է հին վանդակից նորը։ TranslationY-ը բացասական է,
        // որովհետև էկրանին վեր գնալը նշանակում է փոքր y։
        if (sameFile && _pawn is not null && Width > 0 && _shown!.Value.Rank != journey.Rank)
        {
            double cell = Width / 8;
            int steps = journey.Rank - _shown.Value.Rank;
            await _pawn.TranslateTo(0, -steps * cell, StepMs * (uint)Math.Abs(steps), Easing.CubicInOut);
        }

        _theme = theme;
        Redraw();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        if (width > 0 && Math.Abs(HeightRequest - width) > 0.5)
            HeightRequest = width;

        if (width > 0 && Math.Abs(width - _drawnWidth) > 0.5)
            Redraw();
    }

    private void Redraw()
    {
        if (_journey is null || Width <= 0)
            return;

        _drawnWidth = Width;
        double cell = Width / 8;
        PawnJourney journey = _journey;

        _grid.Children.Clear();

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                bool light = (row + col) % 2 == 0;
                Color square = light ? _theme.Light : _theme.Dark;

                // Անցած ճանապարհը. ընթացիկ ֆայլի վանդակները 2-րդ շարքից մինչև զինվորը։
                // Վանդակը «լուսավորվում» է. նրա գույնը խառնում ենք սպիտակի հետ (Blend)։ Այդպես
                // բաց/մուգ նախշը պահպանվում է, և բոլոր թեմաներում նույն ձևով է աշխատում։
                // Թափանցիկ շերտ (Opacity) չենք դնում վանդակի վրա. Android-ում այն նկարվում էր
                // էջի մուգ ֆոնի վրա, ոչ թե վանդակի, և ստացվում էր մոխրագույն։
                int rank = 8 - row;
                if (col == journey.File && rank >= PawnJourney.StartRank && rank < journey.Rank)
                    square = Blend(square, Colors.White, TrailStrength);

                _grid.Add(new BoxView { Color = square }, col, row);

                Color coordinateColor = light ? _theme.Dark : _theme.Light;

                if (row == 7)
                    _grid.Add(Coordinate(((char)('a' + col)).ToString(), coordinateColor, cell,
                        LayoutOptions.End, LayoutOptions.End), col, row);

                if (col == 0)
                    _grid.Add(Coordinate(rank.ToString(), coordinateColor, cell,
                        LayoutOptions.Start, LayoutOptions.Start), col, row);
            }
        }

        // Այս աշխարհում փոխակերպված խաղաքարերը մնում են իրենց ֆայլերի 8-րդ շարքում։
        for (int file = 0; file < journey.Promotions.Count; file++)
            _grid.Add(PieceViews.Create(journey.Promotions[file], PieceColor.White, cell), file, 0);

        _pawn = PieceViews.Create(PieceType.Pawn, PieceColor.White, cell);
        _grid.Add(_pawn, journey.Square.Col, journey.Square.Row);

        _shown = (journey.World, journey.File, journey.Rank);
    }

    // Երկու գույնի խառնուրդ. amount = 0 → from, amount = 1 → to։ Ամեն բաղադրիչը (R, G, B)
    // հաշվվում է առանձին՝ գծային միջարկումով (linear interpolation)։
    private static Color Blend(Color from, Color to, float amount) => new(
        from.Red + (to.Red - from.Red) * amount,
        from.Green + (to.Green - from.Green) * amount,
        from.Blue + (to.Blue - from.Blue) * amount);

    private static Label Coordinate(string text, Color color, double cell,
        LayoutOptions horizontal, LayoutOptions vertical) => new()
    {
        Text = text,
        TextColor = color,
        FontSize = Math.Max(cell * 0.22, 8),
        FontAttributes = FontAttributes.Bold,
        HorizontalOptions = horizontal,
        VerticalOptions = vertical,
        Margin = new Thickness(2, 0),
        InputTransparent = true,
    };
}
