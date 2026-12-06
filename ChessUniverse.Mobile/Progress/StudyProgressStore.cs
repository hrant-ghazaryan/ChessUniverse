using ChessUniverse.Library.Study;

namespace ChessUniverse.Mobile.Progress;

// «Ուսուցում»-ի անցած դասերը. պահում ենք Preferences-ում որպես մեկ տող՝ դասերի բանալիներով
// («Board,Rook,Bishop»)։ Սա զինվորի առաջընթաց չէ, դրա համար progress.json-ում չէ
// (ինչպես SavedPuzzlesStore-ը)։ Բանալին մտնում է պահուստի մեջ (BackupService)։
public static class StudyProgressStore
{
    public const string Key = "study_done";

    public static StudyProgress Load() =>
        new(Preferences.Default.Get(Key, string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    public static StudyProgress MarkDone(string lessonKey)
    {
        StudyProgress progress = Load().With(lessonKey);
        Preferences.Default.Set(Key, string.Join(",", progress.Done.Order(StringComparer.Ordinal)));
        return progress;
    }

    // Անցած ավարտական թեստերը (բաժինների բանալիներով, «Beginners,Openings»)։
    public const string TestsKey = "study_tests";

    public static IReadOnlySet<string> PassedTests() =>
        Preferences.Default.Get(TestsKey, string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(key => StudyCurriculum.FindSection(key) is not null)
            .ToHashSet();

    public static void MarkTestPassed(string sectionKey)
    {
        HashSet<string> passed = [.. PassedTests(), sectionKey];
        Preferences.Default.Set(TestsKey, string.Join(",", passed.Order(StringComparer.Ordinal)));
    }
}
