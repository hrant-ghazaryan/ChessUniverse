using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Lichess;

namespace ChessTests;

// Վերջին քայլում ցանկացած մատ ճիշտ է, նաև եթե փոխակերպման խաղաքարը տարբերվում է լուծման մեջ գրվածից։
public sealed class PuzzlePromotionMateTests
{
    // A4 #25. Kg8, f7 g7 h7 զինվորներ, սպիտակ b7 զինվոր, սև նավակ c8. լուծումը b7×c8=Q#։
    private const int BackRankPromotionPuzzle = 100325;

    private static (ChessPuzzleSession Session, MoveInfo Solution) Start()
    {
        ChessPuzzle puzzle = UniversePuzzles.Find(BackRankPromotionPuzzle)!;
        return (new ChessPuzzleSession(puzzle), puzzle.SolutionMoves[0]);
    }

    private static PuzzleMoveStatus Play(ChessPuzzleSession session, MoveInfo solution, PieceType promotion)
    {
        PuzzleMoveResult result = session.TryMove(new MoveInfo(solution.Start!, solution.Target!) { PromotionType = promotion });
        if (result.Status == PuzzleMoveStatus.PromotionRequired)
            result = session.PromotePawn(promotion);
        return result.Status;
    }

    [Theory]
    [InlineData(PieceType.Queen)]   // լուծումը
    [InlineData(PieceType.Rook)]    // նույնպես մատ
    public void MatingPromotion_SolvesThePuzzle(PieceType promotion)
    {
        var (session, solution) = Start();

        Assert.Equal(PuzzleMoveStatus.Completed, Play(session, solution, promotion));
        Assert.True(session.IsCompleted);
    }

    [Theory]
    [InlineData(PieceType.Bishop)]
    [InlineData(PieceType.Knight)]
    public void NonMatingPromotion_IsIncorrect_AndLeavesThePositionUntouched(PieceType promotion)
    {
        var (session, solution) = Start();

        Assert.Equal(PuzzleMoveStatus.IncorrectMove, Play(session, solution, promotion));
        Assert.False(session.IsCompleted);
        Assert.Equal(PieceType.Pawn, session.Board[solution.Start!]?.Type);

        // Նույն դիրքից ճիշտ լուծումը դեռ աշխատում է։
        Assert.Equal(PuzzleMoveStatus.Completed, Play(session, solution, PieceType.Queen));
    }

    // Եթե փոխակերպման խաղաքարը քայլի հետ չի տրվում (ժամանակային ռեժիմ), այն ընտրվում է PromotePawn-ով։
    [Fact]
    public void PromotionChosenLater_StillChecksAgainstTheSolution()
    {
        var (session, solution) = Start();

        Assert.Equal(PuzzleMoveStatus.PromotionRequired, session.TryMove(new MoveInfo(solution.Start!, solution.Target!)).Status);
        Assert.Equal(PuzzleMoveStatus.Completed, session.PromotePawn(PieceType.Queen).Status);
    }
}
