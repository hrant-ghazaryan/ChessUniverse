using ChessUniverse.Library.Enums;
using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;   // System.IO.Path-ի հետ անվան բախումից խուսափելու համար

namespace ChessUniverse.Mobile.Controls;

// Խաղաքարերի նկարելը՝ մեկ տեղում, որ բոլոր տախտակները (խնդրի տախտակ, փոքր տախտակներ, նախադիտում,
// մոտիվներ, մեկնարկային տեսարան) խաղաքարերը նկարեն նույն ձևով։
//
//   Սև խաղաքար    — լցված նշան մուգ գույնով;
//   Սպիտակ խաղաքար — երկու նշան իրար վրա. սպիտակ լցված «մարմին» և մուգ ուրվագիծ;
//   Զինվոր        — վեկտորային ուրվագիծ (տես ստորև, թե ինչու)։
//
// Երկու ձև կա.
//   Draw / CreateCanvas — կտավի վրա (մեկ native View կամ նույնիսկ ոչ մեկը, եթե նկարվում է ընդհանուր
//                          կտավի վրա). տախտակների համար, որտեղ խաղաքարերը շատ են;
//   Create              — սովորական View-երով (Label, Path). առանձին, մեծ պատկերների համար։
//
// Հավաքածուն (PieceStyle) վերցվում է ընտրված թեմայից, դրա համար ամբողջ ծրագիրը (տախտակներ, գլխավոր էջի
// զինվոր, ներքևի գոտի, ուղեցույց) միասին է անցնում, օր., «Գրաֆիտ» խաղաքարերին։ Խանութը, որ պետք է ցույց
// տա այլ թեմայի խաղաքարերը, հավաքածուն տալիս է բացահայտ (style պարամետր)։
public static class PieceViews
{
    public static readonly Color Ink = Color.FromArgb("#2C2C2A");

    public static PieceStyle ActiveStyle => Settings.SettingsService.Instance.BoardTheme.Pieces;

    // Խաղաքարը կտավի վրա, տրված վանդակի մեջ, ընտրված թեմայի հավաքածուով։
    public static void Draw(ICanvas canvas, PieceType type, PieceColor color, RectF square) =>
        Draw(canvas, type, color, square, ActiveStyle);

    public static void Draw(ICanvas canvas, PieceType type, PieceColor color, RectF square, PieceStyle style)
    {
        if (style == PieceStyle.Graphite)
        {
            GraphitePieces.Draw(canvas, type, color, square);
            return;
        }

        if (type == PieceType.Pawn)
        {
            DrawPawn(canvas, color, square);
            return;
        }

        canvas.FontSize = square.Height * 0.78f;

        if (color == PieceColor.Black)
        {
            canvas.FontColor = Ink;
            canvas.DrawString(FilledGlyph(type), square, HorizontalAlignment.Center, VerticalAlignment.Center);
            return;
        }

        canvas.FontColor = Colors.White;
        canvas.DrawString(FilledGlyph(type), square, HorizontalAlignment.Center, VerticalAlignment.Center);
        canvas.FontColor = Ink;
        canvas.DrawString(OutlineGlyph(type), square, HorizontalAlignment.Center, VerticalAlignment.Center);
    }

    // Մեկ խաղաքար՝ որպես մեկ GraphicsView (Label-ներով տարբերակը 2–3 native View է)։ Լցնում է իրեն
    // տրված տեղը. խնդրի տախտակում դա վանդակն է։
    public static GraphicsView CreateCanvas(PieceType type, PieceColor color) => new()
    {
        Drawable = new PieceDrawable { Type = type, Color = color },
        BackgroundColor = Colors.Transparent,
    };

    // Կտավի խաղաքարը։ Type-ը և Color-ը կարելի է փոխել. խնդրի տախտակը այդպես նույն View-ը նորից է
    // օգտագործում այլ խաղաքարի համար (փոխելուց հետո պետք է կանչել GraphicsView.Invalidate())։
    public sealed class PieceDrawable : IDrawable
    {
        public PieceType Type { get; set; }
        public PieceColor Color { get; set; }

        // null՝ ընտրված թեմայի հավաքածուն (նկարելու պահին)։
        public PieceStyle? Style { get; set; }

        public void Draw(ICanvas canvas, RectF rect) => PieceViews.Draw(canvas, Type, Color, rect, Style ?? ActiveStyle);
    }

    // Զինվորի ուրվագիծը կտավի համար. նույն ձևն է, ինչ PawnPathData-ն (45×45 համակարգ)։
    // Բաց է նաև մեկնարկային անիմացիայի համար (SplashView), որ այնտեղ նկարվի ճիշտ նույն զինվորը, ինչ
    // գլխավոր էջում։
    public static PathF PawnShape { get; } = BuildPawnShape();
    public static RectF PawnBounds { get; } = new(10, 6, 25, 34.5f);

    // Գլխավոր էջի և տախտակների Path-զինվորը իր տեղի այս մասն է զբաղեցնում (տես CreatePawn, DrawPawn)։
    public const double PawnFill = 0.62;

