using System.Text.Json;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;

namespace ChessTests;

public sealed class PawnJourneyTests
{
    private static readonly DateTime T = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static PuzzleSolved Solved(int id, SolveGrade grade = SolveGrade.Good) => new(id, grade, T);

    [Fact]
    public void NewPlayer_StartsOnA2InWorldOne()
    {
        var journey = new PawnJourney();

        Assert.Equal(1, journey.World);
        Assert.Equal("A2", journey.SquareName);
        Assert.Equal(6, journey.StepsToPromotion);
    }

    [Fact]
    public void SolvedPuzzle_MovesPawnOneStep()
    {
        PawnJourney journey = PawnJourney.Replay([Solved(1)]);

        Assert.Equal("A3", journey.SquareName);
    }

    [Fact]
    public void BrilliantSolveFromStart_IsADoubleStep()
    {
        PawnJourney journey = PawnJourney.Replay([Solved(1, SolveGrade.Brilliant)]);

        Assert.Equal("A4", journey.SquareName);
    }

    [Fact]
    public void BrilliantSolveAwayFromStart_IsASingleStep()
    {
        PawnJourney journey = PawnJourney.Replay([Solved(1), Solved(2, SolveGrade.Brilliant)]);

        Assert.Equal("A4", journey.SquareName);
    }

    [Fact]
    public void AssistedSolve_MovesPawnAndCountsHints()
    {
        PawnJourney journey = PawnJourney.Replay([Solved(1), new PuzzleSolved(2, SolveGrade.Assisted, T, HintsUsed: 2)]);

        Assert.Equal("A4", journey.SquareName);
        Assert.True(journey.IsSolved(2));
        Assert.Equal(2, journey.HintsOnFile);
    }

    [Fact]
    public void AssistedSolveFromStart_IsNeverADoubleStep()
    {
        PawnJourney journey = PawnJourney.Replay([new PuzzleSolved(1, SolveGrade.Assisted, T, HintsUsed: 1)]);

        Assert.Equal("A3", journey.SquareName);
    }

    [Fact]
    public void OldAssistedEvent_WithoutHintCount_CountsAsOneHint()
    {
        PawnJourney journey = PawnJourney.Replay([Solved(1, SolveGrade.Assisted)]);

        Assert.Equal(1, journey.HintsOnFile);
    }

    [Fact]
    public void SkippedPuzzle_MovesPawnAndCountsQueenAsHint()
    {
        PawnJourney journey = PawnJourney.Replay([new PuzzleSkipped(1, HintsUsed: 1, T)]);

        Assert.Equal("A3", journey.SquareName);
        Assert.True(journey.IsSolved(1));
        Assert.Equal(2, journey.HintsOnFile);
    }

    [Theory]
    [InlineData(0, new[] { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight })]
    [InlineData(1, new[] { PieceType.Rook, PieceType.Bishop, PieceType.Knight })]
    [InlineData(2, new[] { PieceType.Bishop, PieceType.Knight })]
    [InlineData(5, new[] { PieceType.Bishop, PieceType.Knight })]
    public void AllowedPromotions_DependOnHints(int hints, PieceType[] expected)
    {
        Assert.Equal(expected, PawnJourney.PromotionsFor(hints));
    }

    [Fact]
    public void ForbiddenPromotion_IsRejected()
    {
        var events = new List<ProgressEvent> { new PuzzleSolved(1, SolveGrade.Assisted, T, HintsUsed: 1) };
        events.AddRange(Enumerable.Range(2, 5).Select(id => (ProgressEvent)Solved(id)));

        PawnJourney journey = PawnJourney.Replay(events);
        Assert.True(journey.IsAwaitingPromotion);

        Assert.False(journey.Apply(new PawnPromoted(PieceType.Queen, T)));
        Assert.True(journey.Apply(new PawnPromoted(PieceType.Rook, T)));
    }

    [Fact]
    public void Promotion_ResetsHintsForTheNextFile()
    {
        var events = new List<ProgressEvent> { new PuzzleSkipped(1, HintsUsed: 3, T) };
        events.AddRange(Enumerable.Range(2, 5).Select(id => (ProgressEvent)Solved(id)));
        events.Add(new PawnPromoted(PieceType.Knight, T));

        PawnJourney journey = PawnJourney.Replay(events);

        Assert.Equal("B2", journey.SquareName);
        Assert.Equal(0, journey.HintsOnFile);
        Assert.Equal(4, journey.AllowedPromotions.Count);
    }

    [Fact]
    public void HintPieces_BeforeFirstPromotion_AreAllFour()
    {
        PawnJourney journey = PawnJourney.Replay([Solved(1)]);

        Assert.Equal(4, journey.HintPieces.Count);
    }

    [Fact]
    public void HintPieces_OnNextFile_AreOnlyThePromotedPiece()
    {
        var events = Enumerable.Range(1, 6).Select(id => (ProgressEvent)Solved(id))
            .Append(new PawnPromoted(PieceType.Bishop, T));

        PawnJourney journey = PawnJourney.Replay(events);

        Assert.Equal([PieceType.Bishop], journey.HintPieces);
    }

