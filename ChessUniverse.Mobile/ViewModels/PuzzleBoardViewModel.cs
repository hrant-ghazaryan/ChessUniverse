using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;

namespace ChessUniverse.Mobile.ViewModels;

public sealed class PuzzleBoardViewModel : INotifyPropertyChanged
{
    private readonly ChessPuzzleSession _session;
    private readonly int _puzzleId;
    private readonly bool _hasNextPuzzle;
    private int _mistakes;   // սխալ քայլերի քանակը. որոշում է գնահատականը (!! կամ !)
    private BoardSquareViewModel? _selectedSquare;
    private string _statusMessage;

    public string Title { get; }

    // Խաղացողի գույնը այս խնդրում (կարող է լինել սև, եթե կարգավորումներում այդպես է ընտրված)։
    public PieceColor PlayerColor => _session.PlayerColor;

    public ObservableCollection<BoardSquareViewModel> Squares { get; }

    public bool IsNextButtonVisible =>
        _session.IsCompleted && _hasNextPuzzle;

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            _statusMessage = value;
            OnPropertyChanged();
        }
    }

    // puzzle-ը արդեն պատրաստված է խաղացողի կողմի համար (տես PuzzleTransform.ForSide)։
    public PuzzleBoardViewModel(
        ChessPuzzle puzzle,
        bool hasNextPuzzle)
    {
        Title = PuzzleTexts.PuzzleTitle(puzzle);
        _session = new ChessPuzzleSession(puzzle);
        _puzzleId = puzzle.Id;
        _hasNextPuzzle = hasNextPuzzle;
        _statusMessage = LocalizationService.Instance[
            puzzle.ActiveTurn == PieceColor.White ? "Puzzle_SelectWhite" : "Puzzle_SelectBlack"];
        Squares = [];

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                Squares.Add(new BoardSquareViewModel(row, col));
            }
        }

        RefreshBoard();
    }

    public void SelectSquare(BoardSquareViewModel square)
    {
        if (_session.IsCompleted)
            return;

        if (_selectedSquare is null)
        {
            Piece? piece = _session.Board[square.Row, square.Col];

            if (piece?.Color != _session.PlayerColor)
            {
                StatusMessage = LocalizationService.Instance["Puzzle_SelectOwnPiece"];
                return;
            }

            _selectedSquare = square;
            square.IsSelected = true;
            StatusMessage = LocalizationService.Instance["Puzzle_SelectTarget"];
            return;
        }

        MoveInfo move = new(
            new PiecePosition(_selectedSquare.Row, _selectedSquare.Col),
            new PiecePosition(square.Row, square.Col));

        _selectedSquare.IsSelected = false;
        _selectedSquare = null;

        PuzzleMoveResult result = _session.TryMove(move);

        StatusMessage = PuzzleTexts.MoveStatus(result.Status);

        if (result.Status == PuzzleMoveStatus.IncorrectMove)
            _mistakes++;

        RefreshBoard();

        if (result.Status == PuzzleMoveStatus.Completed)
        {
            // Գրանցում ենք լուծումը. գլխավոր էջ վերադառնալիս զինվորը կքայլի։
            // Օգնություն դեռ չկա, դրա համար գնահատականը կամ Brilliant է, կամ Good։
            SolveGrade grade = _mistakes == 0 ? SolveGrade.Brilliant : SolveGrade.Good;
            _ = ProgressService.Instance.RecordSolveAsync(_puzzleId, grade);

            OnPropertyChanged(nameof(IsNextButtonVisible));
        }
    }

    private void RefreshBoard()
    {
        foreach (BoardSquareViewModel square in Squares)
        {
            square.UpdatePiece(_session.Board[square.Row, square.Col]);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

// Մեկ վանդակի վիճակը։ Գույնը այստեղ չէ. այն կախված է թեմայից, և նկարում է էջը։
public sealed class BoardSquareViewModel : INotifyPropertyChanged
{
    private bool _isSelected;

    public int Row { get; }

    public int Col { get; }

    // Վանդակի խաղաքարը (null, եթե դատարկ է)։ Tuple-ը պահում է միայն այն, ինչ պետք է նկարելու համար։
    public (PieceType Type, PieceColor Color)? Piece { get; private set; }

    public bool IsLight => (Row + Col) % 2 == 0;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            _isSelected = value;
            OnPropertyChanged();
        }
    }

    public BoardSquareViewModel(int row, int col)
    {
        Row = row;
        Col = col;
    }

    public void UpdatePiece(Piece? piece)
    {
        Piece = piece is null ? null : (piece.Type, piece.Color);
        OnPropertyChanged(nameof(Piece));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
