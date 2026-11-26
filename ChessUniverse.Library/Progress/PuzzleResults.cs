namespace ChessUniverse.Library.Progress;

// Ամեն խնդրի լավագույն արդյունքը (տեսակների էջի «!!», «!», «✓» նշանների համար)։
//
// PawnJourney-ն պահում է միայն լուծված խնդիրների բազմությունը, իսկ գնահատականը կա իրադարձություններում.
//   PuzzleSolved   — լուծված զինվորի ճանապարհին (զինվորը քայլել է);
//   PracticeSolved — լուծված որպես վարժություն (ընթացիկ աշխարհից դուրս, զինվորը չի քայլել);
//   PuzzleSkipped  — բաց թողած թագուհով («անցած» է, բայց լուծված չէ)։
// Նույն խնդիրը կարելի է լուծել մի քանի անգամ. պահում ենք լավագույնը։
public sealed class PuzzleResults
{
    private readonly Dictionary<int, SolveGrade> _grades = [];
    private readonly Dictionary<int, SolveGrade> _practice = [];
    private readonly HashSet<int> _skipped = [];

    public static PuzzleResults Replay(IEnumerable<ProgressEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);

        var results = new PuzzleResults();
        foreach (ProgressEvent progressEvent in events)
        {
            switch (progressEvent)
            {
                case PuzzleSolved solved:
                    KeepBest(results._grades, solved.PuzzleId, solved.Grade);
                    break;

                case PracticeSolved practice:
                    KeepBest(results._practice, practice.PuzzleId, practice.Grade);
                    break;

                case PuzzleSkipped skipped:
                    results._skipped.Add(skipped.PuzzleId);
                    break;
            }
        }

        return results;
    }

    // Ճանապարհին ստացած գնահատականը։
    public SolveGrade? GradeOf(int puzzleId) => _grades.TryGetValue(puzzleId, out SolveGrade grade) ? grade : null;

    public SolveGrade? PracticeGradeOf(int puzzleId) => _practice.TryGetValue(puzzleId, out SolveGrade grade) ? grade : null;

    // Լավագույնը երկուսից (նշանի համար)։
    public SolveGrade? BestGradeOf(int puzzleId) =>
        (GradeOf(puzzleId), PracticeGradeOf(puzzleId)) switch
        {
            ({ } a, { } b) => a > b ? a : b,
            ({ } a, null) => a,
            (null, var b) => b,
        };

    // Բաց թողած և երբեք չլուծված (ոչ ճանապարհին, ոչ վարժությամբ)։
    public bool IsSkipped(int puzzleId) => _skipped.Contains(puzzleId) && BestGradeOf(puzzleId) is null;

    public bool IsDone(int puzzleId) =>
        _grades.ContainsKey(puzzleId) || _practice.ContainsKey(puzzleId) || _skipped.Contains(puzzleId);

    private static void KeepBest(Dictionary<int, SolveGrade> grades, int puzzleId, SolveGrade grade)
    {
        if (!grades.TryGetValue(puzzleId, out SolveGrade best) || grade > best)
            grades[puzzleId] = grade;
    }
}
