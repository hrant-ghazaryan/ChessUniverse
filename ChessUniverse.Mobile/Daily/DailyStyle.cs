using ChessUniverse.Mobile.Localization;

namespace ChessUniverse.Mobile.Daily;

// Օրվա խնդրի և շարքի ընդհանուր գույներն ու տեքստերը (գլխավոր էջ, շարքի էջ, վիճակագրություն)։
public static class DailyStyle
{
    public static readonly Color Flame = Color.FromArgb("#F0A050");
    public static readonly Color FlameCore = Color.FromArgb("#FAC775");
    public static readonly Color FlameInk = Color.FromArgb("#2A1608");
    public static readonly Color Gold = Color.FromArgb("#FAC775");
    public static readonly Color Ice = Color.FromArgb("#9CC8F5");
    public static readonly Color IceBackground = Color.FromArgb("#23406A");

    // Կրակի նշանի կողքի կարճ «կրակե» ֆոնը (շարքի պիտակ գլխավոր էջում)։
    public static readonly Color ChipBackground = Color.FromArgb("#3A2418");

    private static LocalizationService Loc => LocalizationService.Instance;

    // «1 օր», «7 օր» / «1 day», «7 days»
    public static string Days(int count) => count == 1 ? Loc["Daily_OneDay"] : Loc.Format("Daily_Days", count);

    // «Nov 25» / «25 նոյ.»՝ ընտրված լեզվով
    public static string ShortDate(DateOnly day) => day.ToString("M", Loc.Culture);

    public static string DayName(DateOnly day) => Loc.Culture.DateTimeFormat.GetDayName(day.DayOfWeek);

    public static string DayLetter(DateOnly day) => Loc.Culture.DateTimeFormat.GetShortestDayName(day.DayOfWeek);
}
