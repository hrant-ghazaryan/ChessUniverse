using ChessUniverse.Library.Enums;

namespace ChessUniverse.Library;

public sealed class ChessPuzzleSession
{
    private readonly ChessPuzzle _puzzle;
    private readonly ChessGame _game = new();

    private int _nextSolutionMoveIndex;

    public ChessBoard Board => _game.Board;

    public PieceColor ActiveTurn => _game.ActiveTurn;
    public PieceColor PlayerColor => _puzzle.ActiveTurn;

    public bool IsCompleted =>
        _nextSolutionMoveIndex >= _puzzle.SolutionMoves.Count;

    public int CurrentStep => _nextSolutionMoveIndex;
    private MoveInfo? _pendingPromotionMove;

    public ChessPuzzleSession(ChessPuzzle puzzle)
    {
        ArgumentNullException.ThrowIfNull(puzzle);

        if (puzzle.SolutionMoves.Count == 0)
            throw new ArgumentException(
                "Puzzle must contain at least one solution move.",
                nameof(puzzle));

        _puzzle = puzzle;

        Restart();
    }

    public void Restart()
    {
        _game.LoadPosition(
            _puzzle.InitialBoard,
            _puzzle.ActiveTurn,
            _puzzle.PreviousMove);

        _nextSolutionMoveIndex = 0;
        _pendingPromotionMove = null;
    }
    // Ընտրված խաղաքարի օրինական քայլերը (UI-ի կետերի համար)։ Դատարկ է, եթե խնդիրը
    // ավարտված է կամ հիմա խաղացողի հերթը չէ։
    public IReadOnlyList<PiecePosition> GetLegalMoves(PiecePosition from)
    {
        ArgumentNullException.ThrowIfNull(from);

        if (IsCompleted || ActiveTurn != PlayerColor)
            return [];

        return _game.GetLegalMoves(from);
    }

    public MoveInfo? GetHint()
    {
        if (IsCompleted)
            return null;

        MoveInfo expectedMove =
            _puzzle.SolutionMoves[_nextSolutionMoveIndex];

        return new MoveInfo(expectedMove);
    }
    public PuzzleMoveResult PromotePawn(PieceType promotionType)
    {
        if (_pendingPromotionMove is null)
            return new PuzzleMoveResult(PuzzleMoveStatus.InvalidMove);

        if (_pendingPromotionMove.PromotionType != promotionType)
            return new PuzzleMoveResult(PuzzleMoveStatus.IncorrectMove);

        MoveResult gameMoveResult = _game.PromotePawn(promotionType);

        if (gameMoveResult.MoveType == MoveType.InvalidMove)
            return new PuzzleMoveResult(PuzzleMoveStatus.InvalidMove);

        _pendingPromotionMove = null;
        _nextSolutionMoveIndex++;

        return CompletePlayerMove(gameMoveResult);
    }
    public PuzzleMoveResult TryMove(MoveInfo moveInfo)
    {
        ArgumentNullException.ThrowIfNull(moveInfo);

        if (IsCompleted)
            return new PuzzleMoveResult(PuzzleMoveStatus.Completed);

        if (ActiveTurn != PlayerColor)
            return new PuzzleMoveResult(PuzzleMoveStatus.InvalidMove);

        MoveInfo expectedMove =
            _puzzle.SolutionMoves[_nextSolutionMoveIndex];

        // MoveInfo.Equals-ը համեմատում է միայն վանդակները։ Եթե խաղացողը փոխակերպման խաղաքարը արդեն
        // ընտրել է (UI-ն այն փոխանցում է քայլի հետ), այն նույնպես պետք է համընկնի լուծման հետ, թե չէ
        // քայլը «ճիշտ» չէ, և ստուգում ենք՝ գուցե այլընտրանքային մատ է։ Օր. A4 #25. b7×c8=Q# լուծման
        // կողքին b7×c8=R#-ն էլ է մատ (8-րդ շարքում), և նախկինում այն մերժվում էր որպես սխալ։
        bool exact = expectedMove.Equals(moveInfo) &&
            (moveInfo.PromotionType is null || moveInfo.PromotionType == expectedMove.PromotionType);
        bool alternativeMate = !exact && IsAlternativeMate(moveInfo);

        if (!exact && !alternativeMate)
            return new PuzzleMoveResult(PuzzleMoveStatus.IncorrectMove);

        MoveResult gameMoveResult = _game.TryMove(moveInfo);

        if (gameMoveResult.MoveType == MoveType.InvalidMove)
            return new PuzzleMoveResult(PuzzleMoveStatus.InvalidMove);

        if (gameMoveResult.MoveType == MoveType.PawnPromotion)
        {
            if (!alternativeMate && expectedMove.PromotionType is null)
            {
                return new PuzzleMoveResult(
                    PuzzleMoveStatus.InvalidPuzzle,
                    gameMoveResult);
            }

            // Այլընտրանքային մատի դեպքում սպասում ենք խաղացողի ընտրած խաղաքարին (որով մատ է ստացվում),
            // ոչ թե լուծման մեջ գրվածին։
            _pendingPromotionMove = new MoveInfo(alternativeMate ? moveInfo : expectedMove);

            return new PuzzleMoveResult(
                PuzzleMoveStatus.PromotionRequired,
                gameMoveResult);
        }

        _nextSolutionMoveIndex++;

        return CompletePlayerMove(gameMoveResult);
    }

    private PuzzleMoveResult CompletePlayerMove(MoveResult gameMoveResult)
    {
        List<MoveResult> automaticMoves = [];

        while (!IsCompleted && ActiveTurn != PlayerColor)
        {
            MoveInfo opponentMove =
                _puzzle.SolutionMoves[_nextSolutionMoveIndex];

            MoveResult automaticMove = _game.TryMove(opponentMove);

            // Հակառակորդի փոխակերպում. լուծման մեջ նշված խաղաքարով ավարտում ենք քայլը։
            if (automaticMove.MoveType == MoveType.PawnPromotion &&
                _game.IsPromotionPending)
            {
                automaticMove = opponentMove.PromotionType is PieceType promotionType
                    ? _game.PromotePawn(promotionType)
                    : InvalidResult(automaticMove);
            }

            if (automaticMove.MoveType == MoveType.InvalidMove)
            {
                return new PuzzleMoveResult(
                    PuzzleMoveStatus.InvalidPuzzle,
                    gameMoveResult,
                    automaticMoves);
            }

            automaticMoves.Add(automaticMove);
            _nextSolutionMoveIndex++;
        }

        PuzzleMoveStatus status = IsCompleted
            ? PuzzleMoveStatus.Completed
            : PuzzleMoveStatus.CorrectMove;

        return new PuzzleMoveResult(
            status,
            gameMoveResult,
            automaticMoves);
    }

    // Լուծման ՎԵՐՋԻՆ քայլում ցանկացած մատ ճիշտ է համարվում,
    // նույնիսկ եթե այն տարբերվում է լուծման մեջ գրված քայլից։
    private bool IsAlternativeMate(MoveInfo moveInfo)
    {
        bool isFinalMove =
            _nextSolutionMoveIndex == _puzzle.SolutionMoves.Count - 1;

        return isFinalMove && _game.IsCheckmatingMove(moveInfo);
    }

    private static MoveResult InvalidResult(MoveResult source)
        => new(source.Board, MoveType.InvalidMove, BoardState.InvalidMove, source.Turn);
}
