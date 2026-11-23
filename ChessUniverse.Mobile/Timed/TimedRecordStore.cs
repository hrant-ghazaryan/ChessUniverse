using ChessUniverse.Library.Timed;

namespace ChessUniverse.Mobile.Timed;

// «Ժամի դեմ» ռեժիմի ռեկորդները՝ ամեն աշխարհի համար առանձին (բանալին՝ ռեժիմի Id-ն)։
//
// ՆԱԽՆԱԿԱՆ ՏԱՐԲԵՐԱԿ. առայժմ պահում ենք միայն լավագույն հաշիվը Preferences-ում։
// Հետո, երբ անցնենք բիզնես տրամաբանությանը, ամեն փորձը կդառնա իրադարձություն (TimedRunFinished)
// progress.json-ում, և ռեկորդը կհաշվվի դրանցից, ինչպես PawnJourney-ն է հաշվվում։
//
// Հին «timed_best» բանալին (30 վ · 3 սխալ) այլևս չի կարդացվում. Blitz-ի կանոնները փոխվեցին
// (30 վ · անսահմանափակ սխալ), և հին ռեկորդի հետ համեմատելն արդար չէր լինի։
public static class TimedRecordStore
{
    private static string Key(TimedMode mode) => $"timed_best_{mode.Id}";

    // null, եթե այս աշխարհում դեռ չես խաղացել
    public static int? Best(TimedMode mode) =>
        Preferences.Default.ContainsKey(Key(mode)) ? Preferences.Default.Get(Key(mode), 0) : null;

    // Վերադարձնում է true, եթե սա նոր ռեկորդ է։
    public static bool TrySetBest(TimedMode mode, int score)
    {
        if (Best(mode) is int best && score <= best)
            return false;

        Preferences.Default.Set(Key(mode), score);
        return true;
    }
}
