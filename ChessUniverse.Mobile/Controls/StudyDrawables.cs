namespace ChessUniverse.Mobile.Controls;

// «Ուսուցում» ներդիրի նկարները (համաստեղության ոճով).
//   PathSegment — ճանապարհի մեկ տողի գիծը. վերևից գալիս է նախորդ կետի կողմից, անցնում է
//                 այս կետի կենտրոնով և իջնում դեպի հաջորդը (սահուն կորերով);
//   Stars       — ֆոնի աստղերը (միայն մուգ թեմաներում);
//   Ring        — վերնագրի փոքր առաջընթացի օղակը;
//   Star        — բաժնի եզրափակիչի և «Հետաքրքիր» բաժնի աստղը։
// Բոլորը IDrawable են (GraphicsView-ի համար), ինչպես BoardMarksDrawable-ը։
public static class StudyDrawables
{
    public sealed class PathSegment : IDrawable
    {
        // Կետի կենտրոնը (x) և վերևի/ներքևի ծայրերը։ null՝ այդ կողմում գիծ չկա (առաջին/վերջին կետ)։
        public float X { get; init; }
        public float? TopX { get; init; }
        public float? BottomX { get; init; }
        public bool Straight { get; init; }   // ենթախմբի վերնագրի տողը. ուղիղ ուղղահայաց գիծ
        public Color Color { get; init; } = Colors.Gray;
        public float Thickness { get; init; } = 1.6f;

        public void Draw(ICanvas canvas, RectF rect)
        {
            canvas.StrokeColor = Color;
            canvas.StrokeSize = Thickness;
            canvas.StrokeLineCap = LineCap.Round;

            float h = rect.Height, mid = h / 2;

            if (Straight)
            {
                if (TopX is { } x)
                    canvas.DrawLine(x, 0, x, h);
                return;
            }

            var path = new PathF();
            if (TopX is { } a)
            {
                path.MoveTo(a, 0);
                path.CurveTo(a, h * 0.23f, X, h * 0.26f, X, mid);
            }
            else
            {
                path.MoveTo(X, mid);
            }

            if (BottomX is { } b)
                path.CurveTo(X, h * 0.74f, b, h * 0.77f, b, h);

            canvas.DrawPath(path);
        }
    }

    public sealed class Stars : IDrawable
    {
        public Color Color { get; set; } = Colors.White;

        public void Draw(ICanvas canvas, RectF rect)
        {
            // Կեղծ պատահական, բայց կայուն դասավորություն (ամեն նկարելիս նույնը)։
            for (int k = 0; k < 70; k++)
            {
                float x = (k * 89 + 13) % Math.Max(rect.Width, 1);
                float y = (k * 113 + 6) % Math.Max(rect.Height, 1);
                float size = k % 7 == 0 ? 3f : k % 3 == 0 ? 2f : 1.5f;
                float alpha = (k % 3) switch { 0 => 0.15f, 1 => 0.35f, _ => 0.6f };

                if (k % 7 == 0)
                {
                    canvas.FillColor = Color.WithAlpha(alpha * 0.25f);
                    canvas.FillCircle(x, y, size * 2);
                }

                canvas.FillColor = Color.WithAlpha(alpha);
                canvas.FillCircle(x, y, size / 2);
            }
        }
    }

    public sealed class Ring : IDrawable
    {
        public double Progress { get; set; }
        public Color Track { get; set; } = Colors.Gray;
        public Color Arc { get; set; } = Colors.White;
        public float Thickness { get; set; } = 5;

        public void Draw(ICanvas canvas, RectF rect)
        {
            float size = Math.Min(rect.Width, rect.Height) - Thickness;
            float x = rect.Center.X - size / 2, y = rect.Center.Y - size / 2;

            canvas.StrokeSize = Thickness;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeColor = Track;
            canvas.DrawEllipse(x, y, size, size);

            if (Progress <= 0)
                return;

            canvas.StrokeColor = Arc;
            if (Progress >= 1)
                canvas.DrawEllipse(x, y, size, size);
            else
                canvas.DrawArc(x, y, size, size, 90, 90 - (float)(360 * Progress), clockwise: true, closed: false);
        }
    }

    public sealed class Star : IDrawable
    {
        public Color Color { get; init; } = Colors.Gold;

        public void Draw(ICanvas canvas, RectF rect)
        {
            float cx = rect.Center.X, cy = rect.Center.Y;
            float outer = Math.Min(rect.Width, rect.Height) / 2, inner = outer * 0.45f;

            var path = new PathF();
            for (int i = 0; i < 10; i++)
            {
                double angle = -Math.PI / 2 + i * Math.PI / 5;
                float r = i % 2 == 0 ? outer : inner;
                float px = cx + (float)(r * Math.Cos(angle)), py = cy + (float)(r * Math.Sin(angle));
                if (i == 0)
                    path.MoveTo(px, py);
                else
                    path.LineTo(px, py);
            }

            path.Close();
            canvas.FillColor = Color;
            canvas.FillPath(path);
        }
    }

    public static GraphicsView View(IDrawable drawable, double width, double height) => new()
    {
        Drawable = drawable,
        WidthRequest = width,
        HeightRequest = height,
        BackgroundColor = Colors.Transparent,
        InputTransparent = true,
    };
}
