using System.ComponentModel;
using System.Runtime.CompilerServices;
using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Lichess;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Daily;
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
    bool Restarted = false,
    bool IsMate = false);

// Օգնության տեսակները. ամեն մեկը մի խաղաքար է (ըստ ուժի աճման կարգի)։
public enum HintKind
{
    Knight,   // լուսավորում է 3×3 գոտին, որտեղ կատարվում է քայլը
    Bishop,   // ցույց է տալիս, թե որ խաղաքարով է քայլը
    Rook,     // ցույց է տալիս լուծումը (ամբողջ քայլը սլաքով, մինչև խնդրի վերջ)
    Queen,    // բաց է թողնում խնդիրը
}

// Մեկ խնդրի վիճակը. սեսիան (կանոնները), սխալները, օգնությունը և էկրանի տեքստերը։
// Անիմացիաները և տախտակի նկարելը էջինն են. ViewModel-ը չգիտի, թե ինչպես է այն ցույց տրվում։
public sealed class PuzzleBoardViewModel : INotifyPropertyChanged
{
    private const int NotUsed = -1;
    private const int ZoneSize = 3;

    private readonly ChessPuzzle _puzzle;
    private readonly ChessPuzzleSession _session;
    private readonly ProgressService _progress = ProgressService.Instance;
    private readonly LocalizationService _loc = LocalizationService.Instance;

    private int _mistakes;
    private int _hintsUsed;
    private int _knightStep = NotUsed;   // լուծման որ քայլի համար է վերցվել ձին (կամ NotUsed)
    private int _bishopStep = NotUsed;
    private bool _solutionShown;         // նավակ. լուծումը երևում է մինչև խնդրի վերջ
    private string _statusMessage;
    private string _pawnText = string.Empty;
    private string _headerWorld = string.Empty;
    private int _pawnRank;
    private int _nextRank;
    private readonly DateOnly? _dailyDay;   // օրվա խնդրի օրը, կամ null սովորական խնդրի համար
    private readonly bool _archive;         // անցած օրվա խնդիր արխիվից. ոչինչ չի գրանցվում
    private readonly int _originalId;       // խնդրի համարը մինչև կողմի փոխակերպումը (օրվա գրառման համար)
    private bool _dailyMarked;

    // puzzle-ը արդեն պատրաստված է խաղացողի կողմի համար (տես PuzzleTransform.ForSide)։
    // dailyDay != null → օրվա խնդիր. զինվորի ճանապարհին չի ազդում, լուծումը գրանցվում է շարքում։
    // archive = true → անցած օր. խաղալ կարելի է, բայց շարքում և կնիքում չի հաշվվում։
    public PuzzleBoardViewModel(ChessPuzzle puzzle, DateOnly? dailyDay = null, bool archive = false)
    {
        _puzzle = puzzle;
        _dailyDay = dailyDay;
        _archive = archive && dailyDay is not null;
        _originalId = puzzle.Id;
        _session = new ChessPuzzleSession(puzzle);
        _statusMessage = _loc["Puzzle_SelectPiece"];

        Title = PuzzleTexts.PuzzleTitle(puzzle);
        TurnText = _loc[puzzle.ActiveTurn == PieceColor.White ? "Puzzle_WhiteToMove" : "Puzzle_BlackToMove"];
        GoalText = PuzzleTexts.Goal(puzzle.Category);

        // Ցուցատախտակի մեջտեղը. «Մատ» փոքր, «1» մեծ, «քայլում» փոքր (հայերենում թիվը մեջտեղում է)։
        int? mateIn = puzzle.Category switch
        {
            PuzzleCategory.MateInOne => 1,
            PuzzleCategory.MateInTwo => 2,
            PuzzleCategory.MateInThree => 3,
            _ => null,   // «Գտիր լավագույն քայլը». ամբողջ տեքստը մեջտեղում, առանց թվի
        };
        GoalLabel = mateIn is null ? GoalText : _loc["Puzzle_GoalMateLabel"];
        GoalNumber = mateIn?.ToString() ?? string.Empty;
        GoalSuffix = mateIn is null ? string.Empty : _loc["Puzzle_GoalMateSuffix"];

        UpdatePawnText();
    }

    public string Title { get; }

    public string TurnText { get; }

    public string GoalText { get; }

    public string GoalLabel { get; }

    public string GoalNumber { get; }

    public string GoalSuffix { get; }

