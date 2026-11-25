using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Localization;

namespace ChessUniverse.Mobile.Universe;

// Խնդրի տեսակ, որը կարող է լինել աշխարհում. Symbol-ը կարճ նշան է ցուցակի համար (#1, !),
// Key-ը թարգմանության բանալին է։
public sealed record PuzzleKind(string Symbol, string Key);

// Աշխարհի տեսքը վահանակում. անունը (արդեն թարգմանված), գլխի նկարագրության բանալին և
// այն խնդիրների տեսակները, որոնք կլինեն այնտեղ։
public sealed record WorldTheme(string Name, string DescriptionKey, IReadOnlyList<PuzzleKind> Kinds);

// Տիեզերքի պլանը (UniversePlan, գրադարանում) → այն, ինչ երևում է աշխարհի վահանակում։
//   անուն       — «World_A2» բանալիով (եզրափակիչը՝ «Եզրափակիչ · գլուխ A»);
//   նկարագրություն — գլխինը («Chapter_A_Text»);
//   տեսակներ    — աշխարհի խնդիրների տեսակը (եզրափակիչում՝ գլխի բոլոր տեսակները)։
public static class WorldThemes
{
    private static readonly PuzzleKind MateInOne = new("#1", "Kind_MateInOne");
    private static readonly PuzzleKind MateInTwo = new("#2", "Kind_MateInTwo");
    private static readonly PuzzleKind MateInThree = new("#3", "Kind_MateInThree");
    private static readonly PuzzleKind BestMove = new("!", "Kind_BestMove");

    public static WorldTheme ForWorld(int world)
    {
        LocalizationService loc = LocalizationService.Instance;
        WorldPlan plan = UniversePlan.ForWorld(world);

        string name = plan.IsFinal
            ? loc.Format("World_Final", loc[$"Chapter_{plan.Chapter}"])
            : loc[$"World_{plan.Square}"];

        // Վերջին աշխարհը (H8) ամեն ինչի խառնուրդ է՝ բոլոր տեսակներով։
        IReadOnlyList<PuzzleKind> kinds = plan.World == UniverseMap.WorldCount
            ? [MateInOne, MateInTwo, MateInThree, BestMove]
            : [KindOf(plan.Category)];

        return new WorldTheme(name, $"Chapter_{plan.Chapter}_Text", kinds);
    }

    public static (int From, int To) RatingRange(int world)
    {
        WorldPlan plan = UniversePlan.ForWorld(world);
        return (plan.RatingFrom, plan.RatingTo);
    }

    private static PuzzleKind KindOf(PuzzleCategory category) => category switch
    {
        PuzzleCategory.MateInOne => MateInOne,
        PuzzleCategory.MateInTwo => MateInTwo,
        PuzzleCategory.MateInThree => MateInThree,
        _ => BestMove,
    };
}
