namespace ChessUniverse.Mobile.Universe;

// Տիեզերքի 8 գլխի գույները (ֆայլ A…H). բացից մուգ, ինչպես վարկանիշը աճում է (600 → 2500)։
// Ink-ը տեքստի գույնն է այդ ֆոնի վրա (բաց ֆոնին՝ մուգ, մուգին՝ բաց), որ կոորդինատները կարդացվեն։
// Գույները կախված չեն տախտակի թեմայից. գլուխը նույն գույնն ունի բոլոր թեմաներում։
public static class ChapterColors
{
    private static readonly Color[] Backgrounds =
    [
        Color.FromArgb("#E1F5EE"),
        Color.FromArgb("#9FE1CB"),
        Color.FromArgb("#5DCAA5"),
        Color.FromArgb("#1D9E75"),
        Color.FromArgb("#0F6E56"),
        Color.FromArgb("#3C3489"),
        Color.FromArgb("#26215C"),
        Color.FromArgb("#1A1640"),
    ];

    private static readonly Color[] Inks =
    [
        Color.FromArgb("#04342C"),
        Color.FromArgb("#04342C"),
        Color.FromArgb("#04342C"),
        Color.FromArgb("#E1F5EE"),
        Color.FromArgb("#E1F5EE"),
        Color.FromArgb("#EEEDFE"),
        Color.FromArgb("#EEEDFE"),
        Color.FromArgb("#EEEDFE"),
    ];

    public static int Count => Backgrounds.Length;

    // file — 0 = A … 7 = H
    public static Color Background(int file) => Backgrounds[Math.Clamp(file, 0, Count - 1)];

    public static Color Ink(int file) => Inks[Math.Clamp(file, 0, Count - 1)];
}
