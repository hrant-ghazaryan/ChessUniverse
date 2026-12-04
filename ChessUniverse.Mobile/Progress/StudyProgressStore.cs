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
}
