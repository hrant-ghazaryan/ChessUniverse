namespace ChessUniverse.Mobile.Controls;

// «CHESS UNIVERSE» անունը, որտեղ ամեն տառ սկզբում շախմատային վանդակ է։
// PlayAsync()-ը. վանդակները հերթով շրջվում են, հետո ֆոնը մարում է, և մնում է տեքստը։
public sealed class TileTitleView : ContentView
{
    private static readonly Color LightTile = Color.FromArgb("#CECBF6");
    private static readonly Color DarkTile = Color.FromArgb("#534AB7");
    private static readonly Color LightTileText = Color.FromArgb("#26215C");
    private static readonly Color ChessText = Color.FromArgb("#EEEDFE");
    private static readonly Color UniverseText = Color.FromArgb("#AFA9EC");

    private const string FirstWord = "CHESS";
    private const string SecondWord = "UNIVERSE";

    private const int StartDelayMs = 200;
    private const int FlipStaggerMs = 140;   // տառերի միջև ընդմիջումը
    private const uint FlipMs = 700;
    private const int PauseBeforeFadeMs = 700;
    private const int FadeStaggerMs = 70;
    private const uint FadeMs = 800;

    private readonly List<Tile> _tiles = [];

    // Մեկ տառի տվյալները. record struct-ը փոքր, արժեքային (value) տիպ է։
    private readonly record struct Tile(Border Box, Label Letter, Color StartBackground, Color StartText, Color FinalText);

    public TileTitleView()
    {
        var row = new HorizontalStackLayout { HorizontalOptions = LayoutOptions.Center };

        int index = 0;
        foreach (char c in FirstWord)
            row.Add(CreateTile(c, index++, ChessText));

        row.Add(new BoxView { WidthRequest = 14, Color = Colors.Transparent });   // բառերի միջև բացատ

        foreach (char c in SecondWord)
            row.Add(CreateTile(c, index++, UniverseText));

        Content = row;
    }

    private Border CreateTile(char letter, int index, Color finalText)
    {
        bool light = index % 2 == 0;
        Color background = light ? LightTile : DarkTile;
        Color text = light ? LightTileText : ChessText;

        var label = new Label
        {
            Text = letter.ToString(),
            TextColor = text,
            FontSize = 19,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
        };

        var box = new Border
        {
            WidthRequest = 21,
            HeightRequest = 31,
            Padding = 0,
            StrokeThickness = 0,
            BackgroundColor = background,
            Content = label,
            // Սկզբնական վիճակ. վանդակը «կողքով» է դեպի մեզ (90°) և անտեսանելի է։
            RotationY = 90,
            Opacity = 0,
        };

        _tiles.Add(new Tile(box, label, background, text, finalText));
        return box;
    }

    // Որքան է տևում շրջման փուլը (մինչև վերջին տառի շրջվելը)։ SplashView-ը սրանով գիտի,
    // թե երբ սկսել հեծյալներին՝ առանց սպասելու մարման ավարտին։
    public static TimeSpan FlipPhaseDuration { get; } = TimeSpan.FromMilliseconds(
        StartDelayMs + (FirstWord.Length + SecondWord.Length - 1) * FlipStaggerMs + FlipMs);

    public async Task PlayAsync(CancellationToken token = default)
    {
        // 1) Շրջում. ամեն վանդակ սկսում է իր ուշացումով, բոլորը զուգահեռ են աշխատում։
        await Task.WhenAll(_tiles.Select((tile, i) => FlipAsync(tile, StartDelayMs + i * FlipStaggerMs, token)));

        await Task.Delay(PauseBeforeFadeMs, token);

        // 2) Մարում. ֆոնը դառնում է թափանցիկ, տառը ստանում է վերջնական գույնը։
        await Task.WhenAll(_tiles.Select((tile, i) => FadeAsync(tile, i * FadeStaggerMs, token)));
    }

    // Հպումով բաց թողնելու համար. կանգնեցնում է անիմացիաները և անմիջապես դնում վերջնական տեսքը։
    public void ShowFinal()
    {
        foreach (Tile tile in _tiles)
        {
            tile.Box.CancelAnimations();          // RotateYTo, FadeTo
            tile.Box.AbortAnimation(FadeAnimation); // մեր գույնի Animation-ը

            tile.Box.RotationY = 0;
            tile.Box.Opacity = 1;
            tile.Box.BackgroundColor = tile.StartBackground.WithAlpha(0);
            tile.Letter.TextColor = tile.FinalText;
        }
    }

    private const string FadeAnimation = "TileFade";

    private static async Task FlipAsync(Tile tile, int delayMs, CancellationToken token)
    {
        await Task.Delay(delayMs, token);
        await Task.WhenAll(
            tile.Box.RotateYToAsync(0, FlipMs, Easing.SpringOut),
            tile.Box.FadeToAsync(1, FlipMs / 3));
    }

    private static async Task FadeAsync(Tile tile, int delayMs, CancellationToken token)
    {
        await Task.Delay(delayMs, token);

        Color transparent = tile.StartBackground.WithAlpha(0);

        // MAUI-ն չունի պատրաստի «գույնի անիմացիա», դրա համար օգտագործում ենք Animation դասը.
        // այն ամեն կադրում կանչում է մեր ֆունկցիան t-ով (0-ից 1), և մենք ինքներս ենք հաշվում գույնը։
        var done = new TaskCompletionSource();
        var animation = new Animation(t =>
        {
            tile.Box.BackgroundColor = Lerp(tile.StartBackground, transparent, t);
            tile.Letter.TextColor = Lerp(tile.StartText, tile.FinalText, t);
        });
        animation.Commit(tile.Box, FadeAnimation, length: FadeMs, easing: Easing.CubicOut,
            finished: (_, _) => done.TrySetResult());

        await done.Task;
    }

    // Գծային միջարկում (linear interpolation). t=0 → from, t=1 → to։
    private static Color Lerp(Color from, Color to, double t) => new(
        (float)(from.Red + (to.Red - from.Red) * t),
        (float)(from.Green + (to.Green - from.Green) * t),
        (float)(from.Blue + (to.Blue - from.Blue) * t),
        (float)(from.Alpha + (to.Alpha - from.Alpha) * t));
}
