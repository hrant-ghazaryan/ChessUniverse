namespace ChessUniverse.Library.Timed;

public enum TimedRunEnd
{
    None,             // փորձը դեռ ընթանում է
    TimeUp,           // ժամանակը սպառվեց
    TooManyMistakes,  // սխալների սահմանը լրացավ
}

// Մեկ խնդրի արդյունքը փորձի ընթացքում. Elapsed-ը այդ խնդրի վրա ծախսված ժամանակն է։
public sealed record TimedAttempt(int PuzzleId, bool Solved, TimeSpan Elapsed);

// «Ժամի դեմ» ռեժիմի մեկ փորձ. ժամանակ, հաշիվ, սխալներ և խնդիրների հերթականություն։
//
// Կարևոր որոշումներ.
//   - Ժամանակը գալիս է դրսից (TimeProvider). ծրագրում սա համակարգի ժամացույցն է, իսկ թեստերում
//     մենք ինքներս ենք «առաջ տանում» ժամանակը։ Այդպես կարող ենք ստուգել 30 վայրկյանը՝ առանց սպասելու։
//   - Հերթականությունը որոշվում է seed-ով (մեկ թիվ)։ Նույն seed → նույն խնդիրները նույն հերթով։
//     Առցանց մրցույթում երկու խաղացողն էլ կստանան նույն seed-ը, և մրցումը կլինի արդար։
//   - Class-ը ոչինչ չգիտի MAUI-ի մասին. էջը միայն հարցնում է վիճակը և հայտնում արդյունքը։
public sealed class TimedRun
{
    public static readonly TimeSpan DefaultDuration = TimeSpan.FromSeconds(30);
    public const int DefaultMaxMistakes = 3;

    private readonly IReadOnlyList<ChessPuzzle> _puzzles;
    private readonly Random _random;
    private readonly TimeProvider _time;
    private readonly List<TimedAttempt> _attempts = [];
    private readonly List<int> _order = [];

    private DateTimeOffset? _startedAt;
    private DateTimeOffset _puzzleShownAt;
    private int _position;

    public TimedRun(
        IReadOnlyList<ChessPuzzle> puzzles,
        int seed,
        TimeSpan? duration = null,
        int maxMistakes = DefaultMaxMistakes,
        TimeProvider? time = null)
        : this(puzzles, seed, new TimedMode("custom", duration ?? DefaultDuration, maxMistakes, false), time)
    {
    }

    // Ռեժիմով. ժամանակը և սխալների սահմանը կարող են չլինել (null), իսկ Escalating-ի դեպքում
    // խնդիրները դասավորվում են հեշտից դեպի դժվար։
    public TimedRun(IReadOnlyList<ChessPuzzle> puzzles, int seed, TimedMode mode, TimeProvider? time = null)
    {
        ArgumentNullException.ThrowIfNull(puzzles);
        ArgumentNullException.ThrowIfNull(mode);
        if (puzzles.Count == 0)
            throw new ArgumentException("A timed run needs at least one puzzle.", nameof(puzzles));
        if (mode.MaxMistakes is int max)
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(max, nameof(mode));
        if (!mode.IsTimed && !mode.HasMistakeLimit)
            throw new ArgumentException("A run needs a time limit or a mistake limit, otherwise it never ends.", nameof(mode));

        _puzzles = puzzles;
        _random = new Random(seed);
        _time = time ?? TimeProvider.System;

        Seed = seed;
        Mode = mode;

        Shuffle();
    }

    public int Seed { get; }

    public TimedMode Mode { get; }

    // null = անժամ
    public TimeSpan? Duration => Mode.Duration;

    // null = «անմահ» (սխալները հաշվվում են, բայց փորձը չեն ավարտում)
    public int? MaxMistakes => Mode.MaxMistakes;

    public int Score { get; private set; }

    public int Mistakes { get; private set; }

    public TimedRunEnd End { get; private set; }

    public bool IsStarted => _startedAt is not null;

    public bool IsFinished => End != TimedRunEnd.None;

    public IReadOnlyList<TimedAttempt> Attempts => _attempts;

    public ChessPuzzle CurrentPuzzle => _puzzles[_order[_position]];

    // Մնացած ժամանակը. մինչև Start-ը ամբողջն է, իսկ ավարտից հետո՝ 0-ից ոչ պակաս։
    // Անժամ ռեժիմում՝ TimeSpan.MaxValue (ժամանակը երբեք չի սպառվում)։
    public TimeSpan Remaining
    {
        get
        {
            if (Duration is not TimeSpan duration)
                return TimeSpan.MaxValue;

            if (_startedAt is not DateTimeOffset started)
                return duration;

            TimeSpan left = duration - (_time.GetUtcNow() - started);
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    public void Start()
    {
        if (IsStarted)
            throw new InvalidOperationException("The run has already started.");

        _startedAt = _time.GetUtcNow();
        _puzzleShownAt = _startedAt.Value;
    }

    // Էջը սա կանչում է ժամացույցի ամեն «զարկի» ժամանակ. եթե ժամանակը սպառվել է, փորձն ավարտվում է։
    // Վերադարձնում է true, եթե փորձը հիմա ավարտված է։
    public bool CheckTime()
    {
        if (!IsFinished && IsStarted && Duration is not null && Remaining == TimeSpan.Zero)
            End = TimedRunEnd.TimeUp;

        return IsFinished;
    }

    public void RecordSolved() => Record(solved: true);

    public void RecordMistake() => Record(solved: false);

    private void Record(bool solved)
    {
        if (!IsStarted)
            throw new InvalidOperationException("Start the run first.");

        // Ժամանակի ավարտից հետո եկած պատասխանը չի հաշվվում։
        if (CheckTime())
            return;

        DateTimeOffset now = _time.GetUtcNow();
        _attempts.Add(new TimedAttempt(CurrentPuzzle.Id, solved, now - _puzzleShownAt));

        if (solved)
        {
            Score++;
        }
        else
        {
            Mistakes++;
            if (MaxMistakes is int max && Mistakes >= max)
            {
                End = TimedRunEnd.TooManyMistakes;
                return;
            }
        }

        Advance(now);
    }

    // Հաջորդ խնդիրը. երբ բոլորն անցել ենք, նույն Random-ով նորից խառնում ենք
    // (այդպես հերթականությունը մնում է կախված միայն seed-ից)։
    private void Advance(DateTimeOffset now)
    {
        _position++;
        if (_position >= _order.Count)
            Shuffle();

        _puzzleShownAt = now;
    }

    // Fisher–Yates խառնում. ամեն տարր փոխանակվում է իրենից առաջ գտնվող պատահական տարրի հետ։
    private void Shuffle()
    {
        _order.Clear();
        for (int i = 0; i < _puzzles.Count; i++)
            _order.Add(i);

        for (int i = _order.Count - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (_order[i], _order[j]) = (_order[j], _order[i]);
        }

        // «Աստիճան». դասավորում ենք ըստ բարդության։ OrderBy-ը կայուն է (stable), դրա համար
        // նույն բարդության խնդիրների մեջ խառնված հերթականությունը պահպանվում է։
        if (Mode.Escalating)
        {
            List<int> sorted = [.. _order.OrderBy(index => _puzzles[index].Difficulty)];
            _order.Clear();
            _order.AddRange(sorted);
        }

        _position = 0;
    }
}
