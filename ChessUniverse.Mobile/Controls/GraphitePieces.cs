using ChessUniverse.Library.Enums;

namespace ChessUniverse.Mobile.Controls;

// Խաղաքարերի հավաքածուն, որով նկարվում են բոլոր խաղաքարերը (տես PieceViews)։
//   Classic  — սովորական. նշաններ (♛♜…) և վեկտորային զինվոր;
//   Graphite — «Գրաֆիտ» վճարովի ոճի մինիմալիստական խաղաքարերը։ Օգտագործվում է ՄԻԱՅՆ Գրաֆիտ թեմայում.
//              այդ խաղաքարերը այլ տախտակների հետ չեն խառնվում (ապրանքի որոշում)։
public enum PieceStyle
{
    Classic,
    Graphite,
}

// «Գրաֆիտ» խաղաքարերը։ Բոլորը 45×45 կոորդինատային համակարգում են (ինչպես PawnShape-ը) և ունեն նույն
// «գմբեթ» մարմինը (կես էլիպս), իսկ գլուխն է տարբեր։ Խաղաքարը զբաղեցնում է ամբողջ վանդակը (45 → վանդակ)։
//   Սպիտակ — լցված #FFFFFF, մուգ եզրագիծ #0F0F0F, հաստությունը 2.2;
//   Սև     — լցված #0F0F0F, բաց եզրագիծ #FFFFFF, հաստությունը 1.2 (մուգ վանդակի վրա էլ երևա)։
// Փղի ճեղքը անցք չէ (հաստ եզրագիծը այն կփակեր). առանձին գիծ է՝ խաղաքարի հակառակ գույնով։
public static class GraphitePieces
{
    private const float Box = 45;
    private const float WhiteStroke = 2.2f;
    private const float BlackStroke = 1.2f;
    private const float SlitStroke = 1.4f;

    public static readonly Color Ink = Color.FromArgb("#0F0F0F");
    public static readonly Color Paper = Color.FromArgb("#FFFFFF");

    private const string Body = "M11.5 38.5A11 16 0 0 1 33.5 38.5Z";

    private static readonly Dictionary<PieceType, PathF> Shapes = new()
    {
        [PieceType.Pawn] = Build(Circle(22.5f, 13.5f, 5.5f)),
        [PieceType.Queen] = Build("M17.6 19.5L16.5 12.8L19.7 16L22.5 11.3L25.3 16L28.5 12.8L27.4 19.5Z" +
                                  Circle(16.5f, 10.4f, 1.2f) + Circle(22.5f, 8.9f, 1.2f) + Circle(28.5f, 10.4f, 1.2f)),
        [PieceType.Rook] = Build("M17.6 19.5V7.5H20.25V9.8H21.4V7.5H23.6V9.8H24.75V7.5H27.4V19.5Z"),
        [PieceType.Bishop] = Build("M22.5 9C24.8 11.4 25.7 13.9 25.7 16C25.7 18.3 24.4 19.7 22.5 19.7C20.6 19.7 19.3 18.3 19.3 16C19.3 13.9 20.2 11.4 22.5 9Z" +
                                   Circle(22.5f, 6.8f, 1.2f)),
        [PieceType.King] = Build("M18 19.73C18 17.03 19.88 15.38 22.5 15.38C25.13 15.38 27 17.03 27 19.73Z" +
                                 "M21.7 6.6L20.9 3.6H24.1L23.3 6.6L26.6 5.8V9.4L23.3 8.6V14.2H21.7V8.6L18.4 9.4V5.8Z"),
        [PieceType.Knight] = Build("M18.6 19.5C19.6 17.3 20.6 15.9 21.6 15L17.2 14.2L15.6 13.2L16 12.4L20.4 10.4L21.2 6.8L22.6 4.6L23.6 7.6L24.6 5.2L25.6 8.6C27.6 10.4 28.4 13.4 28.2 16.2L28.4 19.5Z"),
    };

    // Խաղաքարը տրված վանդակի մեջ (ամբողջ վանդակը = 45×45)։
    public static void Draw(ICanvas canvas, PieceType type, PieceColor color, RectF square)
    {
        float scale = Math.Min(square.Width, square.Height) / Box;
        bool white = color == PieceColor.White;

        canvas.SaveState();
        canvas.Translate(square.Center.X - Box / 2 * scale, square.Center.Y - Box / 2 * scale);
        canvas.Scale(scale, scale);

        PathF shape = Shapes[type];
        canvas.FillColor = white ? Paper : Ink;
        canvas.FillPath(shape, WindingMode.EvenOdd);

        canvas.StrokeColor = white ? Ink : Paper;
        canvas.StrokeSize = white ? WhiteStroke : BlackStroke;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.DrawPath(shape);

        if (type == PieceType.Bishop)
        {
            canvas.StrokeColor = white ? Ink : Paper;
            canvas.StrokeSize = SlitStroke;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.DrawLine(24.1f, 12.65f, 21.7f, 15.45f);
        }

        canvas.RestoreState();
    }

    // Մարմինը ամեն խաղաքարի ձևին կցում ենք մեկ PathF-ում (գլուխը և մարմինը իրար չեն հատվում)։
    private static PathF Build(string head) => PathBuilder.Build(head + Body);

    // SVG-ում շրջան՝ երկու աղեղով։
    private static string Circle(float cx, float cy, float r) =>
        FormattableString.Invariant($"M{cx - r} {cy}A{r} {r} 0 1 0 {cx + r} {cy}A{r} {r} 0 1 0 {cx - r} {cy}Z");
}
