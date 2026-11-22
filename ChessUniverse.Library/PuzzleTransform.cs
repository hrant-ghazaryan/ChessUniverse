using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Pieces;

namespace ChessUniverse.Library;

// Խնդրի «հայելային» փոխակերպում՝ մյուս կողմի համար։
//
// Շախմատը սիմետրիկ է. եթե բոլոր խաղաքարերի գույները փոխենք և շարքերը շրջենք
// (8-րդ շարքը ↔ 1-ին, 7-րդ ↔ 2-րդ ...), ստացվում է նույն խնդիրը մյուս կողմի համար։
// Ֆայլերը (a…h) չեն փոխվում, դրա համար փոքր ու մեծ փոխատեղումները ճիշտ են մնում։
//
// Բոլոր մեթոդները «մաքուր» են. չեն փոխում ստացած օբյեկտը, միշտ վերադարձնում են նորը։
public static class PuzzleTransform
{
    // Վերադարձնում է խնդիրը այնպես, որ լուծողը լինի side-ը։
    // Եթե խնդիրը արդեն այդ կողմի համար է, վերադարձնում է նույն օբյեկտը (պատճեն պետք չէ)։
    public static ChessPuzzle ForSide(ChessPuzzle puzzle, PieceColor side)
    {
        ArgumentNullException.ThrowIfNull(puzzle);

        return puzzle.ActiveTurn == side ? puzzle : SwapColors(puzzle);
    }

    public static ChessPuzzle SwapColors(ChessPuzzle puzzle)
    {
        ArgumentNullException.ThrowIfNull(puzzle);

        return new ChessPuzzle(
            puzzle.Id,
            puzzle.WorldId,
            puzzle.LevelNumber,
            puzzle.Category,
            puzzle.Difficulty,
            puzzle.Title,
            SwapColors(puzzle.InitialBoard),
            ChessRules.Opposite(puzzle.ActiveTurn),
            puzzle.SolutionMoves.Select(Mirror),
            puzzle.PreviousMove is null ? null : Mirror(puzzle.PreviousMove));
    }

    public static ChessBoard SwapColors(ChessBoard board)
    {
        ArgumentNullException.ThrowIfNull(board);

        var pieces = new Piece?[8, 8];

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (board[row, col] is not Piece piece)
                    continue;

                Piece swapped = CreatePiece(piece.Type, ChessRules.Opposite(piece.Color));
                swapped.HasMoved = piece.HasMoved;   // փոխատեղման իրավունքները պահպանվում են

                pieces[7 - row, col] = swapped;      // ChessBoard-ը ինքն է թարմացնում Position-ը
            }
        }

        return new ChessBoard(pieces);
    }

    public static PiecePosition Mirror(PiecePosition position)
    {
        ArgumentNullException.ThrowIfNull(position);

        return new PiecePosition(7 - position.Row, position.Col);
    }

    public static MoveInfo Mirror(MoveInfo move)
    {
        ArgumentNullException.ThrowIfNull(move);

        if (move.Start is null || move.Target is null)
            throw new ArgumentException("Move must have a start and a target.", nameof(move));

        return new MoveInfo(Mirror(move.Start), Mirror(move.Target))
        {
            PromotionType = move.PromotionType   // փոխակերպման տեսակը (օր. թագուհի) չի փոխվում
        };
    }

    private static Piece CreatePiece(PieceType type, PieceColor color) => type switch
    {
        PieceType.King => new King(color),
        PieceType.Queen => new Queen(color),
        PieceType.Rook => new Rook(color),
        PieceType.Bishop => new Bishop(color),
        PieceType.Knight => new Knight(color),
        PieceType.Pawn => new Pawn(color),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };
}