    public bool HasGoalSuffix => GoalSuffix.Length > 0;

    // «Մատ N քայլից» խնդիր (ցուցատախտակին թիվ կա, որը լուծելիս թերթվում և դառնում է «#»)։
    public bool IsMateGoal => GoalNumber.Length > 0;

    public int PuzzleId => _puzzle.Id;

    // Հակառակորդի վերջին քայլը, որը «ստեղծեց» խնդիրը (Lichess-ի խնդիրներում միշտ կա)։
    // Էջը այն ընդգծում է տախտակի վրա, որ պարզ լինի, թե ինչ է նոր կատարվել։
    public (PiecePosition From, PiecePosition To)? PreviousMove =>
        _puzzle.PreviousMove is { Start: { } from, Target: { } to } ? (from, to) : null;

    public PieceColor PlayerColor => _session.PlayerColor;

    public ChessBoard Board => _session.Board;

    public bool IsCompleted => _session.IsCompleted;

    public bool IsAssisted => _hintsUsed > 0 || _solutionWatched;

    // Խնդիրը (արդեն խաղացողի կողմի համար)՝ «Դիտել լուծումը»-ի համար։
    public ChessPuzzle Puzzle => _puzzle;

    private bool _solutionWatched;

    // «Դիտել լուծումը». վարժությունում (արդեն լուծված կամ այլ աշխարհի խնդիր) ոչինչ չի փոխում։ Իսկ եթե
    // խնդիրը զինվորի ճանապարհին դեռ չլուծված է (պահվել է լուծելուց առաջ), լուծումը տեսնելուց հետո
    // լուծելը հաշվվում է օգնությամբ («✓»), ինչպես նավակի օգնությունից հետո. այլապես լուծումը դիտելով
    // կարելի կլիներ «անթերի» քայլեցնել զինվորին։
    public void MarkSolutionWatched()
    {
        if (_solutionWatched || IsPractice || IsDaily || IsCompleted)
            return;

        _solutionWatched = true;
        OnGradeChanged();
    }

    // Լուծման ընթացիկ (սպասվող) քայլը, կամ null, եթե խնդիրը ավարտված է։
    public MoveInfo? ExpectedMove => _session.GetHint();

    // Ձի. 3×3 գոտին ընթացիկ քայլի համար։
    public IReadOnlyList<PiecePosition> HintZone =>
        _knightStep == _session.CurrentStep && ExpectedMove?.Target is { } target ? Zone(target) : [];

    // Փիղ (կամ նավակ). որ խաղաքարով է քայլը։
    public PiecePosition? HintPiece =>
        (_bishopStep == _session.CurrentStep || _solutionShown) ? ExpectedMove?.Start : null;

    // Նավակ. ամբողջ քայլը։
    public (PiecePosition From, PiecePosition To)? HintArrow =>
        _solutionShown && ExpectedMove is { Start: { } from, Target: { } to } ? (from, to) : null;

    // Վարժություն է.
    //   - արդեն լուծված խնդիրը;
    //   - Տիեզերքի խնդիրը ՈՉ զինվորի ընթացիկ աշխարհից (օր. անցած աշխարհից «Բոլոր խնդիրները»-ում)։
    //     Առանց սրա այդպիսի խնդիրը լուծելը կքայլեցներ զինվորին (PawnJourney-ն աշխարհը չի ստուգում)։
    // Վարժությունում օգնությունը չի ծախսվում, թագուհին չի քայլեցնում, լուծումը գրվում է PracticeSolved-ով։
    public bool IsPractice => _progress.Journey.IsSolved(_puzzle.Id) || IsOtherWorld;

    private bool IsOtherWorld =>
        _dailyDay is null
        && _puzzle.Id >= UniversePuzzles.FirstId
        && _puzzle.WorldId != _progress.Journey.World;

    // Այս ֆայլում հասանելի օգնականը՝ նախորդ փոխակերպման խաղաքարը (մինչև առաջին փոխակերպումը՝ բոլորը),
    // եթե այն այս ֆայլում դեռ չի օգտագործվել։
    public bool IsHintAvailable(HintKind kind) => _progress.Journey.AvailableHintPieces.Contains(PieceOf(kind));

    // Օգնականը ստացված է, բայց այս ֆայլում արդեն օգտագործված է (քարտի վրա՝ «Օգտագործված»)։
    public bool IsHintUsed(HintKind kind) => _progress.Journey.IsHintPieceUsed(PieceOf(kind));

