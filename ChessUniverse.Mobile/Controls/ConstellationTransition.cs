namespace ChessUniverse.Mobile.Controls;

// Տիեզերքի տախտակի վանդակները և զինվորը՝ էկրանի կոորդինատներով (անցման սկզբնական պատկերը)։
// Squares-ը շարք առ շարք է (8-րդ շարքից), ամեն շարքում A…H։
public sealed record EnterScene(IReadOnlyList<(RectF Rect, Color Color)> Squares, RectF Pawn)
{
    // Նույն պատկերը՝ տեղաշարժված (օր. էջի կոորդինատներից անցման կտավի կոորդինատներին)։
    public EnterScene Shift(float dx, float dy) => new(
        [.. Squares.Select(square => (square.Rect.Offset(dx, dy), square.Color))],
        Pawn.Offset(dx, dy));
}

// «Մտնել» (Տիեզերք → գլխավոր էջ) անցումը՝ «Համաստեղություն».
//
//   1. Տախտակի 56 վանդակը փոքրանում են և դառնում կլոր կետեր (գլխի գույնից՝ օղակի գույնի);
//   2. կետերը թռչում են և շարվում գլխավոր էջի օղակի վրա (ամեն մեկը իր անկյունով), իսկ զինվորը
//      պոկվում է իր վանդակից և աղեղով թռչում օղակի կենտրոն՝ մեծանալով մինչև գլխավոր էջի զինվորի չափը;
//   3. կետերը մարում են, իսկ դրանց տակ արդեն երևում է գլխավոր էջը՝ իր իսկական օղակով և զինվորով։
//
// Նույն գաղափարն է, ինչ մեկնարկային անիմացիան (աստղերը հավաքվում են, զինվորը թռչում է օղակ), դրա
// համար ամբողջ ծրագիրը մեկ «ձեռագիր» ունի։ Ամեն ինչ նկարվում է ՄԵԿ կտավի վրա, և ամբողջ անցումը
// մեկ Animation է, որը փոխում է միայն ժամանակը (Elapsed). 56 առանձին View շարժելը թույլ հեռախոսում
// կմկմար, իսկ կտավը ամեն կադրում նկարում է 56 կլոր ուղղանկյուն և մեկ զինվոր։
public sealed class ConstellationTransition : GraphicsView
{
    public const int TotalMs = 1150;

    // Երբ սկսի երևալ գլխավոր էջը (կետերը արդեն օղակի մոտ են)։
    public const int HomeRevealMs = 640;

    private const string AnimationName = "Constellation";

    private readonly SceneDrawable _scene = new();

    public ConstellationTransition()
    {
        Drawable = _scene;
        BackgroundColor = Colors.Transparent;
        IsVisible = false;
    }

    public Task PlayAsync(EnterScene scene, PointF ringCenter, float ringRadius, float pawnSquare, Color dotColor)
    {
        _scene.Scene = scene;
        _scene.RingCenter = ringCenter;
        _scene.RingRadius = ringRadius;
        _scene.PawnTarget = pawnSquare;
        _scene.DotColor = dotColor;
        _scene.Elapsed = 0;

        IsVisible = true;
        Invalidate();

        var done = new TaskCompletionSource();
        new Animation(v =>
        {
            _scene.Elapsed = (float)v;
            Invalidate();
        }, 0, TotalMs).Commit(this, AnimationName, 16, TotalMs, Easing.Linear, finished: (_, _) => done.TrySetResult());

        return done.Task;
    }

    // Կտավը տեսանելի է, բայց դեռ ոչինչ չի նկարում. թողնում ենք, որ այն դասավորվի, և կարդում ենք նրա
    // դիրքը (էջի մյուս տարրերը սկսվում են կարգավիճակի գոտուց ներքև, իսկ կտավը՝ իր սեփական տեղից)։
    public void Prepare()
    {
        _scene.Scene = null;
        IsVisible = true;
    }

    public void Clear()
    {
        this.AbortAnimation(AnimationName);
        IsVisible = false;
        _scene.Scene = null;
    }

