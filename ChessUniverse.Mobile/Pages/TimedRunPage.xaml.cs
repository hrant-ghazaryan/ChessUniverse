using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Timed;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Settings;
using ChessUniverse.Mobile.Timed;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Pages;

// «Ժամի դեմ» ռեժիմի էջը. 30 վայրկյանում որքան հնարավոր է շատ խնդիր, 3 սխալից փորձն ավարտվում է։
//
// Բաժանումը.
//   TimedRun (գրադարան) — կանոնները. ժամանակ, հաշիվ, սխալներ, հերթականություն;
//   ChessPuzzleSession   — ընթացիկ խնդիրը. քայլը ճի՞շտ է;
//   այս էջը               — միայն ցույց է տալիս և անիմացիաներ է անում։
//
// Ժամացույցը (IDispatcherTimer) «զարկում» է ամեն կադր (~60 անգամ վայրկյանում). ամեն զարկի ժամանակ էջը
// հարցնում է TimedRun-ին՝ որքան է մնացել, և թարմացնում գիծը։ Ժամանակը ինքը էջը չի հաշվում։
// Այդքան հաճախ թարմացնելը էժան է, որովհետև գիծը կտավ է (միայն վերանկարվում է), իսկ վայրկյանների
// Label-ը փոխվում է միայն վայրկյանը մեկ։
//
// Սահունության կանոնը այս էջում. լուծման ընթացքում ոչ մի View չի ստեղծվում և չի հանվում («+1»-ը մեկն է,
// տախտակի խաղաքարերը նորից են օգտագործվում), իսկ անիմացիաները փոխում են միայն թափանցիկություն,
// տեղաշարժ և մասշտաբ, որոնք layout չեն պահանջում։
//
// Խնդրից խնդիր անցումը ցույց է տալիս արդյունքը. ճիշտ լուծման դեպքում դիրքը մարելով գնում է աջ, սխալի
// դեպքում՝ ձախ, իսկ նորը գալիս է հակառակ կողմից (PuzzleBoardView.SwapPositionAsync)։ Ժամանակները ընտրված են
// այնպես, որ նոր դիրքը դրվի ճիշտ նույն պահին, ինչ առաջ (ճիշտ՝ 300 մվ, սխալ՝ 450 մվ քայլից հետո), իսկ նրա
// հայտնվելը խաղացողին չի սպասեցնում. անցումը ժամացույցից ժամանակ չի խլում։
public partial class TimedRunPage : ContentPage
{
    private const int CorrectHoldMs = 190;   // կանաչ վանդակը, մինչև դիրքը կսկսի հեռանալ (+110 մվ հեռանալը = 300)
    private const int WrongHoldMs = 140;     // ցնցումից (200 մվ) հետո, մինչև դիրքը կսկսի հեռանալ (+110 = 450)
    private const int SolvedDirection = 1;   // ճիշտ լուծում. դիրքը գնում է աջ
    private const int MissedDirection = -1;  // սխալ. դիրքը գնում է ձախ
    private const int CountdownStepMs = 650;
    private const int ReplyDelayMs = 300;
    private const double LowTimeSeconds = 10;

    private static readonly Color CorrectColor = Color.FromArgb("#5DCAA5");
    private static readonly Color WrongColor = Color.FromArgb("#E24B4A");

    private readonly BoardTheme _theme = SettingsService.Instance.BoardTheme;
    private readonly TimedMode _mode;
    private readonly TimeBarDrawable _timeBar = new();
    private readonly AttemptsDrawable _attempts = new();
    private readonly List<Border> _mistakeDots = [];
    private readonly List<(string Move, bool Solved)> _log = [];
    private Label? _mistakeCount;   // «անմահ» ռեժիմում շրջանների փոխարեն՝ «✕ 3»