    public bool HasAnyHint => _progress.Journey.AvailableHintPieces.Count > 0;

    // Փոխակերպված խաղաքարը, եթե օգնականը միայն մեկն է (քարտերի վերևի տեքստի համար)։
    public PieceType? OnlyHintPiece => _progress.Journey.HintPieces is [var only] ? only : null;

    public static PieceType PieceOf(HintKind kind) => kind switch
    {
        HintKind.Knight => PieceType.Knight,
        HintKind.Bishop => PieceType.Bishop,
        HintKind.Rook => PieceType.Rook,
        _ => PieceType.Queen,
    };

    // Ինչ փոխակերպումներ կմնան ֆայլի վերջում, եթե վերցնես ևս extraHints օգնություն։
    // Այս խնդրում արդեն վերցված օգնություններն արդեն HintsOnFile-ի մեջ են (HintTaken-ը գրանցվում է անմիջապես)։
    public IReadOnlyList<PieceType> PromotionsWith(int extraHints) =>
        PawnJourney.PromotionsFor(_progress.Journey.HintsOnFile + (IsPractice ? 0 : extraHints));

    public SolveGrade Grade =>
        IsAssisted ? SolveGrade.Assisted : _mistakes == 0 ? SolveGrade.Brilliant : SolveGrade.Good;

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

    // Էջի վերնագիրը. «A2 · C» և ֆայլի ուղին (2…8)՝ զինվորի շարքով և այն շարքով, ուր կհասնի
    // լուծելու դեպքում։ NextRank == PawnRank, եթե զինվորը չի շարժվի (վարժություն կամ 8-րդ շարք)։
    // Թարմացվում է գնահատականի հետ միասին (օր. օգնությունից հետո C2 → C4-ը դառնում է C2 → C3)։
    public string HeaderWorld
    {
        get => _headerWorld;
        private set => SetField(ref _headerWorld, value);
    }

    public string HeaderTitle => _dailyDay is { } day
        ? _loc.Format("Daily_Header", DailyStyle.ShortDate(day))
        : $"{_headerWorld} · {FileLetter}";

    public bool IsDaily => _dailyDay is not null;

    public bool IsArchive => _archive;

    // Ամսվա կնիքի նոր մակարդակը, եթե այս լուծումը այն բարձրացրեց (նվերի էկրանի համար), այլապես null։
    public Library.Daily.SealTier? NewSeal { get; private set; }

    // Օրվա խնդրում առաջին քայլը (ճիշտ թե սխալ) արդեն նշում է, որ խաղացողը այսօր մտել է խաղ։
    public async Task MarkDailyPlayedAsync()
    {
        if (_dailyDay is not { } day || _dailyMarked || _archive)
            return;

        _dailyMarked = true;
        await _progress.RecordDailyAsync(day, DailyResult.Played, _originalId);
    }

    public string FileLetter => ((char)('A' + _progress.Journey.File)).ToString();

    public int PawnRank
    {
        get => _pawnRank;
        private set => SetField(ref _pawnRank, value);
    }

    public int NextRank
    {
        get => _nextRank;
        private set => SetField(ref _nextRank, value);
    }

    public bool IsOwnPiece(PiecePosition position) =>
        !IsCompleted && Board[position]?.Color == PlayerColor;

    public IReadOnlyList<PiecePosition> GetLegalTargets(PiecePosition from) =>
        _session.GetLegalMoves(from);

    public void ShowSelectTarget() => StatusMessage = _loc["Puzzle_SelectTarget"];

    public void ShowInvalid() => StatusMessage = _loc["Puzzle_Invalid"];

