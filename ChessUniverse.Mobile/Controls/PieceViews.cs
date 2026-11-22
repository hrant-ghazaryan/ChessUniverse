using ChessUniverse.Library.Enums;
using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;   // System.IO.Path-ի հետ անվան բախումից խուսափելու համար

namespace ChessUniverse.Mobile.Controls;

// Խաղաքարի View-ի ստեղծումը՝ մեկ տեղում, որ բոլոր տախտակները (մեկնարկային էջ,
// կարգավորումների նախադիտում, խնդիրների տախտակ) խաղաքարերը նկարեն նույն ձևով։
//
//   Սև խաղաքար    — լցված նշան մուգ գույնով;
//   Սպիտակ խաղաքար — երկու նշան իրար վրա. սպիտակ լցված «մարմին» և մուգ ուրվագիծ;
//   Զինվոր        — վեկտորային Path (տես ստորև, թե ինչու)։
public static class PieceViews
{
    public static readonly Color Ink = Color.FromArgb("#2C2C2A");

    // cell — վանդակի չափը. խաղաքարը չափվում է դրա համեմատ։
    public static View Create(PieceType type, PieceColor color, double cell)
    {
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
        WidthRequest = cell * 0.62,
        HeightRequest = cell * 0.62,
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
