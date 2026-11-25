using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Intro;
using ChessUniverse.Library.Lichess;
using ChessUniverse.Library.Progress;

namespace ChessUniverse.Library.Timed;

// «Ժամի դեմ» ռեժիմի խնդիրները։
//
// Հիմնական աղբյուրը Տիեզերքի խնդիրներն են (Lichess, տես UniversePuzzles)։ Արագ ռեժիմի համար
// վերցնում ենք միայն ԿԱՐՃ խնդիրները՝ խաղացողի առավելագույնը 2 քայլով (լուծման ≤ 3 կես-քայլ)։
//   - բարդացող ռեժիմներ (Ladder, 2 min, 3 min) — բոլոր բարդությունները (TimedRun-ը դրանք դասավորում է հեշտից դժվար);
//   - մնացածը — միայն հեշտ և միջին (Blitz-ում 2300 վարկանիշով խնդիր չպետք է ընկնի)։
// Եթե խնդիրների ֆայլը չկա, մնում են մեկնարկային էջի 16 մատերը (id-ները 9001-ից)։
public static class TimedPuzzles
{
    public const int FirstId = 9001;
    public const int MaxSolutionLength = 3;

    // Բոլոր կարճ խնդիրները (կամ 16 մատերը, եթե Տիեզերքի խնդիրները չկան)։
    public static IReadOnlyList<ChessPuzzle> All { get; } = Create();

    public static IReadOnlyList<ChessPuzzle> ForMode(TimedMode mode)
    {
        if (mode.Escalating)
            return All;

        List<ChessPuzzle> easier = [.. All.Where(puzzle => puzzle.Difficulty != PuzzleDifficulty.Hard)];
        return easier.Count > 0 ? easier : All;
    }

    private static List<ChessPuzzle> Create()
    {
        if (UniversePuzzles.IsAvailable)
        {
            List<ChessPuzzle> universe =
            [
                .. Enumerable.Range(1, UniverseMap.WorldCount)
                    .SelectMany(UniversePuzzles.ForWorld)
                    .Where(puzzle => puzzle.SolutionMoves.Count <= MaxSolutionLength),
            ];

            if (universe.Count > 0)
                return universe;
        }

        return IntroPuzzles();
    }

    private static List<ChessPuzzle> IntroPuzzles()
    {
        var puzzles = new List<ChessPuzzle>();

        for (int i = 0; i < IntroMates.All.Count; i++)
        {
            IntroMate mate = IntroMates.All[i];
            FenPosition position = FenNotation.ParsePosition(mate.Fen);

            puzzles.Add(new ChessPuzzle(
                id: FirstId + i,
                worldId: 1,
                levelNumber: i + 1,
                title: "Timed",
                initialBoard: position.Board,
                activeTurn: position.ActiveTurn,
                solutionMoves: [mate.Move]));
        }

        return puzzles;
    }
}
