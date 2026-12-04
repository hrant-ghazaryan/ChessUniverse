using ChessUniverse.Library.Enums;

namespace ChessUniverse.Library;

// Քայլի կարճ հանրահաշվական նշագրություն (SAN), ինչպես շախմատի գրքերում. «♖xe8#», «bxc8=♕#», «O-O»։
//
//   - խաղաքարը՝ պատկերով (♔ ♕ ♖ ♗ ♘), զինվորը՝ առանց նշանի. պատկերները լեզվից կախված չեն, դրա համար
//     նույն տեքստը ճիշտ է և՛ հայերեն, և՛ անգլերեն (letters = true → K Q R B N, թեստերի համար);
//   - «x»՝ վերցնում (զինվորի դեպքում դրան նախորդում է ելման ֆայլը. «bxc8»);
//   - եթե նույն տեսակի երկու խաղաքար կարող են գնալ նույն վանդակ, ավելացվում է ֆայլը կամ շարքը («♖ae1»);
//   - «=♕»՝ փոխակերպում, «+»՝ շախ, «#»՝ մատ։
public static class MoveNotation
{
    // Տեքստային ներկայացման ընտրիչ (U+FE0E). առանց դրա որոշ Android տառատեսակներ ♔…♘-ը նկարում են
    // գունավոր էմոջիի տեսքով։
    private const string TextPresentation = "︎";

    public static string ToSan(ChessBoard board, MoveInfo move, PieceColor turn, MoveInfo? previousMove, bool letters = false)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(move);

        if (!ChessRules.TrySimulateMove(board, move, turn, previousMove, out ChessBoard after, out MoveType type))
            throw new ArgumentException($"Illegal move {move.Start}-{move.Target}.", nameof(move));

        PiecePosition from = move.Start!, to = move.Target!;
        Piece piece = board[from]!;
        string text;

        if (type is MoveType.LeftCastling or MoveType.RightCastling)
        {
            text = to.Col < from.Col ? "O-O-O" : "O-O";
        }
        else
        {
            bool capture = board[to] is not null || type == MoveType.EnPassant;
            string square = to.ToString().ToLowerInvariant();

            if (piece.Type == PieceType.Pawn)
            {
                text = capture ? $"{File(from)}x{square}" : square;
            }
            else
            {
                text = Symbol(piece.Type, letters) + Disambiguation(board, from, to, piece, turn, previousMove) +
                       (capture ? "x" : "") + square;
            }

            if (type == MoveType.PawnPromotion)
            {
                PieceType promotion = move.PromotionType ?? PieceType.Queen;
                Game.PromotePawn(after, to, promotion);
                text += "=" + Symbol(promotion, letters);
            }
        }

        PieceColor opponent = ChessRules.Opposite(turn);
        if (ChessRules.IsCheckmate(after, opponent, move))
            return text + "#";

        return ChessRules.IsChecked(after, ChessBoard.GetKingPosition(after, opponent), opponent) ? text + "+" : text;
    }

    public static string Symbol(PieceType type, bool letters = false) => letters
        ? type switch
        {
            PieceType.King => "K",
            PieceType.Queen => "Q",
            PieceType.Rook => "R",
            PieceType.Bishop => "B",
            PieceType.Knight => "N",
            _ => "",
        }
        : type switch
        {
            PieceType.King => "♔" + TextPresentation,
            PieceType.Queen => "♕" + TextPresentation,
            PieceType.Rook => "♖" + TextPresentation,
            PieceType.Bishop => "♗" + TextPresentation,
            PieceType.Knight => "♘" + TextPresentation,
            _ => "",
        };

    private static char File(PiecePosition square) => (char)('a' + square.Col);

    private static char Rank(PiecePosition square) => (char)('0' + 8 - square.Row);

    // Նույն տեսակի մյուս խաղաքարերը, որոնք նույնպես կարող են օրինական քայլով գնալ «to»։ Եթե այդպիսիք կան,
    // նախընտրում ենք ֆայլը, հետո շարքը, և միայն վերջում երկուսը միասին (ինչպես FIDE-ի կանոններում)։
    private static string Disambiguation(ChessBoard board, PiecePosition from, PiecePosition to, Piece piece, PieceColor turn, MoveInfo? previousMove)
    {
        var rivals = new List<PiecePosition>();
        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (row == from.Row && col == from.Col)
                    continue;

                if (board[row, col] is { } other && other.Type == piece.Type && other.Color == piece.Color &&
                    ChessRules.IsLegalMove(board, new MoveInfo(new PiecePosition(row, col), to), turn, previousMove))
                {
                    rivals.Add(new PiecePosition(row, col));
                }
            }
        }

        if (rivals.Count == 0)
            return "";

        if (rivals.All(rival => rival.Col != from.Col))
            return File(from).ToString();

        if (rivals.All(rival => rival.Row != from.Row))
            return Rank(from).ToString();

        return $"{File(from)}{Rank(from)}";
    }
}