    private static PathF BuildPawnShape()
    {
        var path = new PathF();
        path.AppendCircle(22.5f, 11.5f, 5.5f);                                   // գլուխ
        path.MoveTo(17, 18.5f);                                                   // պարանոց և մարմին
        path.LineTo(28, 18.5f);
        path.LineTo(26, 21.5f);
        path.CurveTo(28.5f, 25, 30, 29.5f, 31, 33);
        path.LineTo(33, 36.5f);
        path.LineTo(12, 36.5f);
        path.LineTo(14, 33);
        path.CurveTo(15, 29.5f, 16.5f, 25, 19, 21.5f);
        path.Close();
        path.AppendRectangle(10, 37, 25, 3.5f);                                   // հիմք
        return path;
    }

    // Նույն չափը, ինչ Path-ով տարբերակում (վանդակի 62%-ը, համամասնությունը պահպանելով), իսկ գծի
    // հաստությունը վանդակին համեմատական է (մեծ տախտակում ~1.5, փոքրերում՝ բարակ)։
    private static void DrawPawn(ICanvas canvas, PieceColor color, RectF square)
    {
        float size = Math.Min(square.Width, square.Height) * (float)PawnFill;
        float scale = size / Math.Max(PawnBounds.Width, PawnBounds.Height);
        float width = PawnBounds.Width * scale, height = PawnBounds.Height * scale;

        canvas.SaveState();
        canvas.Translate(square.Center.X - width / 2 - PawnBounds.X * scale,
                         square.Center.Y - height / 2 - PawnBounds.Y * scale);
        canvas.Scale(scale, scale);
        canvas.FillColor = color == PieceColor.White ? Colors.White : Ink;
        canvas.StrokeColor = Ink;
        canvas.StrokeSize = Math.Max(square.Width * 0.0375f, 0.6f) / scale;
        canvas.FillPath(PawnShape);
        canvas.DrawPath(PawnShape);
        canvas.RestoreState();
    }

    // cell — վանդակի չափը. խաղաքարը չափվում է դրա համեմատ։
    public static View Create(PieceType type, PieceColor color, double cell) =>
        Create(type, color, cell, ActiveStyle);

    public static View Create(PieceType type, PieceColor color, double cell, PieceStyle style)
    {
        // «Գրաֆիտ» խաղաքարերը միայն կտավով են. վանդակի չափի կտավ, որի մեջ խաղաքարը նկարվում է ամբողջ վանդակով։
        if (style == PieceStyle.Graphite)
        {
            return new GraphicsView
            {
                Drawable = new PieceDrawable { Type = type, Color = color, Style = style },
                BackgroundColor = Colors.Transparent,
                WidthRequest = cell,
                HeightRequest = cell,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                InputTransparent = true,
            };
        }

        if (type == PieceType.Pawn)
            return CreatePawn(color, cell);

        double fontSize = cell * 0.78;

        if (color == PieceColor.Black)
            return CreateGlyph(FilledGlyph(type), Ink, fontSize);

        return new Grid
        {
            InputTransparent = true,
            Children =
            {
                CreateGlyph(FilledGlyph(type), Colors.White, fontSize),
                CreateGlyph(OutlineGlyph(type), Ink, fontSize),
            },
        };
    }

    private static Label CreateGlyph(string text, Color color, double fontSize) => new()
    {
        Text = text,
        TextColor = color,
        FontSize = fontSize,
        HorizontalTextAlignment = TextAlignment.Center,
        VerticalTextAlignment = TextAlignment.Center,
        InputTransparent = true,
    };

    // Զինվորի ուրվագիծը 45×45 կոորդինատային համակարգում. գլուխ (շրջան), պարանոց, մարմին, հիմք։
    // M = տեղափոխվել, L = գիծ, A = աղեղ, C = կոր, Z = փակել։
    private const string PawnPathData =
        "M 22.5,6 A 5.5,5.5 0 1 0 22.5,17 A 5.5,5.5 0 1 0 22.5,6 Z " +
        "M 17,18.5 L 28,18.5 L 26,21.5 C 28.5,25 30,29.5 31,33 L 33,36.5 L 12,36.5 L 14,33 C 15,29.5 16.5,25 19,21.5 Z " +
        "M 10,37 L 35,37 L 35,40.5 L 10,40.5 Z";

    // ♟ նշանը Android-ի սովորական տառատեսակներում չկա. համակարգը այն վերցնում է էմոջիների
    // տառատեսակից, որը միշտ սև է և անտեսում է TextColor-ը։ Դրա համար զինվորը նկարում ենք
    // վեկտորային Path-ով. այն նույնն է բոլոր սարքերում, և գույնը մենք ենք որոշում։
    private static View CreatePawn(PieceColor color, double cell) => new Path
    {
        Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(PawnPathData)!,
        Fill = color == PieceColor.White ? Colors.White : Ink,
        Stroke = Ink,
        StrokeThickness = 1.5,
        Aspect = Stretch.Uniform,   // պահպանում է համամասնությունը՝ տեղավորվելով տրված չափում
        WidthRequest = cell * PawnFill,
        HeightRequest = cell * PawnFill,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center,
        InputTransparent = true,
    };

    // "︎"-ն ասում է՝ ցույց տուր որպես տեքստ, ոչ էմոջի։
    private static string FilledGlyph(PieceType type) => type switch
    {
        PieceType.King => "♚",
        PieceType.Queen => "♛",
        PieceType.Rook => "♜",
        PieceType.Bishop => "♝",
        _ => "♞",
    } + "︎";

    private static string OutlineGlyph(PieceType type) => type switch
    {
        PieceType.King => "♔",
        PieceType.Queen => "♕",
        PieceType.Rook => "♖",
        PieceType.Bishop => "♗",
        _ => "♘",
    } + "︎";
}
