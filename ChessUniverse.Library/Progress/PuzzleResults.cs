namespace ChessUniverse.Library.Progress;

// Ամեն խնդրի լավագույն արդյունքը (տեսակների էջի «!!», «!», «✓» նշանների համար)։
//
// PawnJourney-ն պահում է միայն լուծված խնդիրների բազմությունը, իսկ գնահատականը կա իրադարձություններում
// (PuzzleSolved.Grade)։ Նույն խնդիրը կարելի է լուծել մի քանի անգամ (վարժություն). պահում ենք լավագույնը։
// Թագուհով բաց թողածը (PuzzleSkipped) առանձին է. այն «անցած» է, բայց լուծված չէ։
public sealed class PuzzleResults
{
    private readonly Dictionary<int, SolveGrade> _grades = [];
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
                    if (!results._grades.TryGetValue(solved.PuzzleId, out SolveGrade best) || solved.Grade > best)
                        results._grades[solved.PuzzleId] = solved.Grade;
                    break;

                case PuzzleSkipped skipped:
                    results._skipped.Add(skipped.PuzzleId);
                    break;
            }
        }

        return results;
    }

    public SolveGrade? GradeOf(int puzzleId) => _grades.TryGetValue(puzzleId, out SolveGrade grade) ? grade : null;

    // Բաց թողած և երբեք չլուծված։
    public bool IsSkipped(int puzzleId) => _skipped.Contains(puzzleId) && !_grades.ContainsKey(puzzleId);

    public bool IsDone(int puzzleId) => _grades.ContainsKey(puzzleId) || _skipped.Contains(puzzleId);
}
