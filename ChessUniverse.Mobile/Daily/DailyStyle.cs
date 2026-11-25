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

    // Կնիքների մետաղները. մուգ ֆոն (կնիքի ներսը) և բաց եզր/խաղաքար։
    public static readonly Color Bronze = Color.FromArgb("#D08A4E");
    public static readonly Color BronzeBackground = Color.FromArgb("#3A2418");
    public static readonly Color Silver = Color.FromArgb("#C9CCD6");
    public static readonly Color SilverBackground = Color.FromArgb("#3A3F4E");
    public static readonly Color GoldBackground = Color.FromArgb("#3A2C10");

    public static Color SealColor(Library.Daily.SealTier tier) => tier switch
    {
        Library.Daily.SealTier.Gold => Gold,
        Library.Daily.SealTier.Silver => Silver,
        _ => Bronze,
    };

    public static Color SealBackground(Library.Daily.SealTier tier) => tier switch
    {
        Library.Daily.SealTier.Gold => GoldBackground,
        Library.Daily.SealTier.Silver => SilverBackground,
        _ => BronzeBackground,
    };

    // Ամեն ամսվա կնիքի խաղաքարը. զինվորից արքա, հետո նորից (հունվար ♙ … հունիս ♔, հուլիս ♙ …)։
    // Ուրվագծային նշաններն ենք օգտագործում + VS15, որ Android-ը դրանք էմոջի չդարձնի։
    public static string SealGlyph(int month) => "♙♘♗♖♕♔"[(month - 1) % 6] + "︎";

    // «Նոյեմբեր 2026» / «November 2026»
    public static string MonthYear(int year, int month) =>
        Capitalize(new DateTime(year, month, 1).ToString("MMMM yyyy", Loc.Culture));

    public static string MonthName(int month) =>
        Capitalize(Loc.Culture.DateTimeFormat.GetMonthName(month));

    public static string MonthShort(int month) =>
        Capitalize(Loc.Culture.DateTimeFormat.GetAbbreviatedMonthName(month));

    public static string TierName(Library.Daily.SealTier tier) => Loc[tier switch
    {
        Library.Daily.SealTier.Gold => "Seal_Gold",
        Library.Daily.SealTier.Silver => "Seal_Silver",
        Library.Daily.SealTier.Bronze => "Seal_Bronze",
        _ => "Seal_None",
    }];

    public static string Capitalize(string text) =>
        text.Length == 0 ? text : char.ToUpper(text[0], Loc.Culture) + text[1..];

    private static LocalizationService Loc => LocalizationService.Instance;

    // «1 օր», «7 օր» / «1 day», «7 days»
    public static string Days(int count) => count == 1 ? Loc["Daily_OneDay"] : Loc.Format("Daily_Days", count);

    // «Nov 25» / «25 նոյ.»՝ ընտրված լեզվով
    public static string ShortDate(DateOnly day) => day.ToString("M", Loc.Culture);

    public static string DayName(DateOnly day) => Loc.Culture.DateTimeFormat.GetDayName(day.DayOfWeek);

    public static string DayLetter(DateOnly day) => Loc.Culture.DateTimeFormat.GetShortestDayName(day.DayOfWeek);
}
