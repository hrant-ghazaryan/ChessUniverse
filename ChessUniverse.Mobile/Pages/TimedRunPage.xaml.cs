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
// Ժամացույցը (IDispatcherTimer) «զարկում» է 10 անգամ վայրկյանում. ամեն զարկի ժամանակ էջը
// հարցնում է TimedRun-ին՝ որքան է մնացել, և թարմացնում գիծը։ Ժամանակը ինքը էջը չի հաշվում։
public partial class TimedRunPage : ContentPage
{
    private const int CorrectHoldMs = 300;
    private const int WrongHoldMs = 450;
    private const int CountdownStepMs = 650;
    private const int ReplyDelayMs = 300;
    private const double LowTimeSeconds = 10;

    private static readonly Color CorrectColor = Color.FromArgb("#5DCAA5");
    private static readonly Color WrongColor = Color.FromArgb("#E24B4A");

    private readonly BoardTheme _theme = SettingsService.Instance.BoardTheme;
    private readonly TimedMode _mode;
    private readonly List<Border> _mistakeDots = [];
    private readonly List<(string Move, bool Solved)> _log = [];
    private Label? _mistakeCount;   // «անմահ» ռեժիմում շրջանների փոխարեն՝ «✕ 3»

    private TimedRun _run = null!;                // ստեղծվում է StartRunAsync-ում
    private ChessPuzzleSession _session = null!;
    private ChessPuzzle _puzzle = null!;          // ընթացիկ խնդիրը՝ արդեն խաղացողի կողմի համար
    private PieceColor _playerColor;
    private PiecePosition? _selected;
    private (PiecePosition From, PiecePosition To)? _lastMove;
    private IDispatcherTimer? _timer;
    private bool _busy;
    private bool _finished;
    private bool _started;

    public TimedRunPage(TimedMode mode)
    {
        InitializeComponent();

        _mode = mode;
        Title = TimedModeStyle.Name(mode);

        // Անժամ ռեժիմում ժամանակի գիծ չկա, իսկ վայրկյանների փոխարեն՝ «∞»։
        TimeTrack.IsVisible = mode.IsTimed;
        TimeTrack.BackgroundColor = _theme.Palette.TextMuted.WithAlpha(0.25f);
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
        _timer.Interval = TimeSpan.FromMilliseconds(100);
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

        await RunPanel.FadeToAsync(0, 250);
        RunPanel.IsVisible = false;

        ResultPanel.Opacity = 0;
        ResultPanel.IsVisible = true;
        await ResultPanel.FadeToAsync(1, 300);

        if (newRecord)
        {
            NewRecordBadge.Scale = 0.4;
            await NewRecordBadge.ScaleToAsync(1, 380, Easing.SpringOut);
        }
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
            Select(square);
            return;
        }

