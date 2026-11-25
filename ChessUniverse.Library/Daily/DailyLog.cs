using ChessUniverse.Library.Progress;

namespace ChessUniverse.Library.Daily;

// Օրվա խնդիրների պատմությունը. ամեն օրվա լավագույն արդյունքը և խաղացած խնդրի համարը։
// Կառուցվում է նույն իրադարձությունների ցուցակից, ինչ PawnJourney-ն (DailyPlayed-ները)։
// Կնիքները, պահեստային սառեցումները և բացված ոճերը չեն պահվում առանձին. ամեն անգամ հաշվվում են
// այս պատմությունից, ինչպես շարքը։
public sealed class DailyLog
{
    private readonly Dictionary<DateOnly, DailyResult> _days = [];
    private readonly Dictionary<DateOnly, int> _puzzles = [];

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
    // Խնդրի համարը պահում ենք առաջին անգամ, երբ այն հայտնի է (նույն օրը միշտ նույն խնդիրն է)։
    public bool Apply(DailyPlayed daily)
    {
        if (daily.PuzzleId is int id)
            _puzzles.TryAdd(daily.Day, id);

        if (_days.TryGetValue(daily.Day, out DailyResult current) && current >= daily.Result)
            return false;

        _days[daily.Day] = daily.Result;
        return true;
    }

    public DailyResult? ResultOn(DateOnly day) => _days.TryGetValue(day, out DailyResult result) ? result : null;

    // Այդ օրը խաղացած խնդրի համարը, կամ null (հին գրառումներում համարը չկար)։
    public int? PuzzleOn(DateOnly day) => _puzzles.TryGetValue(day, out int id) ? id : null;

    public static bool IsSolved(DailyResult result) => result >= DailyResult.Solved;

    public MonthSeal Seal(int year, int month) =>
        new(year, month, _days.Count(pair => pair.Key.Year == year && pair.Key.Month == month && IsSolved(pair.Value)));

    // Արդյոք այս ամիսը (որևէ տարում) հասել է տվյալ մակարդակին։ Ամսվա ոճը բացվում է արծաթով
    // և մնում է բաց ընդմիշտ, նույնիսկ եթե հաջորդ տարվա նույն ամիսը այդքան լավ չանցնի։
    public SealTier BestTierForMonth(int month) =>
        _days.Keys
            .Where(day => day.Month == month)
            .Select(day => day.Year)
            .Distinct()
            .Select(year => Seal(year, month).Tier)
            .DefaultIfEmpty(SealTier.None)
            .Max();

    // Այն օրերը, երբ որևէ ամիս հասավ պղնձի (10-րդ լուծված օրը)։ Ամեն այդպիսի օր տալիս է
    // մեկ պահեստային սառեցում։
    public IEnumerable<DateOnly> BronzeDays() =>
        _days
            .Where(pair => IsSolved(pair.Value))
            .Select(pair => pair.Key)
            .GroupBy(day => (day.Year, day.Month))
            .Where(month => month.Count() >= MonthSeal.BronzeDays)
            .Select(month => month.Order().ElementAt(MonthSeal.BronzeDays - 1));

    public DailyStreak Streak(DateOnly today) => DailyStreak.Compute(_days.Keys, today, BronzeDays());
}
