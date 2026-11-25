using ChessUniverse.Library.Daily;

namespace ChessUniverse.Library.Progress;

// Վիճակագրության էջի թվերը՝ հաշված իրադարձություններից։
//   Solved     — լուծված խնդիրներ զինվորի ճանապարհին (առանց թագուհով բաց թողածների);
//   Brilliant  — դրանցից «!!» (առաջին փորձից, առանց սխալի և օգնության);
//   DailyDays  — քանի օր է խաղացել օրվա խնդիրը, DailyFlawless — դրանցից առանց սխալի։
public sealed record ProgressStats(int Solved, int Brilliant, int DailyDays, int DailyFlawless, DailyStreak Streak)
{
    public static ProgressStats From(IReadOnlyList<ProgressEvent> events, DateOnly today)
    {
        // Կրկնակի լուծումները ProgressService-ը չի պահում, բայց TryAdd-ով ապահովագրվում ենք (հաշվվում է առաջին լուծումը)։
        var solved = new Dictionary<int, SolveGrade>();
        foreach (PuzzleSolved puzzle in events.OfType<PuzzleSolved>())
            solved.TryAdd(puzzle.PuzzleId, puzzle.Grade);

        DailyLog daily = DailyLog.Replay(events);

        return new ProgressStats(
            solved.Count,
            solved.Values.Count(grade => grade == SolveGrade.Brilliant),
            daily.Days.Count,
            daily.Days.Values.Count(result => result == DailyResult.Flawless),
            daily.Streak(today));
    }
}
