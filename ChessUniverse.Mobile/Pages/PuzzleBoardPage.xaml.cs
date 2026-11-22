using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Settings;
using ChessUniverse.Mobile.ViewModels;

namespace ChessUniverse.Mobile.Pages;

public partial class PuzzleBoardPage : ContentPage
{
    private const double BoardSize = 260;

    private readonly PuzzleBoardViewModel _viewModel;
    private readonly ChessPuzzle? _nextPuzzle;
    private readonly BoardTheme _theme = SettingsService.Instance.BoardTheme;
    private readonly Dictionary<BoardSquareViewModel, Border> _squareControls = [];

    public PuzzleBoardPage(ChessPuzzle puzzle)
    {
        InitializeComponent();

        // Հաջորդ խնդիրը փնտրում ենք բնօրինակով (կատեգորիա, բարդություն, համար)։
        _nextPuzzle = PuzzleCatalog
            .GetPuzzles(puzzle.Category, puzzle.Difficulty)
            .FirstOrDefault(next =>
                next.LevelNumber > puzzle.LevelNumber);

        // Կողմը որոշվում է մեկ անգամ՝ էջը բացելիս։ Եթե պետք է, խնդիրը փոխակերպվում է
        // մյուս կողմի համար (գույները փոխվում են, շարքերը շրջվում)։
        PieceColor playerColor = SettingsService.Instance.ResolvePlayerColor();
        ChessPuzzle playable = PuzzleTransform.ForSide(puzzle, playerColor);

        _viewModel = new PuzzleBoardViewModel(
            playable,
            _nextPuzzle is not null);
        BindingContext = _viewModel;

        CreateBoard();
    }

    private void CreateBoard()
    {
        // Խաղացողի կողմը միշտ ներքևում է. սևերի դեպքում տախտակը ցույց ենք տալիս շրջված։
        bool flipped = _viewModel.PlayerColor == PieceColor.Black;

        foreach (BoardSquareViewModel square in _viewModel.Squares)
        {
            Border squareControl = new()
            {
                Padding = 0,
                StrokeThickness = 0,
                BindingContext = square
            };

            TapGestureRecognizer tap = new();
            tap.Tapped += (_, _) => OnSquareSelected(square);
            squareControl.GestureRecognizers.Add(tap);

            Grid.SetRow(squareControl, flipped ? 7 - square.Row : square.Row);
            Grid.SetColumn(squareControl, flipped ? 7 - square.Col : square.Col);

            BoardGrid.Children.Add(squareControl);
            _squareControls.Add(square, squareControl);
        }

        RefreshBoardButtons();
    }

    private void OnSquareSelected(BoardSquareViewModel square)
    {
        _viewModel.SelectSquare(square);
        RefreshBoardButtons();
    }

    private async void OnNextClicked(object? sender, EventArgs e)
    {
        if (_nextPuzzle is null)
            return;

        await Navigation.PushAsync(new PuzzleBoardPage(_nextPuzzle));
        Navigation.RemovePage(this);
    }

    private void RefreshBoardButtons()
    {
        double cell = BoardSize / 8;

        foreach ((BoardSquareViewModel square, Border control) in _squareControls)
        {
            control.Content = square.Piece is { } piece
                ? PieceViews.Create(piece.Type, piece.Color, cell)
                : null;

            control.BackgroundColor = square.IsSelected
                ? _theme.Highlight
                : square.IsLight ? _theme.Light : _theme.Dark;
        }
    }
}
