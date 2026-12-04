using ChessUniverse.Library;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Progress;

namespace ChessUniverse.Mobile.Views;

// Մեկնարկային անիմացիան՝ «Համաստեղություն».
//
//   0.00 վ   աստղերը հերթով վառվում են զինվորի ուրվագծի կետերում
//   0.52 վ   աստղերը միանում են բարակ գծերով (գլուխ, մարմին, հիմք)
//   1.10 վ   գծերը դառնում են զինվորի իսկական ուրվագիծը
//   1.42 վ   գլխին վառվում է մանուշակագույն փայլը
//   1.70 վ   (FlyToAsync) զինվորը թռչում է գլխավոր էջի օղակի մեջ, դառնում է սպիտակ մուգ եզրագծով,
//            տակը բացվում է վանդակի գույնի շրջանը, իսկ ֆոնը մարում է՝ բացելով գլխավոր էջը
//
// Առաջընթացը (progress.json) բեռնվում է անիմացիայի հետ զուգահեռ, դրա համար սպասում չի ավելանում։
// Էկրանին հպելը բաց է թողնում աստղերը և անմիջապես անցնում թռիչքին։
//
// Ինչու մեկ կտավ. ամեն կադր փոխվում են տասնյակ աստղերի դիրքեր, թափանցիկություններ, գծերի երկարություններ։
// Առանձին View-երով դա ամեն կադր տասնյակ native փոփոխություն կլիներ, իսկ կտավը պարզապես վերանկարվում է։
//
// Արագ սկիզբ. Android 12+-ում առաջին մասը (աստղեր → գծեր → զինվոր) ցույց է տալիս ՀԱՄԱԿԱՐԳԸ՝ մեկնարկային
// էկրանի շարժվող նկարով (Platforms/Android/Resources/drawable/launch_constellation.xml). այն սկսվում է հենց
// պատկերակին հպելու պահին, մինչ MAUI-ն դեռ կառուցում է էջերը (Debug-ում դա մի քանի վայրկյան է)։ Այդ դեպքում
// այստեղ սկսում ենք ճիշտ նրա վերջին կադրից՝ ձևավորված զինվորից, նույն տեղում և նույն չափով, և շարունակում
// փայլով ու թռիչքով։ Ավելի հին Android-ում և այլ հարթակներում ամբողջ անիմացիան այստեղ է։
// MAUI-ի ընդհանուր մեկնարկային նկարը (Resources/Splash) դատարկ է՝ միայն ֆոնի գույնը։
public partial class SplashView : ContentView
{
    // Համակարգի մեկնարկային էկրանի գույնը (csproj-ում MauiSplashScreen Color). անցումը աննկատ է։
    public static readonly Color LaunchBackground = Color.FromArgb("#14122B");

    private const int StartDelayMs = 120;
    private const string IntroAnimation = "LaunchIntro";
    private const string FlyAnimation = "LaunchFly";

    private readonly LaunchDrawable _drawable = new();
    private Task _loadTask = Task.CompletedTask;
    private bool _started;

    // Աստղերը ավարտվեցին, և տվյալները բեռնված են. գլխավոր էջը կանչում է FlyToAsync-ը։
    public event EventHandler? IntroFinished;

    // Android 12+. համակարգի մեկնարկային էկրանն արդեն ցույց տվեց աստղերը (տես վերևում)։
    private static bool SystemPlayedIntro => OperatingSystem.IsAndroidVersionAtLeast(31);

    public SplashView()
    {
        InitializeComponent();
        Canvas.Drawable = _drawable;

        // Առաջին իսկ կադրը պետք է լինի ձևավորված զինվորը, որ համակարգի էկրանից անցումը չերևա։
        if (SystemPlayedIntro)
        {
            _drawable.IntroTime = LaunchDrawable.IgniteStart;
            _drawable.StartCenterProvider = ScreenCenter;
        }

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => this.AbortAnimation(IntroAnimation);   // finished-ը կդնի վերջնական վիճակը
        Canvas.GestureRecognizers.Add(tap);

        Loaded += OnLoaded;
    }

