namespace ChessTests;

// Վերջնախաղային աղյուսակի ստուգում՝ գրքերից հայտնի փաստերով։
public class EndgameTableTests
{
    [Fact]
    public void LongestMates_MatchKnownValues()
    {
        // KQK-ում ամենաերկար մատը 10 քայլ է (19 կիսաքայլ), KRK-ում՝ 16 քայլ (31 կիսաքայլ)։
        Assert.Equal(19, EndgameTable.Kqk.LongestWhiteWin());
        Assert.Equal(31, EndgameTable.Krk.LongestWhiteWin());
    }

    [Fact]
    public void QueenMateInOne_IsFound()
    {
        IReadOnlyList<EndgameTable.MoveResult> moves = EndgameTable.Analyze("k7/8/1K6/8/8/8/7Q/8 w");

        Assert.Equal("h2h8", moves[0].Move);
        Assert.Equal(EndgameTable.Mate - 1, moves[0].Score);
    }

    [Theory]
    [InlineData("4k3/8/4K3/4P3/8/8/8/8 w", 1)]    // արքան 6-րդ հորիզոնականում զինվորի առջև՝ հաղթանակ
    [InlineData("4k3/8/4K3/4P3/8/8/8/8 b", -1)]   // ... ով էլ քայլի
    [InlineData("8/4k3/8/4K3/4P3/8/8/8 w", 0)]    // օպոզիցիան սևինն է՝ ոչ-ոքի
    [InlineData("8/4k3/8/4K3/4P3/8/8/8 b", -1)]   // օպոզիցիան սպիտակինն է՝ հաղթանակ
    [InlineData("4k3/4P3/4K3/8/8/8/8/8 b", 0)]    // պատ
    [InlineData("k7/8/K7/P7/8/8/8/8 w", 0)]       // նավակային զինվոր, արքան անկյունում՝ ոչ-ոքի
    [InlineData("8/8/8/8/4p3/4k3/8/4K3 b", 1)]    // առաջին դիրքի հայելին՝ սև զինվորով
    public void PawnEndgames_MatchTheory(string fen, int outcome)
    {
        Assert.Equal(outcome, Math.Sign(EndgameTable.Evaluate(fen)));
    }

    // Թագուհի ընդդեմ 7-րդ շարքի զինվորի, սպիտակ արքան հեռու է։
    [Theory]
    [InlineData("K7/8/8/8/8/8/3pk3/7Q w", 1)]     // կենտրոնական զինվոր՝ հաղթանակ
    [InlineData("K7/8/8/8/8/8/2pk4/7Q w", 0)]     // փղային զինվոր՝ ոչ-ոքի (Ka1 և պատ)
    [InlineData("K6Q/8/8/8/8/8/p7/1k6 w", 0)]     // նավակային զինվոր՝ ոչ-ոքի
    [InlineData("k6q/8/8/8/8/8/3KP3/7K b", 0)]    // անհնար դիրք (երկու սպիտակ արքա) չի ընդունվում
    public void QueenAgainstPawn_MatchesTheory(string fen, int outcome)
    {
        if (fen.Count(c => c == 'K') > 1)
        {
            Assert.False(EndgameTable.Covers(fen));
            return;
        }

        Assert.Equal(outcome, Math.Sign(EndgameTable.Evaluate(fen)));
    }

    [Fact]
    public void QueenAgainstPawn_MirroredPositionGivesTheSameResult()
    {
        // Նույն դիրքը, գույները փոխված և տախտակը շրջված։
        Assert.Equal(EndgameTable.Evaluate("K7/8/8/8/8/8/3pk3/7Q w"), EndgameTable.Evaluate("7q/3PK3/8/8/8/8/8/k7 b"));
    }
}
