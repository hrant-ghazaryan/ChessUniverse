using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Settings;

namespace ChessUniverse.Mobile.Controls;

// Կարգավորումների էջի փոքր տախտակը. ցույց է տալիս, թե ինչ տեսք կունենա խնդիրը
// ընտրված թեմայով և կողմով։ Դիրքը միշտ նույնն է (վերջին հորիզոնականի մատ),
// e1-ի նավակը «ընտրված» է, իսկ e8-ում երևում է քայլի կետը։
//
// Ամբողջ տախտակը մեկ կտավ է (GraphicsView)։ Նախկինում այն 64 BoxView-ից, խաղաքարերի Label-ներից և
// կոորդինատներից էր բաղկացած (~150 native View), և Կարգավորումների առաջին բացումը դրանից էլ էր դանդաղում։
// Խաղաքարերը նկարվում են նույն ձևով, ինչ ծրագրի փոքր տախտակներում (MiniBoardView.DrawPiece)։
public sealed class BoardPreviewView : ContentView
{
    private const string PreviewFen = "6k1/pp3ppp/8/8/8/8/PPr2PPP/4R1K1 w";

    private static readonly PiecePosition SelectedSquare = PiecePosition.Parse("e1");
    private static readonly PiecePosition TargetSquare = PiecePosition.Parse("e8");
    private static readonly Color TargetDot = Color.FromRgba(0, 0, 0, 0.22);

    private readonly GraphicsView _canvas;
    private readonly PreviewDrawable _drawable = new();

    public BoardPreviewView()
    {
        _canvas = new GraphicsView
        {
            Drawable = _drawable,
            BackgroundColor = Colors.Transparent,
            InputTransparent = true,
        };

        Content = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 4 },
            Content = _canvas,
        };
    }

    public void Show(BoardTheme theme, PieceColor side)
    {
        _drawable.Theme = theme;
        _drawable.Side = side;
        _canvas.Invalidate();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        if (width > 0 && Math.Abs(HeightRequest - width) > 0.5)
            HeightRequest = width;
    }

    private sealed class PreviewDrawable : IDrawable
    {
        private static readonly ChessBoard WhiteBoard = FenNotation.ParsePosition(PreviewFen).Board;
        private static readonly ChessBoard BlackBoard = PuzzleTransform.SwapColors(WhiteBoard);

        public BoardTheme Theme { get; set; } = BoardThemes.Default;
        public PieceColor Side { get; set; } = PieceColor.White;

        public void Draw(ICanvas canvas, RectF rect)
        {
            float cell = rect.Width / 8;
            bool black = Side == PieceColor.Black;

            // Սևի համար օգտագործում ենք նույն փոխակերպումը, ինչ իրական խնդիրներում։
            ChessBoard board = black ? BlackBoard : WhiteBoard;
            PiecePosition selected = black ? PuzzleTransform.Mirror(SelectedSquare) : SelectedSquare;
            PiecePosition target = black ? PuzzleTransform.Mirror(TargetSquare) : TargetSquare;

            for (int row = 0; row < 8; row++)
            {
                for (int col = 0; col < 8; col++)
                {
                    // Խաղացողի կողմը միշտ ներքևում է. սևի դեպքում տախտակը շրջվում է 180°-ով։
                    int displayRow = black ? 7 - row : row;
                    int displayCol = black ? 7 - col : col;
                    var square = new RectF(rect.X + displayCol * cell, rect.Y + displayRow * cell, cell, cell);

                    bool light = (row + col) % 2 == 0;
                    bool isSelected = row == selected.Row && col == selected.Col;

                    canvas.FillColor = isSelected ? Theme.Highlight : light ? Theme.Light : Theme.Dark;
                    canvas.FillRectangle(square);

                    // Քայլի կետը՝ կլոր, կիսաթափանցիկ։
                    if (row == target.Row && col == target.Col)
                    {
                        canvas.FillColor = TargetDot;
                        canvas.FillCircle(square.Center.X, square.Center.Y, cell * 0.16f);
                    }

                    if (board[row, col] is Piece piece)
                        MiniBoardView.DrawPiece(canvas, piece.Type, piece.Color, square);

                    // Կոորդինատները. ներքևի շարքում՝ տառերը (աջ ներքևում), ձախ սյունակում՝ թվերը (ձախ վերևում)։
                    // Տառատեսակը (թավ) փոխում ենք SaveState/RestoreState-ի ներսում, որ այն չազդի խաղաքարերի վրա։
                    if (displayRow == 7 || displayCol == 0)
                    {
                        canvas.SaveState();
                        canvas.FontColor = light ? Theme.Dark : Theme.Light;
                        canvas.FontSize = Math.Max(cell * 0.24f, 8);
                        canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
                        RectF label = square.Inflate(-2, 0);

                        if (displayRow == 7)
                            canvas.DrawString(((char)('a' + col)).ToString(), label, HorizontalAlignment.Right, VerticalAlignment.Bottom);

                        if (displayCol == 0)
                            canvas.DrawString((8 - row).ToString(), label, HorizontalAlignment.Left, VerticalAlignment.Top);

                        canvas.RestoreState();
                    }
                }
            }
        }
    }
}
