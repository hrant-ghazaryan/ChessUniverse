using ChessUniverse.Library;
using ChessUniverse.Library.Progress;

namespace ChessTests;

public sealed class UniverseMapTests
{
    [Theory]
    [InlineData(1, "A2")]
    [InlineData(7, "A8")]
    [InlineData(8, "B2")]
    [InlineData(17, "C4")]
    [InlineData(56, "H8")]
    public void SquareOf_FollowsPawnPath(int world, string square)
    {
        Assert.Equal(square, UniverseMap.SquareOf(world).ToString());
    }

    [Fact]
    public void WorldAt_IsInverseOfSquareOf()
    {
        for (int world = 1; world <= UniverseMap.WorldCount; world++)
            Assert.Equal(world, UniverseMap.WorldAt(UniverseMap.SquareOf(world)));
    }

    [Fact]
    public void FirstRank_IsNotAWorld()
    {
        Assert.Null(UniverseMap.WorldAt(new PiecePosition(7, 0)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(57)]
    public void SquareOf_RejectsUnknownWorld(int world)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UniverseMap.SquareOf(world));
    }

    [Fact]
    public void Counts_MatchBoard()
    {
        Assert.Equal(56, UniverseMap.WorldCount);
        Assert.Equal(48, UniverseMap.PuzzlesPerWorld);
        Assert.Equal(0, UniverseMap.PuzzlesDone(new PawnJourney()));
    }
}
