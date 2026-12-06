using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Study;

namespace ChessTests;

// Փոքր որոնում դասերի ստուգման համար. քայլերը գնահատվում են նյութով (զինվոր 1, ձի և փիղ 3, նավակ 5,
// թագուհի 9) և մատով, մի քանի կիսաքայլ խորությամբ (negamax + alpha-beta)։ Դիրքերը դասերում փոքր են,
// դրա համար 4–5 կիսաքայլը բավական արագ է։
//
// Նպատակը՝ գտնել, թե դիրքում որ քայլերն են «լավագույնը». մարտավարության «արա քայլը» առաջադրանքում
// (Exact) լավագույն քայլը պետք է լինի միայն մեկը՝ լուծման քայլը։
internal static class TacticSearch
{
    private const int MateScore = 10_000;

    public sealed record RootMove(MoveInfo Move, int Gain)
    {
        public override string ToString() => $"{Name(Move.Start!)}{Name(Move.Target!)}:{(Gain >= MateScore / 2 ? "mate" : Gain.ToString("+0;-0;0"))}";
    }

    // Արմատի բոլոր քայլերը՝ ամեն մեկի շահով (նյութի փոփոխությունը սկզբնական դիրքի համեմատ), լավագույնից։
    public static IReadOnlyList<RootMove> Analyze(FenPosition position, int depth)
    {
        PieceColor side = position.ActiveTurn;
        int start = Material(position.Board, side);

        var result = new List<RootMove>();
        foreach ((MoveInfo move, ChessBoard after) in Moves(position.Board, side, position.PreviousMove))
        {
            int score = -Search(after, ChessRules.Opposite(side), move, depth - 1, -int.MaxValue, int.MaxValue);
            result.Add(new RootMove(move, score >= MateScore / 2 ? score : score - start));
        }

        return [.. result.OrderByDescending(root => root.Gain)];
    }

    public static string Name(PiecePosition square) => $"{(char)('a' + square.Col)}{8 - square.Row}";

    private static int Search(ChessBoard board, PieceColor side, MoveInfo previous, int depth, int alpha, int beta)
    {
        if (depth == 0)
            return Material(board, side);

        List<(MoveInfo Move, ChessBoard After)> moves = Moves(board, side, previous);
        if (moves.Count == 0)
        {
            PiecePosition? king = ChessBoard.GetKingPosition(board, side);
            return king is not null && ChessRules.IsChecked(board, king, side) ? -(MateScore + depth) : 0;
        }

        foreach ((MoveInfo move, ChessBoard after) in moves)
        {
            int score = -Search(after, ChessRules.Opposite(side), move, depth - 1, -beta, -alpha);
            if (score > alpha)
                alpha = score;
            if (alpha >= beta)
                break;
        }

        return alpha;
    }

    // Օրինական քայլերը՝ վերցնողները առաջինը (alpha-beta-ն այդպես ավելի շատ է կտրում)։
    private static List<(MoveInfo Move, ChessBoard After)> Moves(ChessBoard board, PieceColor side, MoveInfo? previous)
    {
        var captures = new List<(MoveInfo, ChessBoard)>();
        var quiet = new List<(MoveInfo, ChessBoard)>();

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (board[row, col]?.Color != side)
                    continue;

                var from = new PiecePosition(row, col);
                foreach (PiecePosition to in ChessRules.GetLegalMoves(board, from, side, previous))
                {
                    var move = new MoveInfo(from, to);
                    if (!LessonMoves.TryPlay(board, move, previous, out ChessBoard after))
                        continue;

                    (board[to] is null ? quiet : captures).Add((move, after));
                }
            }
        }

        captures.AddRange(quiet);
        return captures;
    }

    private static int Material(ChessBoard board, PieceColor side)
    {
        int total = 0;
        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (board[row, col] is not { } piece)
                    continue;

                int value = piece.Type switch
                {
                    PieceType.Pawn => 1,
                    PieceType.Knight or PieceType.Bishop => 3,
                    PieceType.Rook => 5,
                    PieceType.Queen => 9,
                    _ => 0,
                };
                total += piece.Color == side ? value : -value;
            }
        }

        return total;
    }
}