    private TimedRun _run = null!;                // ստեղծվում է StartRunAsync-ում
    private ChessPuzzleSession _session = null!;
    private ChessPuzzle _puzzle = null!;          // ընթացիկ խնդիրը՝ արդեն խաղացողի կողմի համար
    private PieceColor _playerColor;
    private PiecePosition? _selected;
    private IReadOnlyList<PiecePosition> _targets = [];   // ընտրված խաղաքարի հնարավոր վանդակները
    private (PiecePosition From, PiecePosition To)? _lastMove;
    private IDispatcherTimer? _timer;
    private int _shownSeconds = -1;   // SecondsLabel-ում ցույց տրված թիվը
    private bool _busy;
    private bool _finished;
    private bool _started;
    private bool _resultShown;   // արդյունքի էկրանը երևում է, և նրա կոճակները աշխատում են

    public TimedRunPage(TimedMode mode)
    {
        InitializeComponent();

        _mode = mode;
        Title = TimedModeStyle.Name(mode);

        // Անժամ ռեժիմում ժամանակի գիծ չկա, իսկ վայրկյանների փոխարեն՝ «∞»։
        TimeBar.IsVisible = mode.IsTimed;
        TimeBar.Drawable = _timeBar;
        _timeBar.Track = _theme.Palette.TextMuted.WithAlpha(0.25f);
        PlusOneLabel.TextColor = CorrectColor;
        AttemptsView.Drawable = _attempts;
        _attempts.Text = _theme.Palette.Text;
        _attempts.Muted = _theme.Palette.TextMuted;
        BuildMistakeDots();

        Board.SquareTapped += OnSquareTapped;
        Board.DragStarted += OnDragStarted;
        Board.PieceDropped += OnPieceDropped;
        Board.DragCanceled += OnDragCanceled;
        Board.CanDrag = square => !_busy && !_finished && IsOwnPiece(square);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_started)
            return;

