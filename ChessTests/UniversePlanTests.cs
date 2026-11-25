using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;

namespace ChessTests;

public sealed class UniversePlanTests
{
    [Fact]
    public void Plan_HasAWorldForEverySquare()
    {
        Assert.Equal(UniverseMap.WorldCount, UniversePlan.Worlds.Count);
        Assert.Equal("A2", UniversePlan.ForWorld(1).Square.ToString());
        Assert.Equal("H8", UniversePlan.ForWorld(56).Square.ToString());
    }

    [Fact]
    public void RatingGrows_AlongThePawnPath()
    {
        for (int world = 2; world <= UniverseMap.WorldCount; world++)
            Assert.True(UniversePlan.ForWorld(world).RatingFrom >= UniversePlan.ForWorld(world - 1).RatingFrom);

        Assert.Equal(600, UniversePlan.ForWorld(1).RatingFrom);
        Assert.InRange(UniversePlan.ForWorld(56).RatingTo, 2400, 2600);
    }

    [Fact]
    public void EighthRank_IsTheChapterFinal()
    {
        Assert.All(UniversePlan.Worlds, plan =>
            Assert.Equal(plan.Square.ToString()[1] == '8', plan.IsFinal));
    }

    [Theory]
    [InlineData(1, 'A', PuzzleCategory.MateInOne)]
    [InlineData(9, 'B', PuzzleCategory.BestMove)]
    [InlineData(15, 'C', PuzzleCategory.MateInTwo)]
    [InlineData(36, 'F', PuzzleCategory.MateInThree)]
    public void Chapters_HaveTheirPuzzleKind(int world, char chapter, PuzzleCategory category)
    {
        WorldPlan plan = UniversePlan.ForWorld(world);

        Assert.Equal(chapter, plan.Chapter);
        Assert.Equal(category, plan.Category);
        Assert.NotEmpty(plan.LichessThemes);
    }
}
