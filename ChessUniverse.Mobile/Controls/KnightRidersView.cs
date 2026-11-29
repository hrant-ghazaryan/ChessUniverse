namespace ChessUniverse.Mobile.Controls;

// Երկու արքա իրենց ձիերի վրա. սպիտակը գալիս է ձախից, սևը՝ աջից, հանդիպում են,
// ողջունում իրար և մնում որպես պահակներ «Սկսել» կոճակի երկու կողմերում։
//
// Ամեն հեծյալ երեք մակարդակի View է.
//   Root — ամբողջ հեծյալը. շարժվում է ձախ/աջ (մուտք), սպիտակի մոտ արտացոլված է (ScaleX = -1);
//   Body — ձին + արքան միասին. ցատկում է (արշավ), բարձրանում է, «շնչում» է;
//   King — միայն արքան. խոնարհվում է։
// Այդպես ամեն շարժում կիրառվում է իր մակարդակում, և դրանք իրար չեն խանգարում։
public sealed class KnightRidersView : ContentView
{
    private static readonly Color Ink = Color.FromArgb("#2C2C2A");
    private static readonly Color DarkOutline = Color.FromArgb("#AFA9EC");   // սևը մուգ ֆոնի վրա երևա
    private static readonly Color StarColor = Color.FromArgb("#FAC775");

    // Չափերը. եթե սարքում արքան ձիու մեջքին ճիշտ չնստի, այստեղ կարգավորիր։
    private const double RiderWidth = 58;
    private const double RiderHeight = 80;
    private const double KnightSize = 58;
    private const double KingSize = 24;
    private const double KingLeft = 24;
    private const double KingTop = 7;
    private const double SideMargin = 14;

    // Ժամանակներ (մս)
    private const uint EntryMs = 1200;
    private const uint GallopStepMs = 300;
    private const uint RearUpMs = 200;
    private const uint RearDownMs = 250;
    private const uint BowDownMs = 200;
    private const int BowHoldMs = 120;
    private const uint BowUpMs = 250;
    private const int AfterBowMs = 150;
    private const uint IdleCycleMs = 2400;
    private const int BlackIdleDelayMs = 600;

    private const string GallopAnimation = "Gallop";
    private const string IdleAnimation = "Idle";

    private readonly Rider _white;
    private readonly Rider _black;
    private readonly Label _star;

    private bool _galloping;
    private bool _idling;

    private sealed record Rider(View Root, View Body, View King);

    public KnightRidersView()
    {
        _white = CreateRider(fill: Colors.White, outline: Ink, faceRight: true);
        _black = CreateRider(fill: Ink, outline: DarkOutline, faceRight: false);

        _white.Root.HorizontalOptions = LayoutOptions.Start;
        _white.Root.Margin = new Thickness(SideMargin, 0, 0, 0);
        _black.Root.HorizontalOptions = LayoutOptions.End;
        _black.Root.Margin = new Thickness(0, 0, SideMargin, 0);

        _star = new Label
        {
            Text = "✦",
            TextColor = StarColor,
            FontSize = 18,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Start,
            Opacity = 0,
            InputTransparent = true,
        };

        // Սկզբում հեծյալները թաքնված են. PlayAsync-ը նրանց կբերի էկրանից դուրսից։
        _white.Root.Opacity = 0;
        _black.Root.Opacity = 0;

        Content = new Grid { Children = { _white.Root, _black.Root, _star } };
    }

    public async Task PlayAsync(CancellationToken token = default)
    {
        while (Width <= 0)
            await Task.Delay(16, token);

        // 1) Մուտք. սկսում ենք էկրանից դուրս և արշավելով գալիս ենք մեր տեղերը։
        _white.Root.TranslationX = -Width;
        _black.Root.TranslationX = Width;
        _white.Root.Opacity = 1;
        _black.Root.Opacity = 1;

        StartGallop();
        await Task.WhenAll(
            _white.Root.TranslateToAsync(0, 0, EntryMs, Easing.CubicOut),
            _black.Root.TranslateToAsync(0, 0, EntryMs, Easing.CubicOut));
        StopGallop();
        token.ThrowIfCancellationRequested();

        // 2) Ձիերը բարձրանում են հետևի ոտքերի վրա և իջնում։
        await Task.WhenAll(
            _white.Body.RotateToAsync(14, RearUpMs, Easing.CubicOut),
            _black.Body.RotateToAsync(14, RearUpMs, Easing.CubicOut));
        await Task.WhenAll(
            _white.Body.RotateToAsync(0, RearDownMs, Easing.CubicIn),
            _black.Body.RotateToAsync(0, RearDownMs, Easing.CubicIn));
        token.ThrowIfCancellationRequested();

        // 3) Արքաները գլուխ են խոնարհում, միջևում բռնկվում է աստղը։
        Task star = PopStarAsync();
        await Task.WhenAll(
            _white.King.RotateToAsync(-22, BowDownMs, Easing.CubicOut),
            _black.King.RotateToAsync(-22, BowDownMs, Easing.CubicOut));
        await Task.Delay(BowHoldMs, token);
        await Task.WhenAll(
            _white.King.RotateToAsync(0, BowUpMs, Easing.CubicIn),
            _black.King.RotateToAsync(0, BowUpMs, Easing.CubicIn),
            star);

        await Task.Delay(AfterBowMs, token);
    }