    [Fact]
    public void HintPiece_CanBeUsedOncePerFile()
    {
        var events = Enumerable.Range(1, 6).Select(id => (ProgressEvent)Solved(id))
            .Append(new PawnPromoted(PieceType.Rook, T))
            .Append(new HintTaken(101, PieceType.Rook, T));

        PawnJourney journey = PawnJourney.Replay(events);

        Assert.True(journey.IsHintPieceUsed(PieceType.Rook));
        Assert.Empty(journey.AvailableHintPieces);
        Assert.False(journey.Apply(new HintTaken(102, PieceType.Rook, T)));
    }

    [Fact]
    public void UsedHintPieces_ResetOnPromotion()
    {
        var events = new List<ProgressEvent> { new HintTaken(1, PieceType.Knight, T) };
        events.AddRange(Enumerable.Range(1, 6).Select(id => (ProgressEvent)Solved(id)));
        events.Add(new PawnPromoted(PieceType.Knight, T));

        PawnJourney journey = PawnJourney.Replay(events);

        Assert.Equal([PieceType.Knight], journey.AvailableHintPieces);
    }

    [Fact]
    public void HintTaken_CountsEvenIfThePuzzleIsLeftUnsolved()
    {
        PawnJourney journey = PawnJourney.Replay([new HintTaken(1, PieceType.Knight, T)]);

        Assert.Equal(1, journey.HintsOnFile);
        Assert.DoesNotContain(PieceType.Queen, journey.AllowedPromotions);
    }

    [Fact]
    public void SolvingAfterRecordedHint_DoesNotCountItTwice()
    {
        PawnJourney journey = PawnJourney.Replay(
        [
            new HintTaken(1, PieceType.Knight, T),
            new PuzzleSolved(1, SolveGrade.Assisted, T, HintsUsed: 1),
        ]);

        Assert.Equal(1, journey.HintsOnFile);
        Assert.Equal("A3", journey.SquareName);
    }

    [Fact]
    public void QueenSkip_UsesTheQueen()
    {
        PawnJourney journey = PawnJourney.Replay([new PuzzleSkipped(1, HintsUsed: 0, T)]);

        Assert.True(journey.IsHintPieceUsed(PieceType.Queen));
        Assert.DoesNotContain(PieceType.Queen, journey.AvailableHintPieces);
    }

    [Fact]
    public void SolvingTheSamePuzzleAgain_DoesNotMovePawn()
    {
        PawnJourney journey = PawnJourney.Replay([Solved(1), Solved(1), Solved(1)]);

        Assert.Equal("A3", journey.SquareName);
    }

    [Fact]
    public void PawnStopsOnEighthRank_AndWaitsForPromotion()
    {
        PawnJourney journey = PawnJourney.Replay(Enumerable.Range(1, 10).Select(id => Solved(id)));

        Assert.Equal("A8", journey.SquareName);
        Assert.True(journey.IsAwaitingPromotion);
    }

    [Fact]
    public void Promotion_StartsNextPawnOnNextFile()
    {
        var events = Enumerable.Range(1, 6).Select(id => (ProgressEvent)Solved(id))
            .Append(new PawnPromoted(PieceType.Knight, T));

        PawnJourney journey = PawnJourney.Replay(events);

        Assert.Equal("B2", journey.SquareName);
        Assert.Equal([PieceType.Knight], journey.Promotions);
    }

    [Fact]
    public void PromotionBeforeEighthRank_IsIgnored()
    {
        PawnJourney journey = PawnJourney.Replay([Solved(1), new PawnPromoted(PieceType.Queen, T)]);

        Assert.Equal("A3", journey.SquareName);
        Assert.Empty(journey.Promotions);
    }

    [Fact]
    public void EightPromotions_OpenTheNextWorld()
    {
        var events = new List<ProgressEvent>();
        int id = 1;

        for (int file = 0; file < 8; file++)
        {
            for (int step = 0; step < 6; step++)
                events.Add(Solved(id++));

            events.Add(new PawnPromoted(PieceType.Queen, T));
        }

        PawnJourney journey = PawnJourney.Replay(events);

        Assert.Equal(2, journey.World);
        Assert.Equal("A2", journey.SquareName);
        Assert.Empty(journey.Promotions);

        IReadOnlyList<PieceType> firstWorld = Assert.Single(journey.CompletedWorlds);
        Assert.Equal(8, firstWorld.Count);
        Assert.All(firstWorld, piece => Assert.Equal(PieceType.Queen, piece));
    }

    [Fact]
    public void Events_SurviveJsonRoundTrip()
    {
        List<ProgressEvent> events =
        [
            Solved(5, SolveGrade.Brilliant),
            new PuzzleSolved(6, SolveGrade.Assisted, T, HintsUsed: 2),
            new PuzzleSkipped(7, HintsUsed: 1, T),
            new HintTaken(8, PieceType.Bishop, T),
            new PawnPromoted(PieceType.Rook, T),
        ];

        string json = JsonSerializer.Serialize(events);
        List<ProgressEvent> restored = JsonSerializer.Deserialize<List<ProgressEvent>>(json)!;

        Assert.Equal(events, restored);
        Assert.Contains("\"type\":\"solved\"", json);
    }
}
