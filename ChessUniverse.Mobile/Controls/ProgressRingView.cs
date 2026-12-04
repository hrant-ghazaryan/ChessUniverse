namespace ChessUniverse.Mobile.Controls;

// Առաջընթացի օղակ (գլխավոր էջ). մուգ «ուղի» շրջանով և դրա վրա լցված աղեղ,
// որը սկսվում է վերևից և գնում ժամացույցի սլաքի ուղղությամբ։
//
// GraphicsView-ով ենք նկարում, ոչ թե Path-երով. աղեղի երկարությունը փոխվում է անիմացիայով,
// և ամեն քայլին բավական է կանչել Invalidate()։
public sealed class ProgressRingView : GraphicsView
{
    public const float StrokeThickness = 10;

    private readonly RingDrawable _ring = new();

    public Color ArcColor => _ring.Arc;

    // Առանց անիմացիայի (օր. Տիեզերքից «Մտնել»-ի ժամանակ աղեղը սկսում է 0-ից և լցվում աչքի առաջ)։
    public void SetProgress(double progress)
    {
        this.AbortAnimation(nameof(AnimateToAsync));
        _ring.Progress = Math.Clamp(progress, 0, 1);
        Invalidate();
    }

    public ProgressRingView()
    {
        Drawable = _ring;
        BackgroundColor = Colors.Transparent;
        InputTransparent = true;
    }

    public void SetColors(Color track, Color arc)
    {
        _ring.Track = track;
        _ring.Arc = arc;
        Invalidate();
    }

    // Աղեղը սահուն լցվում է ընթացիկ արժեքից մինչև նորը (օր. լուծելուց հետո վերադառնալիս)։
    public Task AnimateToAsync(double progress, uint length = 600)
    {
        double from = _ring.Progress;
        double to = Math.Clamp(progress, 0, 1);
        if (Math.Abs(to - from) < 0.001)
            return Task.CompletedTask;

        var done = new TaskCompletionSource();
        var animation = new Animation(value =>
        {
            _ring.Progress = value;
            Invalidate();
        }, from, to, Easing.CubicOut);

        animation.Commit(this, nameof(AnimateToAsync), length: length, finished: (_, _) => done.TrySetResult());
        return done.Task;
    }

    private sealed class RingDrawable : IDrawable
    {
        private const float Thickness = StrokeThickness;

        public double Progress { get; set; }
        public Color Track { get; set; } = Colors.Gray;
        public Color Arc { get; set; } = Colors.White;

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            float size = Math.Min(dirtyRect.Width, dirtyRect.Height) - Thickness;
            float x = dirtyRect.Center.X - size / 2;
            float y = dirtyRect.Center.Y - size / 2;

            canvas.StrokeSize = Thickness;
            canvas.StrokeLineCap = LineCap.Round;

            canvas.StrokeColor = Track;
            canvas.DrawEllipse(x, y, size, size);

            if (Progress <= 0)
                return;

            canvas.StrokeColor = Arc;
            if (Progress >= 1)
            {
                canvas.DrawEllipse(x, y, size, size);
                return;
            }

            // DrawArc-ի անկյունները. 0° = աջ, դրական = ժամացույցի հակառակ ուղղությամբ։
            // Վերևից (90°) ժամացույցի սլաքով գնալու համար վերջնական անկյունը 90 - 360·progress է։
            float end = 90 - (float)(360 * Progress);
            canvas.DrawArc(x, y, size, size, 90, end, clockwise: true, closed: false);
        }
    }
}
