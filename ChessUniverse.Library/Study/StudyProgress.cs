namespace ChessUniverse.Library.Study;

public enum StudyLessonState
{
    New,
    Current,
    Done,
}

// Ուսուցման առաջընթացը. որ դասերն են անցած (դասի բանալիներով)։
//
// «Ընթացիկ» դասը ծրագրի հերթականությամբ առաջին չանցածն է. ճանապարհի վրա այն ընդգծված է,
// և Study ներդիրը լռելյայն բացում է հենց նրա բաժինը։ Դասերը փակ չեն. կարելի է անցնել ցանկացածը,
// հերթականությունը միայն առաջարկ է։ Անհայտ բանալիները (օր. հին տարբերակից) անտեսվում են։
public sealed class StudyProgress
{
    private readonly HashSet<string> _done;

    public StudyProgress(IEnumerable<string> doneLessons)
    {
        _done = doneLessons.Where(key => StudyCurriculum.FindLesson(key) is not null).ToHashSet();
        Current = StudyCurriculum.AllLessons.FirstOrDefault(lesson => !_done.Contains(lesson.Key));
    }

    public static StudyProgress Empty { get; } = new([]);

    public IReadOnlySet<string> Done => _done;

    // null, երբ ամբողջ ծրագիրը անցած է։
    public StudyLesson? Current { get; }

    public int DoneCount => _done.Count;

    public double Fraction => (double)_done.Count / StudyCurriculum.LessonCount;

    public bool IsDone(StudyLesson lesson) => _done.Contains(lesson.Key);

    public StudyLessonState StateOf(StudyLesson lesson) =>
        _done.Contains(lesson.Key) ? StudyLessonState.Done
        : lesson == Current ? StudyLessonState.Current
        : StudyLessonState.New;

    public (int Done, int Total) CountIn(StudySection section)
    {
        int done = 0, total = 0;
        foreach (StudyLesson lesson in section.Lessons)
        {
            total++;
            if (_done.Contains(lesson.Key))
                done++;
        }

        return (done, total);
    }

    public bool IsComplete(StudySection section) => section.Lessons.All(IsDone);

    public bool IsActive(StudySection section) => Current is not null && section.Lessons.Contains(Current);

    // Բաժինը, որը ներդիրը բացում է լռելյայն. ընթացիկ դասինը, իսկ ամեն ինչ անցնելուց հետո՝ առաջինը։
    public StudySection DefaultSection =>
        Current is null ? StudyCurriculum.Sections[0] : StudyCurriculum.SectionOf(Current);

    public StudyProgress With(string lessonKey) => new(_done.Append(lessonKey));
}