    private sealed class SceneDrawable : IDrawable
    {
        // Կետերի ժամանակացույցը (մեկ կետի համար, իր ուշացումից հաշված).
        //   0–30%   վանդակը փոքրանում և կլորանում է;
        //   30–85%  թռչում է օղակի իր տեղը;
        //   85–100% մարում է (տակը արդեն գլխավոր էջի օղակն է)։
        private const float DotMs = 1000;
        private const float ColumnStaggerMs = 14;   // ձախ սյունակները մի փոքր շուտ են պոկվում
        private const float DotSize = 7;
        private const float DotEndSize = 5;
        private const float SquareCorner = 4;

        private const float PawnDelayMs = 180;
        private const float PawnMs = 760;

        public EnterScene? Scene { get; set; }
        public PointF RingCenter { get; set; }
        public float RingRadius { get; set; }
        public float PawnTarget { get; set; }
        public Color DotColor { get; set; } = Colors.White;
        public float Elapsed { get; set; }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (Scene is not { } scene)
                return;

            int count = scene.Squares.Count;
            for (int i = 0; i < count; i++)
            {
                var (rect, color) = scene.Squares[i];
                float p = Clamp01((Elapsed - i % 8 * ColumnStaggerMs) / DotMs);

                float shrink = EaseOut(Clamp01(p / 0.3f));
                float fly = EaseInOut(Clamp01((p - 0.3f) / 0.55f));
                float alpha = p < 0.85f ? 1 : 1 - (p - 0.85f) / 0.15f;
                if (alpha <= 0)
                    continue;

                // Ամեն կետ իր անկյունով՝ վերևից ժամացույցի սլաքի ուղղությամբ, ինչպես օղակի աղեղը։
                float angle = -MathF.PI / 2 + i * 2 * MathF.PI / count;
                var target = new PointF(RingCenter.X + RingRadius * MathF.Cos(angle), RingCenter.Y + RingRadius * MathF.Sin(angle));

                float width = Lerp(Lerp(rect.Width, DotSize, shrink), DotEndSize, fly);
                float height = Lerp(Lerp(rect.Height, DotSize, shrink), DotEndSize, fly);
                float x = Lerp(rect.Center.X, target.X, fly);
                float y = Lerp(rect.Center.Y, target.Y, fly);

                canvas.FillColor = Mix(color, DotColor, Clamp01((p - 0.15f) / 0.5f)).WithAlpha(alpha);
                canvas.FillRoundedRectangle(x - width / 2, y - height / 2, width, height,
                    Lerp(SquareCorner, Math.Min(width, height) / 2, shrink));
            }

            DrawPawn(canvas, scene.Pawn);
        }

        // Զինվորը. քառակուսի կորով (Bezier) վանդակից օղակի կենտրոն. սկզբում բարձրանում է գրեթե ուղիղ
        // վեր, հետո թեքվում դեպի կենտրոն, և ճանապարհին մեծանում է մինչև գլխավոր էջի զինվորի չափը։
        private void DrawPawn(ICanvas canvas, RectF from)
        {
            float t = EaseInOut(Clamp01((Elapsed - PawnDelayMs) / PawnMs));

            PointF start = from.Center, end = RingCenter;
            var control = new PointF(start.X + (end.X - start.X) * 0.15f, end.Y + (start.Y - end.Y) * 0.25f);

            float u = 1 - t;
            float x = u * u * start.X + 2 * u * t * control.X + t * t * end.X;
            float y = u * u * start.Y + 2 * u * t * control.Y + t * t * end.Y;
            float size = Lerp(from.Width, PawnTarget, t);

            PieceViews.Draw(canvas, Library.Enums.PieceType.Pawn, Library.Enums.PieceColor.White,
                new RectF(x - size / 2, y - size / 2, size, size));
        }

        private static float Clamp01(float value) => Math.Clamp(value, 0, 1);

        private static float Lerp(float from, float to, float t) => from + (to - from) * t;

        private static float EaseOut(float t) => 1 - MathF.Pow(1 - t, 3);

        private static float EaseInOut(float t) => t < 0.5f ? 4 * t * t * t : 1 - MathF.Pow(-2 * t + 2, 3) / 2;

        private static Color Mix(Color from, Color to, float t) => new(
            from.Red + (to.Red - from.Red) * t,
            from.Green + (to.Green - from.Green) * t,
            from.Blue + (to.Blue - from.Blue) * t);
    }
}
