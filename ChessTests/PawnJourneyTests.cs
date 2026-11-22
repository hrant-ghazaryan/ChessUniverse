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
    public void AssistedSolve_KeepsPawnInPlace()
    {
        PawnJourney journey = PawnJourney.Replay([Solved(1), Solved(2, SolveGrade.Assisted)]);

        Assert.Equal("A3", journey.SquareName);
        Assert.True(journey.IsSolved(2));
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
        List<ProgressEvent> events = [Solved(5, SolveGrade.Brilliant), new PawnPromoted(PieceType.Rook, T)];

        string json = JsonSerializer.Serialize(events);
        List<ProgressEvent> restored = JsonSerializer.Deserialize<List<ProgressEvent>>(json)!;

        Assert.Equal(events, restored);
        Assert.Contains("\"type\":\"solved\"", json);
    }
}
