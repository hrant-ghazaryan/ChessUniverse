using ChessUniverse.Library.Lichess;
using ChessUniverse.Library.Progress;

namespace ChessTests;

public sealed class PuzzleTypesTests
{
    private static readonly DateTime T = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void MatesByMoves_CoverWholeChapters()
    {
        Assert.Equal(7, PuzzleTypes.Find("Mate1")!.Worlds.Count);
        Assert.All(PuzzleTypes.Find("Mate2")!.Worlds, world => Assert.Equal('C', UniversePlan.ForWorld(world).Chapter));
        Assert.Equal([PuzzleTypes.WorldAt("H3")], PuzzleTypes.Find("Mate4")!.Worlds);
    }

    [Fact]
    public void ThemedTypes_UseOneWorldWithThatTheme()
    {
        WorldPlan fork = UniversePlan.ForWorld(Assert.Single(PuzzleTypes.Find("B3")!.Worlds));
        Assert.Equal(["fork"], fork.LichessThemes);

        WorldPlan smothered = UniversePlan.ForWorld(Assert.Single(PuzzleTypes.Find("C4")!.Worlds));
        Assert.Equal(["smotheredMate"], smothered.LichessThemes);
    }

    [Fact]
    public void ThemedTypes_NeverIncludeMixedOrFinalWorlds()
    {
        IEnumerable<WorldPlan> themed = PuzzleTypes.Sections
            .SelectMany(section => section.Groups)
            .SelectMany(group => group.Types)
            .SelectMany(type => type.Worlds)
            .Select(UniversePlan.ForWorld);

        Assert.All(themed, plan =>
        {
            Assert.False(plan.IsFinal);
            Assert.DoesNotContain("mix", plan.LichessThemes);
        });
    }

    [Fact]
    public void EveryThemedWorld_AppearsOnce()
    {
        List<string> keys = [.. PuzzleTypes.Sections.SelectMany(s => s.Groups).SelectMany(g => g.Types).Select(t => t.Key)];

        Assert.Equal(keys.Count, keys.Distinct().Count());
        // մատի ձևեր 5+5+5, տակտիկա 6+6+6+3, վերջնախաղ 7
        Assert.Equal(43, keys.Count);
    }

    [Fact]
    public void GroupRating_SpansItsWorlds()
    {
        PuzzleTypeGroup tactics = PuzzleTypes.Sections.Single(s => s.Section == PuzzleTypeSection.Tactics).Groups[0];

        Assert.Equal('B', tactics.Chapter);
        Assert.Equal(UniversePlan.ForWorld(PuzzleTypes.WorldAt("B2")).RatingFrom, tactics.RatingFrom);
        Assert.Equal(UniversePlan.ForWorld(PuzzleTypes.WorldAt("B7")).RatingTo, tactics.RatingTo);
    }

    [Fact]
    public void Results_KeepBestGrade_AndSeparateSkips()
    {
        PuzzleResults results = PuzzleResults.Replay(
        [
            new PuzzleSolved(1, SolveGrade.Good, T),
            new PuzzleSolved(1, SolveGrade.Brilliant, T),
            new PuzzleSolved(1, SolveGrade.Assisted, T),
            new PuzzleSkipped(2, 0, T),
            new PuzzleSkipped(3, 0, T),
            new PuzzleSolved(3, SolveGrade.Good, T),
        ]);

        Assert.Equal(SolveGrade.Brilliant, results.GradeOf(1));
        Assert.True(results.IsSkipped(2));
        Assert.False(results.IsSkipped(3));
        Assert.Equal(SolveGrade.Good, results.GradeOf(3));
        Assert.False(results.IsDone(4));
    }

    [Fact]
    public void Practice_NeverMovesThePawn()
    {
        var journey = new PawnJourney();
        int rank = journey.Rank;

        bool changed = journey.Apply(new PracticeSolved(UniversePuzzles.IdFor(30, 1), SolveGrade.Brilliant, T));

        Assert.False(changed);
        Assert.Equal(rank, journey.Rank);
        Assert.Equal(1, journey.World);
        Assert.False(journey.IsSolved(UniversePuzzles.IdFor(30, 1)));
    }

    [Fact]
    public void Practice_CountsInResults_AndBestGradeWins()
    {
        PuzzleResults results = PuzzleResults.Replay(
        [
            new PuzzleSolved(1, SolveGrade.Good, T),
            new PracticeSolved(1, SolveGrade.Brilliant, T),
            new PracticeSolved(2, SolveGrade.Good, T),
            new PracticeSolved(2, SolveGrade.Assisted, T),
        ]);

        Assert.Equal(SolveGrade.Good, results.GradeOf(1));
        Assert.Equal(SolveGrade.Brilliant, results.BestGradeOf(1));
        Assert.Equal(SolveGrade.Good, results.PracticeGradeOf(2));
        Assert.True(results.IsDone(2));
        Assert.Null(results.GradeOf(2));
    }

    [Fact]
    public void Practice_SurvivesJsonRoundTrip()
    {
        ProgressEvent original = new PracticeSolved(7, SolveGrade.Brilliant, T);

        string json = System.Text.Json.JsonSerializer.Serialize(original);
        var back = System.Text.Json.JsonSerializer.Deserialize<ProgressEvent>(json);

        Assert.Contains("\"practice\"", json);
        Assert.Equal(original, back);
    }
}
