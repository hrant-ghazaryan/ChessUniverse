using ChessUniverse.Library.Intro;

namespace ChessUniverse.Library.Timed;

// «Ժամի դեմ» ռեժիմի խնդիրները։
//
// ՆԱԽՆԱԿԱՆ ՏԱՐԲԵՐԱԿ. առայժմ վերցնում ենք մեկնարկային էջի 16 ստուգված մատը մեկ քայլից։
// 30 վայրկյանի համար սա բավական է, իսկ իսկական բազան (Lichess) կավելացնենք հետո։
public static class TimedPuzzles
{
    // Id-ները 9001-ից են, որ չխառնվեն աշխարհների խնդիրների հետ։
    public const int FirstId = 9001;

    public static IReadOnlyList<ChessPuzzle> All { get; } = Create();

    private static List<ChessPuzzle> Create()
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
