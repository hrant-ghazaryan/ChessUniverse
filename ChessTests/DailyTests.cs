using System.Text.Json;
using ChessUniverse.Library.Daily;
using ChessUniverse.Library.Progress;

namespace ChessTests;

public sealed class DailyTests
{
    private static readonly DateTime T = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    // 2026-11-23-ը երկուշաբթի է։
    private static readonly DateOnly Monday = new(2026, 11, 23);

    private static DateOnly Day(int offsetFromMonday) => Monday.AddDays(offsetFromMonday);

    private static DailyStreak Streak(DateOnly today, params int[] playedOffsets) =>
        DailyStreak.Compute(playedOffsets.Select(Day), today);

    [Fact]
    public void NoGames_NoStreak()
    {
        DailyStreak streak = Streak(Day(3));

        Assert.Equal(0, streak.Current);
        Assert.Equal(0, streak.Longest);
        Assert.True(streak.FreezeAvailable);
    }

    [Fact]
    public void ConsecutiveDays_CountUp()
    {
        Assert.Equal(3, Streak(Day(2), 0, 1, 2).Current);
    }

    [Fact]
    public void TodayNotPlayedYet_DoesNotBreakTheStreak()
    {
        DailyStreak streak = Streak(Day(3), 0, 1, 2);

        Assert.Equal(3, streak.Current);
        Assert.Empty(streak.FrozenDays);
    }

    [Fact]
    public void OneMissedDay_IsFrozenAutomatically()
    {
        DailyStreak streak = Streak(Day(3), 0, 1, 3);

        Assert.Equal(3, streak.Current);                 // սառեցված օրը չի ավելացնում
        Assert.Contains(Day(2), streak.FrozenDays);
        Assert.False(streak.FreezeAvailable);
    }

    [Fact]
    public void SecondMissedDayInTheSameWeek_BreaksTheStreak()
    {
        DailyStreak streak = Streak(Day(5), 0, 2, 4, 5);

        Assert.Equal(2, streak.Current);                 // Day(1)-ը սառեցված էր, Day(3)-ը կոտրեց
        Assert.Equal(2, streak.Longest);
    }

    [Fact]
    public void TwoMissedDaysInARow_BreakTheStreak()
    {
        Assert.Equal(1, Streak(Day(3), 0, 3).Current);
    }

    [Fact]
    public void FreezeComesBackOnMonday()
    {
        // կիրակի բաց թողած (սառեցված), հաջորդ շաբաթվա չորեքշաբթի նորից բաց թողած (նոր սառեցում)
        DailyStreak streak = Streak(Day(10), 4, 5, 7, 8, 10);

        Assert.Equal(5, streak.Current);
        Assert.Equal([Day(6), Day(9)], streak.FrozenDays.Order());
    }

    [Fact]
    public void Longest_IsRemembered()
    {
        DailyStreak streak = Streak(Day(10), 0, 1, 2, 3, 6, 7, 10);

        Assert.Equal(1, streak.Current);
        Assert.Equal(4, streak.Longest);
    }

    [Fact]
    public void DailyLog_KeepsTheBestResultOfTheDay()
    {
        DailyLog log = DailyLog.Replay(
        [
            new DailyPlayed(Day(0), DailyResult.Flawless, T),
            new DailyPlayed(Day(0), DailyResult.Played, T),
            new DailyPlayed(Day(1), DailyResult.Played, T),
            new DailyPlayed(Day(1), DailyResult.Solved, T),
        ]);

        Assert.Equal(DailyResult.Flawless, log.ResultOn(Day(0)));
        Assert.Equal(DailyResult.Solved, log.ResultOn(Day(1)));
        Assert.Null(log.ResultOn(Day(2)));
    }

    [Fact]
    public void DailyGame_DoesNotMoveThePawn()
    {
        PawnJourney journey = PawnJourney.Replay([new DailyPlayed(Day(0), DailyResult.Flawless, T)]);

        Assert.Equal("A2", journey.SquareName);
    }

    [Fact]
    public void DailyEvent_SurvivesJsonRoundTrip()
    {
        List<ProgressEvent> events = [new DailyPlayed(Day(2), DailyResult.Solved, T)];

        string json = JsonSerializer.Serialize(events);
        List<ProgressEvent> back = JsonSerializer.Deserialize<List<ProgressEvent>>(json)!;

        Assert.Equal(events, back);
        Assert.Contains("\"daily\"", json);
    }

    [Fact]
    public void DailyIndex_IsStableAndInRange()
    {
        int first = DailyPuzzles.Index(Day(0), 'A', 336);

        Assert.Equal(first, DailyPuzzles.Index(Day(0), 'A', 336));
        Assert.InRange(first, 0, 335);

        // տարբեր օրերը (մեծ մասամբ) տարբեր խնդիրներ են
        int distinct = Enumerable.Range(0, 30).Select(i => DailyPuzzles.Index(Day(i), 'A', 336)).Distinct().Count();
        Assert.True(distinct > 25);
    }

    [Fact]
    public void Stats_CountSolvedBrilliantAndDaily()
    {
        ProgressStats stats = ProgressStats.From(
        [
            new PuzzleSolved(1, SolveGrade.Brilliant, T),
            new PuzzleSolved(2, SolveGrade.Good, T),
            new PuzzleSkipped(3, 0, T),
            new DailyPlayed(Day(0), DailyResult.Flawless, T),
            new DailyPlayed(Day(1), DailyResult.Played, T),
        ], Day(1));

        Assert.Equal(2, stats.Solved);
        Assert.Equal(1, stats.Brilliant);
        Assert.Equal(2, stats.DailyDays);
        Assert.Equal(1, stats.DailyFlawless);
        Assert.Equal(2, stats.Streak.Current);
    }
}