    // async void թույլատրելի է միայն իրադարձությունների մշակիչներում (event handler)։
    private async void OnLoaded(object? sender, EventArgs e)
    {
        // Loaded-ը կարող է կանչվել մի քանի անգամ. անիմացիան սկսում ենք միայն մեկ անգամ։
        if (_started)
            return;

        _started = true;
        _loadTask = LoadAppDataAsync();   // բեռնումը զուգահեռ է աշխատում անիմացիայի հետ

        // Առաջին կադրերում հավելվածը դեռ ավարտում է գլխավոր էջի կառուցումը (դրանք կարող են ուշանալ)։
        // Մի պահ սպասում ենք, որ այդ ուշացումը ընկնի դատարկ ֆոնի վրա, ոչ թե առաջին աստղերի։
        await Task.Delay(StartDelayMs);
        await PlayIntroAsync();
        await _loadTask;
        IntroFinished?.Invoke(this, EventArgs.Empty);
    }

    // Մեկ Animation ամբողջ ներածության համար. ամեն կադր փոխում է միայն ժամանակը (մվ), իսկ կտավը ինքն է
    // հաշվում, թե այդ պահին ինչ պետք է երևա։ Ընդհատվելու դեպքում (հպում) finished-ը դնում է վերջնական պահը։
    private Task PlayIntroAsync()
    {
        var done = new TaskCompletionSource();
        float from = _drawable.IntroTime;   // 0, կամ փայլի սկիզբը, եթե աստղերը համակարգն արդեն ցույց տվեց

        new Animation(ms =>
        {
            _drawable.IntroTime = (float)ms;
            Canvas.Invalidate();
        }, from, LaunchDrawable.IntroMs).Commit(this, IntroAnimation, 16, (uint)(LaunchDrawable.IntroMs - from), Easing.Linear,
            finished: (_, _) =>
            {
                _drawable.IntroTime = LaunchDrawable.IntroMs;
                Canvas.Invalidate();
                done.TrySetResult();
            });

        return done.Task;
    }

    // Թռիչքը գլխավոր էջի զինվորի տեղը։
    //   center     — գլխավոր էջի զինվորի կենտրոնը այս շերտի կոորդինատներով;
    //   pawnHeight — նրա բարձրությունը, discRadius/discColor — նրա տակի շրջանը;
    //   background — կանչվում է ամեն կադր ֆոնի թափանցիկությամբ (1 → 0), որ էջը իր ֆոնը փոխի նույն պահին։
    //   fadePawn   — գլխավոր էջի զինվորը այլ հավաքածուից է (օր. «Գրաֆիտ»). մեր զինվորը մարում է ֆոնի հետ,
    //                որ վերջում երևա իսկականը, ոչ թե երկուսը իրար վրա։
    public Task FlyToAsync(Point center, double pawnHeight, double discRadius, Color discColor, bool fadePawn,
        Action<float> background)
    {
        _drawable.FadePawn = fadePawn;
        _drawable.FlyCenter = new PointF((float)center.X, (float)center.Y);
        _drawable.FlyHeight = (float)pawnHeight;
        _drawable.DiscRadius = (float)discRadius;
        _drawable.DiscColor = discColor;

        var done = new TaskCompletionSource();

        new Animation(ms =>
        {
            _drawable.FlyTime = (float)ms;
            background(_drawable.BackgroundAlpha);
            Canvas.Invalidate();
        }, 0, LaunchDrawable.FlyMs).Commit(this, FlyAnimation, 16, (uint)LaunchDrawable.FlyMs, Easing.Linear,
            finished: (_, _) =>
            {
                _drawable.FlyTime = LaunchDrawable.FlyMs;
                background(0);
                done.TrySetResult();
            });

        return done.Task;
    }

    // Էկրանի կենտրոնը այս կտավի կոորդինատներով (dp)։ Համակարգի մեկնարկային էկրանը իր նկարը դնում է ամբողջ
    // պատուհանի կենտրոնում (կարգավիճակի և նավիգացիայի գոտիներով), իսկ մեր կտավը սկսվում է կարգավիճակի գոտուց
    // ներքև. դրա համար կենտրոնը հաշվում ենք native View-երի իրական դիրքերով։
    private PointF? ScreenCenter()
    {
#if ANDROID
        if (Canvas.Handler?.PlatformView is not Android.Views.View view || view.RootView is not { } root)
            return null;

        int[] mine = new int[2], rootLocation = new int[2];
        view.GetLocationOnScreen(mine);
        root.GetLocationOnScreen(rootLocation);
        float density = view.Resources!.DisplayMetrics!.Density;

        return new PointF(
            (rootLocation[0] + root.Width / 2f - mine[0]) / density,
            (rootLocation[1] + root.Height / 2f - mine[1]) / density);
#else
        return null;
#endif
    }

