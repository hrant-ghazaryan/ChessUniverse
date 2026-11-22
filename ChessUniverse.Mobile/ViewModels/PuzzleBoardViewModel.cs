using System.ComponentModel;
using System.Runtime.CompilerServices;
using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;

namespace ChessUniverse.Mobile.ViewModels;

// Խաղացողի մեկ փորձի արդյունքը։ Էջը սրանով գիտի, թե ինչ անիմացիա ցույց տալ.
//   BoardAfterPlayer — տախտակը խաղացողի քայլից հետո, մինչև հակառակորդի պատասխանը;
//   Replies          — հակառակորդի պատասխանները (քայլը և տախտակը դրանից հետո);
//   Restarted        — սխալ փոխակերպումից հետո խնդիրը վերադարձվեց սկզբնական դիրքին։
public sealed record MoveAttempt(
    PuzzleMoveStatus Status,
    ChessBoard? BoardAfterPlayer = null,
    IReadOnlyList<(MoveInfo Move, ChessBoard Board)>? Replies = null,
    bool Restarted = false);

// Մեկ խնդրի վիճակը. սեսիան (կանոնները), սխալները, օգնությունը և էկրանի տեքստերը։
// Անիմացիաները և տախտակի նկարելը էջինն են. ViewModel-ը չգիտի, թե ինչպես է այն ցույց տրվում։
public sealed class PuzzleBoardViewModel : INotifyPropertyChanged
{
    private readonly ChessPuzzle _puzzle;
    private readonly ChessPuzzleSession _session;
    private readonly ProgressService _progress = ProgressService.Instance;
    private readonly LocalizationService _loc = LocalizationService.Instance;

    private int _mistakes;
    private bool _assisted;
    private int _hintLevel;
    private MoveInfo? _hintMove;
    private string _statusMessage;
    private string _pawnText = string.Empty;

    // puzzle-ը արդեն պատրաստված է խաղացողի կողմի համար (տես PuzzleTransform.ForSide)։
    public PuzzleBoardViewModel(ChessPuzzle puzzle)
    {
        _puzzle = puzzle;
        _session = new ChessPuzzleSession(puzzle);
        _statusMessage = _loc["Puzzle_SelectPiece"];

        Title = PuzzleTexts.PuzzleTitle(puzzle);
        TurnText = _loc[puzzle.ActiveTurn == PieceColor.White ? "Puzzle_WhiteToMove" : "Puzzle_BlackToMove"];
        GoalText = PuzzleTexts.Goal(puzzle.Category);

        UpdatePawnText();
    }

    public string Title { get; }

    public string TurnText { get; }

    public string GoalText { get; }

    public int PuzzleId => _puzzle.Id;

    public PieceColor PlayerColor => _session.PlayerColor;

    public ChessBoard Board => _session.Board;

    public bool IsCompleted => _session.IsCompleted;

    public bool IsAssisted => _assisted;

    public int HintLevel => _hintLevel;

    public MoveInfo? HintMove => _hintMove;

    public SolveGrade Grade =>
        _assisted ? SolveGrade.Assisted : _mistakes == 0 ? SolveGrade.Brilliant : SolveGrade.Good;

