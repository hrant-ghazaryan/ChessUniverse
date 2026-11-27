using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Settings;

namespace ChessUniverse.Mobile.Controls;

// Կարգավորումների էջի փոքր տախտակը. ցույց է տալիս, թե ինչ տեսք կունենա խնդիրը
// ընտրված թեմայով և կողմով։ Դիրքը միշտ նույնն է (վերջին հորիզոնականի մատ),
// e1-ի նավակը «ընտրված» է, իսկ e8-ում երևում է քայլի կետը։
public sealed class BoardPreviewView : ContentView
{
    private const string PreviewFen = "6k1/pp3ppp/8/8/8/8/PPr2PPP/4R1K1 w";

    private static readonly PiecePosition SelectedSquare = PiecePosition.Parse("e1");
    private static readonly PiecePosition TargetSquare = PiecePosition.Parse("e8");
    private static readonly Color TargetDot = Color.FromRgba(0, 0, 0, 0.22);

    private readonly Grid _grid = new() { RowSpacing = 0, ColumnSpacing = 0 };

    private BoardTheme _theme = BoardThemes.Default;
    private PieceColor _side = PieceColor.White;
    private double _drawnWidth;

    public BoardPreviewView()
    {
        for (int i = 0; i < 8; i++)
        {
            _grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        Content = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 4 },
            Content = _grid,
        };
    }

    public void Show(BoardTheme theme, PieceColor side)
    {
        _theme = theme;
        _side = side;
        Redraw();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        if (width > 0 && Math.Abs(HeightRequest - width) > 0.5)
            HeightRequest = width;

        // Վերանկարում ենք միայն, եթե չափը իսկապես փոխվել է (խաղաքարերի չափը կախված է դրանից)։
        if (width > 0 && Math.Abs(width - _drawnWidth) > 0.5)
            Redraw();
    }

    private void Redraw()
    {
        if (Width <= 0)
            return;

        _drawnWidth = Width;
        double cell = Width / 8;
        bool black = _side == PieceColor.Black;

        // Սևի համար օգտագործում ենք նույն փոխակերպումը, ինչ իրական խնդիրներում։
        ChessBoard board = FenNotation.ParsePosition(PreviewFen).Board;
        PiecePosition selected = SelectedSquare;
        PiecePosition target = TargetSquare;

        if (black)
        {
            board = PuzzleTransform.SwapColors(board);
            selected = PuzzleTransform.Mirror(selected);
            target = PuzzleTransform.Mirror(target);
        }

        _grid.Children.Clear();

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                // Խաղացողի կողմը միշտ ներքևում է. սևի դեպքում տախտակը շրջվում է 180°-ով։
                int displayRow = black ? 7 - row : row;
                int displayCol = black ? 7 - col : col;

                bool light = (row + col) % 2 == 0;
                bool isSelected = row == selected.Row && col == selected.Col;

                _grid.Add(new BoxView
                {
                    Color = isSelected ? _theme.Highlight : light ? _theme.Light : _theme.Dark,
                }, displayCol, displayRow);

                // Քայլի կետը։ Ellipse-ով, ոչ թե BoxView + CornerRadius-ով. Android-ում այդ BoxView-ը
                // նկարվում էր մուգ քառակուսի («■»), իսկ Ellipse-ը միշտ կլոր է և պահում է թափանցիկությունը։
                if (row == target.Row && col == target.Col)
                {
                    double dot = cell * 0.32;
                    _grid.Add(new Microsoft.Maui.Controls.Shapes.Ellipse
                    {
                        Fill = new SolidColorBrush(TargetDot),
                        WidthRequest = dot,
                        HeightRequest = dot,
                        HorizontalOptions = LayoutOptions.Center,
                        VerticalOptions = LayoutOptions.Center,
                        InputTransparent = true,
                    }, displayCol, displayRow);
                }

                if (board[row, col] is Piece piece)
                    _grid.Add(PieceViews.Create(piece.Type, piece.Color, cell), displayCol, displayRow);

                Color coordinateColor = light ? _theme.Dark : _theme.Light;

                if (displayRow == 7)
                    _grid.Add(Coordinate(((char)('a' + col)).ToString(), coordinateColor, cell,
                        LayoutOptions.End, LayoutOptions.End), displayCol, displayRow);

                if (displayCol == 0)
                    _grid.Add(Coordinate((8 - row).ToString(), coordinateColor, cell,
                        LayoutOptions.Start, LayoutOptions.Start), displayCol, displayRow);
            }
        }
    }

    private static Label Coordinate(string text, Color color, double cell,
        LayoutOptions horizontal, LayoutOptions vertical) => new()
    {
        Text = text,
        TextColor = color,
        FontSize = Math.Max(cell * 0.24, 8),
        FontAttributes = FontAttributes.Bold,
        HorizontalOptions = horizontal,
        VerticalOptions = vertical,
        Margin = new Thickness(2, 0),
        InputTransparent = true,
    };
}
