using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;

namespace ChessUniverse.Library.Study;

// «Ուսուցում» ներդիրի ծրագիրը. ինչ դասեր կան, ինչ հերթականությամբ և ինչ բաժիններում։
//
// Կառուցվածքը.
//   - բաժին (StudySection). «Սկսնակների համար», «Սկզբնախաղեր», «Միջնախաղ», …;
//   - բաժնի ներսում՝ ենթախմբեր (StudyGroup), օր. սկսնակների «Տախտակ և խաղաքարեր», «Կանոններ», …
//     (փոքր բաժինները ունեն մեկ անանուն խումբ);
//   - խմբի ներսում՝ դասեր (StudyLesson)։ Դասը կարող է կապված լինել Տիեզերքի աշխարհի հետ
//     (PracticeWorld, օր. «C4»), որտեղ նույն թեմայով խնդիրներ կան՝ վարժվելու համար;
//   - բաժնի վերջում՝ եզրափակիչ. ներքին թեստ (Test), Տիեզերքի աշխարհ (World) կամ ոչինչ (None)։
//
// Հերթականությունը «զրոյից» է. առաջին բաժինը հենց սկզբից է սովորեցնում (խաղաքարերի քայլերը),
// իսկ հաջորդները հենվում են նախորդների վրա։ Տեքստերը (անուններ, նկարագրություններ) Mobile-ում են,
// բանալիներով. Study_Section_{Key}, Study_Group_{Key}, Study_Lesson_{Key} և Study_Lesson_{Key}_Sub։
public enum StudyFinalKind
{
    None,
    Test,
    World,
}

public sealed record StudyLesson(string Key, string? PracticeWorld = null)
{
    public bool HasPractice => PracticeWorld is not null;
}

public sealed record StudyGroup(string? Key, IReadOnlyList<StudyLesson> Lessons);

// Icon. բաժնի նշանը (խաղաքար), իսկ null՝ աստղ («Հետաքրքիր»)։
public sealed record StudySection(
    string Key,
    PieceType? Icon,
    IReadOnlyList<StudyGroup> Groups,
    StudyFinalKind Final,
    string? FinalWorld = null)
{
    public IEnumerable<StudyLesson> Lessons => Groups.SelectMany(group => group.Lessons);
}

public static class StudyCurriculum
{
    public static IReadOnlyList<StudySection> Sections { get; } =
    [
        new("Beginners", PieceType.Pawn,
        [
            new("Pieces",
            [
                L("Board"), L("Rook"), L("Bishop"), L("Queen"), L("King"), L("Knight"), L("Pawn"),
            ]),
            new("Rules",
            [
                L("Capture"), L("Check"), L("Mate"), L("Castling"), L("Promotion"), L("EnPassant"), L("Stalemate"),
            ]),
            new("FirstSteps",
            [
                L("Values"), L("Hanging", "B2"), L("MateInOne", "A2"), L("BackRank", "A4"), L("QueenMate"), L("RookMate"),
            ]),
        ], StudyFinalKind.Test),

        new("Openings", PieceType.Knight,
        [
            new("OpeningBasics",
            [
                L("OpeningPrinciples"), L("OpeningTraps"),
            ]),
            new("OpenGames",
            [
                L("Italian"), L("TwoKnights"), L("Spanish"), L("Scotch"), L("Petrov"), L("Philidor"), L("KingsGambit"), L("Vienna"),
            ]),
            new("SemiOpenGames",
            [
                L("Sicilian"), L("French"), L("CaroKann"), L("Scandinavian"), L("Alekhine"), L("Pirc"),
            ]),
            new("ClosedGames",
            [
                L("QueensGambit"), L("Slav"), L("Catalan"), L("London"), L("Dutch"),
            ]),
            new("IndianDefenses",
            [
                L("KingsIndian"), L("NimzoIndian"), L("QueensIndian"), L("Grunfeld"), L("Benoni"), L("Benko"),
            ]),
            new("FlankOpenings",
            [
                L("English"), L("RetiOpening"), L("KingsIndianAttack"), L("Bird"),
            ]),
        ], StudyFinalKind.Test),

        new("Middlegame", PieceType.Bishop,
        [
            new(null,
            [
                L("Plan"), L("Activity"), L("OpenFiles"), L("GoodBadBishop"),
                L("PawnStructure"), L("WeakSquares"), L("KingAttack"),
            ]),
        ], StudyFinalKind.Test),

        new("Tactics", PieceType.Knight,
        [
            new("BasicTactics",
            [
                L("Fork", "B3"), L("Pin", "B4"), L("Skewer", "B5"), L("Discovered", "B6"), L("DoubleCheck", "B7"),
            ]),
            new("AdvancedTactics",
            [
                L("Deflection", "D2"), L("Attraction", "D3"), L("Interference", "D4"), L("Clearance", "D5"),
                L("XRay", "D6"), L("Overloading", "D7"), L("Intermezzo", "G3"), L("QuietMove", "G2"),
            ]),
        ], StudyFinalKind.World, "D8"),

        new("Mates", PieceType.King,
        [
            new(null,
            [
                L("MateInTwo", "C2"), L("Smothered", "C4"), L("Anastasia", "C5"), L("Arabian", "C6"),
                L("MateInThree", "F2"), L("Boden", "F3"), L("Hook", "F4"), L("TwoBishops", "F5"),
            ]),
        ], StudyFinalKind.World, "C8"),

        new("Endgames", PieceType.King,
        [
            new(null,
            [
                L("Opposition", "E2"), L("SquareRule", "E2"), L("PawnToQueen", "E3"), L("LucenaPhilidor", "E4"),
                L("QueenEndgame", "E5"), L("Zugzwang", "E6"), L("Underpromotion", "E7"),
            ]),
        ], StudyFinalKind.World, "E8"),

        new("Interesting", null,
        [
            new("FamousGames",
            [
                L("OperaGame"), L("ImmortalGame"), L("GameOfTheCentury"), L("Petrosian"),
            ]),
            new("BeautifulPuzzles",
            [
                L("Reti"), L("Sacrifice", "H5"), L("LongCombination", "H2"),
            ]),
        ], StudyFinalKind.None),
    ];

    public static IEnumerable<StudyLesson> AllLessons => Sections.SelectMany(section => section.Lessons);

    public static int LessonCount => AllLessons.Count();

    public static StudySection? FindSection(string key) =>
        Sections.FirstOrDefault(section => section.Key == key);

    public static StudyLesson? FindLesson(string key) =>
        AllLessons.FirstOrDefault(lesson => lesson.Key == key);

    public static StudySection SectionOf(StudyLesson lesson) =>
        Sections.First(section => section.Lessons.Contains(lesson));

    // «C4» → Տիեզերքի աշխարհի համարը (17)։ Ծրագրի բոլոր վանդակները ստուգվում են թեստերով։
    public static int WorldOf(string square)
    {
        int file = char.ToUpperInvariant(square[0]) - 'A';
        int rank = square[1] - '0';
        return UniverseMap.WorldAt(new PiecePosition(8 - rank, file))
            ?? throw new ArgumentException($"{square} is not a world.", nameof(square));
    }

    private static StudyLesson L(string key, string? practiceWorld = null) => new(key, practiceWorld);
}