    // Հպումով բաց թողնելու համար. հեծյալները անմիջապես կանգնում են իրենց տեղերում։
    public void ShowFinal()
    {
        StopGallop();

        foreach (Rider rider in new[] { _white, _black })
        {
            rider.Root.CancelAnimations();
            rider.Body.CancelAnimations();
            rider.King.CancelAnimations();

            rider.Root.TranslationX = 0;
            rider.Root.Opacity = 1;
            rider.Body.Rotation = 0;
            rider.Body.TranslationY = 0;
            rider.King.Rotation = 0;
        }

        _star.CancelAnimations();
        _star.Opacity = 0;
    }

    // «Շնչառություն». շատ դանդաղ վեր-վար, որ էկրանը սառած չթվա։
    public void StartIdle()
    {
        if (_idling)
            return;

        _idling = true;
        StartIdle(_white.Body);
        _ = StartIdleLaterAsync(_black.Body, BlackIdleDelayMs);   // սևը մի փոքր ուշ, որ համաժամ չլինեն
    }

    public void StopIdle()
    {
        _idling = false;
        _white.Body.AbortAnimation(IdleAnimation);
        _black.Body.AbortAnimation(IdleAnimation);
    }

    private async Task StartIdleLaterAsync(View body, int delayMs)
    {
        await Task.Delay(delayMs);
        if (_idling)
            StartIdle(body);
    }

    private void StartIdle(View body)
    {
        // Animation-ի callback-ը ստանում է t (0→1)։ sin(π·t)-ն տալիս է 0→1→0 «ալիք»։
        var idle = new Animation(t => body.TranslationY = -2 * Math.Sin(Math.PI * t));
        idle.Commit(body, IdleAnimation, length: IdleCycleMs, easing: Easing.Linear,
            repeat: () => _idling);
    }

    private void StartGallop()
    {
        _galloping = true;

        foreach (View body in new[] { _white.Body, _black.Body })
        {
            var gallop = new Animation(t =>
            {
                double wave = Math.Sin(Math.PI * t);
                body.TranslationY = -7 * wave;
                body.Rotation = -5 * wave;
            });

            // repeat-ը ամեն ցիկլից հետո հարցնում է՝ շարունակե՞լ. false-ի դեպքում կանգնում է։
            gallop.Commit(body, GallopAnimation, length: GallopStepMs, easing: Easing.SinInOut,
                repeat: () => _galloping);
        }
    }

    private void StopGallop()
    {
        _galloping = false;

        foreach (View body in new[] { _white.Body, _black.Body })
        {
            body.AbortAnimation(GallopAnimation);
            body.TranslationY = 0;
            body.Rotation = 0;
        }
    }

    private async Task PopStarAsync()
    {
        _star.Scale = 0;
        _star.TranslationY = 0;

        await Task.WhenAll(_star.ScaleToAsync(1.6, 280, Easing.CubicOut), _star.FadeToAsync(1, 280));
        await Task.WhenAll(
            _star.ScaleToAsync(0.6, 420, Easing.CubicIn),
            _star.FadeToAsync(0, 420),
            _star.TranslateToAsync(0, -12, 420));
    }

    private static Rider CreateRider(Color fill, Color outline, bool faceRight)
    {
        // Ձին և արքան. ամեն մեկը երկու նշան է իրար վրա՝ լցված (գույնը) + ուրվագիծ (եզրագիծը)։
        View knight = CreateGlyphPair("♞", "♘", fill, outline, KnightSize);
        knight.VerticalOptions = LayoutOptions.End;
        knight.HeightRequest = KnightSize;

        View king = CreateGlyphPair("♚", "♔", fill, outline, KingSize);
        king.HorizontalOptions = LayoutOptions.Start;
        king.VerticalOptions = LayoutOptions.Start;
        king.WidthRequest = KingSize;
        king.HeightRequest = KingSize;
        king.Margin = new Thickness(KingLeft, KingTop, 0, 0);
        king.AnchorX = 0.5;
        king.AnchorY = 1;          // խոնարհվում է «ոտքերի» շուրջ, ոչ թե կենտրոնի

        var body = new Grid
        {
            AnchorX = 0.75,         // բարձրանալիս պտտվում է հետևի ոտքերի շուրջ
            AnchorY = 1,
            Children = { knight, king },   // արքան ավելացված է երկրորդը, դրա համար ձիու վրա է
        };

        var root = new Grid
        {
            WidthRequest = RiderWidth,
            HeightRequest = RiderHeight,
            VerticalOptions = LayoutOptions.End,
            // ♞ նշանը նայում է ձախ. աջ նայելու համար արտացոլում ենք հորիզոնական։
            ScaleX = faceRight ? -1 : 1,
            InputTransparent = true,
            Children = { body },
        };

        return new Rider(root, body, king);
    }

    private static Grid CreateGlyphPair(string filled, string outlined, Color fill, Color outline, double size) => new()
    {
        Children =
        {
            CreateGlyph(filled, fill, size),
            CreateGlyph(outlined, outline, size),
        },
    };

    // "︎". ցույց տալ որպես տեքստ, ոչ էմոջի։
    private static Label CreateGlyph(string text, Color color, double size) => new()
    {
        Text = text + "︎",
        TextColor = color,
        FontSize = size,
        HorizontalTextAlignment = TextAlignment.Center,
        VerticalTextAlignment = TextAlignment.Center,
        InputTransparent = true,
    };
}
