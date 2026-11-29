using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Settings;

namespace ChessUniverse.Mobile.Controls;

// Փոքր տախտակ՝ խնդրի սկզբնական դիրքով (պահված խնդիրների ցանկում)։ Հպում չի ընդունում։
// Քայլողի կողմը ներքևում է, ինչպես խնդրի էջում (սևերի դեպքում տախտակը շրջված է)։
//
// Ամբողջ տախտակը ՄԵԿ GraphicsView է, որը նկարում է canvas-ի վրա։ Առաջին տարբերակում ամեն
// վանդակ և խաղաքար առանձին View էր (մոտ 100 View մեկ տախտակի համար), և աշխարհի վահանակը
// երեք տախտակով բացվում էր ~750 ms. Android-ը պետք է ստեղծեր, չափեր և դասավորեր դրանք բոլորը։
public static class MiniBoardView
{
    // Կլորացված անկյունները նկարվում են հենց կտավի վրա (ClipPath), ոչ թե Border-ով. Border-ը ևս մեկ
    // native View է՝ իր կտրման ուրվագծով, իսկ ցանկերում այդպիսի տախտակները տասնյակներ են։
    public static View Create(ChessPuzzle puzzle, BoardTheme theme, double size) => new GraphicsView
    {
        Drawable = Drawable(puzzle, theme),
        WidthRequest = size,
        HeightRequest = size,
        BackgroundColor = Colors.Transparent,
        InputTransparent = true,
    };

    // Միայն նկարողը (ցանկերի համար, որտեղ GraphicsView-ը ստեղծվում է ցանկի ձևանմուշում)։
    // cornerRadius = 0 → ուղիղ անկյուններ (օր. ծանուցման նկարի համար)։
    public static IDrawable Drawable(ChessPuzzle puzzle, BoardTheme theme, float cornerRadius = 4) =>
        new MiniBoardDrawable(puzzle, theme, cornerRadius);

    private sealed class MiniBoardDrawable(ChessPuzzle puzzle, BoardTheme theme, float cornerRadius) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            if (cornerRadius > 0)
            {
                var clip = new PathF();
                clip.AppendRoundedRectangle(rect, cornerRadius);
                canvas.ClipPath(clip);
            }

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
                        PieceViews.Draw(canvas, piece.Type, piece.Color, square);
                }
            }
        }
    }
}