        if (_selected is { } from)
            await PlayAsync(from, square);
    }

    private void OnDragStarted(object? sender, PiecePosition square)
    {
        if (!_busy && !_finished && IsOwnPiece(square))
            Select(square);
    }

    // Խաղաքարը վերցրեց, բայց հետ դրեց նույն վանդակում. ընտրությունը և կետերը հանվում են։
    private void OnDragCanceled(object? sender, PiecePosition square)
    {
        // PiecePosition-ը class է առանց == օպերատորի, դրա համար համեմատում ենք Equals-ով (արժեքով)։
        if (_busy || _finished || !square.Equals(_selected))
            return;

        _selected = null;
        Board.SetMarks(new BoardMarks { LastMove = _lastMove });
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
        Board.SetMarks(new BoardMarks { LastMove = _lastMove, Selected = square, Targets = _session.GetLegalMoves(square) });
    }

    private async Task PlayAsync(PiecePosition from, PiecePosition to)
    {
        _busy = true;
        try
        {
            // Անհնար քայլը սխալ չի համարվում. պարզապես հանում ենք ընտրությունը։
            if (!_session.GetLegalMoves(from).Contains(to))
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

            if (result.Status == PuzzleMoveStatus.Completed)
            {
                _run.RecordSolved();
                _log.Add((solutionText, true));
                await ShowCorrectAsync(from, to);
            }
            else
            {
                _run.RecordMistake();
                _log.Add((solutionText, false));
                await ShowWrongAsync(to);
            }

            if (_run.IsFinished || _run.CheckTime())
                await FinishAsync();
            else
                LoadPuzzle();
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

    // Ճիշտ է. վանդակը կանաչում է, հաշիվը «ցատկում» է, «+1»-ը թռչում է վերև։
    private async Task ShowCorrectAsync(PiecePosition from, PiecePosition to)
    {
        Board.SetPieces(_session.Board);
        Board.SetMarks(new BoardMarks { LastMove = (from, to), Correct = to });

        ScoreLabel.Text = _run.Score.ToString();
        _ = PopAsync(ScoreLabel);
        _ = FlyPlusOneAsync();

        await Task.Delay(CorrectHoldMs);
    }

    // Սխալ է. վանդակը կարմրում է, տախտակը ցնցվում է, մի շրջան լցվում է կարմիրով։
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
        await Task.Delay(WrongHoldMs - 200);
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
        double fraction = left.TotalMilliseconds / duration.TotalMilliseconds;
        bool low = left.TotalSeconds <= LowTimeSeconds;

        SecondsLabel.Text = ((int)Math.Ceiling(left.TotalSeconds)).ToString();
        TimeFill.WidthRequest = Math.Max(0, TimeTrack.Width * fraction);
        TimeFill.Color = low ? WrongColor : _theme.Palette.Accent;

        // Վերջին 10 վայրկյանում գիծը «զարկում» է. կես վայրկյանը մեկ փոխում ենք թափանցիկությունը։
        TimeFill.Opacity = low && (int)(left.TotalMilliseconds / 500) % 2 == 1 ? 0.55 : 1;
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

    private async Task FlyPlusOneAsync()
    {
        var plus = new Label
        {
            Text = "+1",
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            TextColor = CorrectColor,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Start,
            TranslationX = 48,
            InputTransparent = true,
        };
        ScoreBox.Add(plus);

        await Task.WhenAll(
            plus.TranslateToAsync(48, -28, 550, Easing.CubicOut),
            plus.FadeToAsync(0, 550));

        ScoreBox.Remove(plus);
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
        dot.Content.Opacity = filled ? 1 : 0;
    }

    private void FillAttemptList()
    {
        AppPalette palette = _theme.Palette;
        LocalizationService loc = LocalizationService.Instance;

        AttemptList.Children.Clear();

        if (_log.Count == 0)
        {
            AttemptList.Add(new Label
            {
                Text = loc["Timed_NoneSolved"],
                FontSize = 13,
                TextColor = palette.TextMuted,
                HorizontalTextAlignment = TextAlignment.Center,
            });
            return;
        }

        for (int i = 0; i < _log.Count; i++)
        {
            var (move, solved) = _log[i];

            var row = new Grid
            {
                ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(new GridLength(40))],
                Padding = new Thickness(0, 7),
            };
            row.Add(new Label { Text = loc.Format("Timed_PuzzleRow", i + 1), FontSize = 13, TextColor = palette.TextMuted }, 0, 0);
            row.Add(new Label { Text = move, FontSize = 13, FontFamily = "monospace", TextColor = palette.Text }, 1, 0);

            View mark = solved
                ? AppIcons.Check(CorrectColor, 16)
                : AppIcons.Close(WrongColor, 16);
            mark.HorizontalOptions = LayoutOptions.End;
            row.Add(mark, 2, 0);

            AttemptList.Add(new BoxView { HeightRequest = 0.5, Color = palette.TextMuted.WithAlpha(0.25f) });
            AttemptList.Add(row);
        }
    }

    // ---------------------------------------------------------------
    // Կոճակներ
    // ---------------------------------------------------------------

    private async void OnAgainClicked(object? sender, EventArgs e) => await StartRunAsync();

    private async void OnHomeClicked(object? sender, EventArgs e) => await Navigation.PopToRootAsync();
}
