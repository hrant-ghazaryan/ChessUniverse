using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Pieces;
using ChessUniverse.Library.Study;

namespace ChessTests;

// Դասերի բովանդակության ստուգում. ամեն դաս պետք է «աշխատի». դիրքերը ճիշտ են, քայլերի լուծումները
// օրինական են, մատի առաջադրանքներում մատ իսկապես կա, և բոլոր տեքստերը կան երկու լեզվով։
public sealed class StudyLessonsTests
{
    private static readonly string[] Languages = ["hy", "en"];

    public static TheoryData<string> LessonKeys()
    {
        var data = new TheoryData<string>();
        foreach (StudyLessonContent lesson in StudyLessons.All)
            data.Add(lesson.Key);
        return data;
    }

    [Fact]
    public void AllBeginnersLessons_HaveContent()
    {
        StudySection beginners = StudyCurriculum.FindSection("Beginners")!;
        Assert.All(beginners.Lessons, lesson => Assert.True(StudyLessons.Has(lesson.Key), lesson.Key));
    }

    [Fact]
    public void AllBasicTacticsLessons_HaveContent()
    {
        StudyGroup basic = StudyCurriculum.FindSection("Tactics")!.Groups.Single(group => group.Key == "BasicTactics");
        Assert.All(basic.Lessons, lesson => Assert.True(StudyLessons.Has(lesson.Key), lesson.Key));
    }

    [Fact]
    public void EveryLesson_IsInTheCurriculum()
    {
        Assert.NotEmpty(StudyLessons.All);
        Assert.All(StudyLessons.All, lesson => Assert.NotNull(StudyCurriculum.FindLesson(lesson.Key)));
    }

    [Theory]
    [MemberData(nameof(LessonKeys))]
    public void Lesson_HasTextsInBothLanguages(string key)
    {
        StudyLessonContent lesson = StudyLessons.Find(key)!;

        AssertBothLanguages(lesson.Summary, $"{key} summary");
        Assert.InRange(lesson.Steps.Count, 3, 8);

        for (int i = 0; i < lesson.Steps.Count; i++)
        {
            LessonStep step = lesson.Steps[i];
            AssertBothLanguages(step.Text, $"{key}[{i}]");
            if (step.Success is not null)
                AssertBothLanguages(step.Success, $"{key}[{i}] success");
            foreach (LessonText option in step.Options)
                AssertBothLanguages(option, $"{key}[{i}] option");
        }
    }

    [Theory]
    [MemberData(nameof(LessonKeys))]
    public void Lesson_StepsAreSolvable(string key)
    {
        StudyLessonContent lesson = StudyLessons.Find(key)!;

        for (int i = 0; i < lesson.Steps.Count; i++)
        {
            LessonStep step = lesson.Steps[i];
            string where = $"{key}[{i}]";

            switch (step.Kind)
            {
                case LessonStepKind.Tap:
                    Assert.True(step.Goal.Count > 0, $"{where}: tap step without goal");
                    Assert.Equal(step.Goal.Count, step.Goal.Distinct().Count());
                    break;

                case LessonStepKind.Quiz:
                    Assert.InRange(step.Options.Count, 2, 3);
                    Assert.InRange(step.Answer, 0, step.Options.Count - 1);
                    break;

                case LessonStepKind.Move:
                    AssertMoveStepSolvable(step, where);
                    break;
            }
        }
    }

    [Theory]
    [InlineData("Rook", 2, 9)]
    [InlineData("Bishop", 2, 9)]
    [InlineData("Queen", 1, 9)]
    [InlineData("King", 2, 5)]
    [InlineData("Knight", 2, 8)]
    [InlineData("Pawn", 2, 4)]
    public void PieceLessons_TapGoalsAreThePieceMoves(string key, int step, int count)
    {
        Assert.Equal(count, StudyLessons.Find(key)!.Steps[step].Goal.Count);
    }

    [Fact]
    public void QueenShow_HasTwentySevenSquaresFromD4()
    {
        Assert.Equal(27, StudyLessons.Find("Queen")!.Steps[0].Dots.Count);
    }

