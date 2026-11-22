using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Intro;

namespace ChessTests;

public sealed class IntroMatesTests
{
    // MemberData-ն xUnit-ին տալիս է թեստի տվյալները. ամեն դիրքի համար
    // առանձին թեստ է գործարկվում, և ձախողման դեպքում երևում է, թե որ ինդեքսն է սխալ։
    public static TheoryData<int> Indexes()
    {
        var data = new TheoryData<int>();
        for (int i = 0; i < IntroMates.All.Count; i++)
            data.Add(i);
        return data;
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void EveryIntroPosition_EndsInCheckmate(int index)
    {
        IntroMate mate = IntroMates.All[index];

        var game = new ChessGame();
        game.LoadFen(mate.Fen);

        // Դիրքը ինքնին դեռ մատ չպետք է լինի։
        Assert.Equal(BoardState.Ongoing,
            ChessRules.GetBoardState(game.Board, game.ActiveTurn, game.PreviousMove));

        MoveResult result = game.TryMove(mate.Move);

        Assert.Equal(BoardState.CheckMate, result.BoardState);
    }
}
