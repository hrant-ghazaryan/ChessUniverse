using ChessUniverse.Library.Timed;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;

namespace ChessUniverse.Mobile.Timed;

// Ինչպես է «Ժամի դեմ» աշխարհը երևում էկրանին. պատկերակ, սալիկի գույներ, անուն, ժամանակի տեքստ։
// Գրադարանի TimedMode-ը միայն կանոններն է (ժամանակ, սխալներ). տեսքը MAUI-ինն է, դրա համար այստեղ է։
public static class TimedModeStyle
{
    private static LocalizationService Loc => LocalizationService.Instance;

    // Սալիկի ֆոնը և պատկերակի գույնը (մուգ ֆոն, բաց պատկերակ)
    public static (Color Background, Color Foreground) TileColors(TimedMode mode) => mode.Id switch
    {
        "blitz" => (Color.FromArgb("#779954"), Color.FromArgb("#FFFFFF")),
        "ladder" => (Color.FromArgb("#854F0B"), Color.FromArgb("#FAEEDA")),
        "minute" => (Color.FromArgb("#4A5A8C"), Color.FromArgb("#DFE3FF")),
        "two-min" => (Color.FromArgb("#0F6E56"), Color.FromArgb("#E1F5EE")),
        "three-min" => (Color.FromArgb("#3C3489"), Color.FromArgb("#EEEDFE")),
        _ => (Color.FromArgb("#993C1D"), Color.FromArgb("#FAECE7")),
    };

    public static View Icon(TimedMode mode, double size)
    {
        Color color = TileColors(mode).Foreground;
        return mode.Id switch
        {
            "blitz" => AppIcons.Bolt(color, size),
            "ladder" => AppIcons.Stairs(color, size),
            "minute" => AppIcons.Stopwatch(color, size),
            "two-min" => AppIcons.Hourglass(color, size),
            "three-min" => AppIcons.Clock(color, size),
            _ => AppIcons.Skull(color, size),
        };
    }

    // Օր. «Blitz», «2 min» (թարգմանվում է՝ «Բլից», «2 րոպե»)
    public static string Name(TimedMode mode) => Loc[$"TimedMode_{mode.Id}"];

    // «30 s», «2 min» կամ «∞» (անժամ)
    public static string TimeText(TimedMode mode) => mode.Duration switch
    {
        null => "∞",
        { TotalSeconds: <= 60 } duration => Loc.Format("Timed_SecondsShort", (int)duration.TotalSeconds),
        { } duration => Loc.Format("Timed_MinutesShort", (int)duration.TotalMinutes),
    };
}
