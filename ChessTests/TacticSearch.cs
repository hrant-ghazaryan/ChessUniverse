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
        // "e7e8n"-ի նման (փոխակերպման տառը՝ միայն եթե տեսակը նշված է)։
        public string Uci => $"{Name(Move.Start!)}{Name(Move.Target!)}{Move.PromotionType switch
        {
            PieceType.Queen => "q",
            PieceType.Rook => "r",
            PieceType.Bishop => "b",
            PieceType.Knight => "n",
            _ => "",
        }}";

        public override string ToString() => $"{Uci}:{(Gain >= MateScore / 2 ? "mate" : Gain.ToString("+0;-0;0"))}";
    }

    // Արմատի բոլոր քայլերը՝ ամեն մեկի շահով (նյութի փոփոխությունը սկզբնական դիրքի համեմատ), լավագույնից։
    // underpromotions. փոխակերպման ժամանակ դիտարկել նաև նավակը, փիղը և ձին (այլապես՝ միայն թագուհին)։
    public static IReadOnlyList<RootMove> Analyze(FenPosition position, int depth, bool underpromotions = false)
    {
        PieceColor side = position.ActiveTurn;
        int start = Material(position.Board, side);

        var result = new List<RootMove>();
        foreach ((MoveInfo move, ChessBoard after) in Moves(position.Board, side, position.PreviousMove, underpromotions))
        {
            int score = -Search(after, ChessRules.Opposite(side), move, depth - 1, -int.MaxValue, int.MaxValue, underpromotions);
            result.Add(new RootMove(move, score >= MateScore / 2 ? score : score - start));
        }

        return [.. result.OrderByDescending(root => root.Gain)];
    }

    public static string Name(PiecePosition square) => $"{(char)('a' + square.Col)}{8 - square.Row}";

    // Արմատի այն քայլերը, որոնք ստիպողաբար մատ են տալիս ամենաշատը `moves` քայլում (իր քայլերով հաշված)։
    // Միայն մատ է որոնվում (առանց նյութի գնահատման), ուստի որոնումը կտրվում է անմիջապես. պաշտպանին
    // բավական է մեկ փրկող պատասխան, հարձակվողին՝ մեկ մատ տվող քայլ։ Շատ ավելի արագ է, քան Analyze-ը
    // նույն խորությամբ։
    public static IReadOnlyList<MoveInfo> MatingMoves(FenPosition position, int moves)
    {
        PieceColor side = position.ActiveTurn;
        return [.. Moves(position.Board, side, position.PreviousMove, underpromotions: false)
            .Where(root => EveryReplyIsMated(root.After, ChessRules.Opposite(side), root.Move, moves - 1))
            .Select(root => root.Move)];
    }

    // Արդյոք տվյալ քայլը ստիպողաբար մատ է տալիս ամենաշատը `moves` քայլում (միայն մեկ արմատ. արագ է)։
    public static bool IsMatingMove(FenPosition position, MoveInfo move, int moves)
    {
        PieceColor side = position.ActiveTurn;
        return LessonMoves.TryPlay(position.Board, move, position.PreviousMove, out ChessBoard after) &&
               EveryReplyIsMated(after, ChessRules.Opposite(side), move, moves - 1);
    }

    private static bool CanMate(ChessBoard board, PieceColor side, MoveInfo previous, int moves) =>
        Moves(board, side, previous, underpromotions: false)
            .Any(next => EveryReplyIsMated(next.After, ChessRules.Opposite(side), next.Move, moves - 1));

    // Պաշտպանի քայլն է. արդյոք նա արդեն մատ է, կամ ամեն պատասխանից հետո հարձակվողը մատ է տալիս movesLeft քայլում։
    private static bool EveryReplyIsMated(ChessBoard board, PieceColor defender, MoveInfo previous, int movesLeft)
    {
        List<(MoveInfo Move, ChessBoard After)> replies = Moves(board, defender, previous, underpromotions: false);
        if (replies.Count == 0)
            return ChessBoard.GetKingPosition(board, defender) is { } king && ChessRules.IsChecked(board, king, defender);

        return movesLeft > 0 && replies.All(reply => CanMate(reply.After, ChessRules.Opposite(defender), reply.Move, movesLeft));
    }

    private static int Search(ChessBoard board, PieceColor side, MoveInfo previous, int depth, int alpha, int beta, bool underpromotions)
    {
        if (depth == 0)
            return Material(board, side);

        List<(MoveInfo Move, ChessBoard After)> moves = Moves(board, side, previous, underpromotions);
        if (moves.Count == 0)
        {
            PiecePosition? king = ChessBoard.GetKingPosition(board, side);
            return king is not null && ChessRules.IsChecked(board, king, side) ? -(MateScore + depth) : 0;
        }

        foreach ((MoveInfo move, ChessBoard after) in moves)
        {
            int score = -Search(after, ChessRules.Opposite(side), move, depth - 1, -beta, -alpha, underpromotions);
            if (score > alpha)
                alpha = score;
            if (alpha >= beta)
                break;
        }

        return alpha;
    }

    // Օրինական քայլերը՝ վերցնողները առաջինը (alpha-beta-ն այդպես ավելի շատ է կտրում)։
    private static readonly PieceType?[] QueenOnly = [null];
    private static readonly PieceType?[] AllPromotions = [PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight];

    private static List<(MoveInfo Move, ChessBoard After)> Moves(ChessBoard board, PieceColor side, MoveInfo? previous, bool underpromotions)
    {
        var captures = new List<(MoveInfo, ChessBoard)>();
        var quiet = new List<(MoveInfo, ChessBoard)>();

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (board[row, col] is not { } piece || piece.Color != side)
                    continue;

                var from = new PiecePosition(row, col);
                foreach (PiecePosition to in ChessRules.GetLegalMoves(board, from, side, previous))
                {
                    bool promotes = piece.Type == PieceType.Pawn && to.Row is 0 or 7;
                    foreach (PieceType? promotion in promotes && underpromotions ? AllPromotions : QueenOnly)
                    {
                        var move = new MoveInfo(from, to) { PromotionType = promotion };
                        if (!LessonMoves.TryPlay(board, move, previous, out ChessBoard after))
                            continue;

                        (board[to] is null ? quiet : captures).Add((move, after));
                    }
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
