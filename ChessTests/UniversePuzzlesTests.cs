using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Lichess;
using ChessUniverse.Library.Progress;

namespace ChessTests;

public sealed class UniversePuzzlesTests
{
    [Fact]
    public void EveryWorld_Has48Puzzles()
    {
        Assert.True(UniversePuzzles.IsAvailable);

        for (int world = 1; world <= UniverseMap.WorldCount; world++)
            Assert.Equal(UniverseMap.PuzzlesPerWorld, UniversePuzzles.ForWorld(world).Count);
    }

    [Fact]
    public void EveryPuzzle_IsPlayableWithOurRules()
    {
        var broken = new List<int>();

        for (int world = 1; world <= UniverseMap.WorldCount; world++)
            broken.AddRange(UniversePuzzles.ForWorld(world).Where(p => !LichessPuzzleConverter.IsPlayable(p)).Select(p => p.Id));

        Assert.Empty(broken);
    }

    [Fact]
    public void Puzzles_HaveTheirWorldCategory_AndUniqueIds()
    {
        var ids = new HashSet<int>();

        for (int world = 1; world <= UniverseMap.WorldCount; world++)
        {
            foreach (ChessPuzzle puzzle in UniversePuzzles.ForWorld(world))
            {
                Assert.Equal(UniversePlan.ForWorld(world).Category, puzzle.Category);
                Assert.True(ids.Add(puzzle.Id));
                Assert.Same(puzzle, UniversePuzzles.Find(puzzle.Id));
            }
        }
    }

    [Fact]
    public void MateInOneWorld_EndsInCheckmate()
    {
        ChessPuzzle puzzle = UniversePuzzles.ForWorld(1)[0];
        Assert.Equal(PuzzleCategory.MateInOne, puzzle.Category);
        Assert.Single(puzzle.SolutionMoves);

        var game = new ChessGame();
        game.LoadPosition(puzzle.InitialBoard, puzzle.ActiveTurn, puzzle.PreviousMove);
        Assert.True(game.IsCheckmatingMove(puzzle.SolutionMoves[0]));
    }

    [Theory]
    [InlineData("e2e4", "E2", "E4", null)]
    [InlineData("a7a8q", "A7", "A8", PieceType.Queen)]
    [InlineData("b2b1n", "B2", "B1", PieceType.Knight)]
    public void Uci_IsParsed(string uci, string from, string to, PieceType? promotion)
    {
        MoveInfo move = LichessPuzzleConverter.ParseUci(uci);

        Assert.Equal(from, move.Start!.ToString());
        Assert.Equal(to, move.Target!.ToString());
        Assert.Equal(promotion, move.PromotionType);
    }
}
