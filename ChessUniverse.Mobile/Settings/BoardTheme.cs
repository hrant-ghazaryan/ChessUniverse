namespace ChessUniverse.Mobile.Settings;

// Ծրագրի գույները՝ տախտակի թեմային համապատասխան (ֆոն, քարտեր, տեքստ, կոճակներ)։
// Բոլորը զուսպ են. մուգ ֆոն, որի վրա տախտակը լավ է երևում և աչքը չի հոգնում։
public sealed record AppPalette(
    Color Background,   // էջի ֆոն
    Color Surface,      // քարտեր, ընտրության խմբեր
    Color Text,         // հիմնական տեքստ
    Color TextMuted,    // երկրորդական տեքստ
    Color Accent);      // հիմնական կոճակներ (տեքստը սպիտակ է)

// Տախտակի գունային թեմա։ record-ը անփոփոխ է. թեման ստեղծվում է մեկ անգամ և չի փոխվում։
//   Id        — պահվում է կարգավորումներում (Preferences), դրա համար երբեք չպետք է փոխվի;
//   NameKey   — թարգմանության բանալին (AppResources-ում);
//   Highlight — ընտրված վանդակի գույնը;
//   Palette   — ծրագրի մնացած գույները այս թեմայի համար։
public sealed record BoardTheme(string Id, string NameKey, Color Light, Color Dark, Color Highlight, AppPalette Palette);

public static class BoardThemes
{
    public static BoardTheme Universe { get; } = new(
        "universe", "Theme_Universe",
        Color.FromArgb("#CECBF6"), Color.FromArgb("#534AB7"), Color.FromArgb("#E9B865"),
        new AppPalette(
            Background: Color.FromArgb("#14122B"),
            Surface: Color.FromArgb("#1E1B3A"),
            Text: Color.FromArgb("#EEEDFE"),
            TextMuted: Color.FromArgb("#AFA9EC"),
            Accent: Color.FromArgb("#7F77DD")));

    public static BoardTheme Wood { get; } = new(
        "wood", "Theme_Wood",
        Color.FromArgb("#F0D9B5"), Color.FromArgb("#B58863"), Color.FromArgb("#CDD26A"),
        // Միակ բաց գունապնակը. «ավազ», մի փոքր մգեցված։ Քարտերը ֆոնից մի փոքր մուգ են,
        // տեքստը՝ մուգ շագանակագույն, որ բաց ֆոնի վրա հեշտ կարդացվի։
        new AppPalette(
            Background: Color.FromArgb("#E6DAC4"),
            Surface: Color.FromArgb("#D8C9AE"),
            Text: Color.FromArgb("#2F2620"),
            TextMuted: Color.FromArgb("#6B5E52"),
            Accent: Color.FromArgb("#8B5E3C")));

    public static BoardTheme Green { get; } = new(
        "green", "Theme_Green",
        Color.FromArgb("#EEEED2"), Color.FromArgb("#769656"), Color.FromArgb("#F6F669"),
        new AppPalette(
            Background: Color.FromArgb("#182016"),
            Surface: Color.FromArgb("#243021"),
            Text: Color.FromArgb("#EEF2E6"),
            TextMuted: Color.FromArgb("#AFC19C"),
            Accent: Color.FromArgb("#5E7D45")));

    public static BoardTheme Default => Universe;

    public static IReadOnlyList<BoardTheme> All { get; } = [Universe, Wood, Green];

    // Անհայտ id-ի դեպքում (օր. հին տարբերակից մնացած) վերադարձնում ենք լռելյայնը։
    public static BoardTheme Find(string? id) =>
        All.FirstOrDefault(theme => theme.Id == id) ?? Default;
}
