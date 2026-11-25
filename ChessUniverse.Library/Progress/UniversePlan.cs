using ChessUniverse.Library.Enums;

namespace ChessUniverse.Library.Progress;

// Տիեզերքի 56 աշխարհի պլանը. ինչ խնդիրներ են ամեն աշխարհում և ինչ բարդության։
//
// Կառուցվածքը.
//   - ամեն ֆայլ (A…H) մի «գլուխ» է իր թեմայով (A՝ առաջին մատեր, B՝ նյութ շահել, …);
//   - ամեն շարք (2…7) գլխի մի ենթաթեմա է, իսկ 8-րդ շարքը՝ գլխի եզրափակիչը (բոլոր թեմաների խառնուրդ);
//   - վարկանիշը աճում է զինվորի ճանապարհով (A2 → A8, B2 → B8, …)՝ 600-ից մինչև 2500։
//
// LichessThemes-ը այն թեմաներն են, որոնցով Lichess-ի խնդիրների բազայից կընտրենք ամեն աշխարհի
// 48 խնդիրը (դրա համար պլանը գրադարանում է. ներմուծող գործիքն էլ է այն օգտագործելու)։
public sealed record WorldPlan(
    int World,
    PiecePosition Square,
    char Chapter,
    int Theme,                         // ենթաթեմայի համարը գլխում (0…5), եզրափակիչում՝ -1
    PuzzleCategory Category,
    int RatingFrom,
    int RatingTo,
    IReadOnlyList<string> LichessThemes)
{
    public bool IsFinal => Theme < 0;
}

public static class UniversePlan
{
    private sealed record Chapter(char Letter, int RatingFrom, int RatingTo, PuzzleCategory Category, string[][] Themes, string[] FinalThemes);

    // Ամեն գլխի 6 ենթաթեման (շարքեր 2…7). ամեն ենթաթեմա՝ Lichess-ի մեկ կամ մի քանի թեմա։
    private static readonly Chapter[] Chapters =
    [
        new('A', 600, 800, PuzzleCategory.MateInOne,
            // Թագուհով, նավակով, թեթև խաղաքարերով մատերը Lichess-ում առանձին թեմա չունեն.
            // ներմուծելիս դրանք կզտենք ըստ այն խաղաքարի, որով արվում է մատային քայլը։
            [["mateIn1"], ["mateIn1"], ["mateIn1", "backRankMate"], ["mateIn1"], ["mateIn1"], ["mateIn1"]],
            ["mateIn1", "backRankMate"]),
        new('B', 800, 1000, PuzzleCategory.BestMove,
            [["hangingPiece"], ["fork"], ["pin"], ["skewer"], ["discoveredAttack"], ["doubleCheck"]],
            ["fork", "pin", "skewer", "hangingPiece"]),
        new('C', 1000, 1200, PuzzleCategory.MateInTwo,
            [["mateIn2", "sacrifice"], ["mateIn2", "backRankMate"], ["smotheredMate"], ["anastasiaMate"], ["arabianMate"], ["mateIn2"]],
            ["mateIn2"]),
        new('D', 1200, 1400, PuzzleCategory.BestMove,
            [["deflection"], ["attraction"], ["interference"], ["clearance"], ["xRayAttack"], ["capturingDefender"]],
            ["deflection", "attraction", "interference", "clearance"]),
        new('E', 1400, 1600, PuzzleCategory.BestMove,
            [["pawnEndgame"], ["promotion", "advancedPawn"], ["rookEndgame"], ["queenEndgame"], ["zugzwang"], ["underPromotion"]],
            ["endgame"]),
        new('F', 1600, 1800, PuzzleCategory.MateInThree,
            [["mateIn3"], ["bodenMate"], ["hookMate"], ["doubleBishopMate"], ["mateIn3", "doubleCheck"], ["mateIn3", "sacrifice"]],
            ["mateIn3"]),
        new('G', 1800, 2100, PuzzleCategory.BestMove,
            [["quietMove"], ["intermezzo"], ["defensiveMove"], ["trappedPiece"], ["attackingF2F7"], ["long"]],
            ["quietMove", "intermezzo", "defensiveMove"]),
        new('H', 2100, 2500, PuzzleCategory.BestMove,
            [["veryLong"], ["mateIn4", "mateIn5"], ["crushing"], ["sacrifice"], ["endgame"], ["mix"]],
            ["mix"]),
    ];

    public static IReadOnlyList<WorldPlan> Worlds { get; } = Build();

    public static WorldPlan ForWorld(int world) =>
        Worlds[Math.Clamp(world, 1, UniverseMap.WorldCount) - 1];

    private static List<WorldPlan> Build()
    {
        var worlds = new List<WorldPlan>(UniverseMap.WorldCount);

        for (int world = 1; world <= UniverseMap.WorldCount; world++)
        {
            PiecePosition square = UniverseMap.SquareOf(world);
            Chapter chapter = Chapters[square.Col];
            int rank = 8 - square.Row;            // 2…8
            int theme = rank == 8 ? -1 : rank - 2;

            // Գլխի վարկանիշը բաժանում ենք 7 հավասար քայլի. ամեն աշխարհը մի քիչ դժվար է նախորդից,
            // իսկ միջակայքերը մի փոքր իրար վրա են գալիս (+40), որ անցումները սահուն լինեն։
            int step = (chapter.RatingTo - chapter.RatingFrom) / 7;
            int from = RoundTo10(chapter.RatingFrom + step * (rank - 2));
            int to = RoundTo10(from + step + 40);

            worlds.Add(new WorldPlan(
                world,
                square,
                chapter.Letter,
                theme,
                chapter.Category,
                from,
                to,
                theme < 0 ? chapter.FinalThemes : chapter.Themes[theme]));
        }

        return worlds;
    }

    private static int RoundTo10(int value) => (int)Math.Round(value / 10.0) * 10;
}
