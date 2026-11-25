using ChessUniverse.Library.Progress;

namespace ChessUniverse.Library.Daily;

// Օրվա խնդիրների պատմությունը. ամեն օրվա լավագույն արդյունքը։
// Կառուցվում է նույն իրադարձությունների ցուցակից, ինչ PawnJourney-ն (DailyPlayed-ները)։
public sealed class DailyLog
{
    private readonly Dictionary<DateOnly, DailyResult> _days = [];

    public IReadOnlyDictionary<DateOnly, DailyResult> Days => _days;

    public static DailyLog Replay(IEnumerable<ProgressEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);

        var log = new DailyLog();
        foreach (DailyPlayed daily in events.OfType<DailyPlayed>())
            log.Apply(daily);

        return log;
    }

    // true, եթե գրառումը լավացրեց օրվա արդյունքը (օր. Played → Flawless)։ Վատթարը չի փոխարինում լավին։
    public bool Apply(DailyPlayed daily)
    {
        if (_days.TryGetValue(daily.Day, out DailyResult current) && current >= daily.Result)
            return false;

        _days[daily.Day] = daily.Result;
        return true;
    }

    public DailyResult? ResultOn(DateOnly day) => _days.TryGetValue(day, out DailyResult result) ? result : null;

    public DailyStreak Streak(DateOnly today) => DailyStreak.Compute(_days.Keys, today);
}
