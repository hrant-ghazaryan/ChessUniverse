using ChessUniverse.Library;
using ChessUniverse.Library.Daily;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Graphics.Platform;

namespace ChessUniverse.Mobile.Daily;

// Օրվա խնդրի հիշեցումը (տեղային ծանուցում, ինտերնետ պետք չէ)։
//
// Ծանուցումը գալիս է ճիշտ ընտրված ժամին, եթե Android-ը թույլ է տալիս ճշգրիտ զարթուցիչ (IsExact).
// Android 12–13-ում այն լռելյայն թույլատրված է, իսկ 14+-ում խաղացողը պետք է ինքը միացնի
// համակարգի կարգավորումներում։ Առանց դրա ծանուցումը կարող է ուշանալ մինչև մեկ ժամ։
//
// Միշտ պլանավորված է ՄԵԿ ծանուցում՝ հաջորդ «հիշեցման պահը».
//   - եթե այսօր դեռ չի խաղացել, և ժամը դեռ չի եկել → այսօր, ընտրված ժամին;
//   - այլապես → վաղը, նույն ժամին։
// Reschedule-ը կանչվում է ծրագիրը բացելիս, օրվա խնդիրը խաղալուց հետո (ProgressService.Changed)
// և կարգավորումները փոխելիս։ Այդպես խաղալուց հետո այդ օրվա ծանուցումը չեղարկվում է։
//
// Ծանուցման բովանդակությունը (վերնագիր, տեքստ, դիրքի նկարը) պատրաստվում է ՀԵՆՑ ՀԻՄԱ, պլանավորելիս.
// ծանուցման պահին ծրագիրը կարող է փակ լինել, և խնդիրների ֆայլը բեռնված չի լինի։
// Հարթակից կախված մասը (Android-ի AlarmManager) IReminderScheduler-ում է։
public sealed class ReminderService
{
    private const string EnabledKey = "reminder_enabled";
    private const string MinutesKey = "reminder_minutes";
    private const string AskedKey = "reminder_permission_asked";
    private const int DefaultMinutes = 20 * 60;
    private const int ImageSize = 192;

    public static ReminderService Instance { get; } = new();

    private readonly IPreferences _preferences = Preferences.Default;
    private bool _listening;

    public bool IsEnabled
    {
        get => _preferences.Get(EnabledKey, true);
        set
        {
            _preferences.Set(EnabledKey, value);
            _ = RescheduleAsync();
        }
    }

    public TimeSpan Time
    {
        get => TimeSpan.FromMinutes(_preferences.Get(MinutesKey, DefaultMinutes));
        set
        {
            _preferences.Set(MinutesKey, (int)value.TotalMinutes);
            _ = RescheduleAsync();
        }
    }

    // Ծրագրի մեկնարկին (առաջընթացը բեռնելուց հետո)։ Լսում է առաջընթացի և լեզվի փոփոխությունները։
    public Task StartAsync()
    {
        if (!_listening)
        {
            _listening = true;
            ProgressService.Instance.Changed += (_, _) => _ = RescheduleAsync();
            SettingsService.Instance.Changed += (_, _) => _ = RescheduleAsync();
        }

        return RescheduleAsync();
    }

    // Ճշգրիտ ժամ։ Առանց թույլտվության Android-ը ծանուցումը կարող է ուշացնել մինչև մեկ ժամ։
    public bool IsExact => PlatformScheduler?.IsExact ?? true;

    public void OpenExactSettings() => PlatformScheduler?.OpenExactSettings();

    // Կարգավորումների էջը լսում է սա, որ «Թույլ տալ ճշգրիտ ժամը» տողը թարմանա։
    public event EventHandler? StateChanged;

