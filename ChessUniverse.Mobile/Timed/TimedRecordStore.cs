namespace ChessUniverse.Mobile.Timed;

// «Ժամի դեմ» ռեժիմի ռեկորդը։
//
// ՆԱԽՆԱԿԱՆ ՏԱՐԲԵՐԱԿ. առայժմ պահում ենք միայն լավագույն հաշիվը Preferences-ում։
// Հետո, երբ անցնենք բիզնես տրամաբանությանը, ամեն փորձը կդառնա իրադարձություն (TimedRunFinished)
// progress.json-ում, և ռեկորդը կհաշվվի դրանցից, ինչպես PawnJourney-ն է հաշվվում։
public static class TimedRecordStore
{
    private const string BestKey = "timed_best";

    public static int Best => Preferences.Default.Get(BestKey, 0);

    // Վերադարձնում է true, եթե սա նոր ռեկորդ է։
    public static bool TrySetBest(int score)
    {
        if (score <= Best)
            return false;

        Preferences.Default.Set(BestKey, score);
        return true;
    }
}