    // Քայլի ստուգումը (շախմատի տրամաբանություն. լուծման հետ համեմատում, հակառակորդի պատասխաններ,
    // մատի ստուգում) կատարվում է ֆոնային թելում, որ էջը կարողանա այն գործարկել խաղաքարի սահելու
    // անիմացիայի հետ ՄԻԱԺԱՄԱՆԱԿ։ Նախկինում այն կատարվում էր սահելուց հետո UI թելում, և այդ պահին
    // (հատկապես մատի քայլից հետո) պատկերը մի քանի կադր կանգնում էր։
    // Անվտանգ է, քանի որ քայլի ընթացքում (_busy) էջը սեսիային չի դիմում. սեսիան փոխվում է միայն
    // ֆոնային թելում, իսկ PropertyChanged-ները (StatusMessage, Grade) կանչվում են await-ից հետո՝ UI թելում։
    public async Task<MoveAttempt> AttemptAsync(PiecePosition from, PiecePosition to, PieceType? promotion)
    {
        int step = _session.CurrentStep;

        (PuzzleMoveResult result, bool restarted) = await Task.Run(() =>
        {
            PuzzleMoveResult moved = _session.TryMove(new MoveInfo(from, to) { PromotionType = promotion });

            if (moved.Status != PuzzleMoveStatus.PromotionRequired || promotion is not PieceType chosen)
                return (moved, false);

            moved = _session.PromotePawn(chosen);

            // Սխալ փոխակերպման դեպքում խաղը մնում է «կիսատ» քայլով. վերադառնում ենք սկզբին։
            if (moved.Status != PuzzleMoveStatus.IncorrectMove)
                return (moved, false);

            _session.Restart();
            return (moved, true);
        });

        // Իսկական մա՞տ է (ոչ բոլոր խնդիրներն են մատով ավարտվում. օր. «շահիր նյութ»)։ Մատի նշումը
        // (թագավորի կարմիր վանդակ, «#») ցույց ենք տալիս միայն այդ դեպքում։ Հաշվարկը (հակառակորդի բոլոր
        // քայլերի ստուգում) նույնպես ֆոնային թելում է։
        bool mate = result.Status == PuzzleMoveStatus.Completed
            && result.AutomaticMoveResults.Count == 0
            && result.GameMoveResult?.Board is ChessBoard finalBoard
            && await Task.Run(() => ChessRules.IsCheckmate(finalBoard, ChessRules.Opposite(PlayerColor)));

        switch (result.Status)
        {
            case PuzzleMoveStatus.IncorrectMove:
                _mistakes++;
                StatusMessage = _loc["Puzzle_Incorrect"];
                OnGradeChanged();
                return new MoveAttempt(PuzzleMoveStatus.IncorrectMove, Restarted: restarted);

            case PuzzleMoveStatus.CorrectMove or PuzzleMoveStatus.Completed:
                // Ձին և փիղը վերաբերում էին միայն այս քայլին, նավակը մնում է մինչև խնդրի վերջ։
                // Հակառակորդի պատասխանները. քայլերը լուծումից են, տախտակները՝ սեսիայից։
                var replies = result.AutomaticMoveResults
                    .Select((reply, i) => (_puzzle.SolutionMoves[step + 1 + i], reply.Board))
                    .ToList();

                StatusMessage = result.Status == PuzzleMoveStatus.Completed
                    ? _loc["Puzzle_Mate"]
                    : _loc[replies.Count > 0 ? "Puzzle_Opponent" : "Puzzle_KeepGoing"];

                return new MoveAttempt(result.Status, result.GameMoveResult?.Board ?? Board, replies, IsMate: mate);

            default:
                StatusMessage = _loc["Puzzle_Invalid"];
                return new MoveAttempt(result.Status);
        }
    }

    // Հակառակորդի պատասխանից հետո։
    public void ShowKeepGoing() => StatusMessage = _loc["Puzzle_KeepGoing"];

    // Ձի, փիղ կամ նավակ։ Վերադարձնում է false, եթե օգնությունն արդեն գործում է
    // (նույն քայլի համար կրկին սեղմելը չի հաշվվում)։ Թագուհին առանձին է՝ SkipAsync։
    public async Task<bool> UseHintAsync(HintKind kind)
    {
        if (!UseHint(kind))
            return false;

        // Վարժության մեջ (արդեն լուծված խնդիր) օգնականը չի «ծախսվում»։
        if (!IsPractice)
            await _progress.RecordHintAsync(_puzzle.Id, PieceOf(kind));

        return true;
    }

    private bool UseHint(HintKind kind)
    {
        if (IsCompleted || !IsHintAvailable(kind))
            return false;

        int step = _session.CurrentStep;

        switch (kind)
        {
            case HintKind.Knight when _knightStep != step && !_solutionShown:
                _knightStep = step;
                StatusMessage = _loc["Puzzle_HintZone"];
                break;

            case HintKind.Bishop when _bishopStep != step && !_solutionShown:
                _bishopStep = step;
                StatusMessage = _loc["Puzzle_HintPiece"];
                break;

            case HintKind.Rook when !_solutionShown:
                _solutionShown = true;
                StatusMessage = _loc["Puzzle_HintMove"];
                break;

            default:
                return false;
        }

        _hintsUsed++;
        OnGradeChanged();
        return true;
    }

