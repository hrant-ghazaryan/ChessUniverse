namespace ChessUniverse.Library.Timed;

// «Ժամի դեմ» ռեժիմի մեկ «աշխարհ»՝ իր կանոններով։
//   Duration    — ժամանակը, կամ null (անժամ);
//   MaxMistakes — թույլատրված սխալները, կամ null («անմահ». սխալից հետո պարզապես անցնում ես հաջորդին);
//   Escalating  — խնդիրները աստիճանաբար բարդանում են (հեշտից դեպի դժվար)։
// Id-ն կայուն բանալի է. դրանով են պահվում ռեկորդները և կապվում թարգմանությունները։
public sealed record TimedMode(string Id, TimeSpan? Duration, int? MaxMistakes, bool Escalating)
{
    public bool IsTimed => Duration is not null;

    public bool HasMistakeLimit => MaxMistakes is not null;
}

public static class TimedModes
{
    public static TimedMode Blitz { get; } = new("blitz", TimeSpan.FromSeconds(30), null, false);

    public static TimedMode Ladder { get; } = new("ladder", TimeSpan.FromSeconds(60), null, true);

    public static TimedMode Minute { get; } = new("minute", TimeSpan.FromSeconds(60), null, false);

    public static TimedMode TwoMinutes { get; } = new("two-min", TimeSpan.FromMinutes(2), 2, true);

    public static TimedMode ThreeMinutes { get; } = new("three-min", TimeSpan.FromMinutes(3), 3, true);

    public static TimedMode SuddenDeath { get; } = new("sudden-death", null, 1, false);

    // Ցուցակի հերթականությամբ (էջում հենց այսպես են երևում)։
    public static IReadOnlyList<TimedMode> All { get; } =
        [Blitz, Ladder, Minute, TwoMinutes, ThreeMinutes, SuddenDeath];
}
