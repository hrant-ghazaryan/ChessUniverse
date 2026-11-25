using ChessUniverse.Library.Enums;

namespace ChessUniverse.Library.Lichess;

// Lichess-ի խնդիրը → մեր ChessPuzzle-ը։
//
// Lichess-ում խնդիրը տրված է այսպես.
//   FEN   — դիրքը ՀԱԿԱՌԱԿՈՐԴԻ քայլից առաջ;
//   Moves — UCI քայլեր ("e2e4", "e7e8q"). առաջինը հակառակորդինն է (այն «ստեղծում» է խնդիրը),
//           հետո՝ խաղացողի լուծումը (խաղացող, հակառակորդ, խաղացող, …)։
// Մենք կիրառում ենք առաջին քայլը, և ստացված դիրքը դառնում է խնդրի սկիզբը, իսկ այդ քայլը՝
// PreviousMove (տախտակի վրա «վերջին քայլ»-ի նշման և en passant-ի համար)։
public static class LichessPuzzleConverter
{
    // null, եթե քայլերը մեր կանոններով անհնար են (այդպիսի խնդիրը ներմուծելիս բաց ենք թողնում)։
    public static ChessPuzzle? Create(
        int id,
        int worldId,
        int levelNumber,
        PuzzleCategory category,
        int rating,
        string fen,
        string uciMoves)
    {
        string[] moves = uciMoves.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (moves.Length < 2)
            return null;

        FenPosition position = FenNotation.ParsePosition(fen);
        var game = new ChessGame();
        game.LoadPosition(position.Board, position.ActiveTurn, position.PreviousMove);

        MoveInfo opening = ParseUci(moves[0]);
        if (!Play(game, opening))
            return null;

        List<MoveInfo> solution = [.. moves.Skip(1).Select(ParseUci)];

        return new ChessPuzzle(
            id,
            worldId,
            levelNumber,
            category,
            DifficultyFor(rating),
            "Lichess",
            game.Board,
            game.ActiveTurn,
            solution,
            new MoveInfo(opening.Start!, opening.Target!));
    }

    // "e2e4" կամ "e7e8q" (փոխակերպման խաղաքարը փոքրատառով)։
    public static MoveInfo ParseUci(string uci)
    {
        if (uci.Length is not (4 or 5))
            throw new FormatException($"Invalid UCI move: '{uci}'.");

        var move = new MoveInfo(PiecePosition.Parse(uci[..2]), PiecePosition.Parse(uci[2..4]));

        if (uci.Length == 5)
        {
            move.PromotionType = uci[4] switch
            {
                'q' => PieceType.Queen,
                'r' => PieceType.Rook,
                'b' => PieceType.Bishop,
                'n' => PieceType.Knight,
                _ => throw new FormatException($"Invalid promotion in UCI move: '{uci}'."),
            };
        }

        return move;
    }

    // Ստուգում է, որ լուծումը մեր կանոններով ամբողջությամբ խաղարկվում է (խաղացողի քայլերը՝
    // TryMove/PromotePawn-ով, հակառակորդինը՝ ավտոմատ)։ Ներմուծելիս անհամապատասխան խնդիրները դուրս ենք թողնում։
    public static bool IsPlayable(ChessPuzzle puzzle)
    {
        var session = new ChessPuzzleSession(puzzle);

        while (!session.IsCompleted)
        {
            MoveInfo expected = session.GetHint()!;
            PuzzleMoveResult result = session.TryMove(new MoveInfo(expected.Start!, expected.Target!));

            if (result.Status == PuzzleMoveStatus.PromotionRequired && expected.PromotionType is PieceType piece)
                result = session.PromotePawn(piece);

            if (result.Status is not (PuzzleMoveStatus.CorrectMove or PuzzleMoveStatus.Completed))
                return false;
        }

        return true;
    }

    private static bool Play(ChessGame game, MoveInfo move)
    {
        MoveResult result = game.TryMove(move);

        if (result.MoveType == MoveType.PawnPromotion && game.IsPromotionPending)
            result = move.PromotionType is PieceType piece ? game.PromotePawn(piece) : result;

        return result.MoveType != MoveType.InvalidMove && !game.IsPromotionPending;
    }

    private static PuzzleDifficulty DifficultyFor(int rating) => rating switch
    {
        < 1200 => PuzzleDifficulty.Easy,
        < 1800 => PuzzleDifficulty.Medium,
        _ => PuzzleDifficulty.Hard,
    };
}
