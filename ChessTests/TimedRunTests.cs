using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Timed;

namespace ChessTests;

public sealed class TimedRunTests
{
    // Ժամացույց, որը մենք ինքներս ենք առաջ տանում. թեստը չի սպասում իսկական 30 վայրկյան։
    private sealed class ManualTime : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;
    }

    private static TimedRun NewRun(ManualTime time, int seed = 7) =>
        new(TimedPuzzles.All, seed, time: time);

    [Fact]
    public void ImmortalMode_MistakesNeverEndTheRun()
    {
        var run = new TimedRun(TimedPuzzles.All, 3, TimedModes.Blitz, new ManualTime());
        run.Start();

        for (int i = 0; i < 20; i++)
            run.RecordMistake();

        Assert.False(run.IsFinished);
        Assert.Equal(20, run.Mistakes);
    }

    [Fact]
    public void SuddenDeath_HasNoClock_AndEndsOnFirstMistake()
    {
        var time = new ManualTime();
        var run = new TimedRun(TimedPuzzles.All, 3, TimedModes.SuddenDeath, time);
        run.Start();

        time.Advance(TimeSpan.FromHours(5));
        Assert.False(run.CheckTime());
        Assert.Equal(TimeSpan.MaxValue, run.Remaining);

        run.RecordSolved();
        run.RecordMistake();
        Assert.Equal(TimedRunEnd.TooManyMistakes, run.End);
        Assert.Equal(1, run.Score);
    }

    [Fact]
    public void ModeWithoutAnyLimit_IsRejected()
    {
        var endless = new TimedMode("endless", null, null, false);

        Assert.Throws<ArgumentException>(() => new TimedRun(TimedPuzzles.All, 1, endless));
    }

    [Fact]
    public void EscalatingMode_ServesEasyPuzzlesFirst()
    {
        PuzzleDifficulty[] levels = [PuzzleDifficulty.Hard, PuzzleDifficulty.Easy, PuzzleDifficulty.Medium];
        List<ChessPuzzle> puzzles = [.. TimedPuzzles.All.Take(9).Select((p, i) => new ChessPuzzle(
            p.Id, 1, i + 1, p.Category, levels[i % 3], "T", p.InitialBoard, p.ActiveTurn, p.SolutionMoves))];

        var run = new TimedRun(puzzles, 11, TimedModes.Ladder, new ManualTime());
        run.Start();

        var served = new List<PuzzleDifficulty>();
        for (int i = 0; i < 9; i++)
        {
            served.Add(run.CurrentPuzzle.Difficulty);
            run.RecordSolved();
        }

        Assert.Equal(served.OrderBy(d => d), served);
    }

    [Fact]
    public void NewRun_HasFullTimeAndNoScore()
    {
        var run = NewRun(new ManualTime());

        Assert.Equal(TimeSpan.FromSeconds(30), run.Remaining);
        Assert.Equal(0, run.Score);
        Assert.False(run.IsStarted);
        Assert.False(run.IsFinished);
    }

    [Fact]
    public void Run_EndsWhenTimeIsUp()
    {
        var time = new ManualTime();
        var run = NewRun(time);
        run.Start();

        time.Advance(TimeSpan.FromSeconds(29));
        Assert.False(run.CheckTime());

        time.Advance(TimeSpan.FromSeconds(1));
        Assert.True(run.CheckTime());
        Assert.Equal(TimedRunEnd.TimeUp, run.End);
        Assert.Equal(TimeSpan.Zero, run.Remaining);
    }

    [Fact]
    public void Run_EndsAfterThreeMistakes()
    {
        var run = NewRun(new ManualTime());
        run.Start();

        run.RecordMistake();
        run.RecordSolved();
        run.RecordMistake();
        Assert.False(run.IsFinished);

        run.RecordMistake();
        Assert.Equal(TimedRunEnd.TooManyMistakes, run.End);
        Assert.Equal(1, run.Score);
        Assert.Equal(3, run.Mistakes);
    }

    [Fact]
    public void AnswerAfterTimeUp_IsNotCounted()
    {
        var time = new ManualTime();
        var run = NewRun(time);
        run.Start();

        time.Advance(TimeSpan.FromSeconds(31));
        run.RecordSolved();

        Assert.Equal(0, run.Score);
        Assert.Empty(run.Attempts);
    }

    [Fact]
    public void Attempts_RecordTimeSpentOnEachPuzzle()
    {
        var time = new ManualTime();
        var run = NewRun(time);
        run.Start();

        int firstId = run.CurrentPuzzle.Id;
        time.Advance(TimeSpan.FromSeconds(4));
        run.RecordSolved();
        time.Advance(TimeSpan.FromSeconds(2));
        run.RecordMistake();

        Assert.Equal(new TimedAttempt(firstId, true, TimeSpan.FromSeconds(4)), run.Attempts[0]);
        Assert.Equal(TimeSpan.FromSeconds(2), run.Attempts[1].Elapsed);
    }

    [Fact]
    public void SameSeed_GivesSameOrder()
    {
        List<int> Order(int seed)
        {
            var run = new TimedRun(TimedPuzzles.All, seed, maxMistakes: 100, time: new ManualTime());
            run.Start();
            var ids = new List<int>();
            for (int i = 0; i < 40; i++)
            {
                ids.Add(run.CurrentPuzzle.Id);
                run.RecordSolved();
            }
            return ids;
        }

        Assert.Equal(Order(42), Order(42));
        Assert.NotEqual(Order(42), Order(43));
    }

    [Fact]
    public void EveryPuzzle_AppearsOnceBeforeAnyRepeats()
    {
        var run = new TimedRun(TimedPuzzles.All, 5, time: new ManualTime());
        run.Start();

        var seen = new HashSet<int>();
        for (int i = 0; i < TimedPuzzles.All.Count; i++)
        {
            Assert.True(seen.Add(run.CurrentPuzzle.Id));
            run.RecordSolved();
        }
    }

    [Fact]
    public void TimedPuzzles_AreShort_AndPlayable()
    {
        Assert.True(TimedPuzzles.All.Count > 500);

        foreach (ChessPuzzle puzzle in TimedPuzzles.All)
        {
            Assert.InRange(puzzle.SolutionMoves.Count, 1, TimedPuzzles.MaxSolutionLength);
            Assert.True(ChessUniverse.Library.Lichess.LichessPuzzleConverter.IsPlayable(puzzle));
        }
    }

    [Fact]
    public void CalmModes_GetNoHardPuzzles_LadderGetsAll()
    {
        Assert.DoesNotContain(TimedPuzzles.ForMode(TimedModes.Blitz), p => p.Difficulty == PuzzleDifficulty.Hard);
        Assert.Contains(TimedPuzzles.ForMode(TimedModes.Ladder), p => p.Difficulty == PuzzleDifficulty.Hard);
    }
}
