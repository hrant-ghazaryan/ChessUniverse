using System.ComponentModel;
using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using ChessUniverse.Mobile.ViewModels;

namespace ChessUniverse.Mobile.Pages;

// Մեկ խնդրի էջ։ Այս դասը «ռեժիսոր» է.
//   - տախտակից (PuzzleBoardView) ստանում է, թե ինչ արեց խաղացողը (հպում, քաշում);
//   - ViewModel-ին հարցնում է՝ քայլը ճի՞շտ է;
//   - արդյունքից կախված ցույց է տալիս անիմացիան (սահք, կարմիր վանդակ, պատասխան, մատ)։
// _busy դրոշակը թույլ չի տալիս նոր քայլ սկսել, քանի դեռ նախորդի անիմացիան չի ավարտվել։
public partial class PuzzleBoardPage : ContentPage
{
    private const int WrongHoldMs = 280;
    private const int ReplyDelayMs = 450;
    private const int DonePanelDelayMs = 500;

    private static readonly Color GradeGold = Color.FromArgb("#FAC775");

    private readonly PuzzleBoardViewModel _viewModel;
    private readonly BoardTheme _theme = SettingsService.Instance.BoardTheme;

    private PiecePosition? _selected;
    private (PiecePosition From, PiecePosition To)? _lastMove;
    private TaskCompletionSource<PieceType?>? _promotionChoice;
    private bool _busy;

