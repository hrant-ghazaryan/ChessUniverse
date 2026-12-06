namespace ChessUniverse.Library.Study;

// Բաժնի ավարտական թեստը (StudyFinalKind.Test)։
//
// Թեստը առանձին բովանդակություն չունի. այն հավաքվում է բաժնի դասերից։ Ամեն առաջադրանք տարբեր դասից է,
// և դա դասի «արա քայլը», «նշիր վանդակները» կամ հարցի քայլ է (ցուցադրումները չեն մտնում)։ Թեստում
// հուշումներ չկան. սլաքները, ընդգծումները և կետերը հանված են։ Ամեն առաջադրանքին՝ մեկ փորձ։
// Անցնելու համար պետք է PassScore ճիշտ պատասխան։
public sealed record StudyTestTask(string LessonKey, LessonStep Step);

public static class StudySectionTest
{
    public const int TaskCount = 6;
    public const int PassScore = 5;

    // seed. տարբեր փորձերը ստանում են տարբեր առաջադրանքներ, իսկ նույն seed-ը՝ նույնը (թեստերի համար)։
    public static IReadOnlyList<StudyTestTask> Build(StudySection section, int seed)
    {
        var random = new Random(seed);

        List<StudyTestTask> candidates =
        [
            .. section.Lessons
                .Select(lesson => StudyLessons.Find(lesson.Key))
                .OfType<StudyLessonContent>()
                .Select(content => (content.Key, Steps: content.Steps.Where(IsTask).ToList()))
                .Where(lesson => lesson.Steps.Count > 0)
                .OrderBy(_ => random.Next())
                .Take(TaskCount)
                .Select(lesson => new StudyTestTask(lesson.Key, WithoutHints(lesson.Steps[random.Next(lesson.Steps.Count)]))),
        ];

        // Դասերի հերթականությամբ (ծրագրում), որ թեստը գնա պարզից բարդ։
        List<string> order = [.. section.Lessons.Select(lesson => lesson.Key)];
        return [.. candidates.OrderBy(task => order.IndexOf(task.LessonKey))];
    }

    public static bool Passed(int score, int total) => score >= Math.Min(PassScore, total);

    // Առաջադրանք է միայն այն քայլը, որը պատասխան է պահանջում (քայլ, վանդակներ կամ հարց)։
    private static bool IsTask(LessonStep step) => step.Kind switch
    {
        LessonStepKind.Move => step.MoveGoal is LessonMoveGoal.Exact or LessonMoveGoal.Mate or LessonMoveGoal.Squares,
        LessonStepKind.Tap or LessonStepKind.Quiz => true,
        _ => false,
    };

    private static LessonStep WithoutHints(LessonStep step) => new()
    {
        Kind = step.Kind,
        Fen = step.Fen,
        Text = step.Text,
        Success = step.Success,
        Goal = step.Goal,
        Solution = step.Solution,
        MoveGoal = step.MoveGoal,
        Piece = step.Piece,
        Options = step.Options,
        Answer = step.Answer,
    };
}
