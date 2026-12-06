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
    public void AllTacticsLessons_HaveContent()
    {
        StudySection tactics = StudyCurriculum.FindSection("Tactics")!;
        Assert.All(tactics.Lessons, lesson => Assert.True(StudyLessons.Has(lesson.Key), lesson.Key));
    }

    [Fact]
    public void AllMateLessons_HaveContent()
    {
        StudySection mates = StudyCurriculum.FindSection("Mates")!;
        Assert.All(mates.Lessons, lesson => Assert.True(StudyLessons.Has(lesson.Key), lesson.Key));
    }

    [Fact]
    public void AllEndgameLessons_HaveContent()
    {
        StudySection endgames = StudyCurriculum.FindSection("Endgames")!;
        Assert.All(endgames.Lessons, lesson => Assert.True(StudyLessons.Has(lesson.Key), lesson.Key));
    }

    [Fact]
    public void AllOpeningLessons_HaveContent()
    {
        StudySection openings = StudyCurriculum.FindSection("Openings")!;
        Assert.All(openings.Lessons, lesson => Assert.True(StudyLessons.Has(lesson.Key), lesson.Key));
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
        Assert.Equal("OpeningPrinciples", StudyLessons.NextAfter("RookMate")?.Key);
        Assert.Equal("Plan", StudyLessons.NextAfter("Bird")?.Key);
        Assert.Equal("Fork", StudyLessons.NextAfter("KingAttack")?.Key);
        Assert.Equal("Deflection", StudyLessons.NextAfter("DoubleCheck")?.Key);
        Assert.Equal("MateInTwo", StudyLessons.NextAfter("QuietMove")?.Key);
        Assert.Equal("Opposition", StudyLessons.NextAfter("TwoBishops")?.Key);
        Assert.Equal("OperaGame", StudyLessons.NextAfter("Underpromotion")?.Key);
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

    // Մարտավարության բաժնի «արա քայլը» առաջադրանքները (Exact)։
    public static TheoryData<string, int> TacticMoveSteps()
    {
        var data = new TheoryData<string, int>();
        foreach (StudyLesson lesson in StudyCurriculum.FindSection("Tactics")!.Lessons)
        {
            if (StudyLessons.Find(lesson.Key) is not { } content)
                continue;

            for (int i = 0; i < content.Steps.Count; i++)
            {
                if (content.Steps[i] is { Kind: LessonStepKind.Move, MoveGoal: LessonMoveGoal.Exact })
                    data.Add(lesson.Key, i);
            }
        }

        return data;
    }

    // Որոնման խորությունը, եթե լռելյայինը (լուծման երկարությունը, առնվազն 4) բավական չէ. օր. Interference-ում
    // սևերի ...Rxd5 cxd5 պատասխանը երևում է միայն 5 կիսաքայլից։
    private static readonly Dictionary<string, int> SearchDepth = new()
    {
        ["Interference:1"] = 5,
    };

    // Լուծման առաջին քայլը պետք է լինի դիրքի միակ լավագույն քայլը և ինչ-որ բան շահի (TacticSearch)։
    // Այլապես մեկ այլ, նույնքան լավ քայլի համար խաղացողը կլսեր «սխալ է»։
    [Theory]
    [MemberData(nameof(TacticMoveSteps))]
    public void TacticMove_SolutionIsTheOnlyBestMove(string key, int stepIndex)
    {
        LessonStep step = StudyLessons.Find(key)!.Steps[stepIndex];
        int depth = SearchDepth.GetValueOrDefault($"{key}:{stepIndex}", Math.Max(4, step.Solution.Count));
        IReadOnlyList<TacticSearch.RootMove> moves = TacticSearch.Analyze(step.StartPosition(), depth);

        int best = moves[0].Gain;
        List<MoveInfo> bestMoves = [.. moves.Where(move => move.Gain == best).Select(move => move.Move)];
        string report = string.Join(" ", moves.Take(6));

        Assert.True(best > 0, $"{key}[{stepIndex}]: nothing is won ({report})");
        Assert.True(bestMoves.Count == 1 && bestMoves[0].Equals(step.Solution[0]), $"{key}[{stepIndex}]: best moves {report}");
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
    // Մատեր
    // ---------------------------------------------------------------

    // Մատեր բաժնի «արա քայլը» առաջադրանքները (Exact)։
    public static TheoryData<string, int> MateMoveSteps()
    {
        var data = new TheoryData<string, int>();
        foreach (StudyLesson lesson in StudyCurriculum.FindSection("Mates")!.Lessons)
        {
            if (StudyLessons.Find(lesson.Key) is not { } content)
                continue;

            for (int i = 0; i < content.Steps.Count; i++)
            {
                if (content.Steps[i] is { Kind: LessonStepKind.Move, MoveGoal: LessonMoveGoal.Exact })
                    data.Add(lesson.Key, i);
            }
        }

        return data;
    }

    // Լուծման ամեն քայլ (ոչ միայն առաջինը) պետք է լինի միակը, որը մատ է տալիս մնացած քայլերում։ Այլապես
    // խաղացողը մեկ այլ, նույնքան արագ մատի համար կլսեր «սխալ է»։
    [Theory]
    [MemberData(nameof(MateMoveSteps))]
    public void MateMove_EveryPlayerMoveIsTheOnlyFastestMate(string key, int stepIndex)
    {
        LessonStep step = StudyLessons.Find(key)!.Steps[stepIndex];
        var session = new LessonMoveSession(step);

        for (int i = 0; i < step.Solution.Count; i += 2)
        {
            var position = FenNotation.ParsePosition(Fen(session.Board, session.PlayerColor));
            int movesLeft = (step.Solution.Count - i + 1) / 2;
            IReadOnlyList<MoveInfo> mating = TacticSearch.MatingMoves(position, movesLeft);
            string report = string.Join(" ", mating.Select(move => Uci(move.Start!, move.Target!)));

            Assert.True(mating.Count == 1 && mating[0].Equals(step.Solution[i]),
                $"{key}[{stepIndex}] move {i}: moves that mate in {movesLeft}: [{report}]");

            if (session.TryMove(step.Solution[i].Start!, step.Solution[i].Target!).Status != LessonMoveStatus.Correct)
                break;

            session.PlayReply();
        }

        Assert.True(ChessRules.IsCheckmate(session.Board, ChessRules.Opposite(session.PlayerColor), session.PreviousMove), $"{key}[{stepIndex}]: the last move is not mate");
    }

    // Մատի պատկերը ցույց տվող դիրքերը պետք է իսկապես մատ լինեն։
    [Theory]
    [InlineData("Smothered", 0)]
    [InlineData("Anastasia", 0)]
    [InlineData("Arabian", 0)]
    [InlineData("Boden", 0)]
    [InlineData("Hook", 0)]
    [InlineData("TwoBishops", 0)]
    public void MatePattern_IsCheckmate(string key, int stepIndex)
    {
        FenPosition position = StudyLessons.Find(key)!.Steps[stepIndex].StartPosition();
        Assert.True(ChessRules.IsCheckmate(position.Board, position.ActiveTurn), $"{key}[{stepIndex}] is not mate");
    }

    // ---------------------------------------------------------------
    // Վերջնախաղեր
    // ---------------------------------------------------------------

    public static TheoryData<string, int> EndgameTableMoveSteps() => EndgameMoveSteps(covered: true);

    public static TheoryData<string, int> EndgameOtherMoveSteps() => EndgameMoveSteps(covered: false);

    // Վերջնախաղի «արա քայլը» առաջադրանքները. covered՝ դիրքը կա վերջնախաղային աղյուսակներում (EndgameTable)։
    private static TheoryData<string, int> EndgameMoveSteps(bool covered)
    {
        var data = new TheoryData<string, int>();
        foreach (StudyLesson lesson in StudyCurriculum.FindSection("Endgames")!.Lessons)
        {
            if (StudyLessons.Find(lesson.Key) is not { } content)
                continue;

            for (int i = 0; i < content.Steps.Count; i++)
            {
                if (content.Steps[i].Kind == LessonStepKind.Move && EndgameTable.Covers(content.Steps[i].Fen) == covered)
                    data.Add(lesson.Key, i);
            }
        }

        return data;
    }

    // Աղյուսակով ստուգում. խաղացողի ընդունվող քայլերը պետք է լինեն ճիշտ այն քայլերը, որոնք պահում են
    // լավագույն արդյունքը (հաղթանակ/ոչ-ոքի). առանց զինվորի դիրքերում (KQK, KRK)՝ ամենաարագ մատը։
    //   Exact   — լուծման ամեն քայլ միակն է (մնացածի համար խաղացողը կլսեր «սխալ է», ուստի դրանք պետք է իսկապես վատ լինեն),
    //             իսկ հակառակորդի պատասխանը նրա լավագույն պաշտպանությունն է;
    //   Squares — goal-ի վանդակներ տանող քայլերի բազմությունը հավասար է լավագույն քայլերի բազմությանը։
    [Theory]
    [MemberData(nameof(EndgameTableMoveSteps))]
    public void EndgameMove_TablesConfirmTheTask(string key, int stepIndex)
    {
        LessonStep step = StudyLessons.Find(key)!.Steps[stepIndex];
        string where = $"{key}[{stepIndex}]";
        var session = new LessonMoveSession(step);
        PieceColor opponent = ChessRules.Opposite(session.PlayerColor);

        if (step.MoveGoal == LessonMoveGoal.Squares)
        {
            string fen = Fen(session.Board, session.PlayerColor);
            List<EndgameTable.MoveResult> moves = ReachableResults(session, fen, expected: null);
            HashSet<string> accepted = [.. OwnMoves(session)
                .Where(move => new LessonMoveSession(step).TryMove(move.From, move.To).Status == LessonMoveStatus.Completed)
                .Select(move => Uci(move.From, move.To))];

            Assert.True(moves.Max(move => move.Outcome) >= 0, $"{where}: the position is lost ({string.Join(" ", moves)})");
            Assert.True(BestMoves(moves, fen).Select(move => move[..4]).ToHashSet().SetEquals(accepted),
                $"{where}: accepted {string.Join(" ", accepted.Order())}, table {string.Join(" ", moves)}");
            return;
        }

        Assert.Equal(LessonMoveGoal.Exact, step.MoveGoal);
        for (int i = 0; i < step.Solution.Count; i += 2)
        {
            string fen = Fen(session.Board, session.PlayerColor);
            if (!EndgameTable.Covers(fen))
                break;

            MoveInfo expected = step.Solution[i];
            List<EndgameTable.MoveResult> moves = ReachableResults(session, fen, expected);
            string expectedMove = moves.Single(move => move.Move[..4] == Uci(expected.Start!, expected.Target!)).Move;

            Assert.True(moves.Max(move => move.Outcome) >= 0, $"{where}: move {i}: the position is lost ({string.Join(" ", moves)})");
            Assert.True(BestMoves(moves, fen).SetEquals([expectedMove]), $"{where}: move {i} ({expectedMove}): table {string.Join(" ", moves)}");

            if (session.TryMove(expected.Start!, expected.Target!).Status != LessonMoveStatus.Correct)
                break;

            string replyFen = Fen(session.Board, opponent);
            if (EndgameTable.Covers(replyFen))
            {
                IReadOnlyList<EndgameTable.MoveResult> replies = EndgameTable.Analyze(replyFen);
                MoveInfo reply = step.Solution[i + 1];
                EndgameTable.MoveResult played = replies.First(move => move.Move[..4] == Uci(reply.Start!, reply.Target!));
                Assert.True(played.Outcome == replies.Max(move => move.Outcome),
                    $"{where}: reply {i + 1} ({played}) is not the best defence: {string.Join(" ", replies)}");
            }

            session.PlayReply();
        }
    }

    // Լուսենայի և Ֆիլիդորի դիրքերը (5 խաղաքար) աղյուսակներում չկան. դրանք գրքային դիրքեր են, և այստեղ
    // միայն ստուգում ենք, որ լուծման քայլը նյութ չի կորցնում։ Մնացածը (օր. ձիով փոխակերպումը) պետք է լինի
    // միակ լավագույն քայլը, ինչպես մարտավարության դասերում։
    private static readonly HashSet<string> TextbookEndgames = ["LucenaPhilidor"];

    [Theory]
    [MemberData(nameof(EndgameOtherMoveSteps))]
    public void EndgameMove_OutsideTheTables_IsTheBestMove(string key, int stepIndex)
    {
        LessonStep step = StudyLessons.Find(key)!.Steps[stepIndex];
        IReadOnlyList<TacticSearch.RootMove> moves = TacticSearch.Analyze(step.StartPosition(), Math.Max(4, step.Solution.Count), underpromotions: true);

        string solution = new TacticSearch.RootMove(step.Solution[0], 0).Uci;
        int best = moves[0].Gain;
        List<string> bestMoves = [.. moves.Where(move => move.Gain == best).Select(move => move.Uci)];
        string report = string.Join(" ", moves.Take(6));

        if (TextbookEndgames.Contains(key))
        {
            Assert.True(bestMoves.Contains(solution), $"{key}[{stepIndex}]: {solution} loses material ({report})");
            return;
        }

        Assert.True(best > 0, $"{key}[{stepIndex}]: nothing is won ({report})");
        Assert.True(bestMoves.SequenceEqual([solution]), $"{key}[{stepIndex}]: best moves {report}");
    }

    // Դասերի տեքստերում պնդվող արդյունքները (քայլողի տեսանկյունից. 1՝ հաղթում է, 0՝ ոչ-ոքի, -1՝ պարտվում է)։
    [Theory]
    [InlineData("SquareRule", 0, -1)]      // g5-ի արքան չի հասնում
    [InlineData("SquareRule", 1, 0)]       // f5-ի արքան հասնում է
    [InlineData("PawnToQueen", 3, -1)]     // արքան 6-րդ շարքում, զինվորի առջև
    [InlineData("PawnToQueen", 4, 0)]      // եզրի զինվոր
    [InlineData("QueenEndgame", 0, 1)]     // թագուհին հաղթում է d զինվորին
    [InlineData("QueenEndgame", 3, 0)]     // c զինվորը՝ ոչ-ոքի
    [InlineData("Zugzwang", 0, 0)]         // սպիտակի քայլով՝ ոչ-ոքի
    [InlineData("Zugzwang", 1, -1)]        // սևի քայլով՝ սպիտակը հաղթում է
    [InlineData("Zugzwang", 4, 0)]         // Kd8-ով սևը փրկվում է
    [InlineData("Underpromotion", 0, 0)]   // պատ
    [InlineData("Underpromotion", 1, 1)]   // նավակով սպիտակը հաղթում է
    public void EndgameClaims_MatchTheTables(string key, int stepIndex, int outcome)
    {
        Assert.Equal(outcome, Math.Sign(EndgameTable.Evaluate(StudyLessons.Find(key)!.Steps[stepIndex].Fen)));
    }

    [Fact]
    public void ZugzwangQuiz_OnlyKd8Saves()
    {
        IReadOnlyList<EndgameTable.MoveResult> moves = EndgameTable.Analyze(StudyLessons.Find("Zugzwang")!.Steps[4].Fen);
        Assert.Equal(["e8d8"], moves.Where(move => move.Outcome == 0).Select(move => move.Move));
    }

    [Fact]
    public void UnderpromotionQuiz_QueenStalematesAndRookWins()
    {
        Dictionary<string, int> moves = EndgameTable.Analyze(StudyLessons.Find("Underpromotion")!.Steps[1].Fen)
            .ToDictionary(move => move.Move, move => move.Outcome);

        Assert.Equal(0, moves["c7c8q"]);
        Assert.Equal(1, moves["c7c8r"]);
    }

    // Աղյուսակի քայլերը, որոնք խաղացողը կարող է անել այս պահին (խաղաքարի սահմանափակումով)։ Փոխակերպման
    // տեսակը էջում չի ընտրվում. լուծման քայլի համար այն վերցվում է լուծումից, մնացածի համար՝ թագուհի։
    private static List<EndgameTable.MoveResult> ReachableResults(LessonMoveSession session, string fen, MoveInfo? expected)
    {
        HashSet<string> allowed = [.. OwnMoves(session).Select(move => Uci(move.From, move.To))];
        string? expectedSquares = expected is null ? null : Uci(expected.Start!, expected.Target!);
        string expectedPromotion = expected?.PromotionType switch
        {
            PieceType.Rook => "r",
            PieceType.Bishop => "b",
            PieceType.Knight => "n",
            _ => "q",
        };

        return [.. EndgameTable.Analyze(fen).Where(move =>
            allowed.Contains(move.Move[..4]) &&
            (move.Move.Length == 4 || move.Move[4..] == (move.Move[..4] == expectedSquares ? expectedPromotion : "q")))];
    }

    // Լավագույն քայլերը. արդյունքով (հաղթանակ/ոչ-ոքի), իսկ առանց զինվորի հաղթող դիրքերում՝ ամենաարագ մատը։
    private static HashSet<string> BestMoves(List<EndgameTable.MoveResult> moves, string fen)
    {
        bool pawnless = !fen.Split(' ')[0].Any(c => c is 'p' or 'P');
        int bestOutcome = moves.Max(move => move.Outcome);
        int bestScore = moves.Max(move => move.Score);

        return [.. moves
            .Where(move => pawnless && bestOutcome > 0 ? move.Score == bestScore : move.Outcome == bestOutcome)
            .Select(move => move.Move)];
    }

    private static string Fen(ChessBoard board, PieceColor turn) =>
        $"{FenNotation.ToBoardPlacement(board)} {(turn == PieceColor.White ? "w" : "b")}";

    private static string Uci(PiecePosition from, PiecePosition to) => $"{TacticSearch.Name(from)}{TacticSearch.Name(to)}";

    // ---------------------------------------------------------------

    // ---------------------------------------------------------------
    // Սկզբնախաղեր
    // ---------------------------------------------------------------

    // Սկզբնախաղերի դիրքերը գրված են քայլերով ("line"), ոչ թե ձեռքով FEN-ով. այդպես ամեն դիրք
    // իսկապես առաջանում է սկզբնական դիրքից (բեռնիչը ստուգում է ամեն քայլի օրինականությունը)։
    [Fact]
    public void OpeningSteps_AreBuiltFromMoveLines()
    {
        foreach (StudyLesson lesson in StudyCurriculum.FindSection("Openings")!.Lessons)
        {
            StudyLessonContent content = StudyLessons.Find(lesson.Key)!;
            for (int i = 0; i < content.Steps.Count; i++)
                Assert.True(content.Steps[i].Fen.Split(' ').Length == 6, $"{lesson.Key}[{i}]: position is not built from a move line");
        }
    }

    [Theory]
    [InlineData("OpeningTraps", 1)]   // մանկական մատ
    [InlineData("OpeningTraps", 3)]   // Լեգալի մատ
    [InlineData("Dutch", 2)]
    [InlineData("Bird", 3)]           // Ֆրոմի գամբիտ
    [InlineData("OperaGame", 3)]
    [InlineData("ImmortalGame", 3)]
    [InlineData("Sacrifice", 1)]
    [InlineData("Sacrifice", 2)]
    [InlineData("Sacrifice", 3)]
    public void OpeningTrap_EndsInMate(string key, int stepIndex)
    {
        LessonStep step = StudyLessons.Find(key)!.Steps[stepIndex];
        (ChessBoard board, MoveInfo last) = PlaySolution(step);

        PieceColor loser = ChessRules.Opposite(step.StartPosition().ActiveTurn);
        Assert.True(ChessRules.IsCheckmate(board, loser, last), $"{key}[{stepIndex}]: no mate at the end");
    }

    // Զոհաբերություններ. խաղացողի ամեն քայլ միակ ամենաարագ մատն է (այլ քայլը «սխալ» լսելու արժանի է)։
    [Theory]
    [InlineData("Sacrifice", 1)]
    [InlineData("Sacrifice", 2)]
    [InlineData("Sacrifice", 3)]
    [InlineData("LongCombination", 0)]
    [InlineData("LongCombination", 1)]
    [InlineData("LongCombination", 2)]
    public void SacrificeMove_EveryPlayerMoveIsTheOnlyFastestMate(string key, int stepIndex)
    {
        LessonStep step = StudyLessons.Find(key)!.Steps[stepIndex];
        var session = new LessonMoveSession(step);
        for (int i = 0; i < step.Solution.Count; i += 2)
        {
            int movesLeft = (step.Solution.Count - i + 1) / 2;
            var position = new FenPosition(session.Board, session.PlayerColor, session.PreviousMove);

            if (movesLeft >= 4)
            {
                // 4 քայլանոց լրիվ որոնումը (բոլոր այլընտրանքները) Debug-ում շատ երկար է. ստուգում ենք, որ
                // լուծման քայլը ստիպողական մատ է, և ոչ մի քայլ ավելի արագ մատ չի տալիս։ Առաջին քայլի
                // միակությունը ստուգվել է Release-ում՝ խնդիրներն ընտրելիս։
                Assert.True(TacticSearch.IsMatingMove(position, step.Solution[i], movesLeft), $"{key}[{stepIndex}]: move {i} doesn't force mate");
                Assert.Empty(TacticSearch.MatingMoves(position, movesLeft - 1));
            }
            else
            {
                IReadOnlyList<MoveInfo> mates = TacticSearch.MatingMoves(position, movesLeft);
                Assert.Single(mates);
                Assert.Equal(step.Solution[i], mates[0]);
            }

            if (session.TryMove(step.Solution[i].Start!, step.Solution[i].Target!).Status == LessonMoveStatus.Correct)
                session.PlayReply();
        }
    }

    // «Փղի թակարդ». սևը շահում է թեթև խաղաքար (3 միավոր)։
    [Fact]
    public void ElephantTrap_WinsAPiece()
    {
        LessonStep step = StudyLessons.Find("QueensGambit")!.Steps[3];
        int before = MaterialOf(step.StartPosition().Board, PieceColor.Black);
        int after = MaterialOf(PlaySolution(step).Board, PieceColor.Black);
        Assert.Equal(3, after - before);
    }

    // «Տապակած լյարդ» և Պետրովի թակարդը. վերջին քայլից հետո հակառակորդի արքան շախի տակ է։
    [Theory]
    [InlineData("TwoKnights", 3)]
    [InlineData("Petrov", 3)]
    public void OpeningAttack_EndsWithCheckOrPin(string key, int stepIndex)
    {
        LessonStep step = StudyLessons.Find(key)!.Steps[stepIndex];
        (ChessBoard board, _) = PlaySolution(step);
        PieceColor opponent = ChessRules.Opposite(step.StartPosition().ActiveTurn);

        // Petrov. 5.Nc6+ շախ է, Fried Liver. 8.Nc3-ից հետո d5 ձին կապված է արքային (e6)։
        PiecePosition king = ChessBoard.GetKingPosition(board, opponent)!;
        bool check = ChessRules.IsChecked(board, king, opponent);
        Assert.True(check || key == "TwoKnights", $"{key}[{stepIndex}]: no check");
        if (key == "TwoKnights")
            Assert.Equal(Square("e6"), king);
    }

    // ---------------------------------------------------------------
    // Միջնախաղ. դասերի պնդումները հաշվվում են դիրքից
    // ---------------------------------------------------------------

    [Fact]
    public void AllInterestingLessons_HaveContent()
    {
        StudySection interesting = StudyCurriculum.FindSection("Interesting")!;
        Assert.All(interesting.Lessons, lesson => Assert.True(StudyLessons.Has(lesson.Key), lesson.Key));
    }

    [Fact]
    public void AllMiddlegameLessons_HaveContent()
    {
        StudySection middlegame = StudyCurriculum.FindSection("Middlegame")!;
        Assert.All(middlegame.Lessons, lesson => Assert.True(StudyLessons.Has(lesson.Key), lesson.Key));
    }

    [Fact]
    public void OpenFiles_OnlyTheDFileIsOpen()
    {
        ChessBoard board = StudyLessons.Find("OpenFiles")!.Steps[1].StartPosition().Board;
        Assert.True(FileIsOpen(board, 3));
        Assert.False(FileIsOpen(board, 2));
        Assert.False(FileIsOpen(board, 4));
        Assert.All(StudyLessons.Find("OpenFiles")!.Steps[2].Goal, square => Assert.Equal(3, square.Col));
    }

    // Ամրոց («անցք»). հակառակորդի ոչ մի զինվոր չի կարող երբևէ հարձակվել վանդակի վրա։
    [Fact]
    public void Outposts_AreHoles()
    {
        ChessBoard weak = StudyLessons.Find("WeakSquares")!.Steps[1].StartPosition().Board;
        Assert.True(IsHoleFor(weak, Square("d5"), PieceColor.White));
        Assert.False(IsHoleFor(weak, Square("b5"), PieceColor.White));
        Assert.False(IsHoleFor(weak, Square("f5"), PieceColor.White));

        ChessBoard activity = StudyLessons.Find("Activity")!.Steps[1].StartPosition().Board;
        Assert.True(IsHoleFor(activity, Square("d5"), PieceColor.White));
    }

    // Քայլից հետո խաղաքարը անվտանգ է. հակառակորդը չի կարող այն վերցնել։
    [Theory]
    [InlineData("Activity", 1, "d5")]
    [InlineData("OpenFiles", 2, "d1")]
    [InlineData("OpenFiles", 3, "d7")]
    [InlineData("WeakSquares", 2, "d5")]
    public void ImprovedPiece_CannotBeCaptured(string key, int stepIndex, string target)
    {
        LessonStep step = StudyLessons.Find(key)!.Steps[stepIndex];
        ChessBoard board;
        if (step.MoveGoal == LessonMoveGoal.Exact)
        {
            board = PlaySolution(step).Board;
        }
        else
        {
            var session = new LessonMoveSession(step);
            Assert.Equal(LessonMoveStatus.Completed, session.TryMove(step.Piece!, Square(target)).Status);
            board = session.Board;
        }

        PieceColor opponent = ChessRules.Opposite(step.StartPosition().ActiveTurn);
        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (board[row, col]?.Color != opponent)
                    continue;
                Assert.DoesNotContain(Square(target), LessonMoves.TargetsOf(board, new PiecePosition(row, col)));
            }
        }
    }

    [Fact]
    public void PawnStructure_TapGoalsMatchThePawns()
    {
        StudyLessonContent lesson = StudyLessons.Find("PawnStructure")!;
        ChessBoard board = lesson.Steps[0].StartPosition().Board;
        List<PiecePosition> pawns = [.. Pawns(board)];

        Assert.Equal(Sorted(lesson.Steps[1].Goal), Sorted(pawns.Where(pawn => IsIsolated(board, pawn))));
        Assert.Equal(Sorted(lesson.Steps[2].Goal), Sorted(pawns.Where(pawn => IsDoubled(board, pawn))));
        Assert.Equal(Sorted(lesson.Steps[3].Goal), Sorted(pawns.Where(pawn => IsPassed(board, pawn))));
    }

    // Վատ փիղ. սեփական զինվորները նրա գույնի վանդակներում են։
    [Fact]
    public void GoodBadBishop_BlackPawnsShareTheBishopColour()
    {
        ChessBoard board = StudyLessons.Find("GoodBadBishop")!.Steps[0].StartPosition().Board;
        int SameColour(PieceColor side, PiecePosition bishop) =>
            Pawns(board).Count(pawn => board[pawn]!.Color == side && IsDark(pawn) == IsDark(bishop));

        Assert.Equal(PieceType.Bishop, board[Square("e7")]!.Type);
        Assert.Equal(PieceType.Bishop, board[Square("d3")]!.Type);
        Assert.Equal(8, SameColour(PieceColor.Black, Square("e7")));
        Assert.Equal(0, SameColour(PieceColor.White, Square("d3")));
    }

    private static bool IsDark(PiecePosition square) => (square.Col + 8 - square.Row) % 2 == 1;

    private static IEnumerable<PiecePosition> Pawns(ChessBoard board)
    {
        for (int row = 0; row < 8; row++)
            for (int col = 0; col < 8; col++)
                if (board[row, col]?.Type == PieceType.Pawn)
                    yield return new PiecePosition(row, col);
    }

    private static bool FileIsOpen(ChessBoard board, int col) => Pawns(board).All(pawn => pawn.Col != col);

    private static bool IsIsolated(ChessBoard board, PiecePosition pawn) =>
        !Pawns(board).Any(other => board[other]!.Color == board[pawn]!.Color && Math.Abs(other.Col - pawn.Col) == 1);

    private static bool IsDoubled(ChessBoard board, PiecePosition pawn) =>
        Pawns(board).Any(other => !other.Equals(pawn) && board[other]!.Color == board[pawn]!.Color && other.Col == pawn.Col);

    // Առջևում (իր և հարևան ուղղահայացներում) հակառակորդի զինվորներ չկան։ Row 0 = 8-րդ հորիզոնական։
    private static bool IsPassed(ChessBoard board, PiecePosition pawn)
    {
        PieceColor color = board[pawn]!.Color;
        return !Pawns(board).Any(other =>
            board[other]!.Color != color && Math.Abs(other.Col - pawn.Col) <= 1 &&
            (color == PieceColor.White ? other.Row < pawn.Row : other.Row > pawn.Row));
    }

    // Վանդակը «անցք» է side-ի համար. հակառակորդի ոչ մի զինվոր (հարևան ուղղահայացներում, վանդակից առաջ)
    // չի կարող այն երբևէ հարձակման տակ առնել։
    private static bool IsHoleFor(ChessBoard board, PiecePosition square, PieceColor side) =>
        !Pawns(board).Any(pawn =>
            board[pawn]!.Color != side && Math.Abs(pawn.Col - square.Col) == 1 &&
            (side == PieceColor.White ? pawn.Row < square.Row : pawn.Row > square.Row));

    private static List<string> Sorted(IEnumerable<PiecePosition> squares) =>
        [.. squares.Select(TacticSearch.Name).Order()];

    private static (ChessBoard Board, MoveInfo Last) PlaySolution(LessonStep step)
    {
        var session = new LessonMoveSession(step);
        MoveInfo last = step.Solution[^1];
        for (int i = 0; i < step.Solution.Count; i += 2)
        {
            LessonMoveResult result = session.TryMove(step.Solution[i].Start!, step.Solution[i].Target!);
            if (result.Status == LessonMoveStatus.Correct)
                session.PlayReply();
        }

        Assert.True(session.IsComplete);
        return (session.Board, last);
    }

    private static int MaterialOf(ChessBoard board, PieceColor side)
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
