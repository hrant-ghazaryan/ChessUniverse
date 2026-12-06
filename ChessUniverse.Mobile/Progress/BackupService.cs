using System.Text.Json;
using ChessUniverse.Library.Progress;
using ChessUniverse.Library.Timed;

namespace ChessUniverse.Mobile.Progress;

// Առաջընթացի պահուստ. մեկ JSON ֆայլ, որը խաղացողը պահում է որտեղ ուզում է (Drive, Files, …)
// և հետո կարող է վերականգնել։
//
//   { "app": "ChessUniverse", "version": 1, "createdUtc": "…",
//     "events": [ … progress.json-ի իրադարձությունները … ],
//     "preferences": { "saved_puzzles": "…", "timed_best_blitz": "7", "board_theme": "green", … } }
//
// Android-ում բացի սրանից աշխատում է նաև համակարգի ավտոմատ պահուստը (allowBackup="true").
// այն պահում է ծրագրի ֆայլերը և Preferences-ը Google հաշվում և վերականգնում նոր տեղադրման ժամանակ։
public static class BackupService
{
    private const string AppTag = "ChessUniverse";
    private const int CurrentVersion = 1;

    // Preferences-ի բանալիները, որոնք մտնում են պահուստի մեջ։
    private static IEnumerable<string> PreferenceKeys =>
    [
        "saved_puzzles",
        StudyProgressStore.Key,
        StudyProgressStore.TestsKey,
        "player_side",
        "board_theme",
        "app_language",
        "onboarding_done",
        .. TimedModes.All.Select(mode => $"timed_best_{mode.Id}"),
    ];

    private static bool IsIntKey(string key) => key.StartsWith("timed_best_", StringComparison.Ordinal);

    public sealed class BackupFile
    {
        public string App { get; set; } = AppTag;
        public int Version { get; set; } = CurrentVersion;
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
        public List<ProgressEvent> Events { get; set; } = [];
        public Dictionary<string, string> Preferences { get; set; } = [];
    }

    // Ստեղծում է պահուստի ֆայլը ժամանակավոր թղթապանակում և վերադարձնում դրա ճանապարհը։
    public static async Task<string> CreateFileAsync()
    {
        await ProgressService.Instance.LoadAsync();

        var backup = new BackupFile { Events = [.. ProgressService.Instance.Events] };

        foreach (string key in PreferenceKeys.Where(key => Microsoft.Maui.Storage.Preferences.Default.ContainsKey(key)))
        {
            backup.Preferences[key] = IsIntKey(key)
                ? Microsoft.Maui.Storage.Preferences.Default.Get(key, 0).ToString()
                : Microsoft.Maui.Storage.Preferences.Default.Get(key, string.Empty);
        }

        string path = Path.Combine(FileSystem.CacheDirectory, $"chess-universe-backup-{DateTime.Now:yyyy-MM-dd}.json");
        await using FileStream stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, backup, JsonProgressStore.Options);

        return path;
    }

    // Կարդում և ստուգում է ֆայլը։ null, եթե սա մեր պահուստը չէ կամ վնասված է։
    public static async Task<BackupFile?> ReadAsync(Stream stream)
    {
        try
        {
            BackupFile? backup = await JsonSerializer.DeserializeAsync<BackupFile>(stream, JsonProgressStore.Options);
            if (backup is null || backup.App != AppTag || backup.Version > CurrentVersion)
                return null;

            // Ստուգում ենք, որ իրադարձություններից հնարավոր է կառուցել զինվորի ճանապարհը։
            PawnJourney.Replay(backup.Events);
            return backup;
        }
        catch (Exception)
        {
            return null;
        }
    }

    // Փոխարինում է ընթացիկ առաջընթացը, պահված խնդիրները, ռեկորդները և կարգավորումները։
    public static async Task RestoreAsync(BackupFile backup)
    {
        foreach (string key in PreferenceKeys)
        {
            if (!backup.Preferences.TryGetValue(key, out string? value))
            {
                Microsoft.Maui.Storage.Preferences.Default.Remove(key);
                continue;
            }

            if (IsIntKey(key))
            {
                if (int.TryParse(value, out int number))
                    Microsoft.Maui.Storage.Preferences.Default.Set(key, number);
            }
            else
            {
                Microsoft.Maui.Storage.Preferences.Default.Set(key, value);
            }
        }

        await ProgressService.Instance.ReplaceAsync(backup.Events);

        // Թեման և լեզուն կիրառում ենք անմիջապես (setter-ը թարմացնում է ամբողջ ծրագրի գույները)։
        Settings.SettingsService settings = Settings.SettingsService.Instance;
        settings.BoardTheme = settings.BoardTheme;
        settings.ApplyLanguage();
    }
}