    // Շերտը հանվում է էջից (կամ էջը փակվում է)։
    public void Stop()
    {
        this.AbortAnimation(IntroAnimation);
        this.AbortAnimation(FlyAnimation);
    }

    // Խաղացողի առաջընթացը և աշխարհների ցանկը. երբ անիմացիան ավարտվի, գլխավոր էջը արդեն պատրաստ տվյալներ
    // կունենա։ Հիշեցումը պլանավորվում է ամեն մեկնարկին (օրը կարող էր փոխվել, ծրագիրը փակ լինելիս)։
    private static async Task LoadAppDataAsync()
    {
        _ = PuzzleCatalog.Worlds;
        await ProgressService.Instance.LoadAsync();
        _ = Daily.ReminderService.Instance.StartAsync();
    }

    // ---------------------------------------------------------------
    // Կտավը
    // ---------------------------------------------------------------

    // Ամեն ինչ հաշվվում է ժամանակից (IntroTime, FlyTime), ոչ թե պահվում է վիճակով. դրա համար անիմացիան
    // կարելի է ցանկացած պահի կանգնեցնել կամ «վերջ տալ»՝ պարզապես ժամանակը փոխելով։
    // Զինվորի կոորդինատները PieceViews.PawnShape-ի 45×45 համակարգում են (նույն զինվորը, ինչ գլխավոր էջում)։
    private sealed class LaunchDrawable : IDrawable
    {
        // Ներածության ժամանակացույցը (մվ)
        private const float StarsMs = 520;                                  // աստղերը վառվում են
        private const float LineMs = 420, LineStaggerMs = 80;               // գծերը (երեքը, մի փոքր իրարից հետո)
        private const float FormMs = 320, IgniteMs = 280;                   // ուրվագիծ, փայլ
        private const float LinesStart = StarsMs;
        private const float FormStart = LinesStart + 2 * LineStaggerMs + LineMs;
        public const float IgniteStart = FormStart + FormMs;
        public const float IntroMs = IgniteStart + IgniteMs;                // 1700

        // Թռիչքի ժամանակացույցը (մվ՝ թռիչքի սկզբից)
        public const float FlyMs = 640;
        private const float MoveMs = 520;
        private const float ColorStart = 200, ColorMs = 320;
        private const float DotFadeStart = 150, DotFadeMs = 200;
        private const float DiscStart = 180, DiscMs = 420;
        private const float BackgroundStart = 260, BackgroundMs = 380;

        private const float StartHeight = 120;          // զինվորի բարձրությունը մեկնարկին (միավոր). նույնը, ինչ launch_constellation.xml-ում
        private const float StartStroke = 0.038f;       // ուրվագծի հաստությունը՝ բարձրության մասով
        private const float HomeStroke = 1.5f;          // գլխավոր էջի զինվորի եզրագիծը (PieceViews.CreatePawn)

        private static readonly Color Lavender = Color.FromArgb("#AFA9EC");
        private static readonly PointF GlowPoint = new(20.6f, 9.6f);
        private static readonly PointF ShapeCenter = new(
            PieceViews.PawnBounds.Center.X, PieceViews.PawnBounds.Center.Y);

        // Համաստեղության գծերը. գլուխը (7 կետ շրջանի վրա), մարմինը, հիմքը։ Աստղերը՝ կետերում։
        private static readonly PointF[][] Lines = BuildLines();
        private static readonly PointF[] Stars = Lines.SelectMany(line => line.Take(line.Length - 1)).ToArray();

        public float IntroTime { get; set; }
        public float FlyTime { get; set; } = -1;   // -1՝ թռիչքը դեռ չի սկսվել

