using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Controls;

// Փոքր տախտակ՝ խնդրի սկզբնական դիրքով (պահված խնդիրների ցանկում)։ Հպում չի ընդունում։
// Քայլողի կողմը ներքևում է, ինչպես խնդրի էջում (սևերի դեպքում տախտակը շրջված է)։
//
// Ամբողջ տախտակը ՄԵԿ GraphicsView է, որը նկարում է canvas-ի վրա։ Առաջին տարբերակում ամեն
// վանդակ և խաղաքար առանձին View էր (մոտ 100 View մեկ տախտակի համար), և աշխարհի վահանակը
// երեք տախտակով բացվում էր ~750 ms. Android-ը պետք է ստեղծեր, չափեր և դասավորեր դրանք բոլորը։
public static class MiniBoardView
{
    public static View Create(ChessPuzzle puzzle, BoardTheme theme, double size) => new Border
    {
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = 4 },
        InputTransparent = true,
        Content = new GraphicsView
        {
            Drawable = Drawable(puzzle, theme),
            WidthRequest = size,
            HeightRequest = size,
            InputTransparent = true,
        },
    };

    // Միայն նկարողը (ցանկերի համար, որտեղ GraphicsView-ը ստեղծվում է ցանկի ձևանմուշում)։
    public static IDrawable Drawable(ChessPuzzle puzzle, BoardTheme theme) => new MiniBoardDrawable(puzzle, theme);

    // Մեկ խաղաքար վանդակի մեջ՝ նույն ոճով (մոտիվների դիագրամներն էլ են օգտագործում)։
    public static void DrawPiece(ICanvas canvas, PieceType type, PieceColor color, RectF square) =>
        MiniBoardDrawable.DrawPiece(canvas, type, color, square);

    private sealed class MiniBoardDrawable(ChessPuzzle puzzle, BoardTheme theme) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            float cell = rect.Width / 8;
            bool flipped = puzzle.ActiveTurn == PieceColor.Black;

            for (int row = 0; row < 8; row++)
            {
                for (int col = 0; col < 8; col++)
                {
                    int displayRow = flipped ? 7 - row : row;
                    int displayCol = flipped ? 7 - col : col;
                    var square = new RectF(rect.X + displayCol * cell, rect.Y + displayRow * cell, cell, cell);

                    canvas.FillColor = (row + col) % 2 == 0 ? theme.Light : theme.Dark;
                    canvas.FillRectangle(square);

                    if (puzzle.InitialBoard[row, col] is Piece piece)
                        DrawPiece(canvas, piece.Type, piece.Color, square);
                }
            }
        }

        // Խաղաքարը նույն ձևով, ինչ PieceViews-ում. սևը՝ լցված նշան, սպիտակը՝ սպիտակ մարմին և
        // մուգ ուրվագիծ, իսկ զինվորը՝ պարզ ձևերով (♟ նշանը Android-ում էմոջի է և սև)։
        internal static void DrawPiece(ICanvas canvas, PieceType type, PieceColor color, RectF square)
        {
            if (type == PieceType.Pawn)
            {
                DrawPawn(canvas, color, square);
                return;
            }

            canvas.FontSize = square.Height * 0.78f;

            if (color == PieceColor.Black)
            {
                canvas.FontColor = PieceViews.Ink;
                canvas.DrawString(Filled(type), square, HorizontalAlignment.Center, VerticalAlignment.Center);
                return;
            }

            canvas.FontColor = Colors.White;
            canvas.DrawString(Filled(type), square, HorizontalAlignment.Center, VerticalAlignment.Center);
            canvas.FontColor = PieceViews.Ink;
            canvas.DrawString(Outline(type), square, HorizontalAlignment.Center, VerticalAlignment.Center);
        }

        // Գլուխ (շրջան), մարմին (սեղան) և հիմք (ուղղանկյուն)՝ վանդակի համեմատական չափերով։
        private static void DrawPawn(ICanvas canvas, PieceColor color, RectF s)
        {
            float x = s.X, y = s.Y, w = s.Width;
            canvas.FillColor = color == PieceColor.White ? Colors.White : PieceViews.Ink;
            canvas.StrokeColor = PieceViews.Ink;
            canvas.StrokeSize = Math.Max(w * 0.04f, 0.6f);

            var body = new PathF();
            body.MoveTo(x + w * 0.40f, y + w * 0.42f);
            body.LineTo(x + w * 0.60f, y + w * 0.42f);
            body.LineTo(x + w * 0.70f, y + w * 0.78f);
            body.LineTo(x + w * 0.30f, y + w * 0.78f);
            body.Close();

            canvas.FillCircle(x + w * 0.5f, y + w * 0.32f, w * 0.12f);
            canvas.DrawCircle(x + w * 0.5f, y + w * 0.32f, w * 0.12f);
            canvas.FillPath(body);
            canvas.DrawPath(body);
            canvas.FillRectangle(x + w * 0.24f, y + w * 0.78f, w * 0.52f, w * 0.08f);
            canvas.DrawRectangle(x + w * 0.24f, y + w * 0.78f, w * 0.52f, w * 0.08f);
        }

        private static string Filled(PieceType type) => type switch
        {
            PieceType.King => "♚",
            PieceType.Queen => "♛",
            PieceType.Rook => "♜",
            PieceType.Bishop => "♝",
            _ => "♞",
        } + "︎";

        private static string Outline(PieceType type) => type switch
        {
            PieceType.King => "♔",
            PieceType.Queen => "♕",
            PieceType.Rook => "♖",
            PieceType.Bishop => "♗",
            _ => "♘",
        } + "︎";
    }
}
