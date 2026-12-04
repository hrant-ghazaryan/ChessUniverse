using ChessUniverse.Library.Enums;

namespace ChessUniverse.Library;

// Լուծման մեկ քայլը «Դիտել լուծումը»-ի համար. քայլը, նրա նշագրությունը և տախտակը քայլից հետո։
// ByPlayer = false՝ հակառակորդի պատասխանն է (լուծման մեջ քայլերը հերթափոխվում են)։
public sealed record ReplayStep(MoveInfo Move, string San, ChessBoard BoardAfter, bool ByPlayer);

// Խնդրի լուծումը քայլ առ քայլ՝ սկզբնական դիրքից։ Մաքուր հաշվարկ է. խնդիրը չի փոխվում, և
// ամեն քայլի տախտակը առանձին պատճեն է (էջը կարող է ազատ անցնել նախորդ/հաջորդ քայլերին)։
public static class SolutionReplay
{
    public static IReadOnlyList<ReplayStep> Build(ChessPuzzle puzzle, bool letters = false)
    {
        ArgumentNullException.ThrowIfNull(puzzle);

        var steps = new List<ReplayStep>(puzzle.SolutionMoves.Count);
        ChessBoard board = puzzle.InitialBoard;
        PieceColor turn = puzzle.ActiveTurn;
        MoveInfo? previous = puzzle.PreviousMove;

        foreach (MoveInfo move in puzzle.SolutionMoves)
        {
            string san = MoveNotation.ToSan(board, move, turn, previous, letters);
            ChessBoard after = Apply(board, move, turn, previous);

            steps.Add(new ReplayStep(new MoveInfo(move), san, after, turn == puzzle.ActiveTurn));
            board = after;
            previous = move;
            turn = ChessRules.Opposite(turn);
        }

        return steps;
    }

    // Լուծման վերջին քայլի դիրքում՝ բոլոր ԱՅԼ քայլերը, որոնք նույնպես մատ են (նշագրությամբ), օր.
    // b7×c8=♕#-ի կողքին b7×c8=♖#-ը։ Դատարկ է, եթե լուծումը մատով չի ավարտվում։
    // Էջը սա ցույց է տալիս լուծման տակ, որովհետև վերջին քայլում ցանկացած մատ ճիշտ է ընդունվում։
    public static IReadOnlyList<string> AlternativeMates(ChessPuzzle puzzle, bool letters = false)
    {
        ArgumentNullException.ThrowIfNull(puzzle);

        int last = puzzle.SolutionMoves.Count - 1;
        ChessBoard board = puzzle.InitialBoard;
        PieceColor turn = puzzle.ActiveTurn;
        MoveInfo? previous = puzzle.PreviousMove;

        for (int i = 0; i < last; i++)
        {
            board = Apply(board, puzzle.SolutionMoves[i], turn, previous);
            previous = puzzle.SolutionMoves[i];
            turn = ChessRules.Opposite(turn);
        }

        MoveInfo solution = puzzle.SolutionMoves[last];
        if (!IsMate(board, solution, turn, previous))
            return [];

        var mates = new List<string>();
        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (board[row, col] is not { } piece || piece.Color != turn)
                    continue;

                var from = new PiecePosition(row, col);
                foreach (PiecePosition to in ChessRules.GetLegalMoves(board, from, turn, previous))
                {
                    var plain = new MoveInfo(from, to);
                    PieceType?[] promotions = ChessRules.RequiresPawnPromotion(board, plain)
                        ? [PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight]
                        : [null];

                    foreach (PieceType? promotion in promotions)
                    {
                        var move = new MoveInfo(from, to) { PromotionType = promotion };
                        bool isSolution = move.Equals(solution) && promotion == solution.PromotionType;

                        if (!isSolution && IsMate(board, move, turn, previous))
                            mates.Add(MoveNotation.ToSan(board, move, turn, previous, letters));
                    }
                }
            }
        }

        return mates;
    }

    private static ChessBoard Apply(ChessBoard board, MoveInfo move, PieceColor turn, MoveInfo? previous)
    {
        if (!ChessRules.TrySimulateMove(board, move, turn, previous, out ChessBoard after, out MoveType type))
            throw new InvalidOperationException($"Solution move {move.Start}-{move.Target} is illegal.");

        if (type == MoveType.PawnPromotion)
            Game.PromotePawn(after, move.Target!, move.PromotionType ?? PieceType.Queen);

        return after;
    }

    private static bool IsMate(ChessBoard board, MoveInfo move, PieceColor turn, MoveInfo? previous)
    {
        if (!ChessRules.TrySimulateMove(board, move, turn, previous, out ChessBoard after, out MoveType type))
            return false;

        if (type == MoveType.PawnPromotion && !Game.PromotePawn(after, move.Target!, move.PromotionType ?? PieceType.Queen))
            return false;

        return ChessRules.IsCheckmate(after, ChessRules.Opposite(turn), move);
    }
}
