namespace ChessUniverse.Mobile.Settings;

// Տախտակի գունային թեմա։ record-ը անփոփոխ է. թեման ստեղծվում է մեկ անգամ և չի փոխվում։
//   Id       — պահվում է կարգավորումներում (Preferences), դրա համար երբեք չպետք է փոխվի;
//   NameKey  — թարգմանության բանալին (AppResources-ում);
//   Highlight — ընտրված վանդակի գույնը։
public sealed record BoardTheme(string Id, string NameKey, Color Light, Color Dark, Color Highlight);

public static class BoardThemes
{
    public static BoardTheme Universe { get; } = new(
        "universe", "Theme_Universe",
        Color.FromArgb("#CECBF6"), Color.FromArgb("#534AB7"), Color.FromArgb("#E9B865"));

    public static BoardTheme Wood { get; } = new(
        "wood", "Theme_Wood",
        Color.FromArgb("#F0D9B5"), Color.FromArgb("#B58863"), Color.FromArgb("#CDD26A"));

    public static BoardTheme Green { get; } = new(
        "green", "Theme_Green",
        Color.FromArgb("#EEEED2"), Color.FromArgb("#769656"), Color.FromArgb("#F6F669"));

    public static BoardTheme Default => Universe;

    public static IReadOnlyList<BoardTheme> All { get; } = [Universe, Wood, Green];

    // Անհայտ id-ի դեպքում (օր. հին տարբերակից մնացած) վերադարձնում ենք լռելյայնը։
    public static BoardTheme Find(string? id) =>
        All.FirstOrDefault(theme => theme.Id == id) ?? Default;
}
