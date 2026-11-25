using Android.App;
using Android.Content;
using Android.Graphics;
using Android.OS;
using AndroidX.Core.App;
using ChessUniverse.Mobile.Daily;

namespace ChessUniverse.Mobile.Platforms.Android;

// Android-ի մասը. AlarmManager-ը «արթնացնում է» ReminderReceiver-ը նշված պահին, իսկ այն ցույց է տալիս
// ծանուցումը։ Բովանդակությունը (վերնագիր, տեքստ, նկարի ֆայլ) պահվում է SharedPreferences-ում, որ
// հեռախոսը վերագործարկելուց հետո (BootReceiver) նույն ծանուցումը նորից պլանավորվի առանց ծրագիրը բացելու։
//
// Ժամը.
//   SetExactAndAllowWhileIdle — ճիշտ նշված պահին, նաև Doze ռեժիմում։ Android 12+-ում պահանջում է
//     SCHEDULE_EXACT_ALARM թույլտվությունը (12–13-ում տրված է լռելյայն, 14+-ում խաղացողը միացնում է ինքը);
//   SetAndAllowWhileIdle      — եթե թույլտվություն չկա. Android-ը կարող է ուշացնել մինչև մեկ ժամ։
public sealed class AndroidReminderScheduler : IReminderScheduler
{
    internal const string ChannelId = "daily_reminder";
    private const string Store = "reminder";
    private const int RequestCode = 2026;
    internal const int NotificationId = 1;

    public bool IsExact => CanExact(global::Android.App.Application.Context);

    // Համակարգի «Զարթուցիչներ և հիշեցումներ» էկրանը հենց այս ծրագրի համար։
    public void OpenExactSettings()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(31))
            return;

        Context context = global::Android.App.Application.Context;
        var intent = new Intent(global::Android.Provider.Settings.ActionRequestScheduleExactAlarm,
            global::Android.Net.Uri.Parse("package:" + context.PackageName));
        intent.AddFlags(ActivityFlags.NewTask);
        context.StartActivity(intent);
    }

    private static bool CanExact(Context context) =>
        !OperatingSystem.IsAndroidVersionAtLeast(31)
        || (context.GetSystemService(Context.AlarmService) is AlarmManager alarms && alarms.CanScheduleExactAlarms());

    public void Schedule(DateTime at, string title, string text, string? imagePath)
    {
        Context context = global::Android.App.Application.Context;

        context.GetSharedPreferences(Store, FileCreationMode.Private)!.Edit()!
            .PutLong("at", new DateTimeOffset(at).ToUnixTimeMilliseconds())
            .PutString("title", title)
            .PutString("text", text)
            .PutString("image", imagePath)
            .Apply();

        SetAlarm(context);
    }

    public void Cancel()
    {
        Context context = global::Android.App.Application.Context;
        context.GetSharedPreferences(Store, FileCreationMode.Private)!.Edit()!.Clear()!.Apply();

        if (context.GetSystemService(Context.AlarmService) is AlarmManager alarms)
            alarms.Cancel(AlarmIntent(context));
    }

    // Պահված պահով նորից պլանավորում է (Schedule-ից և վերագործարկումից հետո)։
    internal static void SetAlarm(Context context)
    {
        ISharedPreferences store = context.GetSharedPreferences(Store, FileCreationMode.Private)!;
        long at = store.GetLong("at", 0);

        if (at <= 0 || context.GetSystemService(Context.AlarmService) is not AlarmManager alarms)
            return;

        // Եթե պահը արդեն անցել է (օր. հեռախոսը անջատված էր), ծանուցումը ցույց չենք տալիս ուշացած.
        // ծրագիրը բացելիս ReminderService-ը կպլանավորի հաջորդը։
        if (at < Java.Lang.JavaSystem.CurrentTimeMillis())
            return;

        if (CanExact(context))
            alarms.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, at, AlarmIntent(context));
        else
            alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, at, AlarmIntent(context));
    }

    private static PendingIntent AlarmIntent(Context context) => PendingIntent.GetBroadcast(
        context, RequestCode, new Intent(context, typeof(ReminderReceiver)),
        PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;

    internal static void Show(Context context)
    {
        ISharedPreferences store = context.GetSharedPreferences(Store, FileCreationMode.Private)!;
        string? title = store.GetString("title", null);
        string? text = store.GetString("text", null);
        string? image = store.GetString("image", null);

        if (title is null)
            return;

        EnsureChannel(context);

        Intent open = context.PackageManager!.GetLaunchIntentForPackage(context.PackageName!)!;
        open.SetFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);
        PendingIntent tap = PendingIntent.GetActivity(context, 0, open, PendingIntentFlags.Immutable)!;

        var builder = new NotificationCompat.Builder(context, ChannelId)
            .SetSmallIcon(Resource.Drawable.ic_notification)!
            .SetContentTitle(title)!
            .SetContentText(text)!
            .SetAutoCancel(true)!
            .SetContentIntent(tap)!
            .SetPriority(NotificationCompat.PriorityDefault)!;

        if (image is not null && File.Exists(image) && BitmapFactory.DecodeFile(image) is Bitmap board)
            builder.SetLargeIcon(board);

        NotificationManagerCompat.From(context).Notify(NotificationId, builder.Build());

        // Ցույց տրվեց. ջնջում ենք, որ վերագործարկումից հետո նույնը չկրկնվի։
        store.Edit()!.Remove("at")!.Apply();
    }

    private static void EnsureChannel(Context context)
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.O)
            return;

        var manager = (NotificationManager)context.GetSystemService(Context.NotificationService)!;
        if (manager.GetNotificationChannel(ChannelId) is not null)
            return;

        string name = context.Resources!.Configuration!.Locales.Get(0)!.Language == "hy" ? "Օրվա խնդիր" : "Daily puzzle";
        manager.CreateNotificationChannel(new NotificationChannel(ChannelId, name, NotificationImportance.Default));
    }
}

[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class ReminderReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null)
            return;

        try
        {
            AndroidReminderScheduler.Show(context);
        }
        catch (Exception ex)
        {
            // Ծանուցումը չստացվեց. ծրագիրը չպետք է փլվի ֆոնում, բայց սխալը թողնում ենք logcat-ում։
            global::Android.Util.Log.Error("ChessReminder", ex.ToString());
        }
    }
}

// Զարթուցիչը նորից ենք դնում պահված պահով երկու դեպքում.
//   - վերագործարկումից հետո (Android-ը ջնջում է բոլոր զարթուցիչները);
//   - երբ խաղացողը թույլ տվեց ճշգրիտ ժամը (նույն պահը, բայց արդեն ճշգրիտ եղանակով)։
// Երկու հաղորդագրությունն էլ «պաշտպանված» են. դրանք կարող է ուղարկել միայն համակարգը։
[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter([Intent.ActionBootCompleted, ExactAlarmStateChanged])]
public sealed class BootReceiver : BroadcastReceiver
{
    private const string ExactAlarmStateChanged = "android.app.action.SCHEDULE_EXACT_ALARM_PERMISSION_STATE_CHANGED";

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is not null && intent?.Action is Intent.ActionBootCompleted or ExactAlarmStateChanged)
            AndroidReminderScheduler.SetAlarm(context);
    }
}
