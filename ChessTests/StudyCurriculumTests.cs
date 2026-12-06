using ChessUniverse.Library.Progress;
using ChessUniverse.Library.Study;

namespace ChessTests;

public sealed class StudyCurriculumTests
{
    [Fact]
    public void Curriculum_StartsWithBeginnersAndThePieces()
    {
        StudySection first = StudyCurriculum.Sections[0];
        Assert.Equal("Beginners", first.Key);
        Assert.Equal("Pieces", first.Groups[0].Key);
        Assert.Equal("Board", first.Lessons.First().Key);
    }

    [Fact]
    public void Curriculum_HasSevenSectionsAndNinetyThreeLessons()
    {
        Assert.Equal(
            ["Beginners", "Openings", "Middlegame", "Tactics", "Mates", "Endgames", "Interesting"],
            StudyCurriculum.Sections.Select(section => section.Key));
        Assert.Equal(93, StudyCurriculum.LessonCount);
    }

    [Fact]
    public void Keys_AreUnique()
    {
        Assert.Equal(StudyCurriculum.LessonCount, StudyCurriculum.AllLessons.Select(lesson => lesson.Key).Distinct().Count());
        Assert.Equal(StudyCurriculum.Sections.Count, StudyCurriculum.Sections.Select(section => section.Key).Distinct().Count());

        string[] groupKeys = [.. StudyCurriculum.Sections.SelectMany(s => s.Groups).Select(g => g.Key).OfType<string>()];
        Assert.Equal(groupKeys.Length, groupKeys.Distinct().Count());
    }

    [Fact]
    public void PracticeWorlds_AreRealThemedWorlds()
    {
        foreach (StudyLesson lesson in StudyCurriculum.AllLessons.Where(lesson => lesson.HasPractice))
        {
            int world = StudyCurriculum.WorldOf(lesson.PracticeWorld!);
            Assert.True(UniverseMap.IsWorld(world), lesson.Key);
            Assert.False(UniversePlan.ForWorld(world).IsFinal, lesson.Key);
        }
    }

    [Theory]
    [InlineData("Fork", "fork")]
    [InlineData("Smothered", "smotheredMate")]
    [InlineData("Zugzwang", "zugzwang")]
    [InlineData("Clearance", "clearance")]
    public void PracticeWorlds_MatchTheLessonTheme(string lesson, string theme)
    {
        int world = StudyCurriculum.WorldOf(StudyCurriculum.FindLesson(lesson)!.PracticeWorld!);
        Assert.Contains(theme, UniversePlan.ForWorld(world).LichessThemes);
    }

    [Fact]
    public void WorldFinals_AreChapterFinals()
    {
        foreach (StudySection section in StudyCurriculum.Sections)
        {
            if (section.Final == StudyFinalKind.World)
                Assert.True(UniversePlan.ForWorld(StudyCurriculum.WorldOf(section.FinalWorld!)).IsFinal, section.Key);
            else
                Assert.Null(section.FinalWorld);
        }
    }

    [Fact]
    public void WorldOf_ConvertsSquares()
    {
        Assert.Equal(1, StudyCurriculum.WorldOf("A2"));
        Assert.Equal(17, StudyCurriculum.WorldOf("C4"));
        Assert.Throws<ArgumentException>(() => StudyCurriculum.WorldOf("C1"));
    }
}

public sealed class StudyProgressTests
{
    [Fact]
    public void Empty_CurrentIsTheFirstLesson()
    {
        StudyProgress progress = StudyProgress.Empty;
        Assert.Equal("Board", progress.Current!.Key);
        Assert.Equal("Beginners", progress.DefaultSection.Key);
        Assert.Equal(StudyLessonState.Current, progress.StateOf(progress.Current));
        Assert.Equal(0, progress.DoneCount);
    }

    [Fact]
    public void Current_IsTheFirstLessonNotDone_EvenWhenLaterOnesAreDone()
    {
        var progress = new StudyProgress(["Board", "Rook", "Fork"]);

        Assert.Equal("Bishop", progress.Current!.Key);
        Assert.Equal(StudyLessonState.Done, progress.StateOf(StudyCurriculum.FindLesson("Fork")!));
        Assert.Equal(StudyLessonState.New, progress.StateOf(StudyCurriculum.FindLesson("Pin")!));
        Assert.Equal((1, 13), progress.CountIn(StudyCurriculum.FindSection("Tactics")!));
    }

    [Fact]
    public void UnknownKeys_AreIgnored()
    {
        var progress = new StudyProgress(["Board", "NoSuchLesson"]);
        Assert.Equal(1, progress.DoneCount);
    }

    [Fact]
    public void FinishingASection_MovesTheDefaultToTheNextOne()
    {
        StudySection beginners = StudyCurriculum.Sections[0];
        var progress = new StudyProgress(beginners.Lessons.Select(lesson => lesson.Key));

        Assert.True(progress.IsComplete(beginners));
        Assert.False(progress.IsActive(beginners));
        Assert.Equal("Openings", progress.DefaultSection.Key);
        Assert.True(progress.IsActive(progress.DefaultSection));
    }

    [Fact]
    public void EverythingDone_NoCurrentAndDefaultIsFirst()
    {
        var progress = new StudyProgress(StudyCurriculum.AllLessons.Select(lesson => lesson.Key));

        Assert.Null(progress.Current);
        Assert.Equal(1.0, progress.Fraction);
        Assert.Equal("Beginners", progress.DefaultSection.Key);
    }

    [Fact]
    public void With_AddsALesson()
    {
        StudyProgress progress = StudyProgress.Empty.With("Board");
        Assert.True(progress.IsDone(StudyCurriculum.FindLesson("Board")!));
        Assert.Equal("Rook", progress.Current!.Key);
    }
}

// Ծրագրի ամեն բաժին, ենթախումբ և դաս պետք է ունենա իր տեքստը (Mobile-ը դրանք գտնում է բանալիով)։
// Լեզուների միջև համապատասխանությունը արդեն ստուգում է LocalizationResourceTests-ը։
public sealed class StudyResourcesTests
{
    [Fact]
    public void EveryCurriculumKeyHasEnglishText()
    {
        Dictionary<string, string> english = LocalizationResourceTests.ReadEntries("AppResources.resx");
        var missing = new List<string>();

        void Need(string key)
        {
            if (!english.ContainsKey(key))
                missing.Add(key);
        }

        foreach (StudySection section in StudyCurriculum.Sections)
        {
            Need($"Study_Section_{section.Key}");
            Need($"Study_SectionShort_{section.Key}");

            foreach (StudyGroup group in section.Groups.Where(group => group.Key is not null))
                Need($"Study_Group_{group.Key}");

            foreach (StudyLesson lesson in section.Lessons)
            {
                Need($"Study_Lesson_{lesson.Key}");
                if (!lesson.HasPractice)
                    Need($"Study_Lesson_{lesson.Key}_Sub");
            }
        }

        Assert.True(missing.Count == 0, "Missing: " + string.Join(", ", missing));
    }
}
