using ChessUniverse.Library.Enums;

namespace ChessUniverse.Library.Study;

// Քայլերը դասերում։ Դասի դիրքը հաճախ «կիսատ» է՝ առանց արքայի (օր. «Ձի» դասում տախտակին միայն ձին է)։
// ChessRules-ը արքա է պահանջում (քայլը օրինական է, եթե սեփական արքան շախի տակ չի մնում), դրա համար
// այստեղ. եթե կողմն արքա ունի, քայլերը լրիվ օրինական են (ChessRules), իսկ եթե չունի՝ միայն խաղաքարի
// քայլի ձևն է ստուգվում (MoveValidation)։
public static class LessonMoves
{
    // Խաղաքարի բոլոր քայլերը (իր գույնով)։ Դատարկ վանդակի դեպքում՝ դատարկ ցանկ։
    public static IReadOnlyList<PiecePosition> TargetsOf(ChessBoard board, PiecePosition from, MoveInfo? previousMove = null)
    {
        if (board[from] is not Piece piece)
            return [];

        if (ChessBoard.GetKingPosition(board, piece.Color) is not null)
            return ChessRules.GetLegalMoves(board, from, piece.Color, previousMove);

        var targets = new List<PiecePosition>();
        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                var target = new PiecePosition(row, col);
                if (ChessRules.MoveValidation(board, from, target, piece.Color))
                    targets.Add(target);
            }
        }

        return targets;
    }

    // Քայլից հետո դիրքը (board-ը չի փոխվում)։ Փոխակերպման դեպքում զինվորը դառնում է move.PromotionType
    // (եթե տրված չէ՝ թագուհի)։
    public static bool TryPlay(ChessBoard board, MoveInfo move, MoveInfo? previousMove, out ChessBoard after)
    {
        after = board;
        if (move.Start is null || move.Target is null || board[move.Start] is not Piece piece)
            return false;

        if (ChessBoard.GetKingPosition(board, piece.Color) is not null)
        {
            if (!ChessRules.TrySimulateMove(board, move, piece.Color, previousMove, out after, out _))
                return false;
        }
        else
        {
            if (!ChessRules.MoveValidation(board, move.Start, move.Target, piece.Color))
                return false;

            after = (ChessBoard)board.Clone();
            Game.RegularMove(after, move);
        }

        if (piece.Type == PieceType.Pawn && move.Target.Row is 0 or 7)
            Game.PromotePawn(after, move.Target, move.PromotionType ?? PieceType.Queen);

        return true;
    }
}

public enum LessonMoveStatus
{
    Illegal,    // այդպես քայլել չի կարելի (կամ այս խաղաքարով չէ)
    Wrong,      // օրինական է, բայց առաջադրանքը չէ. տախտակը չի փոխվում
    Correct,    // ճիշտ է, և հակառակորդը պատասխանում է (Reply)
    Completed,  // ճիշտ է, և քայլն ավարտված է
}

public sealed record LessonMoveResult(LessonMoveStatus Status, ChessBoard? BoardAfter = null, MoveInfo? Reply = null);

// «Արա քայլը» քայլի ընթացքը։ Էջը կանչում է TryMove-ը, ցույց է տալիս արդյունքը, իսկ Correct-ի դեպքում
// մի պահ անց կանչում է PlayReply-ը (հակառակորդի պատասխանը)։
public sealed class LessonMoveSession
{
    private readonly LessonStep _step;
    private int _index;   // Solution-ի հաջորդ քայլը

    public LessonMoveSession(LessonStep step)
    {
        _step = step;
        FenPosition position = step.StartPosition();
        Board = position.Board;
        PlayerColor = position.ActiveTurn;
        PreviousMove = position.PreviousMove;
    }

    public ChessBoard Board { get; private set; }

    public PieceColor PlayerColor { get; }

    public MoveInfo? PreviousMove { get; private set; }

    public bool IsComplete { get; private set; }

    public bool AwaitingReply { get; private set; }

    public bool IsOwnPiece(PiecePosition square) =>
        !IsComplete && !AwaitingReply && Board[square]?.Color == PlayerColor &&
        (_step.Piece is null || _step.Piece.Equals(square));

    public IReadOnlyList<PiecePosition> TargetsOf(PiecePosition from) =>
        IsOwnPiece(from) ? LessonMoves.TargetsOf(Board, from, PreviousMove) : [];

    public LessonMoveResult TryMove(PiecePosition from, PiecePosition to)
    {
        if (!IsOwnPiece(from))
            return new LessonMoveResult(LessonMoveStatus.Illegal);

        MoveInfo? expected = _step.MoveGoal == LessonMoveGoal.Exact && _index < _step.Solution.Count ? _step.Solution[_index] : null;
        var move = new MoveInfo(from, to)
        {
            PromotionType = expected is not null && expected.Start!.Equals(from) && expected.Target!.Equals(to) ? expected.PromotionType : null,
        };

        if (!LessonMoves.TryPlay(Board, move, PreviousMove, out ChessBoard after))
            return new LessonMoveResult(LessonMoveStatus.Illegal);

        if (!IsGoal(move, after, expected))
            return new LessonMoveResult(LessonMoveStatus.Wrong);

        Board = after;
        PreviousMove = move;
        _index++;

        if (_step.MoveGoal == LessonMoveGoal.Exact && _index < _step.Solution.Count)
        {
            AwaitingReply = true;
            return new LessonMoveResult(LessonMoveStatus.Correct, after, _step.Solution[_index]);
        }

        IsComplete = true;
        return new LessonMoveResult(LessonMoveStatus.Completed, after);
    }

    // Հակառակորդի պատասխանը (Correct-ից հետո)։ Վերադարձնում է նոր դիրքը։
    public ChessBoard PlayReply()
    {
        if (!AwaitingReply)
            return Board;

        MoveInfo reply = _step.Solution[_index];
        if (!LessonMoves.TryPlay(Board, reply, PreviousMove, out ChessBoard after))
            throw new InvalidOperationException($"Lesson reply {reply.Start}-{reply.Target} is not legal.");

        Board = after;
        PreviousMove = reply;
        _index++;
        AwaitingReply = false;
        return after;
    }

    private bool IsGoal(MoveInfo move, ChessBoard after, MoveInfo? expected)
    {
        PieceColor opponent = ChessRules.Opposite(PlayerColor);

        return _step.MoveGoal switch
        {
            LessonMoveGoal.Exact => expected is not null && expected.Equals(move),
            LessonMoveGoal.Squares => _step.Goal.Contains(move.Target!),
            LessonMoveGoal.Check => ChessBoard.GetKingPosition(after, opponent) is { } king && ChessRules.IsChecked(after, king, opponent),
            LessonMoveGoal.Mate => ChessRules.IsCheckmate(after, opponent, move),
            _ => true,
        };
    }
}