    // Գոտին ընտրում ենք այնպես, որ թիրախը միշտ մեջտեղում չլինի (այլապես գոտին կտար պատասխանը)։
    // Random-ը սկսվում է խնդրի և քայլի համարից (seed), դրա համար նույն քայլի գոտին միշտ նույնն է։
    private IReadOnlyList<PiecePosition> Zone(PiecePosition target)
    {
        var random = new Random(_puzzle.Id * 97 + _session.CurrentStep);
        int top = Math.Clamp(target.Row - random.Next(ZoneSize), 0, 8 - ZoneSize);
        int left = Math.Clamp(target.Col - random.Next(ZoneSize), 0, 8 - ZoneSize);

        var squares = new List<PiecePosition>(ZoneSize * ZoneSize);
        for (int row = top; row < top + ZoneSize; row++)
            for (int col = left; col < left + ZoneSize; col++)
                squares.Add(new PiecePosition(row, col));

        return squares;
    }

    // Թագուհի. խնդիրը բաց է թողնվում, զինվորը քայլում է։ Վերադարձնում է արդյունքի տեքստը։
    public async Task<string> SkipAsync()
    {
        if (!IsHintAvailable(HintKind.Queen))
            return StatusMessage;

        if (IsPractice)
            return StatusMessage = _loc["Puzzle_Skipped"];

        string before = _progress.Journey.SquareName;
        await _progress.SkipAsync(_puzzle.Id, _hintsUsed);
        string after = _progress.Journey.SquareName;

        PawnText = before == after
            ? _loc.Format("Puzzle_PawnStayed", before)
            : _loc.Format("Puzzle_PawnMoved", before, after);
        StatusMessage = _loc["Puzzle_Skipped"];
        return PawnText;
    }

    // «Նորից». դիրքը սկզբնական է, բայց սխալներն ու օգնությունները մնում են (գնահատականը չի վերականգնվում)։
    public void Restart()
    {
        _session.Restart();
        StatusMessage = _loc["Puzzle_SelectPiece"];
    }

    // Գրանցում է լուծումը և վերադարձնում արդյունքի տեքստը (օր. «Զինվորը քայլեց A4 → A5»)։
    public async Task<string> RecordSolveAsync()
    {
        // Օրվա խնդիր. «նվերը» միայն առանց սխալի (Flawless), իսկ սխալներով լուծածը միայն նշում է օրը։
        if (_dailyDay is { } day)
        {
            bool flawless = _mistakes == 0;

            if (_archive)
                return _loc["Archive_Done"];

            NewSeal = await _progress.RecordDailyAsync(day, flawless ? DailyResult.Flawless : DailyResult.Solved, _originalId);

            string days = DailyStyle.Days(_progress.Streak.Current);
            return _loc.Format(flawless ? "Daily_DoneFlawless" : "Daily_DoneSolved", days);
        }

        // Վարժություն. զինվորը չի շարժվում, պահվում է միայն արդյունքը (տեսակների էջի համար)։
        if (IsPractice)
        {
            bool solvedOnPath = _progress.Journey.IsSolved(_puzzle.Id);
            await _progress.RecordPracticeAsync(_puzzle.Id, Grade);
            return _loc[solvedOnPath ? "Puzzle_Practice" : "Puzzle_PracticeOtherWorld"];
        }

        string before = _progress.Journey.SquareName;
        await _progress.RecordSolveAsync(_puzzle.Id, Grade, _hintsUsed);
        string after = _progress.Journey.SquareName;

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

        string current = journey.SquareName;
        HeaderWorld = UniverseMap.SquareOf(journey.World).ToString();
        PawnRank = journey.Rank;

        if (IsDaily)
        {
            NextRank = journey.Rank;
            PawnText = string.Empty;
            return;
        }

        if (IsPractice)
        {
            NextRank = journey.Rank;
            PawnText = _loc[journey.IsSolved(_puzzle.Id) ? "Puzzle_Practice" : "Puzzle_PracticeOtherWorld"];
            return;
        }

        PawnJourney preview = _progress.PreviewSolve(_puzzle.Id, Grade, _hintsUsed);
        string next = preview.SquareName;
        NextRank = preview.File == journey.File ? preview.Rank : journey.Rank;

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
