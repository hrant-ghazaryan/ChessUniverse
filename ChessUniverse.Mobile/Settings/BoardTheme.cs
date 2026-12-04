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
//   Palette   — ծրագրի մնացած գույները այս թեմայի համար;
//   Month     — ամսվա ոճերի համար (1…12). բացվում է այդ ամսվա արծաթե կնիքով (տես ThemeUnlocks);
//   TurnCell  — խնդրի ցուցատախտակի ձախ վանդակի ֆոնը (այնտեղ երևում է քայլող կողմի զինվորը)։
//               Եթե տրված չէ, օգտագործվում է տախտակի բաց վանդակի գույնը (Light);
//   Pieces    — խաղաքարերի հավաքածուն այս թեմայում (ամբողջ ծրագրում, տես PieceViews);
//   ProductId — վճարովի ոճերի համար՝ խանութի ապրանքի id-ն (տես Store/PurchaseService). null՝ անվճար։
public sealed record BoardTheme(string Id, string NameKey, Color Light, Color Dark, Color Highlight, AppPalette Palette,
    int? Month = null, Color? TurnCell = null, Controls.PieceStyle Pieces = Controls.PieceStyle.Classic,
    string? ProductId = null)
{
    public Color TurnBackground => TurnCell ?? Light;

    public bool IsPremium => ProductId is not null;
}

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
            Accent: Color.FromArgb("#8B5E3C")),
        // Բաց «ավազե» ֆոնի վրա բաց վանդակի գույնը (#F0D9B5) համարյա չէր տարբերվում ցուցատախտակից.
        // խլացված կանաչը առանձնանում է, բայց չի «գոռում», և երկու գույնի զինվորն էլ լավ է երևում։
        TurnCell: Color.FromArgb("#71866F"));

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

    // Միշտ բաց ոճերը։
    public static IReadOnlyList<BoardTheme> Basic { get; } = [Universe, Wood, Green];

    // Ամսվա ոճերը (հունվար…դեկտեմբեր)։ Ամեն մեկի գույները վերցված են իր թեմայից, իսկ ծրագրի ֆոնը
    // նույն երանգի շատ մուգ տարբերակն է, որ ամբողջ էկրանը «հնչի» նույն տոնով։
    // Id-ները պահվում են կարգավորումներում, դրա համար չպետք է փոխվեն։
    public static IReadOnlyList<BoardTheme> Monthly { get; } =
    [
        Month(1, "#E3F4FB", "#4B9CC6", "#F2C94C", "#0F1C26", "#172A38", "#E8F4FA", "#9CC0D6", "#3F8DBA"),   // Սառնամանիք
        Month(2, "#E6E1EC", "#8A7F9E", "#E9C46A", "#18161E", "#24212D", "#EEEAF3", "#B3AAC2", "#7D7296"),   // Մշուշ
        Month(3, "#EEF1D0", "#A3B04E", "#E8A0BF", "#161A0E", "#222817", "#F0F3DF", "#BAC392", "#7F8F33"),   // Զարթոնք
        Month(4, "#DCE3EA", "#5F7590", "#E9C46A", "#12171D", "#1C232C", "#E7EDF3", "#A4B3C4", "#5A7394"),   // Անձրև
        Month(5, "#DCEFC8", "#3F8F3F", "#F2D45C", "#0F1A0F", "#192919", "#E9F5E0", "#A6C99A", "#3D8A3D"),   // Մարգագետին
        Month(6, "#D3F0EC", "#1F8C8A", "#F4D35E", "#0B1A1B", "#13292A", "#E2F5F3", "#8FC7C2", "#1F8483"),   // Ծով
        Month(7, "#F7E9C0", "#D4A23F", "#8FC1D4", "#1C170B", "#2A2312", "#F7EFD6", "#CDB98A", "#A8791F"),   // Ավազ
        Month(8, "#D0D6EA", "#283460", "#E9C46A", "#0A0D1C", "#141A30", "#E3E7F5", "#9AA4C8", "#4A5A9C"),   // Աստղաթափ
        Month(9, "#E7D8EA", "#6E3F78", "#C9D46A", "#170E19", "#241827", "#F1E7F3", "#BFA3C6", "#7E4A8A"),   // Խաղող
        Month(10, "#F3D8B8", "#B5602E", "#E9D36A", "#1C120B", "#2A1C12", "#F6E8DA", "#CFA889", "#A8582A"),  // Աշուն
        Month(11, "#F1D6D6", "#9A2C3A", "#E9C46A", "#1A0C0F", "#281418", "#F5E5E6", "#C99DA3", "#9A2C3A"),  // Նուռ
        Month(12, "#F8F9FB", "#9AA3AE", "#9CC8F5", "#14171B", "#1F2329", "#F1F3F6", "#AEB6C0", "#6F7A88"),  // Ձյուն
    ];

    // «Գրաֆիտ» — առաջին վճարովի ոճը. մինիմալիստական խաղաքարեր, խորը մոխրագույն տախտակ, սաթե ընդգծում և
    // մուգ ինտերֆեյս ամբողջ ծրագրում։ Գնվում և օգտագործվում է միայն ամբողջությամբ. այս խաղաքարերը այլ
    // տախտակների հետ չեն խառնվում։ Id-ն և ProductId-ն պահվում են (կարգավորումներ, գնումներ). երբեք չփոխել։
    public static BoardTheme Graphite { get; } = new(
        "graphite", "Theme_Graphite",
        Color.FromArgb("#D6D8DC"), Color.FromArgb("#555B64"), Color.FromArgb("#D9A441"),
        new AppPalette(
            Background: Color.FromArgb("#101113"),
            Surface: Color.FromArgb("#1A1C1F"),
            Text: Color.FromArgb("#EAEBED"),
            TextMuted: Color.FromArgb("#979CA4"),
            Accent: Color.FromArgb("#454B55")),
        Pieces: Controls.PieceStyle.Graphite,
        ProductId: "style_graphite");

    // Վճարովի ոճերը (խանութում և կարգավորումներում)։ Ամսվա ոճերը վաստակվում են, դրանք երբեք չեն վաճառվում։
    public static IReadOnlyList<BoardTheme> Premium { get; } = [Graphite];

    public static IReadOnlyList<BoardTheme> All { get; } = [.. Basic, .. Monthly, .. Premium];

    private static BoardTheme Month(int month, string light, string dark, string highlight,
        string background, string surface, string text, string muted, string accent) => new(
        $"month-{month:00}", $"Theme_Month{month:00}",
        Color.FromArgb(light), Color.FromArgb(dark), Color.FromArgb(highlight),
        new AppPalette(Color.FromArgb(background), Color.FromArgb(surface), Color.FromArgb(text),
            Color.FromArgb(muted), Color.FromArgb(accent)),
        month);

    // Անհայտ id-ի դեպքում (օր. հին տարբերակից մնացած) վերադարձնում ենք լռելյայնը։
    public static BoardTheme Find(string? id) =>
        All.FirstOrDefault(theme => theme.Id == id) ?? Default;
}