        // Եթե կա, զինվորը սկսում է այս կետից (համակարգի մեկնարկային էկրանի նկարի կենտրոնը) և ճիշտ StartHeight
        // չափով։ Հարցվում է առաջին նկարելիս, երբ native View-երը արդեն իրենց տեղերում են։
        public Func<PointF?>? StartCenterProvider { get; set; }
        private PointF? _startCenter;
        public PointF FlyCenter { get; set; }
        public float FlyHeight { get; set; }
        public float DiscRadius { get; set; }
        public Color DiscColor { get; set; } = Colors.White;
        public bool FadePawn { get; set; }

        public float BackgroundAlpha => 1 - EaseInOut(FlyProgress(BackgroundStart, BackgroundMs));

        public void Draw(ICanvas canvas, RectF rect)
        {
            float backgroundAlpha = BackgroundAlpha;
            if (backgroundAlpha > 0)
            {
                canvas.FillColor = LaunchBackground.WithAlpha(backgroundAlpha);
                canvas.FillRectangle(rect);
            }

            // Զինվորի տեղը և չափը. մեկնարկին՝ էկրանի կենտրոնից մի փոքր վեր, թռիչքի ընթացքում՝ դեպի գլխավոր էջ։
            _startCenter ??= StartCenterProvider?.Invoke();
            PointF startCenter = _startCenter ?? new PointF(rect.Center.X, rect.Y + rect.Height * 0.45f);
            float startHeight = _startCenter is null ? Math.Min(StartHeight, rect.Width * 0.3f) : StartHeight;
            float move = EaseInOut(FlyProgress(0, MoveMs));

            PointF center = Lerp(startCenter, FlyCenter, move);
            float height = Lerp(startHeight, FlyHeight, move);
            float scale = height / PieceViews.PawnBounds.Height;

            float disc = EaseOut(FlyProgress(DiscStart, DiscMs));
            if (disc > 0)
            {
                canvas.FillColor = DiscColor;
                canvas.FillCircle(FlyCenter.X, FlyCenter.Y, DiscRadius * disc);
            }

            float form = Progress(IntroTime, FormStart, FormMs);
            DrawConstellation(canvas, startCenter, startHeight, fade: 1 - form);

            if (FadePawn)
                form *= backgroundAlpha;

            if (form > 0)
            {
                float strokeWidth = Lerp(startHeight * StartStroke, HomeStroke, move);
                DrawPawn(canvas, center, scale, form, FlyProgress(ColorStart, ColorMs), strokeWidth);
            }

            DrawGlow(canvas, center, scale);
        }

        private void DrawConstellation(ICanvas canvas, PointF center, float height, float fade)
        {
            if (fade <= 0)
                return;

            float scale = height / PieceViews.PawnBounds.Height;
            PointF ToScreen(PointF p) => new(center.X + (p.X - ShapeCenter.X) * scale, center.Y + (p.Y - ShapeCenter.Y) * scale);

            // Գծերը. ամեն մեկը «գծվում» է իր երկարությամբ (մասնակի բեկյալ)։
            canvas.StrokeColor = Lavender.WithAlpha(0.7f * fade);
            canvas.StrokeSize = height * 0.0115f;
            canvas.StrokeLineCap = LineCap.Round;
            for (int i = 0; i < Lines.Length; i++)
            {
                float drawn = EaseInOut(Progress(IntroTime, LinesStart + i * LineStaggerMs, LineMs));
                if (drawn > 0)
                    DrawPartialLine(canvas, Lines[i].Select(ToScreen).ToArray(), drawn);
            }

            // Աստղերը. հերթով վառվում են, մի փոքր «ուռչում» և մնում։
            float starRadius = height * 0.022f;
            for (int i = 0; i < Stars.Length; i++)
            {
                float appear = Progress(IntroTime, i / (float)Stars.Length * 0.7f * StarsMs, 0.3f * StarsMs);
                if (appear <= 0)
                    continue;

                PointF p = ToScreen(Stars[i]);
                canvas.FillColor = Colors.White.WithAlpha(appear * fade);
                canvas.FillCircle(p.X, p.Y, starRadius * 1.2f * EaseOut(appear));
            }
        }

        // Բեկյալի առաջին `fraction` մասը (ըստ երկարության)։
        private static void DrawPartialLine(ICanvas canvas, PointF[] points, float fraction)
        {
            float total = 0;
            for (int i = 1; i < points.Length; i++)
                total += points[i - 1].Distance(points[i]);

            float left = total * fraction;
            var path = new PathF(points[0]);
            for (int i = 1; i < points.Length && left > 0; i++)
            {
                float segment = points[i - 1].Distance(points[i]);
                float part = Math.Min(1, left / segment);
                path.LineTo(Lerp(points[i - 1], points[i], part));
                left -= segment;
            }

            canvas.DrawPath(path);
        }

