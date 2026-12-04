using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Lichess;

namespace ChessTests;

public sealed class MoveNotationTests
{
    private static PiecePosition Sq(string name) => new(8 - (name[1] - '0'), name[0] - 'a');

    private static string San(string fen, string from, string to, PieceType? promotion = null)
    {
        FenPosition position = FenNotation.ParsePosition(fen);
        var move = new MoveInfo(Sq(from), Sq(to)) { PromotionType = promotion };
        return MoveNotation.ToSan(position.Board, move, position.ActiveTurn, position.PreviousMove, letters: true);
    }

    [Fact]
    public void QuietMoves()
    {
        const string start = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        Assert.Equal("e4", San(start, "e2", "e4"));
        Assert.Equal("Nf3", San(start, "g1", "f3"));
    }

    [Fact]
    public void CapturesChecksAndMates()
    {
        // Կլասիկ 8-րդ շարքի մատ. ♖e1×e8#
        Assert.Equal("Rxe8#", San("4n1k1/5ppp/8/8/8/8/5PPP/4R1K1 w - - 0 1", "e1", "e8"));

        // Շախ առանց մատի
        Assert.Equal("Re8+", San("6k1/8/8/8/8/8/5PPP/4R1K1 w - - 0 1", "e1", "e8"));

        // Զինվորի վերցնում. ֆայլը վերցնելուց առաջ
        Assert.Equal("exd5", San("4k3/8/8/3p4/4P3/8/8/4K3 w - - 0 1", "e4", "d5"));
    }

    [Theory]
    [InlineData(PieceType.Queen, "bxc8=Q#")]
    [InlineData(PieceType.Rook, "bxc8=R#")]
    [InlineData(PieceType.Knight, "bxc8=N")]
    public void Promotion(PieceType promotion, string expected) =>
        Assert.Equal(expected, San("2r3k1/KP3ppp/8/2n3P1/7P/8/8/8 w - - 0 1", "b7", "c8", promotion));

    [Fact]
    public void Disambiguation_ByFile_ThenByRank()
    {
        // Երկու նավակ նույն շարքում → ֆայլ
        Assert.Equal("Rad1", San("4k3/8/8/8/8/8/8/R4RK1 w - - 0 1", "a1", "d1"));

        // Երկու նավակ նույն ֆայլում → շարք
        Assert.Equal("R1a4", San("4k3/R7/8/8/8/8/8/R5K1 w - - 0 1", "a1", "a4"));
    }

    [Fact]
    public void Castling()
    {
        const string fen = "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1";

        Assert.Equal("O-O", San(fen, "e1", "g1"));
        Assert.Equal("O-O-O", San(fen, "e1", "c1"));
    }

    [Fact]
    public void Figurines_AreUsedByDefault()
    {
        FenPosition position = FenNotation.ParsePosition("4n1k1/5ppp/8/8/8/8/5PPP/4R1K1 w - - 0 1");
        string san = MoveNotation.ToSan(position.Board, new MoveInfo(Sq("e1"), Sq("e8")), PieceColor.White, null);

        Assert.StartsWith("♖", san);
        Assert.EndsWith("xe8#", san);
    }
}

public sealed class SolutionReplayTests
{
    [Fact]
    public void Build_ReplaysEveryMove_WithBoardsAndNotation()
    {
        ChessPuzzle puzzle = UniversePuzzles.Find(100325)!;   // A4 #25. b7×c8=Q#

        IReadOnlyList<ReplayStep> steps = SolutionReplay.Build(puzzle, letters: true);

        ReplayStep only = Assert.Single(steps);
        Assert.Equal("bxc8=Q#", only.San);
        Assert.True(only.ByPlayer);
        Assert.Equal(PieceType.Queen, only.BoardAfter[only.Move.Target!]?.Type);
        Assert.Equal(PieceType.Pawn, puzzle.InitialBoard[only.Move.Start!]?.Type);   // խնդիրը չի փոխվել
    }

    [Fact]
    public void AlternativeMates_ListsTheRookPromotion()
    {
        ChessPuzzle puzzle = UniversePuzzles.Find(100325)!;

        Assert.Equal(["bxc8=R#"], SolutionReplay.AlternativeMates(puzzle, letters: true));
    }

    [Fact]
    public void MultiMovePuzzle_AlternatesSides_AndEndsAtTheFinalPosition()
    {
        ChessPuzzle puzzle = Enumerable.Range(1, 56)
            .SelectMany(world => ChessUniverse.Library.Progress.UniverseMap.IsWorld(world) ? UniversePuzzles.ForWorld(world) : [])
            .First(p => p.SolutionMoves.Count >= 3);

        IReadOnlyList<ReplayStep> steps = SolutionReplay.Build(puzzle);

        Assert.Equal(puzzle.SolutionMoves.Count, steps.Count);
        for (int i = 0; i < steps.Count; i++)
            Assert.Equal(i % 2 == 0, steps[i].ByPlayer);

        // Նույն վերջնական դիրքը, ինչ խաղալով սեսիայում։
        var session = new ChessPuzzleSession(puzzle);
        foreach (MoveInfo move in puzzle.SolutionMoves.Where((_, i) => i % 2 == 0))
        {
            PuzzleMoveResult result = session.TryMove(new MoveInfo(move));
            if (result.Status == PuzzleMoveStatus.PromotionRequired)
                session.PromotePawn(move.PromotionType!.Value);
        }

        Assert.True(session.IsCompleted);
        Assert.Equal(FenNotation.ToBoardPlacement(session.Board), FenNotation.ToBoardPlacement(steps[^1].BoardAfter));
    }
}
