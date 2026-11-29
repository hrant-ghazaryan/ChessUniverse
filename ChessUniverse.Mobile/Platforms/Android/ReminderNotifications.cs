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
// Ժամը. SetWindow — «ոչ ճշգրիտ» զարթուցիչ՝ [ընտրված ժամ, +10 րոպե] միջակայքում։
//   Ճշգրիտ զարթուցիչը (SetExact…) պահանջում է SCHEDULE_EXACT_ALARM, որը Google Play-ը թույլ է տալիս միայն
//   զարթուցիչ/օրացույց ծրագրերին. օրվա խնդրի հիշեցումը դրան չի համապատասխանում։
//   10 րոպեն Android-ի թույլատրած ամենափոքր միջակայքն է։ Եթե հեռախոսը Doze ռեժիմում է (երկար անշարժ
//   և էկրանն անջատված), ծանուցումը կգա, երբ խաղացողը վերցնի հեռախոսը, կամ համակարգի հաջորդ «արթնացման» ժամանակ։
public sealed class AndroidReminderScheduler : IReminderScheduler
{
    internal const string ChannelId = "daily_reminder";
    private const string Store = "reminder";
    private const int RequestCode = 2026;
    internal const int NotificationId = 1;
    private const long WindowMillis = 10 * 60 * 1000;

    public void Schedule(DateTime at, string title, string text, string? imagePath)
    {
        Context context = global::Android.App.Application.Context;

        // Java-ի «շղթայական» մեթոդները .NET-ում nullable են հայտարարված, թեև իրականում միշտ նույն
        // editor-ն են վերադարձնում. դրա համար կանչում ենք նույն օբյեկտի վրա, առանց շղթայի։
        ISharedPreferencesEditor editor = context.GetSharedPreferences(Store, FileCreationMode.Private)!.Edit()!;
        editor.PutLong("at", new DateTimeOffset(at).ToUnixTimeMilliseconds());
        editor.PutString("title", title);
        editor.PutString("text", text);
        editor.PutString("image", imagePath);
        editor.Apply();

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

        alarms.SetWindow(AlarmType.RtcWakeup, at, WindowMillis, AlarmIntent(context));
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

        NotificationManagerCompat.From(context)!.Notify(NotificationId, builder.Build());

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

// Վերագործարկումից հետո Android-ը ջնջում է բոլոր զարթուցիչները. նորից ենք դնում պահված պահով։
// BOOT_COMPLETED-ը «պաշտպանված» հաղորդագրություն է. այն կարող է ուղարկել միայն համակարգը։
[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter([Intent.ActionBootCompleted])]
public sealed class BootReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is not null && intent?.Action == Intent.ActionBootCompleted)
            AndroidReminderScheduler.SetAlarm(context);
    }
}