    // «!!» առանց սխալի, «!» սխալներով, «✓» օգնությամբ։
    public string GradeText => Grade switch
    {
        SolveGrade.Brilliant => "!!",
        SolveGrade.Good => "!",
        _ => "✓",
    };

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetField(ref _statusMessage, value);
    }

    public string PawnText
    {
        get => _pawnText;
        private set => SetField(ref _pawnText, value);
    }

    public bool IsOwnPiece(PiecePosition position) =>
        !IsCompleted && Board[position]?.Color == PlayerColor;

    public IReadOnlyList<PiecePosition> GetLegalTargets(PiecePosition from) =>
        _session.GetLegalMoves(from);

    public void ShowSelectTarget() => StatusMessage = _loc["Puzzle_SelectTarget"];

    public void ShowInvalid() => StatusMessage = _loc["Puzzle_Invalid"];

    public MoveAttempt Attempt(PiecePosition from, PiecePosition to, PieceType? promotion)
    {
        int step = _session.CurrentStep;
        PuzzleMoveResult result = _session.TryMove(new MoveInfo(from, to) { PromotionType = promotion });

        bool restarted = false;

        if (result.Status == PuzzleMoveStatus.PromotionRequired && promotion is PieceType chosen)
        {
            result = _session.PromotePawn(chosen);

            // Սխալ փոխակերպման դեպքում խաղը մնում է «կիսատ» քայլով. վերադառնում ենք սկզբին։
            if (result.Status == PuzzleMoveStatus.IncorrectMove)
            {
                _session.Restart();
                restarted = true;
            }
        }

        switch (result.Status)
        {
            case PuzzleMoveStatus.IncorrectMove:
                _mistakes++;
                StatusMessage = _loc["Puzzle_Incorrect"];
                OnGradeChanged();
                return new MoveAttempt(PuzzleMoveStatus.IncorrectMove, Restarted: restarted);

            case PuzzleMoveStatus.CorrectMove or PuzzleMoveStatus.Completed:
                _hintLevel = 0;
                _hintMove = null;
                OnPropertyChanged(nameof(HintLevel));

                // Հակառակորդի պատասխանները. քայլերը լուծումից են, տախտակները՝ սեսիայից։
                var replies = result.AutomaticMoveResults
                    .Select((reply, i) => (_puzzle.SolutionMoves[step + 1 + i], reply.Board))
                    .ToList();

                StatusMessage = result.Status == PuzzleMoveStatus.Completed
                    ? _loc["Puzzle_Mate"]
                    : _loc[replies.Count > 0 ? "Puzzle_Opponent" : "Puzzle_KeepGoing"];

                return new MoveAttempt(result.Status, result.GameMoveResult?.Board ?? Board, replies);

            default:
                StatusMessage = _loc["Puzzle_Invalid"];
                return new MoveAttempt(result.Status);
        }
    }

    // Հակառակորդի պատասխանից հետո։
    public void ShowKeepGoing() => StatusMessage = _loc["Puzzle_KeepGoing"];

    // Առաջին սեղմում՝ ցույց տալ խաղաքարը, երկրորդ՝ ամբողջ քայլը։
    public void UseHint()
    {
        if (IsCompleted)
            return;

        _hintMove ??= _session.GetHint();
        _hintLevel = Math.Min(_hintLevel + 1, 2);
        _assisted = true;

        StatusMessage = _loc[_hintLevel == 1 ? "Puzzle_HintPiece" : "Puzzle_HintMove"];
        OnPropertyChanged(nameof(HintLevel));
        OnGradeChanged();
    }

    // «Նորից». դիրքը սկզբնական է, բայց սխալներն ու օգնությունը մնում են (գնահատականը չի վերականգնվում)։
    public void Restart()
    {
        _session.Restart();
        _hintLevel = 0;
        _hintMove = null;
        StatusMessage = _loc["Puzzle_SelectPiece"];
        OnPropertyChanged(nameof(HintLevel));
    }

    // Գրանցում է լուծումը և վերադարձնում արդյունքի տեքստը (օր. «Զինվորը քայլեց A4 → A5»)։
    public async Task<string> RecordSolveAsync()
    {
        string before = _progress.Journey.SquareName;
        bool alreadySolved = _progress.Journey.IsSolved(_puzzle.Id);

        await _progress.RecordSolveAsync(_puzzle.Id, Grade);
        string after = _progress.Journey.SquareName;

        if (alreadySolved)
            return _loc["Puzzle_Practice"];

        return before == after
            ? _loc.Format("Puzzle_PawnStayed", before)
            : _loc.Format("Puzzle_PawnMoved", before, after);
    }

    private void OnGradeChanged()
    {
        OnPropertyChanged(nameof(Grade));
        OnPropertyChanged(nameof(GradeText));
        OnPropertyChanged(nameof(IsAssisted));
        UpdatePawnText();
    }

    // Ներքևի տողը. ինչ կտա լուծումը զինվորին՝ ընթացիկ գնահատականով։
    private void UpdatePawnText()
    {
        PawnJourney journey = _progress.Journey;

        if (journey.IsSolved(_puzzle.Id))
        {
            PawnText = _loc["Puzzle_Practice"];
            return;
        }

        string current = journey.SquareName;
        string next = _progress.PreviewSolve(_puzzle.Id, Grade).SquareName;

        PawnText = current == next
            ? _loc.Format("Puzzle_PawnStays", current)
            : _loc.Format("Puzzle_PawnWillMove", current, next);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    // Փոխում է դաշտը և հայտնում UI-ին միայն այն դեպքում, երբ արժեքը իսկապես փոխվել է։
    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;

        field = value;
        OnPropertyChanged(propertyName);
    }
}
