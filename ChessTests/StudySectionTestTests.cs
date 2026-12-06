using ChessUniverse.Library.Study;

namespace ChessTests;

// Բաժնի ավարտական թեստը. 6 առաջադրանք տարբեր դասերից, առանց հուշումների, ամեն մեկը լուծելի։
public sealed class StudySectionTestTests
{
    public static TheoryData<string> TestSections()
    {
        var data = new TheoryData<string>();
        foreach (StudySection section in StudyCurriculum.Sections.Where(section => section.Final == StudyFinalKind.Test))
            data.Add(section.Key);
        return data;
    }

    [Theory]
    [MemberData(nameof(TestSections))]
    public void Test_HasSixTasksFromDifferentLessons(string sectionKey)
    {
        StudySection section = StudyCurriculum.FindSection(sectionKey)!;

        for (int seed = 0; seed < 20; seed++)
        {
            IReadOnlyList<StudyTestTask> tasks = StudySectionTest.Build(section, seed);

            Assert.Equal(StudySectionTest.TaskCount, tasks.Count);
            Assert.Equal(tasks.Count, tasks.Select(task => task.LessonKey).Distinct().Count());
            Assert.All(tasks, task => Assert.Contains(section.Lessons, lesson => lesson.Key == task.LessonKey));
        }
    }

    [Theory]
    [MemberData(nameof(TestSections))]
    public void Tasks_HaveNoHintsAndAnAnswer(string sectionKey)
    {
        StudySection section = StudyCurriculum.FindSection(sectionKey)!;

        for (int seed = 0; seed < 20; seed++)
        {
            foreach (StudyTestTask task in StudySectionTest.Build(section, seed))
            {
                LessonStep step = task.Step;
                Assert.NotEqual(LessonStepKind.Show, step.Kind);
                Assert.Empty(step.Arrows);
                Assert.Empty(step.Highlights);
                Assert.Empty(step.Dots);

                if (step.Kind == LessonStepKind.Tap)
                    Assert.NotEmpty(step.Goal);
                if (step.Kind == LessonStepKind.Quiz)
                    Assert.InRange(step.Answer, 0, step.Options.Count - 1);
                if (step.Kind == LessonStepKind.Move && step.MoveGoal == LessonMoveGoal.Exact)
                    Assert.True(step.Solution.Count % 2 == 1);
            }
        }
    }

    [Fact]
    public void SameSeed_GivesTheSameTest_AndSeedsDiffer()
    {
        StudySection openings = StudyCurriculum.FindSection("Openings")!;
        string Keys(int seed) => string.Join(",", StudySectionTest.Build(openings, seed).Select(task => task.LessonKey));

        Assert.Equal(Keys(7), Keys(7));
        Assert.True(Enumerable.Range(0, 10).Select(Keys).Distinct().Count() > 1);
    }

    [Fact]
    public void Tasks_FollowTheCurriculumOrder()
    {
        StudySection section = StudyCurriculum.FindSection("Openings")!;
        List<string> order = [.. section.Lessons.Select(lesson => lesson.Key)];
        List<int> positions = [.. StudySectionTest.Build(section, 3).Select(task => order.IndexOf(task.LessonKey))];
        Assert.Equal(positions.Order(), positions);
    }

    [Theory]
    [InlineData(6, 6, true)]
    [InlineData(5, 6, true)]
    [InlineData(4, 6, false)]
    [InlineData(0, 6, false)]
    public void Passing_NeedsFiveOfSix(int score, int total, bool passed) =>
        Assert.Equal(passed, StudySectionTest.Passed(score, total));
}
