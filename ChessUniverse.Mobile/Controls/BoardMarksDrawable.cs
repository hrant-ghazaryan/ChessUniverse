using ChessUniverse.Library;
using ChessUniverse.Mobile.Settings;

namespace ChessUniverse.Mobile.Controls;

// Տախտակի նշումների շերտը որպես ՄԵԿ կտավ (GraphicsView-ի համար)։
//
// Նախկինում ամեն նշում (վերջին քայլի գույն, ընտրություն, կետեր, մատ, գոտի, սլաք) առանձին View էր
// (Border, Ellipse, Line)։ Նշումները փոխելիս տասնյակ native View-եր հանվում ու ստեղծվում էին, և ամբողջ
// շերտը նորից էր դասավորվում (layout)։ Ամենից շատ դա զգացվում էր քայլի ավարտին (օր. մատի պահին),
// երբ ընտրության կետերը փոխարինվում էին մատի նշումով, և պատկերը մի քանի կադր կանգնում էր։
// Կտավով նշումների փոփոխությունը պարզապես վերանկարում է (Invalidate). նոր View չկա, layout չկա։
internal sealed class BoardMarksDrawable : IDrawable
{
    private static readonly Color DotColor = Color.FromRgba(0, 0, 0, 0.25);
    private static readonly Color WrongColor = Color.FromArgb("#E24B4A");
    private static readonly Color HintColor = Color.FromArgb("#FAC775");
    private static readonly Color CorrectColor = Color.FromArgb("#5DCAA5");

    public BoardMarks Marks { get; set; } = BoardMarks.None;
    public BoardTheme Theme { get; set; } = BoardThemes.Default;
    public bool Flipped { get; set; }

    // Վերցնելու օղակը (կետի փոխարեն) այն վանդակներում, որտեղ խաղաքար կա։
    public ChessBoard? Board { get; set; }

    // Մատի կարմիր վանդակի «վառվածությունը» (0…1)՝ մեղմ հայտնվելու անիմացիայի համար։
    public float MateAlpha { get; set; } = 1;

    public void Draw(ICanvas canvas, RectF rect)
    {
        float cell = rect.Width / 8;
        BoardMarks marks = Marks;

        foreach (PiecePosition square in marks.Highlights)
            Fill(canvas, cell, square, HintColor, 0.45f);

        if (marks.LastMove is { } last)
        {
            Fill(canvas, cell, last.From, Theme.Highlight, 0.35f);
            Fill(canvas, cell, last.To, Theme.Highlight, 0.35f);
        }

        if (marks.Selected is { } selected)
            Fill(canvas, cell, selected, Theme.Highlight, 0.75f);

        if (marks.Wrong is { } wrong)
            Fill(canvas, cell, wrong, WrongColor, 0.85f);

        if (marks.Mate is { } mate)
            Fill(canvas, cell, mate, WrongColor, 0.85f * MateAlpha);

        if (marks.Correct is { } correct)
            Fill(canvas, cell, correct, CorrectColor, 0.8f);

        if (marks.Zone.Count > 0)
            DrawZone(canvas, cell, marks.Zone);

        if (marks.HintPiece is { } hintPiece)
        {
            canvas.StrokeColor = HintColor;
            canvas.StrokeSize = 3;
            canvas.DrawRoundedRectangle(Inset(SquareRect(cell, hintPiece), 1.5f), 4);
        }

        foreach (PiecePosition target in marks.Targets)
        {
            RectF square = SquareRect(cell, target);

            if (Board?[target] is null)
            {
                // Դատարկ վանդակ, ուր կարելի է գնալ. փոքր կլոր կետ մեջտեղում։
                float radius = cell * 0.16f;
                canvas.FillColor = DotColor;
                canvas.FillCircle(square.Center.X, square.Center.Y, radius);
            }
            else
            {
                // Հակառակորդի խաղաքար, որը կարելի է վերցնել. կլոր օղակ վանդակի եզրերով։
                float thickness = Math.Max(cell * 0.08f, 2);
                canvas.StrokeColor = DotColor;
                canvas.StrokeSize = thickness;
                canvas.DrawCircle(square.Center.X, square.Center.Y, (cell - thickness) / 2);
            }
        }

        // Գտնված վանդակներ. կանաչ կետ (մի փոքր մեծ, քան սովորական կետը)։ Խաղաքարով վանդակում՝ կանաչ օղակ։
        foreach (PiecePosition found in marks.Found)
        {
            RectF square = SquareRect(cell, found);
            if (Board?[found] is null)
            {
                canvas.FillColor = CorrectColor;
                canvas.FillCircle(square.Center.X, square.Center.Y, cell * 0.2f);
            }
            else
            {
                float thickness = Math.Max(cell * 0.09f, 2);
                canvas.StrokeColor = CorrectColor;
                canvas.StrokeSize = thickness;
                canvas.DrawCircle(square.Center.X, square.Center.Y, (cell - thickness) / 2);
            }
        }

        if (marks.HintArrow is { } arrow)
            DrawArrow(canvas, cell, arrow.From, arrow.To);

        foreach (var (from, to) in marks.Arrows)
            DrawArrow(canvas, cell, from, to);
    }

