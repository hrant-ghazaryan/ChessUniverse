namespace ChessUniverse.Mobile.Universe;

// Խնդրի տեսակ, որը կարող է լինել աշխարհում. Symbol-ը կարճ նշան է ցուցակի համար (#1, !, ♞),
// Key-ը թարգմանության բանալին է։
public sealed record PuzzleKind(string Symbol, string Key);

// Աշխարհի թեման. անուն, նկարագրություն և այն խնդիրների տեսակները, որոնք կլինեն այնտեղ։
public sealed record WorldTheme(string NameKey, string DescriptionKey, IReadOnlyList<PuzzleKind> Kinds);

// ՆԱԽՆԱԿԱՆ ՏԱՐԲԵՐԱԿ. թեմաները առայժմ օրինակ են, որ տեսնենք քարտեզի տեսքը։
// Իսկական բաշխումը (որ աշխարհում ինչ խնդիրներ) կորոշենք, երբ անցնենք բիզնես տրամաբանությանը։
public static class WorldThemes
{
    // "︎"-ն ասում է՝ շախմատային նշանը ցույց տուր որպես տեքստ, ոչ էմոջի։
    private const string Text = "︎";

    private static readonly PuzzleKind MateInOne = new("#1", "Kind_MateInOne");
    private static readonly PuzzleKind MateInTwo = new("#2", "Kind_MateInTwo");
    private static readonly PuzzleKind MateInThree = new("#3", "Kind_MateInThree");
    private static readonly PuzzleKind BestMove = new("!", "Kind_BestMove");
    private static readonly PuzzleKind OnlyMove = new("!!", "Kind_OnlyMove");
    private static readonly PuzzleKind Sacrifice = new("♗" + Text, "Kind_Sacrifice");
    private static readonly PuzzleKind F7Attack = new("f7", "Kind_F7Attack");
    private static readonly PuzzleKind Fork = new("♞" + Text, "Kind_Fork");
    private static readonly PuzzleKind KingAttack = new("♚" + Text, "Kind_KingAttack");
    private static readonly PuzzleKind Pin = new("♝" + Text, "Kind_Pin");
    private static readonly PuzzleKind Discovered = new("↯", "Kind_Discovered");
    private static readonly PuzzleKind BackRank = new("♜" + Text, "Kind_BackRank");
    private static readonly PuzzleKind Smothered = new("♘" + Text, "Kind_Smothered");
    private static readonly PuzzleKind Promotion = new("♙" + Text, "Kind_Promotion");
    private static readonly PuzzleKind Opposition = new("♔" + Text, "Kind_Opposition");
    private static readonly PuzzleKind RookEndgame = new("♖" + Text, "Kind_RookEndgame");

    public static IReadOnlyList<WorldTheme> All { get; } =
    [
        new("WorldTheme_MixedMates", "WorldTheme_MixedMatesText", [MateInOne, MateInTwo, MateInThree]),
        new("WorldTheme_BestMove", "WorldTheme_BestMoveText", [BestMove, OnlyMove, Sacrifice]),
        new("WorldTheme_Italian", "WorldTheme_ItalianText", [F7Attack, Fork, KingAttack]),
        new("WorldTheme_French", "WorldTheme_FrenchText", [Sacrifice, Pin, KingAttack]),
        new("WorldTheme_Tactics", "WorldTheme_TacticsText", [Fork, Pin, Discovered]),
        new("WorldTheme_BackRank", "WorldTheme_BackRankText", [BackRank, MateInTwo, Sacrifice]),
        new("WorldTheme_Sicilian", "WorldTheme_SicilianText", [Sacrifice, Discovered, KingAttack]),
        new("WorldTheme_Endgame", "WorldTheme_EndgameText", [Promotion, Opposition, RookEndgame]),
        new("WorldTheme_Smothered", "WorldTheme_SmotheredText", [Smothered, Sacrifice, MateInTwo]),
    ];

    // Առաջին աշխարհը միշտ մատերի խառնուրդն է (ամենահասկանալին սկսնակի համար),
    // մնացածը առայժմ հերթով են։
    public static WorldTheme ForWorld(int world) => All[(world - 1) % All.Count];

    // Վարկանիշի նախնական միջակայքը. ամեն աշխարհ մի փոքր ավելի դժվար է (600-ից մինչև ~2400)։
    public static (int From, int To) RatingRange(int world)
    {
        int from = 600 + (world - 1) / 2 * 66 / 50 * 50;
        return (from, from + 200);
    }
}