    // «Նշիր անպաշտպան խաղաքարերը». Goal-ը պետք է լինի ճիշտ սևերի անպաշտպան խաղաքարերը (առանց արքայի)։
    [Fact]
    public void Hanging_TapGoal_IsExactlyTheUndefendedPieces()
    {
        LessonStep step = StudyLessons.Find("Hanging")!.Steps[1];
        ChessBoard board = step.StartPosition().Board;

        var undefended = new List<PiecePosition>();
        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (board[row, col] is not { Color: PieceColor.Black } piece || piece.Type == PieceType.King)
                    continue;

                // Խաղաքարը «պաշտպանված է», եթե սևերը հարձակվում են նրա վանդակի վրա, երբ այնտեղ սպիտակ խաղաքար է։
                var probe = (ChessBoard)board.Clone();
                probe[row, col] = new Pawn(PieceColor.White);
                if (!ChessRules.IsSquareAttacked(probe, new PiecePosition(row, col), PieceColor.Black))
                    undefended.Add(new PiecePosition(row, col));
            }
        }

        Assert.Equal(undefended.OrderBy(Key), step.Goal.OrderBy(Key));
    }

    [Fact]
    public void MoveSession_WrongMove_LeavesTheBoard()
    {
        LessonStep step = StudyLessons.Find("Knight")!.Steps[3];   // Nxf3
        var session = new LessonMoveSession(step);
        ChessBoard before = session.Board;

        LessonMoveResult result = session.TryMove(Square("g1"), Square("h3"));

        Assert.Equal(LessonMoveStatus.Wrong, result.Status);
        Assert.Same(before, session.Board);
        Assert.False(session.IsComplete);
    }

    [Fact]
    public void MoveSession_IllegalMove_IsRejected()
    {
        var session = new LessonMoveSession(StudyLessons.Find("King")!.Steps[3]);

        // Kxd4. զինվորին պաշտպանում է c5-ը։
        Assert.Equal(LessonMoveStatus.Illegal, session.TryMove(Square("e4"), Square("d4")).Status);
        Assert.Equal(LessonMoveStatus.Completed, session.TryMove(Square("e4"), Square("f4")).Status);
    }

    [Fact]
    public void MoveSession_EnPassant_RemovesThePassedPawn()
    {
        var session = new LessonMoveSession(StudyLessons.Find("EnPassant")!.Steps[1]);

        LessonMoveResult result = session.TryMove(Square("e5"), Square("d6"));

        Assert.Equal(LessonMoveStatus.Completed, result.Status);
        Assert.Null(session.Board[Square("d5")]);
        Assert.Equal(PieceType.Pawn, session.Board[Square("d6")]?.Type);
    }

    [Fact]
    public void MoveSession_Castling_MovesTheRook()
    {
        var session = new LessonMoveSession(StudyLessons.Find("Castling")!.Steps[1]);

        Assert.Equal(LessonMoveStatus.Completed, session.TryMove(Square("e1"), Square("g1")).Status);
        Assert.Equal(PieceType.Rook, session.Board[Square("f1")]?.Type);
        Assert.Null(session.Board[Square("h1")]);
    }

    [Fact]
    public void MoveSession_Promotion_BecomesAQueen()
    {
        var session = new LessonMoveSession(StudyLessons.Find("Promotion")!.Steps[2]);

        Assert.Equal(LessonMoveStatus.Completed, session.TryMove(Square("g7"), Square("h8")).Status);
        Assert.Equal(PieceType.Queen, session.Board[Square("h8")]?.Type);
    }

    [Fact]
    public void MoveSession_PieceRestriction_IgnoresOtherPieces()
    {
        var session = new LessonMoveSession(StudyLessons.Find("Check")!.Steps[3]);   // ծածկիր փղով

        Assert.False(session.IsOwnPiece(Square("e1")));
        Assert.Equal([Square("e3")], session.TargetsOf(Square("c1")));
    }

    [Fact]
    public void NextAfter_SkipsLessonsWithoutContent()
    {
        Assert.Equal("Rook", StudyLessons.NextAfter("Board")?.Key);
        Assert.Equal("Fork", StudyLessons.NextAfter("RookMate")?.Key);   // Սկզբնախաղերը և Միջնախաղը դեռ բովանդակություն չունեն
        Assert.Null(StudyLessons.NextAfter("DoubleCheck"));               // բարդ մարտավարությունը նույնպես
    }

    // Մարտավարության «արա քայլը» առաջադրանքներում (Exact) ընդունվում է միայն լուծման քայլը, դրա համար
    // նույն գաղափարով այլ քայլ չպետք է լինի (այլապես խաղացողը կլսեր «սխալ է» ճիշտ գաղափարի համար)։
    // Ստուգում ենք. լուծման շախը միակ անվտանգ շախն է (խաղաքարին չեն կարող վերցնել), որից հետո
    // քայլած խաղաքարը հարձակվում է թիրախի վրա (շամփուրում՝ արքայի «միջով»)։
    [Theory]
    [InlineData("Fork", 1, "e7", "c6")]
    [InlineData("Fork", 3, "d5", "a8")]
    [InlineData("Skewer", 1, "a6", "g6")]
    [InlineData("Skewer", 2, "e4", "a8")]
    [InlineData("Discovered", 3, "c4", "b6")]
    public void TacticCheck_IsTheOnlySafeCheckThatAttacksTheTarget(string key, int stepIndex, string checkSquare, string target)
    {
        LessonStep step = StudyLessons.Find(key)!.Steps[stepIndex];
        FenPosition position = step.StartPosition();
        PieceColor player = position.ActiveTurn;
        PieceColor opponent = ChessRules.Opposite(player);

        var winning = new List<PiecePosition>();
        foreach ((PiecePosition from, PiecePosition to) in OwnMoves(new LessonMoveSession(step)))
        {
            if (!LessonMoves.TryPlay(position.Board, new MoveInfo(from, to), null, out ChessBoard after))
                continue;

            PiecePosition king = ChessBoard.GetKingPosition(after, opponent)!;
            if (!ChessRules.IsChecked(after, king, opponent) || ChessRules.IsSquareAttacked(after, to, opponent))
                continue;

            var xray = (ChessBoard)after.Clone();
            xray[king.Row, king.Col] = null;
            if (ChessRules.MoveValidation(xray, to, Square(target), player))
                winning.Add(to);
        }

        Assert.Equal([Square(checkSquare)], winning);
    }

    [Fact]
    public void DoubleCheckMate_HasOneMatingMove()
    {
        LessonStep step = StudyLessons.Find("DoubleCheck")!.Steps[3];
        var session = new LessonMoveSession(step);

        var mates = OwnMoves(session)
            .Where(move => new LessonMoveSession(step).TryMove(move.From, move.To).Status == LessonMoveStatus.Completed)
            .ToList();

        Assert.Equal([(Square("e4"), Square("g6"))], mates);
    }

    // ---------------------------------------------------------------

    private static void AssertMoveStepSolvable(LessonStep step, string where)
    {
        var session = new LessonMoveSession(step);

        if (step.MoveGoal == LessonMoveGoal.Exact)
        {
            Assert.True(step.Solution.Count % 2 == 1, $"{where}: solution must start and end with the player's move");

            for (int i = 0; i < step.Solution.Count; i += 2)
            {
                MoveInfo move = step.Solution[i];
                LessonMoveResult result = session.TryMove(move.Start!, move.Target!);
                Assert.True(result.Status is LessonMoveStatus.Correct or LessonMoveStatus.Completed, $"{where}: move {i} is {result.Status}");

                if (result.Status == LessonMoveStatus.Correct)
                    session.PlayReply();
            }

            Assert.True(session.IsComplete, $"{where}: not complete after the solution");
            return;
        }

        // Մյուս նպատակների համար. պետք է լինի գոնե մեկ քայլ, որ համապատասխանում է նպատակին։
        bool solvable = OwnMoves(session).Any(move =>
        {
            var probe = new LessonMoveSession(step);
            return probe.TryMove(move.From, move.To).Status == LessonMoveStatus.Completed;
        });

        Assert.True(solvable, $"{where}: no move satisfies {step.MoveGoal}");
    }

    private static IEnumerable<(PiecePosition From, PiecePosition To)> OwnMoves(LessonMoveSession session)
    {
        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                var from = new PiecePosition(row, col);
                foreach (PiecePosition to in session.TargetsOf(from))
                    yield return (from, to);
            }
        }
    }

    private static void AssertBothLanguages(LessonText text, string where)
    {
        foreach (string language in Languages)
            Assert.False(string.IsNullOrWhiteSpace(text.Values.GetValueOrDefault(language)), $"{where}: missing '{language}'");
    }

    private static PiecePosition Square(string name) => PiecePosition.Parse(name);

    private static int Key(PiecePosition square) => square.Row * 8 + square.Col;
}
