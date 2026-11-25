using System.Text.Json;
using ChessUniverse.Library.Daily;
using ChessUniverse.Library.Progress;

namespace ChessTests;

public sealed class MonthSealTests
{
    private static readonly DateTime T = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    // 2026-11-23-ը երկուշաբթի է։
    private static readonly DateOnly Monday = new(2026, 11, 23);

    private static DateOnly Day(int offsetFromMonday) => Monday.AddDays(offsetFromMonday);

    private static DailyPlayed Solved(DateOnly day, DailyResult result = DailyResult.Solved) => new(day, result, T);

    private static DailyLog Log(IEnumerable<DateOnly> days, DailyResult result = DailyResult.Solved) =>
        DailyLog.Replay(days.Select(day => Solved(day, result)).ToList());

    private static IEnumerable<DateOnly> NovemberDays(int first, int last) =>
        Enumerable.Range(first, last - first + 1).Select(d => new DateOnly(2026, 11, d));

    [Theory]
    [InlineData(0, SealTier.None)]
    [InlineData(9, SealTier.None)]
    [InlineData(10, SealTier.Bronze)]
    [InlineData(19, SealTier.Bronze)]
    [InlineData(20, SealTier.Silver)]
    [InlineData(29, SealTier.Silver)]
    [InlineData(30, SealTier.Gold)]
    public void Tier_FollowsSolvedDays(int solved, SealTier expected)
    {
        Assert.Equal(expected, MonthSeal.TierFor(solved, daysInMonth: 30));
    }

    [Fact]
    public void Gold_InFebruary_NeedsAllDaysOfThatMonth()
    {
        Assert.Equal(SealTier.Gold, new MonthSeal(2026, 2, 28).Tier);
        Assert.Equal(SealTier.Silver, new MonthSeal(2026, 2, 27).Tier);
    }

    [Fact]
    public void Seal_CountsOnlySolvedDays_NotPlayedOnly()
    {
        DailyLog log = DailyLog.Replay(
        [
            Solved(new DateOnly(2026, 11, 1), DailyResult.Played),
            Solved(new DateOnly(2026, 11, 2), DailyResult.Solved),
            Solved(new DateOnly(2026, 11, 3), DailyResult.Flawless),
            Solved(new DateOnly(2026, 10, 31), DailyResult.Flawless),   // ուրիշ ամիս
        ]);

        Assert.Equal(2, log.Seal(2026, 11).SolvedDays);
    }

    [Fact]
    public void BronzeDay_IsTheTenthSolvedDayOfTheMonth()
    {
        DailyLog log = Log(NovemberDays(1, 15));

        Assert.Equal([new DateOnly(2026, 11, 10)], log.BronzeDays());
    }

    [Fact]
    public void BestTierForMonth_KeepsSilverFromAnEarlierYear()
    {
        var days = Enumerable.Range(1, 20).Select(d => new DateOnly(2025, 11, d))
            .Concat(Enumerable.Range(1, 3).Select(d => new DateOnly(2026, 11, d)));

        Assert.Equal(SealTier.Silver, Log(days).BestTierForMonth(11));
        Assert.Equal(SealTier.None, Log(days).BestTierForMonth(12));
    }

    [Fact]
    public void Reserve_SavesSecondMissInTheSameWeek()
    {
        // Երկ–Երք խաղացած, Չրք բաց (շաբաթվա սառեցում), Հնգ խաղացած, Ուրբ բաց (պահեստային), Շբթ խաղացած։
        DailyStreak streak = DailyStreak.Compute(
            [Day(0), Day(1), Day(3), Day(5)], today: Day(5), reserveEarnedDays: [Day(-3)]);

        Assert.Equal(4, streak.Current);
        Assert.Equal([Day(2), Day(4)], streak.FrozenDays.Order());
        Assert.Equal([Day(4)], streak.ReserveDays!);
        Assert.Equal(0, streak.Reserves);
    }

    [Fact]
    public void WeeklyFreeze_IsSpentBeforeTheReserve()
    {
        DailyStreak streak = DailyStreak.Compute(
            [Day(0), Day(2)], today: Day(2), reserveEarnedDays: [Day(-3)]);

        Assert.Equal(2, streak.Current);
        Assert.Empty(streak.ReserveDays!);
        Assert.Equal(1, streak.Reserves);
    }

    [Fact]
    public void Reserve_CannotSaveADayBeforeItWasEarned()
    {
        // Չրք-ն ու Ուրբ-ը բաց են. շաբաթվանը փրկում է Չրք-ը, իսկ պահեստայինը ստացվել է միայն Ուրբ-ին,
        // դրա համար Ուրբ-ը (նույն օրը) արդեն չի փրկվում, և շարքը կոտրվում է։
        DailyStreak streak = DailyStreak.Compute(
            [Day(0), Day(1), Day(3), Day(5)], today: Day(5), reserveEarnedDays: [Day(4)]);

        Assert.Equal(1, streak.Current);
        Assert.Empty(streak.ReserveDays!);
    }

    [Fact]
    public void Reserve_EarnedToday_IsAlreadyCounted()
    {
        DailyStreak streak = DailyStreak.Compute([Day(0)], today: Day(0), reserveEarnedDays: [Day(0)]);

        Assert.Equal(1, streak.Reserves);
    }

    [Fact]
    public void Reserves_AreCappedAtTwo()
    {
        DailyStreak streak = DailyStreak.Compute(
            [Day(-2), Day(-1), Day(0)], today: Day(0), reserveEarnedDays: [Day(-2), Day(-1), Day(0)]);

        Assert.Equal(DailyStreak.MaxReserves, streak.Reserves);
    }

    [Fact]
    public void Reserve_IsNotSpentWithoutAStreak()
    {
        // -19-ը փրկում է շաբաթվանը, -18-ին պահեստային դեռ չկա, և շարքը կոտրվում է։ Պահեստայինը
        // գալիս է -14-ից, բայց շարք չկա, դրա համար այն չի ծախսվում և մնում է։
        DailyStreak streak = DailyStreak.Compute(
            [Day(-20), Day(0)], today: Day(0), reserveEarnedDays: [Day(-15)]);

        Assert.Equal(1, streak.Current);
        Assert.Equal(1, streak.Reserves);
    }

    [Fact]
    public void Log_KeepsPuzzleIdOfTheDay()
    {
        DailyLog log = DailyLog.Replay(
        [
            new DailyPlayed(Day(0), DailyResult.Played, T, PuzzleId: 42),
            new DailyPlayed(Day(0), DailyResult.Flawless, T, PuzzleId: 42),
            new DailyPlayed(Day(1), DailyResult.Solved, T),
        ]);

        Assert.Equal(42, log.PuzzleOn(Day(0)));
        Assert.Null(log.PuzzleOn(Day(1)));
    }

    [Fact]
    public void OldJson_WithoutPuzzleId_StillLoads()
    {
        const string json = """[{"type":"daily","Day":"2026-11-23","Result":2,"AtUtc":"2026-11-23T10:00:00Z"}]""";

        var events = JsonSerializer.Deserialize<List<ProgressEvent>>(json)!;

        DailyPlayed daily = Assert.IsType<DailyPlayed>(Assert.Single(events));
        Assert.Null(daily.PuzzleId);
        Assert.Equal(DailyResult.Flawless, daily.Result);
    }
}
