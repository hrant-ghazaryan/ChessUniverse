using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Lichess;
using ChessUniverse.Library.Progress;

namespace ChessUniverse.Mobile.Progress;

// Առաջընթացի միակ «մուտքի դուռը» էջերի համար։
//   - մեկ անգամ բեռնում է իրադարձությունները ֆայլից և դրանցից կառուցում PawnJourney-ն;
//   - նոր իրադարձությունը նախ կիրառվում է Journey-ի վրա, հետո ավելացվում ցուցակին և պահվում;
//   - Changed իրադարձությամբ հայտնում է էջերին, որ պետք է թարմանալ։
public sealed class ProgressService
{
    public static ProgressService Instance { get; } = new(
        new JsonProgressStore(Path.Combine(FileSystem.AppDataDirectory, "progress.json")));

    private readonly JsonProgressStore _store;
    private readonly List<ProgressEvent> _events = [];
    private Task? _loading;

    public PawnJourney Journey { get; private set; } = new();

    public event EventHandler? Changed;

    public ProgressService(JsonProgressStore store)
    {
        _store = store;
    }

    // Կարելի է կանչել մի քանի անգամ. ֆայլը կկարդացվի միայն առաջին անգամ։
    public Task LoadAsync() => _loading ??= LoadCoreAsync();

    private async Task LoadCoreAsync()
    {
        IReadOnlyList<ProgressEvent> events = await _store.LoadAsync();

        _events.Clear();
        _events.AddRange(events);
        Journey = PawnJourney.Replay(_events);
    }

    public Task RecordSolveAsync(int puzzleId, SolveGrade grade, int hintsUsed = 0) =>
        AppendAsync(new PuzzleSolved(puzzleId, grade, DateTime.UtcNow, hintsUsed));

    // Թագուհու օգնություն. խնդիրը բաց է թողնվում, զինվորը քայլում է։
    public Task<bool> SkipAsync(int puzzleId, int hintsUsed) =>
        AppendAsync(new PuzzleSkipped(puzzleId, hintsUsed, DateTime.UtcNow));

    // Ձի, փիղ կամ նավակ. պահվում է անմիջապես, որ օգնականը այս ֆայլում այլևս հասանելի չլինի։
    public Task<bool> RecordHintAsync(int puzzleId, PieceType piece) =>
        AppendAsync(new HintTaken(puzzleId, piece, DateTime.UtcNow));

    public Task<bool> PromoteAsync(PieceType piece) =>
        AppendAsync(new PawnPromoted(piece, DateTime.UtcNow));

    // «Ի՞նչ կլինի, եթե լուծեմ». վերադարձնում է զինվորի ապագա վիճակը՝ առանց իրականում
    // ոչինչ պահելու։ Իրադարձությունների պատճենի վրա կիրառում ենք ևս մեկը (event sourcing-ի առավելությունը)։
    public PawnJourney PreviewSolve(int puzzleId, SolveGrade grade, int hintsUsed = 0)
    {
        PawnJourney preview = PawnJourney.Replay(_events);
        preview.Apply(new PuzzleSolved(puzzleId, grade, DateTime.UtcNow, hintsUsed));
        return preview;
    }

    // Հաջորդ չլուծված խնդիրը. ընթացիկ աշխարհի իրական խնդիրներից (Lichess, հեշտից դժվար)։
    // Եթե խնդիրների ֆայլը չկա (օր. թեստերում), մնում է նախնական կատալոգը։
    public ChessPuzzle? NextPuzzle()
    {
        if (UniversePuzzles.IsAvailable)
            return UniversePuzzles.ForWorld(Journey.World).FirstOrDefault(puzzle => !Journey.IsSolved(puzzle.Id));

        return PuzzleCatalog.Worlds
            .SelectMany(world => world.Puzzles)
            .FirstOrDefault(puzzle => !Journey.IsSolved(puzzle.Id));
    }

    private async Task<bool> AppendAsync(ProgressEvent progressEvent)
    {
        await LoadAsync();

        // Պահում ենք միայն այն իրադարձությունները, որոնք իսկապես ինչ-որ բան փոխեցին
        // (օր. նույն խնդրի կրկնակի լուծումը չի պահվում)։
        if (!Journey.Apply(progressEvent))
            return false;

        _events.Add(progressEvent);
        await _store.SaveAsync(_events);

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }
}