        // Ուրվագիծը սպիտակ գծով (opacity = form), իսկ թռիչքի ընթացքում (color 0 → 1) այն լցվում է սպիտակով,
        // և եզրագիծը դառնում է մուգ՝ ինչպես գլխավոր էջի զինվորը։
        private static void DrawPawn(ICanvas canvas, PointF center, float scale, float form, float color, float strokeWidth)
        {
            canvas.SaveState();
            canvas.Translate(center.X - ShapeCenter.X * scale, center.Y - ShapeCenter.Y * scale);
            canvas.Scale(scale, scale);

            if (color > 0)
            {
                canvas.FillColor = Colors.White.WithAlpha(color * form);
                canvas.FillPath(PieceViews.PawnShape);
            }

            canvas.StrokeColor = LerpColor(Colors.White, PieceViews.Ink, color).WithAlpha(form);
            canvas.StrokeSize = strokeWidth / scale;
            canvas.StrokeLineJoin = LineJoin.Round;
            canvas.DrawPath(PieceViews.PawnShape);
            canvas.RestoreState();
        }

        // Փայլը. վառվում է «զարկով» (0 → 2.4 → 1), թռիչքի սկզբում մարում։
        private void DrawGlow(ICanvas canvas, PointF center, float scale)
        {
            float ignite = EaseOut(Progress(IntroTime, IgniteStart, IgniteMs));
            float alpha = 1 - FlyProgress(DotFadeStart, DotFadeMs);
            if (ignite <= 0 || alpha <= 0)
                return;

            float pulse = ignite < 0.5f ? 2.4f * ignite / 0.5f : 2.4f - 1.4f * (ignite - 0.5f) / 0.5f;
            var p = new PointF(center.X + (GlowPoint.X - ShapeCenter.X) * scale, center.Y + (GlowPoint.Y - ShapeCenter.Y) * scale);
            canvas.FillColor = Lavender.WithAlpha(alpha);
            canvas.FillCircle(p.X, p.Y, 0.9f * scale * pulse);
        }

        private static PointF[][] BuildLines()
        {
            var head = new PointF[8];
            for (int i = 0; i < 7; i++)
            {
                double angle = -Math.PI / 2 + i * 2 * Math.PI / 7;
                head[i] = new PointF(22.5f + 5.5f * (float)Math.Cos(angle), 11.5f + 5.5f * (float)Math.Sin(angle));
            }
            head[7] = head[0];

            PointF[] body = [new(17, 18.5f), new(28, 18.5f), new(26, 21.5f), new(31, 33), new(33, 36.5f),
                             new(12, 36.5f), new(14, 33), new(19, 21.5f), new(17, 18.5f)];
            PointF[] foot = [new(10, 37), new(35, 37), new(35, 40.5f), new(10, 40.5f), new(10, 37)];
            return [head, body, foot];
        }

        // Ներածության փուլի առաջընթացը (0…1)։
        private static float Progress(float time, float start, float duration) =>
            Math.Clamp((time - start) / duration, 0, 1);

        // Թռիչքի փուլի առաջընթացը. 0, քանի դեռ թռիչքը չի սկսվել։
        private float FlyProgress(float start, float duration) =>
            FlyTime < 0 ? 0 : Progress(FlyTime, start, duration);

        private static float EaseOut(float t) => 1 - MathF.Pow(1 - t, 3);
        private static float EaseInOut(float t) => t < 0.5f ? 4 * t * t * t : 1 - MathF.Pow(-2 * t + 2, 3) / 2;
        private static float Lerp(float from, float to, float t) => from + (to - from) * t;
        private static PointF Lerp(PointF from, PointF to, float t) => new(Lerp(from.X, to.X, t), Lerp(from.Y, to.Y, t));
        private static Color LerpColor(Color from, Color to, float t) =>
            new(Lerp(from.Red, to.Red, t), Lerp(from.Green, to.Green, t), Lerp(from.Blue, to.Blue, t));
    }
}
