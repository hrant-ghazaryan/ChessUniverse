using ChessUniverse.Library;
using ChessUniverse.Library.Enums;

namespace ChessTests;

public sealed class PuzzleTransformTests
{
    private static IReadOnlyList<ChessPuzzle> AllPuzzles =>
        PuzzleCatalog.Worlds.SelectMany(world => world.Puzzles).ToList();

    public static TheoryData<int> PuzzleIds()
    {
        var data = new TheoryData<int>();
        foreach (ChessPuzzle puzzle in AllPuzzles)
            data.Add(puzzle.Id);
        return data;
    }

    // Կատալոգի ամեն խնդիր (այդ թվում փորձնական աշխարհներինը) պետք է լուծելի լինի իր լուծումով։
    [Theory]
    [MemberData(nameof(PuzzleIds))]
    public void CatalogPuzzle_IsSolvableWithItsSolution(int puzzleId)
    {
        ChessPuzzle puzzle = AllPuzzles.Single(p => p.Id == puzzleId);

        Assert.Equal(PuzzleMoveStatus.Completed, PlaySolution(puzzle));
    }

    [Fact]
    public void PuzzleIds_AreUniqueAcrossWorlds()
    {
        Assert.Equal(AllPuzzles.Count, AllPuzzles.Select(p => p.Id).Distinct().Count());
    }

    // Ամեն խնդիր պետք է լուծելի լինի նաև մյուս կողմով. խաղում ենք լուծման
    // խաղացողի քայլերը (զույգ ինդեքսներ), իսկ հակառակորդի պատասխանները սեսիան ինքն է անում։
    [Theory]
    [MemberData(nameof(PuzzleIds))]
    public void SwappedPuzzle_IsSolvableWithMirroredSolution(int puzzleId)
    {
        ChessPuzzle original = AllPuzzles.Single(p => p.Id == puzzleId);
        ChessPuzzle swapped = PuzzleTransform.SwapColors(original);

        Assert.Equal(ChessRules.Opposite(original.ActiveTurn), swapped.ActiveTurn);
        Assert.Equal(PuzzleMoveStatus.Completed, PlaySolution(swapped));
    }

    [Theory]
    [MemberData(nameof(PuzzleIds))]
    public void SwappingTwice_ReturnsTheOriginalPosition(int puzzleId)
    {
        ChessPuzzle original = AllPuzzles.Single(p => p.Id == puzzleId);
        ChessPuzzle twice = PuzzleTransform.SwapColors(PuzzleTransform.SwapColors(original));

        Assert.Equal(
            FenNotation.ToBoardPlacement(original.InitialBoard),
            FenNotation.ToBoardPlacement(twice.InitialBoard));
        Assert.Equal(original.ActiveTurn, twice.ActiveTurn);
        Assert.Equal(original.SolutionMoves, twice.SolutionMoves);
    }

    [Fact]
    public void Mirror_KeepsFileAndFlipsRank()
    {
        PiecePosition h5 = PiecePosition.Parse("h5");

        Assert.Equal(PiecePosition.Parse("h4"), PuzzleTransform.Mirror(h5));
    }

    [Fact]
    public void ForSide_ReturnsSameObject_WhenSideAlreadyMatches()
    {
        ChessPuzzle puzzle = AllPuzzles.First();

        Assert.Same(puzzle, PuzzleTransform.ForSide(puzzle, puzzle.ActiveTurn));
        Assert.NotSame(puzzle, PuzzleTransform.ForSide(puzzle, ChessRules.Opposite(puzzle.ActiveTurn)));
    }

    [Fact]
    public void SwapColors_KeepsCastlingRights()
    {
        ChessBoard board = FenNotation.ParsePosition("r3k2r/8/8/8/8/8/8/R3K2R w K - 0 1").Board;

        ChessBoard swapped = PuzzleTransform.SwapColors(board);

        // Սպիտակի «K» իրավունքը դառնում է սևի «k» իրավունք։
        Assert.Equal("r3k2r/8/8/8/8/8/8/R3K2R b k - 0 1",
            FenNotation.ToFen(swapped, PieceColor.Black));
    }

    private static PuzzleMoveStatus PlaySolution(ChessPuzzle puzzle)
    {
        var session = new ChessPuzzleSession(puzzle);
        PuzzleMoveStatus status = PuzzleMoveStatus.InvalidMove;

        for (int i = 0; i < puzzle.SolutionMoves.Count; i += 2)
            status = session.TryMove(puzzle.SolutionMoves[i]).Status;

        return status;
    }
}