    // Տրամաբանական վանդակ → էկրանի ուղղանկյուն։ Շրջված տախտակի դեպքում (սևերով) 180° պտույտ։
    private RectF SquareRect(float cell, PiecePosition position)
    {
        int row = Flipped ? 7 - position.Row : position.Row;
        int col = Flipped ? 7 - position.Col : position.Col;
        return new RectF(col * cell, row * cell, cell, cell);
    }

    private static RectF Inset(RectF rect, float by) =>
        new(rect.X + by, rect.Y + by, rect.Width - by * 2, rect.Height - by * 2);

    private void Fill(ICanvas canvas, float cell, PiecePosition position, Color color, float alpha)
    {
        canvas.FillColor = color.WithAlpha(alpha);
        canvas.FillRectangle(SquareRect(cell, position));
    }

    // Ձիու գոտի. գոտուց դուրս վանդակները մթնում են, իսկ գոտին ստանում է ոսկեգույն շրջանակ։
    private void DrawZone(ICanvas canvas, float cell, IReadOnlyList<PiecePosition> zone)
    {
        var inside = zone.Select(square => SquareRect(cell, square)).ToList();
        float left = inside.Min(r => r.Left), top = inside.Min(r => r.Top);
        float right = inside.Max(r => r.Right), bottom = inside.Max(r => r.Bottom);

        canvas.FillColor = Colors.Black.WithAlpha(0.5f);
        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                var square = new RectF(col * cell, row * cell, cell, cell);
                if (!inside.Any(r => r.Center == square.Center))
                    canvas.FillRectangle(square);
            }
        }

        canvas.StrokeColor = HintColor;
        canvas.StrokeSize = 3;
        canvas.DrawRoundedRectangle(Inset(new RectF(left, top, right - left, bottom - top), 1.5f), 6);
    }

    // Նավակի օգնություն. ամբողջ քայլը սլաքով (գիծ + եռանկյուն գլուխ)։
    private void DrawArrow(ICanvas canvas, float cell, PiecePosition from, PiecePosition to)
    {
        PointF start = SquareRect(cell, from).Center;
        PointF end = SquareRect(cell, to).Center;

        // Ուղղության միավոր վեկտորը (dx, dy) և դրան ուղղահայացը (-dy, dx)՝ սլաքի «գլխի» համար։
        float length = MathF.Sqrt((end.X - start.X) * (end.X - start.X) + (end.Y - start.Y) * (end.Y - start.Y));
        if (length <= 0)
            return;

        float dx = (end.X - start.X) / length, dy = (end.Y - start.Y) / length;
        float head = cell * 0.4f, halfWidth = cell * 0.22f;
        var headBase = new PointF(end.X - dx * head, end.Y - dy * head);
        Color color = HintColor.WithAlpha(0.85f);

        canvas.StrokeColor = color;
        canvas.StrokeSize = cell * 0.16f;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.DrawLine(start, headBase);

        var path = new PathF();
        path.MoveTo(end);
        path.LineTo(headBase.X - dy * halfWidth, headBase.Y + dx * halfWidth);
        path.LineTo(headBase.X + dy * halfWidth, headBase.Y - dx * halfWidth);
        path.Close();
        canvas.FillColor = color;
        canvas.FillPath(path);
    }
}