    // Ծրագիրը նորից առջևում է (օր. խաղացողը վերադարձավ համակարգի կարգավորումներից, որտեղ
    // թույլ տվեց ճշգրիտ ժամը)։ Նորից պլանավորում ենք, որ նոր թույլտվությունը անմիջապես կիրառվի։
    public async Task OnResumedAsync()
    {
        await RescheduleAsync();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    // Առաջին լուծված օրվա խնդրից հետո մեկ անգամ. նախ ծանուցումների թույլտվությունը, հետո (եթե պետք է)
    // բացատրում ենք, թե ինչու է պետք ճշգրիտ ժամը, և առաջարկում բացել համակարգի էկրանը։
    public async Task AskPermissionOnceAsync()
    {
        if (_preferences.Get(AskedKey, false) || !IsEnabled)
            return;

        _preferences.Set(AskedKey, true);
        await RequestPermissionAsync();

        if (IsExact || !await NotificationsAllowedAsync() || Shell.Current is not Page page)
            return;

        LocalizationService loc = LocalizationService.Instance;
        string time = DateTime.Today.Add(Time).ToString("HH:mm");
        if (await page.DisplayAlertAsync(loc["Reminder_ExactTitle"], loc.Format("Reminder_ExactText", time),
                loc["Reminder_ExactAllow"], loc["Reward_Later"]))
            OpenExactSettings();
    }

    private static async Task<bool> NotificationsAllowedAsync()
    {
        try
        {
            return await Permissions.CheckStatusAsync<Permissions.PostNotifications>() == PermissionStatus.Granted;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public async Task RequestPermissionAsync()
    {
        try
        {
            if (await Permissions.CheckStatusAsync<Permissions.PostNotifications>() != PermissionStatus.Granted)
                await Permissions.RequestAsync<Permissions.PostNotifications>();
        }
        catch (Exception)
        {
            // Որոշ հարթակներում այս թույլտվությունը չկա. ծանուցումն այնտեղ ուղղակի չի աշխատի։
        }

        await RescheduleAsync();
    }

    public async Task RescheduleAsync()
    {
        IReminderScheduler? scheduler = PlatformScheduler;
        if (scheduler is null)
            return;

        if (!IsEnabled)
        {
            scheduler.Cancel();
            return;
        }

        ProgressService progress = ProgressService.Instance;
        await progress.LoadAsync();

        DateTime now = DateTime.Now;
        DateOnly today = ProgressService.Today;
        bool playedToday = progress.Daily.ResultOn(today) is not null;

        DateTime fireAt = today.ToDateTime(TimeOnly.FromTimeSpan(Time));
        if (playedToday || fireAt <= now)
            fireAt = fireAt.AddDays(1);

        DateOnly day = DateOnly.FromDateTime(fireAt);
        ChessPuzzle? puzzle = progress.DailyPuzzle(day);
        LocalizationService loc = LocalizationService.Instance;

        // Շարքը ծանուցման օրը. եթե այսօր խաղացել է, վաղը շարքը նույնն է (այսօրը ներառված է)։
        int streak = progress.Streak.Current;
        int hoursLeft = Math.Max(1, 24 - fireAt.Hour);

        string title = puzzle is null ? loc["Reminder_TitleFallback"] : PuzzleTexts.Goal(puzzle.Category);
        string text = streak > 0
            ? loc.Format("Reminder_TextStreak", streak, hoursLeft)
            : loc["Reminder_TextNoStreak"];

        string? image = puzzle is null ? null : await SaveBoardImageAsync(puzzle);
        scheduler.Schedule(fireAt, title, text, image);
    }

    // Դիրքի նկարը (PNG)՝ նույն նկարողով, ինչ ծրագրի փոքր տախտակները (MiniBoardView)։
    private static async Task<string?> SaveBoardImageAsync(ChessPuzzle puzzle)
    {
        try
        {
            var export = new PlatformBitmapExportService();
            using BitmapExportContext context = export.CreateContext(ImageSize, ImageSize);
            MiniBoardView.Drawable(puzzle, SettingsService.Instance.BoardTheme)
                .Draw(context.Canvas, new RectF(0, 0, ImageSize, ImageSize));

            string path = System.IO.Path.Combine(FileSystem.CacheDirectory, "reminder-board.png");
            await using FileStream file = File.Create(path);
            await context.Image.SaveAsync(file);
            return path;
        }
        catch (Exception)
        {
            return null;   // առանց նկարի ծանուցումը նույնպես աշխատում է
        }
    }

#if ANDROID
    private static IReminderScheduler? PlatformScheduler { get; } = new Platforms.Android.AndroidReminderScheduler();
#else
    private static IReminderScheduler? PlatformScheduler => null;
#endif
}

public interface IReminderScheduler
{
    void Schedule(DateTime at, string title, string text, string? imagePath);

    void Cancel();

    // Կարո՞ղ է ծանուցումը գալ ճիշտ նշված պահին (Android 12+-ում պետք է «ճշգրիտ զարթուցիչի» թույլտվություն)։
    bool IsExact { get; }

    // Բացում է համակարգի էկրանը, որտեղ խաղացողը տալիս է այդ թույլտվությունը։
    void OpenExactSettings();
}