        _started = true;
        await StartRunAsync();
    }

    // Էջից դուրս գալիս ժամացույցը կանգնեցնում ենք, որ այն հետին պլանում չաշխատի։
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _timer?.Stop();
    }

    // ---------------------------------------------------------------
    // Փորձի սկիզբ և ավարտ
    // ---------------------------------------------------------------

    private async Task StartRunAsync()
    {
        _run = new TimedRun(TimedPuzzles.ForMode(_mode), Random.Shared.Next(), _mode);
        _log.Clear();
        _finished = false;
        _busy = true;
        _shownSeconds = -1;

        ScoreLabel.Text = "0";
        foreach (Border dot in _mistakeDots)
            SetDot(dot, filled: false);
        UpdateMistakeCount();

        ResultPanel.IsVisible = false;
        RunPanel.IsVisible = true;
        RunPanel.Opacity = 1;

        LoadPuzzle();
        UpdateClock();

        await CountdownAsync();

        _run.Start();
        _busy = false;

        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(16);
        _timer.Tick += OnTimerTick;
        _timer.Start();
    }

    private async void OnTimerTick(object? sender, EventArgs e)
    {
        UpdateClock();

        // Եթե հենց հիմա անիմացիա է ընթանում (_busy), ավարտը կստուգի PlayAsync-ը։
        if (_run.CheckTime() && !_busy)
            await FinishAsync();
    }

    private async Task FinishAsync()
    {
        if (_finished)
            return;

        _finished = true;
        _timer?.Stop();
        if (_timer is not null)
            _timer.Tick -= OnTimerTick;

        LocalizationService loc = LocalizationService.Instance;
        bool newRecord = TimedRecordStore.TrySetBest(_mode, _run.Score) && _run.Score > 0;

        FinalScoreLabel.Text = _run.Score.ToString();
        ReasonLabel.Text = _run.End == TimedRunEnd.TooManyMistakes
            ? loc.Format("Timed_TooManyMistakes", _run.MaxMistakes ?? _run.Mistakes)
            : loc["Timed_TimeUp"];
        NewRecordBadge.IsVisible = newRecord;
        BestLabel.Text = loc.Format("Timed_BestFormat", TimedRecordStore.Best(_mode) ?? 0);
        FillAttemptList();

        // Արդյունքի էկրանը պատրաստում ենք ՆԱԽՔԱՆ մարումները, երբ լուծման էկրանը դեռ անշարժ է.
        //   - այն դառնում է «տեսանելի» և ստանում է իր դասավորությունը (layout);
        //   - թափանցիկությունը 0 չէ, այլ 0.01. Android-ը լրիվ թափանցիկ View-ը ընդհանրապես չի նկարում, և առաջին
        //     իսկական նկարումը (տեքստեր, կոճակներ, ցանկ) կընկներ մարման առաջին կադրի վրա։ 1%-ը աչքի համար
        //     անտեսանելի է, բայց նկարումը կատարվում է հենց հիմա։
        // Նախկինում երկուսն էլ տեղի էին ունենում մարումների միջև, և արդյունքի էկրանը հայտնվում էր թեթև «ցատկով»։
        // Քանի դեռ այն անտեսանելի է, կոճակները ոչինչ չեն անում (_resultShown), որ պատահական հպումը (խաղացողը
        // հենց այդ պահին հպում էր տախտակին) չսեղմի անտեսանելի «Կրկին»-ը։ InputTransparent-ը այստեղ չենք
        // օգտագործում. դրա փոփոխությունը Android-ում native View-երի վերադասավորում է պահանջում և կանգ էր տալիս
        // հենց արդյունքի էկրանի հայտնվելու պահին։
        _resultShown = false;
        ResultPanel.Opacity = 0.01;
        ResultPanel.IsVisible = true;
        await WaitForLayoutAsync(ResultPanel);

        await RunPanel.FadeToAsync(0, 250);

        _resultShown = true;
        await ResultPanel.FadeToAsync(1, 300);

        if (newRecord)
        {
            NewRecordBadge.Scale = 0.4;
            await NewRecordBadge.ScaleToAsync(1, 380, Easing.SpringOut);
        }

        // Լուծման էկրանը թաքցնում ենք միայն անիմացիաներից հետո. IsVisible-ի փոփոխությունը layout է պահանջում,
        // և մարման մեջտեղում այն կանգ կառաջացներ։ Մինչ այդ այն արդեն լրիվ թափանցիկ է և ծածկված արդյունքի էկրանով։
        RunPanel.IsVisible = false;
    }

    // Սպասում է, մինչև View-ը ստանա իր չափը (layout-ը կատարվի)։ Եթե չափը չի փոխվում (էկրանը արդեն մեկ անգամ
    // ցույց է տրվել՝ «Կրկին»-ից հետո), SizeChanged չի գա, և բավական է կարճ սպասումը։
    // RunContinuationsAsynchronously. await-ից հետո կոդը չի աշխատի հենց layout-ի ներսում (SizeChanged-ի
    // կանչի մեջ), այլ դրանից հետո՝ UI թելի հերթում։
    private static async Task WaitForLayoutAsync(VisualElement view)
    {
        var laidOut = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnSizeChanged(object? sender, EventArgs e) => laidOut.TrySetResult();

        view.SizeChanged += OnSizeChanged;
        await Task.WhenAny(laidOut.Task, Task.Delay(120));
        view.SizeChanged -= OnSizeChanged;
    }

    // ---------------------------------------------------------------
    // Խնդիրը
    // ---------------------------------------------------------------

    private void LoadPuzzle()
    {
        // Կողմը որոշվում է ամեն խնդրի համար (կարգավորումներում «Պատահական»-ի դեպքում այն փոխվում է)։
        _playerColor = SettingsService.Instance.ResolvePlayerColor();
        _puzzle = PuzzleTransform.ForSide(_run.CurrentPuzzle, _playerColor);
        _session = new ChessPuzzleSession(_puzzle);
        _selected = null;

        // Հակառակորդի վերջին քայլը, որը «ստեղծեց» խնդիրը (Lichess-ի խնդիրներում)։
        _lastMove = _puzzle.PreviousMove is { Start: { } start, Target: { } target } ? (start, target) : null;

        Board.Configure(_theme, flipped: _playerColor == PieceColor.Black);
        Board.SetPieces(_session.Board);
        Board.SetMarks(new BoardMarks { LastMove = _lastMove });

        LocalizationService loc = LocalizationService.Instance;
        string turn = loc[_playerColor == PieceColor.White ? "Puzzle_WhiteToMove" : "Puzzle_BlackToMove"];
        GoalLabel.Text = $"{turn} · {PuzzleTexts.Goal(_puzzle.Category)}";
    }

    private bool IsOwnPiece(PiecePosition square) => _session.Board[square]?.Color == _playerColor;

    private async void OnSquareTapped(object? sender, PiecePosition square)
    {
        if (_busy || _finished)
            return;

        if (IsOwnPiece(square))
        {
            // Արդեն ընտրված խաղաքարին կրկին հպելը փակում է կետերը (բացառություն՝ նույն հպումը հենց նոր
            // ընտրեց խաղաքարը քաշման սկզբով, տե՛ս DragJustSelected)։
            if (square.Equals(_selected) && !DragJustSelected(square))
                Deselect();
            else
                Select(square);
            return;
        }

        if (_selected is { } from)
            await PlayAsync(from, square);
    }

    private PiecePosition? _dragSelected;
    private long _dragSelectedAt;
    private const long TapAfterDragMs = 500;

    private void OnDragStarted(object? sender, PiecePosition square)
    {
        if (_busy || _finished || !IsOwnPiece(square))
            return;

        if (!square.Equals(_selected))
        {
            _dragSelected = square;
            _dragSelectedAt = Environment.TickCount64;
        }

        Select(square);
    }

    // Մի փոքր սահող հպումը կարող է նախ սկսել քաշումը (ընտրում է), հետո նաև հպում համարվել. այդ
    // հպումը չպետք է նույն պահին փակի հենց նոր բացված կետերը։
    private bool DragJustSelected(PiecePosition square) =>
        square.Equals(_dragSelected) && Environment.TickCount64 - _dragSelectedAt < TapAfterDragMs;

    private void Deselect()
    {
        _selected = null;
        Board.SetMarks(new BoardMarks { LastMove = _lastMove });
    }

    // Խաղաքարը վերցրեց, բայց հետ դրեց նույն վանդակում. ընտրությունը և կետերը հանվում են։
    private void OnDragCanceled(object? sender, PiecePosition square)
    {
        // PiecePosition-ը class է առանց == օպերատորի, դրա համար համեմատում ենք Equals-ով (արժեքով)։
        if (_busy || _finished || !square.Equals(_selected))
            return;

        Deselect();
    }

    private async void OnPieceDropped(object? sender, (PiecePosition From, PiecePosition To) drop)
    {
        if (_busy || _finished || !IsOwnPiece(drop.From))
        {
            await Board.SlideBackAsync(drop.From);
            return;
        }

        await PlayAsync(drop.From, drop.To);
    }

    private void Select(PiecePosition square)
    {
        _selected = square;
        _targets = _session.GetLegalMoves(square);
        Board.SetMarks(new BoardMarks { LastMove = _lastMove, Selected = square, Targets = _targets });
    }

    private async Task PlayAsync(PiecePosition from, PiecePosition to)
    {
        _busy = true;
        try
        {
            // Անհնար քայլը սխալ չի համարվում. պարզապես հանում ենք ընտրությունը։
            // Ընտրված խաղաքարի վանդակները արդեն հաշված են (Select), նորից չենք հաշվում։
            IReadOnlyList<PiecePosition> legal = from.Equals(_selected) ? _targets : _session.GetLegalMoves(from);
            if (!legal.Contains(to))
            {
                await Board.SlideBackAsync(from);
                _selected = null;
                Board.SetMarks(new BoardMarks { LastMove = _lastMove });
                return;
            }

            // Սահելը և քայլի ստուգումը միաժամանակ. ստուգումը (շախմատի տրամաբանություն) ֆոնային թելում է,
            // որ անիմացիայի ավարտին UI թելը չզբաղեցնի։ Քայլի ընթացքում (_busy) էջը սեսիային չի դիմում։
            int step = _session.CurrentStep;
            ChessPuzzleSession session = _session;
            ChessPuzzle puzzle = _puzzle;
            Task slide = Board.SlideAsync(from, to);
            Task<PuzzleMoveResult> check = Task.Run(() =>
            {
                PuzzleMoveResult moved = session.TryMove(new MoveInfo(from, to));

                // Փոխակերպում. արագ ռեժիմում ընտրության պատուհան չենք բացում, վերցնում ենք լուծման խաղաքարը
                // (սովորաբար թագուհի)։
                if (moved.Status == PuzzleMoveStatus.PromotionRequired)
                    moved = session.PromotePawn(puzzle.SolutionMoves[step].PromotionType ?? PieceType.Queen);

                return moved;
            });
            await slide;
            PuzzleMoveResult result = await check;

            MoveInfo solution = _puzzle.SolutionMoves[0];
            string solutionText = $"{solution.Start}–{solution.Target}".ToLowerInvariant();

            // Մի քանի քայլանոց խնդիր. քայլը ճիշտ է, բայց խնդիրը դեռ չի ավարտվել.
            // հակառակորդը պատասխանում է, և սպասում ենք հաջորդ քայլին (ժամանակը շարունակում է գնալ)։
            if (result.Status == PuzzleMoveStatus.CorrectMove)
            {
                await ShowStepAsync(from, to, step, result);
                if (_run.CheckTime())
                    await FinishAsync();
                return;
            }

            int direction;
            if (result.Status == PuzzleMoveStatus.Completed)
            {
                _run.RecordSolved();
                _log.Add((solutionText, true));
                await ShowCorrectAsync(from, to);
                direction = SolvedDirection;
            }
            else
            {
                _run.RecordMistake();
                _log.Add((solutionText, false));
                await ShowWrongAsync(to);
                direction = MissedDirection;
            }

            if (_run.IsFinished || _run.CheckTime())
                await FinishAsync();
            else
                await Board.SwapPositionAsync(direction, LoadPuzzle);
        }
        finally
        {
            _busy = false;
        }
    }

    // Ճիշտ միջանկյալ քայլ. վանդակը կանաչում է, հետո սահում է հակառակորդի պատասխանը։
    private async Task ShowStepAsync(PiecePosition from, PiecePosition to, int step, PuzzleMoveResult result)
    {
        _selected = null;
        Board.SetPieces(result.GameMoveResult?.Board ?? _session.Board);
        Board.SetMarks(new BoardMarks { LastMove = (from, to), Correct = to });

        for (int i = 0; i < result.AutomaticMoveResults.Count; i++)
        {
            MoveInfo reply = _puzzle.SolutionMoves[step + 1 + i];
            await Task.Delay(ReplyDelayMs);
            await Board.SlideAsync(reply.Start!, reply.Target!);

            _lastMove = (reply.Start!, reply.Target!);
            Board.SetPieces(result.AutomaticMoveResults[i].Board);
            Board.SetMarks(new BoardMarks { LastMove = _lastMove });
        }
    }

    // Ճիշտ է. վանդակը կանաչում է, հաշիվը «ցատկում» է, «+1»-ը թռչում է վերև։ Հետո դիրքը կգնա աջ (PlayAsync)։
    private async Task ShowCorrectAsync(PiecePosition from, PiecePosition to)
    {
        Board.SetPieces(_session.Board);
        Board.SetMarks(new BoardMarks { LastMove = (from, to), Correct = to });

        ScoreLabel.Text = _run.Score.ToString();
        _ = PopAsync(ScoreLabel);
        _ = FlyPlusOneAsync();

        await Task.Delay(CorrectHoldMs);
    }

    // Սխալ է. վանդակը կարմրում է, տախտակը ցնցվում է, մի շրջան լցվում է կարմիրով։ Հետո դիրքը կգնա ձախ։
    private async Task ShowWrongAsync(PiecePosition to)
    {
        Board.SetMarks(new BoardMarks { Wrong = to });

        int index = _run.Mistakes - 1;
        if (index >= 0 && index < _mistakeDots.Count)
        {
            SetDot(_mistakeDots[index], filled: true);
            _ = PopAsync(_mistakeDots[index]);
        }
        else if (_mistakeCount is not null)
        {
            UpdateMistakeCount();
            _ = PopAsync(_mistakeCount);
        }

        await ShakeAsync(Board);
        await Task.Delay(WrongHoldMs);
    }

    // ---------------------------------------------------------------
    // Ժամացույց և անիմացիաներ
    // ---------------------------------------------------------------

    private void UpdateClock()
    {
        if (_run.Duration is not TimeSpan duration)
        {
            SecondsLabel.Text = "∞";
            return;
        }

        TimeSpan left = _run.Remaining;
        bool low = left.TotalSeconds <= LowTimeSeconds;

        // Label-ի տեքստի փոփոխությունը layout է պահանջում, դրա համար այն դնում ենք միայն, երբ թիվը փոխվում է։
        int seconds = (int)Math.Ceiling(left.TotalSeconds);
        if (seconds != _shownSeconds)
        {
            _shownSeconds = seconds;
            SecondsLabel.Text = seconds.ToString();
        }

        _timeBar.Fraction = (float)(left.TotalMilliseconds / duration.TotalMilliseconds);
        _timeBar.Fill = low ? WrongColor : _theme.Palette.Accent;

        // Վերջին 10 վայրկյանում գիծը մեղմ «զարկում» է վայրկյանը մեկ. թափանցիկությունը սահուն գնում է
        // 1 → 0.55 → 1 (կոսինուսով), ոչ թե ցատկում։
        _timeBar.Alpha = low ? (float)(0.775 + 0.225 * Math.Cos(left.TotalMilliseconds / 1000 * 2 * Math.PI)) : 1;
        TimeBar.Invalidate();
    }

    private async Task CountdownAsync()
    {
        CountdownOverlay.IsVisible = true;

        for (int n = 3; n >= 1; n--)
        {
            CountdownLabel.Text = n.ToString();
            CountdownLabel.Scale = 1.6;
            CountdownLabel.Opacity = 1;
            await CountdownLabel.ScaleToAsync(1, 300, Easing.CubicOut);
            await Task.Delay(CountdownStepMs - 300);
        }

        CountdownOverlay.IsVisible = false;
    }

    private static async Task PopAsync(VisualElement view)
    {
        await view.ScaleToAsync(1.18, 90, Easing.CubicOut);
        await view.ScaleToAsync(1, 140, Easing.CubicIn);
    }

    private static async Task ShakeAsync(VisualElement view)
    {
        await view.TranslateToAsync(-8, 0, 50);
        await view.TranslateToAsync(7, 0, 50);
        await view.TranslateToAsync(-4, 0, 50);
        await view.TranslateToAsync(0, 0, 50);
    }

    // «+1»-ը մեկն է (XAML-ում). ամեն անգամ նույն Label-ը վերադառնում է սկզբնակետ և նորից թռչում.
    // նոր Label ավելացնելը և հանելը layout և native View-ի ստեղծում էր պահանջում հենց ճիշտ լուծման պահին։
    private async Task FlyPlusOneAsync()
    {
        PlusOneLabel.CancelAnimations();
        PlusOneLabel.TranslationY = 0;
        PlusOneLabel.Opacity = 1;

        await Task.WhenAll(
            PlusOneLabel.TranslateToAsync(48, -28, 550, Easing.CubicOut),
            PlusOneLabel.FadeToAsync(0, 550));
    }

    // Ժամանակի գիծը։ Նախկինում սա Border էր՝ մեջը BoxView, որի լայնությունը (WidthRequest) փոխվում էր
    // 10 անգամ վայրկյանում, և ամեն փոփոխություն ամբողջ էջի դասավորություն (layout) էր պահանջում՝
    // խաղաքարը քաշելու և սահելու ժամանակ նույնպես։ Կտավը պարզապես վերանկարվում է, դրա համար գիծը
    // կարող է շարժվել ամեն կադր՝ առանց «քայլերի»։
    private sealed class TimeBarDrawable : IDrawable
    {
        public float Fraction { get; set; } = 1;   // մնացած ժամանակի մասը (0…1)
        public Color Track { get; set; } = Colors.Gray;
        public Color Fill { get; set; } = Colors.Gray;
        public float Alpha { get; set; } = 1;     // լցված մասի թափանցիկությունը (զարկի համար)

        public void Draw(ICanvas canvas, RectF rect)
        {
            float radius = rect.Height / 2;
            canvas.FillColor = Track;
            canvas.FillRoundedRectangle(rect, radius);

            float width = rect.Width * Math.Clamp(Fraction, 0, 1);
            if (width <= 0)
                return;

            canvas.FillColor = Fill.WithAlpha(Alpha);
            canvas.FillRoundedRectangle(new RectF(rect.X, rect.Y, width, rect.Height), radius);
        }
    }

    // ---------------------------------------------------------------
    // Սխալների շրջաններ և արդյունքների ցանկ
    // ---------------------------------------------------------------

    // Սխալների սահմանով ռեժիմում՝ այդքան շրջան, իսկ «անմահ» ռեժիմում՝ «✕ 0» հաշվիչ։
    private void BuildMistakeDots()
    {
        if (_mode.MaxMistakes is not int max)
        {
            _mistakeCount = new Label
            {
                FontSize = 15,
                FontAttributes = FontAttributes.Bold,
                TextColor = _theme.Palette.TextMuted,
                VerticalOptions = LayoutOptions.Center,
            };
            MistakeDots.Add(_mistakeCount);
            return;
        }

        for (int i = 0; i < max; i++)
        {
            var dot = new Border
            {
                WidthRequest = 22,
                HeightRequest = 22,
                StrokeShape = new Ellipse(),
                StrokeThickness = 1.5,
                Content = new Label
                {
                    Text = "✕",
                    FontSize = 12,
                    TextColor = Colors.White,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center,
                },
            };
            _mistakeDots.Add(dot);
            MistakeDots.Add(dot);
        }
    }

    private void UpdateMistakeCount()
    {
        if (_mistakeCount is null)
            return;

        int mistakes = _run?.Mistakes ?? 0;
        _mistakeCount.Text = $"✕ {mistakes}";
        _mistakeCount.TextColor = mistakes > 0 ? WrongColor : _theme.Palette.TextMuted;
    }

    private void SetDot(Border dot, bool filled)
    {
        dot.BackgroundColor = filled ? WrongColor : Colors.Transparent;
        dot.Stroke = filled ? WrongColor : _theme.Palette.TextMuted.WithAlpha(0.5f);
        if (dot.Content is { } mark)
            mark.Opacity = filled ? 1 : 0;
    }

    private void FillAttemptList()
    {
        LocalizationService loc = LocalizationService.Instance;

        _attempts.Rows = [.. _log.Select((entry, i) => (loc.Format("Timed_PuzzleRow", i + 1), entry.Move, entry.Solved))];
        _attempts.EmptyText = loc["Timed_NoneSolved"];
        AttemptsView.HeightRequest = Math.Max(_log.Count, 1) * AttemptsDrawable.RowHeight;
        AttemptsView.Invalidate();
    }

    // Արդյունքների ցանկը՝ մեկ կտավ։ Նախկինում ամեն տող 5 View էր (Grid, 2 Label, պատկերակ, բաժանարար),
    // և 15 տողի ստեղծումը փորձի ավարտին UI թելը ~120 մվ կանգնեցնում էր (դանդաղ հեռախոսում՝ մի քանի անգամ
    // ավելի), հենց այն պահին, երբ լուծման էկրանը պետք է սահուն մարեր։
    //
    // Տողը. ձախում «Խնդիր N», աջում քայլը (monospace) և ✓/✕ պատկերակը՝ 40 միավոր լայնությամբ սյունակում։
    //
    // Տառաչափը. Label-ները ինքնաբերաբար հետևում են համակարգի տառաչափի կարգավորմանը (Android. Settings →
    // Display → Font size), իսկ կտավը՝ ոչ։ Դրա համար տեքստը և տողի բարձրությունը բազմապատկում ենք նույն
    // գործակցով (FontScale), որ մեծ տառեր ընտրած խաղացողի մոտ ցանկը չմնա մանր՝ էջի մյուս տեքստերի կողքին։
    private sealed class AttemptsDrawable : IDrawable
    {
        private const float FontSize = 13;
        private const float TextLine = 18;     // 13-անոց տեքստի տողի բարձրությունը (գործակից 1-ի դեպքում)
        private const float RowPadding = 14;   // 7 վերևից + 7 ներքևից, ինչպես նախկին Grid-ում
        private const float IconColumn = 40;
        private const float IconSize = 16;

        public static float RowHeight => TextLine * FontScale + RowPadding;

        private static float FontScale =>
#if ANDROID
            Android.App.Application.Context.Resources?.Configuration?.FontScale ?? 1;
#else
            1;
#endif

        private static readonly Microsoft.Maui.Graphics.Font TextFont = new("OpenSansRegular");
        private static readonly Microsoft.Maui.Graphics.Font MoveFont = new("monospace");

        public IReadOnlyList<(string Title, string Move, bool Solved)> Rows { get; set; } = [];
        public string EmptyText { get; set; } = "";
        public Color Text { get; set; } = Colors.White;
        public Color Muted { get; set; } = Colors.Gray;

        public void Draw(ICanvas canvas, RectF rect)
        {
            float rowHeight = RowHeight;
            canvas.FontSize = FontSize * FontScale;
            canvas.Font = TextFont;

            if (Rows.Count == 0)
            {
                canvas.FontColor = Muted;
                canvas.DrawString(EmptyText, rect, HorizontalAlignment.Center, VerticalAlignment.Center);
                return;
            }

            canvas.StrokeColor = Muted.WithAlpha(0.25f);
            canvas.StrokeSize = 0.5f;

            for (int i = 0; i < Rows.Count; i++)
            {
                var (title, move, solved) = Rows[i];
                var row = new RectF(rect.X, rect.Y + i * rowHeight, rect.Width, rowHeight);

                canvas.DrawLine(row.Left, row.Top, row.Right, row.Top);   // բաժանարար՝ ամեն տողից առաջ

                canvas.Font = TextFont;
                canvas.FontColor = Muted;
                canvas.DrawString(title, row, HorizontalAlignment.Left, VerticalAlignment.Center);

                canvas.Font = MoveFont;
                canvas.FontColor = Text;
                canvas.DrawString(move, new RectF(row.X, row.Y, row.Width - IconColumn, rowHeight),
                    HorizontalAlignment.Right, VerticalAlignment.Center);

                var iconCenter = new PointF(row.Right - IconSize / 2, row.Center.Y);
                if (solved)
                    AppIcons.DrawCheck(canvas, CorrectColor, iconCenter, IconSize);
                else
                    AppIcons.DrawClose(canvas, WrongColor, iconCenter, IconSize);
            }
        }
    }

    // ---------------------------------------------------------------
    // Կոճակներ
    // ---------------------------------------------------------------

    // Կոճակները աշխատում են միայն այն ժամանակ, երբ արդյունքի էկրանը իսկապես երևում է։ Սեղմելուց հետո դրոշակը
    // միանգամից հանվում է, որ կրկնակի հպումը երկու փորձ չսկսի (կամ երկու անգամ հետ չգնա)։
    private async void OnAgainClicked(object? sender, EventArgs e)
    {
        if (!_resultShown)
            return;

        _resultShown = false;
        await StartRunAsync();
    }

    private async void OnHomeClicked(object? sender, EventArgs e)
    {
        if (!_resultShown)
            return;

        _resultShown = false;
        await Navigation.PopToRootAsync();
    }
}
