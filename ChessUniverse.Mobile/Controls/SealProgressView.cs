using ChessUniverse.Library.Daily;
using ChessUniverse.Mobile.Daily;

namespace ChessUniverse.Mobile.Controls;

// Ամսվա կնիքի առաջընթացի գիծը. լցված մասը՝ լուծված օրերը, իսկ գծի վրա երեք կետ՝
// պղինձ (10), արծաթ (20) և ոսկի (ամսվա վերջ)։ Հասած կետը լցված է իր մետաղով, չհասածը՝ միայն եզրով։
// Մեկ GraphicsView է (ոչ թե մի քանի Border), որ կետերը ճիշտ նստեն գծի վրա ցանկացած լայնության դեպքում։
public sealed class SealProgressView : GraphicsView
{
    private readonly ProgressDrawable _drawable = new();

    public SealProgressView()
    {
        Drawable = _drawable;
        HeightRequest = 18;
        InputTransparent = true;
    }

    public void Show(MonthSeal seal, Color track, Color background)
    {
        _drawable.Seal = seal;
        _drawable.Track = track;
        _drawable.Background = background;
        Invalidate();
    }

    private sealed class ProgressDrawable : IDrawable
    {
        private const float BarHeight = 8;
        private const float Dot = 16;

        public MonthSeal Seal { get; set; } = new(2026, 1, 0);
        public Color Track { get; set; } = Colors.Gray;
        public Color Background { get; set; } = Colors.Black;

        public void Draw(ICanvas canvas, RectF rect)
        {
            float left = rect.X + Dot / 2, right = rect.Right - Dot / 2;
            float width = right - left, y = rect.Center.Y;
            float days = Seal.DaysInMonth;

            canvas.FillColor = Track;
            canvas.FillRoundedRectangle(left, y - BarHeight / 2, width, BarHeight, BarHeight / 2);

            float filled = width * Math.Min(1f, Seal.SolvedDays / days);
            if (filled > 0)
            {
                canvas.FillColor = DailyStyle.Flame;
                canvas.FillRoundedRectangle(left, y - BarHeight / 2, filled, BarHeight, BarHeight / 2);
            }

            DrawMark(canvas, left + width * MonthSeal.BronzeDays / days, y, SealTier.Bronze);
            DrawMark(canvas, left + width * MonthSeal.SilverDays / days, y, SealTier.Silver);
            DrawMark(canvas, right, y, SealTier.Gold);
        }

        private void DrawMark(ICanvas canvas, float x, float y, SealTier tier)
        {
            bool reached = Seal.Tier >= tier;
            Color metal = DailyStyle.SealColor(tier);

            // Ֆոնի գույնով օղակը «կտրում» է գիծը կետի շուրջը, որ կետը առանձին երևա։
            canvas.FillColor = Background;
            canvas.FillCircle(x, y, Dot / 2 + 2);

            canvas.FillColor = reached ? metal : Track;
            canvas.FillCircle(x, y, Dot / 2);

            canvas.StrokeColor = metal;
            canvas.StrokeSize = 2;
            canvas.DrawCircle(x, y, Dot / 2 - 1);
        }
    }
}