    public PuzzleBoardPage(ChessPuzzle puzzle)
    {
        InitializeComponent();

        // Կողմը որոշվում է մեկ անգամ՝ էջը բացելիս։ Եթե պետք է, խնդիրը փոխակերպվում է
        // մյուս կողմի համար (գույները փոխվում են, շարքերը շրջվում)։
        PieceColor playerColor = SettingsService.Instance.ResolvePlayerColor();
        _viewModel = new PuzzleBoardViewModel(PuzzleTransform.ForSide(puzzle, playerColor));
        BindingContext = _viewModel;

        TurnDot.Fill = playerColor == PieceColor.White ? Colors.White : PieceViews.Ink;

        // Խաղացողի կողմը միշտ ներքևում է. սևերի դեպքում տախտակը շրջված է։
        Board.Configure(_theme, flipped: playerColor == PieceColor.Black);
        Board.SetPieces(_viewModel.Board);
        Board.SquareTapped += OnSquareTapped;
        Board.DragStarted += OnDragStarted;
        Board.PieceDropped += OnPieceDropped;
        Board.CanDrag = square => !_busy && !_viewModel.IsCompleted && _viewModel.IsOwnPiece(square);

        BuildPromotionChoices();
        UpdateGradeColor();
        _viewModel.PropertyChanged += OnViewModelChanged;
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PuzzleBoardViewModel.GradeText))
            UpdateGradeColor();
    }

    // Ոսկեգույնը լավ է երևում մուգ ֆոնի վրա, իսկ բաց թեմայում (փայտ) օգտագործում ենք accent-ը։
    // «✓»-ը (օգնությամբ) միշտ զուսպ գույնով է։
    private void UpdateGradeColor()
    {
        AppPalette palette = _theme.Palette;
        bool lightTheme = palette.Background.GetLuminosity() > 0.5f;

        GradeLabel.TextColor = _viewModel.IsAssisted
            ? palette.TextMuted
            : lightTheme ? palette.Accent : GradeGold;
    }

    // ---------------------------------------------------------------
    // Խաղացողի գործողությունները տախտակի վրա
    // ---------------------------------------------------------------

    private async void OnSquareTapped(object? sender, PiecePosition square)
    {
        if (_busy || _viewModel.IsCompleted)
            return;

        if (_viewModel.IsOwnPiece(square))
        {
            Select(square);
            return;
        }

        if (_selected is { } from)
            await PlayAsync(from, square);
    }

    private void OnDragStarted(object? sender, PiecePosition square)
    {
        if (!_busy && _viewModel.IsOwnPiece(square))
            Select(square);
    }

    private async void OnPieceDropped(object? sender, (PiecePosition From, PiecePosition To) drop)
    {
        if (_busy || !_viewModel.IsOwnPiece(drop.From))
        {
            await Board.SlideBackAsync(drop.From);
            return;
        }

        await PlayAsync(drop.From, drop.To);
    }

    private void Select(PiecePosition square)
    {
        _selected = square;
        Board.SetMarks(BaseMarks() with
        {
            Selected = square,
            Targets = _viewModel.GetLegalTargets(square),
        });
        _viewModel.ShowSelectTarget();
    }

    private void Deselect()
    {
        _selected = null;
        Board.SetMarks(BaseMarks());
    }

    // Նշումներ, որոնք միշտ պետք է երևան. վերջին քայլը և օգնությունը (եթե օգտվել է)։
    private BoardMarks BaseMarks() => new()
    {
        LastMove = _lastMove,
        HintPiece = _viewModel.HintLevel >= 1 ? _viewModel.HintMove?.Start : null,
        HintArrow = _viewModel.HintLevel >= 2 && _viewModel.HintMove is { Start: { } start, Target: { } target }
            ? (start, target)
            : null,
    };

    // ---------------------------------------------------------------
    // Քայլը և դրա անիմացիան
    // ---------------------------------------------------------------

    private async Task PlayAsync(PiecePosition from, PiecePosition to)
    {
        _busy = true;
        try
        {
            if (!_viewModel.GetLegalTargets(from).Contains(to))
            {
                await Board.SlideBackAsync(from);
                Deselect();
                _viewModel.ShowInvalid();
                return;
            }

            PieceType? promotion = null;
            if (IsPromotionMove(from, to))
            {
                promotion = await AskPromotionAsync();
                if (promotion is null)
                {
                    await Board.SlideBackAsync(from);
                    Deselect();
                    return;
                }
            }

            await Board.SlideAsync(from, to);
            MoveAttempt attempt = _viewModel.Attempt(from, to, promotion);

            switch (attempt.Status)
            {
                case PuzzleMoveStatus.IncorrectMove:
                    await ShowWrongMoveAsync(from, to, attempt.Restarted);
                    break;

                case PuzzleMoveStatus.CorrectMove or PuzzleMoveStatus.Completed:
                    await ShowCorrectMoveAsync(from, to, attempt);
                    break;

                default:
                    await Board.SlideBackAsync(from);
                    Deselect();
                    break;
            }
        }
        finally
        {
            _busy = false;
        }
    }

    // Սխալ. վանդակը կարմրում է, խաղաքարը մի պահ մնում է այնտեղ, հետո վերադառնում։
    private async Task ShowWrongMoveAsync(PiecePosition from, PiecePosition to, bool restarted)
    {
        _selected = null;
        Board.SetMarks(BaseMarks() with { Wrong = to });
        await Task.Delay(WrongHoldMs);
        await Board.SlideBackAsync(from);

        if (restarted)
        {
            _lastMove = null;
            Board.SetPieces(_viewModel.Board);
        }

        Board.SetMarks(BaseMarks());
    }

    private async Task ShowCorrectMoveAsync(PiecePosition from, PiecePosition to, MoveAttempt attempt)
    {
        _selected = null;
        _lastMove = (from, to);
        Board.SetPieces(attempt.BoardAfterPlayer!);
        Board.SetMarks(BaseMarks());

        // Հակառակորդի պատասխանը՝ կարճ դադարից հետո, որ հասկանալի լինի, թե ինչ կատարվեց։
        foreach (var (move, boardAfter) in attempt.Replies ?? [])
        {
            await Task.Delay(ReplyDelayMs);
            await Board.SlideAsync(move.Start!, move.Target!);
            _lastMove = (move.Start!, move.Target!);
            Board.SetPieces(boardAfter);
            Board.SetMarks(BaseMarks());
        }

        if (attempt.Status == PuzzleMoveStatus.Completed)
            await FinishAsync();
        else if (attempt.Replies is { Count: > 0 })
            _viewModel.ShowKeepGoing();
    }

    private async Task FinishAsync()
    {
        PiecePosition? matedKing = FindKing(_viewModel.Board, ChessRules.Opposite(_viewModel.PlayerColor));
        Board.SetMarks(new BoardMarks { LastMove = _lastMove, Mate = matedKing });

        string pawnText = await _viewModel.RecordSolveAsync();

        DoneGradeLabel.Text = _viewModel.GradeText;
        DoneGradeLabel.TextColor = GradeLabel.TextColor;
        DonePawnLabel.Text = pawnText;
        NextButton.IsVisible = ProgressService.Instance.NextPuzzle() is not null;
        ActionRow.IsVisible = false;

        await Task.Delay(DonePanelDelayMs);
        DonePanel.IsVisible = true;
        await DonePanel.TranslateTo(0, 0, 350, Easing.CubicOut);
    }

    // ---------------------------------------------------------------
    // Կոճակներ
    // ---------------------------------------------------------------

    private void OnHintClicked(object? sender, EventArgs e)
    {
        if (_busy || _viewModel.IsCompleted)
            return;

        _viewModel.UseHint();
        _selected = null;
        Board.SetMarks(BaseMarks());
    }

    private void OnRestartClicked(object? sender, EventArgs e)
    {
        if (_busy || _viewModel.IsCompleted)
            return;

        _viewModel.Restart();
        _selected = null;
        _lastMove = null;
        Board.SetPieces(_viewModel.Board);
        Board.SetMarks(BaseMarks());
    }

    private async void OnNextClicked(object? sender, EventArgs e)
    {
        if (ProgressService.Instance.NextPuzzle() is not ChessPuzzle next)
            return;

        // Նոր էջը դնում ենք այս էջի տեղը, որ «հետ»-ը տանի գլխավոր էջ, ոչ թե նախորդ խնդիր։
        await Navigation.PushAsync(new PuzzleBoardPage(next));
        Navigation.RemovePage(this);
    }

    private async void OnHomeClicked(object? sender, EventArgs e) =>
        await Navigation.PopToRootAsync();

    // ---------------------------------------------------------------
    // Փոխակերպում
    // ---------------------------------------------------------------

    private bool IsPromotionMove(PiecePosition from, PiecePosition to) =>
        _viewModel.Board[from]?.Type == PieceType.Pawn && to.Row is 0 or 7;

    // TaskCompletionSource-ը թույլ է տալիս «սպասել» խաղացողի ընտրությանը await-ով.
    // Task-ը ավարտվում է, երբ խաղացողը հպում է խաղաքարին (կամ ֆոնին՝ չեղարկելու համար)։
    private Task<PieceType?> AskPromotionAsync()
    {
        _promotionChoice = new TaskCompletionSource<PieceType?>();
        PromotionOverlay.IsVisible = true;
        return _promotionChoice.Task;
    }

    private void CompletePromotion(PieceType? piece)
    {
        PromotionOverlay.IsVisible = false;
        _promotionChoice?.TrySetResult(piece);
        _promotionChoice = null;
    }

    private void OnPromotionCancelled(object? sender, TappedEventArgs e) => CompletePromotion(null);

    private void BuildPromotionChoices()
    {
        PieceColor color = _viewModel.PlayerColor;

        foreach (PieceType piece in new[] { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight })
        {
            var choice = new Border
            {
                WidthRequest = 60,
                HeightRequest = 60,
                BackgroundColor = _theme.Light,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                Content = PieceViews.Create(piece, color, 60),
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => CompletePromotion(piece);
            choice.GestureRecognizers.Add(tap);

            PromotionChoices.Add(choice);
        }
    }

    private static PiecePosition? FindKing(ChessBoard board, PieceColor color)
    {
        for (int row = 0; row < 8; row++)
            for (int col = 0; col < 8; col++)
                if (board[row, col] is { Type: PieceType.King } king && king.Color == color)
                    return new PiecePosition(row, col);

        return null;
    }
}
