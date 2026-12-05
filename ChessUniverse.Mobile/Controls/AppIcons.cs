using System.Globalization;
using System.Text;
using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace ChessUniverse.Mobile.Controls;

// Ծրագրի պատկերակները՝ վեկտորային Path-երով (24×24 կոորդինատային համակարգում)։
// Տառատեսակի պատկերակներ (էմոջի կամ ⚙) չենք օգտագործում, որովհետև տարբեր սարքերում
// դրանք տարբեր տեսք ունեն կամ ընդհանրապես չկան։
public static class AppIcons
{
    // Ծալված քարտեզ
    private const string MapData =
        "M3,6 L9,3 L15,6 L21,3 L21,18 L15,21 L9,18 L3,21 Z M9,3 L9,18 M15,6 L15,21";

    // Կողպեք
    private const string LockData =
        "M6,11 L18,11 L18,21 L6,21 Z M8.5,11 L8.5,8 A3.5,3.5 0 0 1 15.5,8 L15.5,11";

    // Նշան ✓
    private const string CheckData = "M5,12.5 L10,17.5 L19,7";

    // Ժամացույց. շրջան (երկու կիսաշրջան) և երկու սլաք
    private const string ClockData = "M21,12 A9,9 0 1 0 3,12 A9,9 0 1 0 21,12 Z M12,7 L12,12 L15.5,14";

    // Աստղադիտակ (օգնություն). թեք խողովակ, առջևի ոսպնյակ, ակնադիտակ, եռոտանի և փոքր աստղ։
    private const string TelescopeData =
        "M4.5,14.5 L15.5,8 L17.5,11.5 L6.5,18 Z " +
        "M15.5,8 L18.5,6.2 L21,10.5 L17.5,11.5 " +
        "M2.5,15.7 L4.5,14.5 L6.5,18 L4.5,19.2 Z " +
        "M11,14.5 L8,21.5 M11,14.5 L14,21.5 " +
        "M8,3 L8,7 M6,5 L10,5";

    // Խաչ ✕ (փակել)
    private const string CloseData = "M6,6 L18,18 M18,6 L6,18";

    // Հետ սլաք ←
    private const string BackData = "M19,12 L5,12 M11,6 L5,12 L11,18";

    // Սայլակ (Խանութ). բռնակ, զամբյուղ և երկու անիվ (շրջանները՝ երկու կիսաշրջանով)
    private const string CartData =
        "M3,4 L5.2,4 L7.5,14.5 L17.5,14.5 L20,8 L6.3,8 " +
        "M10.9,19 A1.4,1.4 0 1 0 8.1,19 A1.4,1.4 0 1 0 10.9,19 Z " +
        "M17.9,19 A1.4,1.4 0 1 0 15.1,19 A1.4,1.4 0 1 0 17.9,19 Z";

    // Ավարտական գլխարկ (Ուսուցում). վերևի շեղանկյուն, տակը գլխարկի մարմինը և ժապավենը
    private const string StudyData =
        "M2.5,9 L12,4.5 L21.5,9 L12,13.5 Z " +
        "M6.5,11 L6.5,16 C6.5,17.6 9,19 12,19 C15,19 17.5,17.6 17.5,16 L17.5,11 " +
        "M21.5,9 L21.5,14";

    // Անկյուններ ‹ › (ամիսների միջև անցնելու համար)
    private const string ChevronLeftData = "M15,5 L8,12 L15,19";
    private const string ChevronRightData = "M9,5 L16,12 L9,19";
    private const string ChevronDownData = "M5,9 L12,16 L19,9";
    private const string ChevronUpData = "M5,15 L12,8 L19,15";

    // «Նորից». գրեթե լրիվ շրջան (աղեղ) և սլաքի գլուխ վերևի ծայրին
    private const string RestartData = "M19.5,9 A8,8 0 1 0 20,13 M20,4 L19.5,9 L14.5,8.5";

    // «Ժամի դեմ» աշխարհների պատկերակները
    private const string BoltData = "M13,2 L4,14 L11,14 L10,22 L20,9.5 L13,9.5 Z";
    private const string StairsData = "M3,20 L8,20 L8,15 L13,15 L13,10 L18,10 L18,5 L21,5";
    private const string StopwatchData =
        "M20,13.5 A8,8 0 1 0 4,13.5 A8,8 0 1 0 20,13.5 Z M12,13.5 L12,9.5 M10,2.5 L14,2.5 M12,2.5 L12,5.5 M18.2,6 L19.6,7.4";
    private const string HourglassData =
        "M6,2.5 L18,2.5 M6,21.5 L18,21.5 M7.5,2.5 C7.5,8 12,9.5 12,12 C12,14.5 7.5,16 7.5,21.5 " +
        "M16.5,2.5 C16.5,8 12,9.5 12,12 C12,14.5 16.5,16 16.5,21.5";
    private const string SkullData =
        "M12,3 C7.2,3 4,6.4 4,10.5 C4,13 5.2,14.8 7,16 L7,19 C7,20.2 7.8,21 9,21 L15,21 C16.2,21 17,20.2 17,19 " +
        "L17,16 C18.8,14.8 20,13 20,10.5 C20,6.4 16.8,3 12,3 Z " +
        "M10.5,11 A1.6,1.6 0 1 0 7.3,11 A1.6,1.6 0 1 0 10.5,11 Z " +
        "M16.7,11 A1.6,1.6 0 1 0 13.5,11 A1.6,1.6 0 1 0 16.7,11 Z M10.5,21 L10.5,18.5 M13.5,21 L13.5,18.5";

    // Էջանիշ (խնդիրը պահել)
    private const string BookmarkData =
        "M7,3.5 L17,3.5 C17.6,3.5 18,3.9 18,4.5 L18,20.5 L12,16.5 L6,20.5 L6,4.5 C6,3.9 6.4,3.5 7,3.5 Z";

    // «Դիտել լուծումը»-ի կառավարումը. խաղալ (լցված եռանկյուն), դադար, նախորդ և հաջորդ քայլ
    private const string PlayData = "M8,5 L19,12 L8,19 Z";
    private const string PauseData = "M8.5,5.5 L8.5,18.5 M15.5,5.5 L15.5,18.5";
    private const string StepBackData = "M18,6 L10,12 L18,18 Z M6.5,6 L6.5,18";
    private const string StepForwardData = "M6,6 L14,12 L6,18 Z M17.5,6 L17.5,18";

    // Փոքր «աստիճան» (խնդիրները բարդանում են)
    private const string StepData = "M1,12 L5,12 L5,8.5 L9,8.5 L9,5 L13,5 L13,1.5 L15,1.5";

    // Կրակ (օրվա շարք). լցված բոց և ներսում փոքր լեզվակ
    private const string FlameData =
        "M12,2 C12.8,5.6 16.4,7.8 18,11.6 C19.8,16 17,21.5 12,21.5 C7,21.5 4.4,17.6 5.4,13.4 " +
        "C6,10.8 8,9.6 8.6,7 C10.2,8.6 10.9,10.4 10.6,12.6 C12.4,10.8 13,6.6 12,2 Z";
    private const string FlameCoreData =
        "M12,13 C13.6,14.6 14.6,16 14.2,17.8 C13.9,19.2 12.9,20 12,20 C10.6,20 9.6,18.8 9.9,17.3 C10.1,16.1 11.2,15.1 12,13 Z";

    // Ձյան փաթիլ (սառեցում). երեք գիծ և ծայրերին փոքր ճյուղեր
    private const string SnowflakeData =
        "M12,2.5 L12,21.5 M3.8,7.2 L20.2,16.8 M3.8,16.8 L20.2,7.2 " +
        "M9.6,4.2 L12,6.4 L14.4,4.2 M9.6,19.8 L12,17.6 L14.4,19.8 " +
        "M4.3,10.4 L7.4,9.4 L6.7,6.2 M19.7,13.6 L16.6,14.6 L17.3,17.8 " +
        "M4.3,13.6 L7.4,14.6 L6.7,17.8 M19.7,10.4 L16.6,9.4 L17.3,6.2";

    private static readonly string GearData = BuildGear();

    // Կրակ. լցված բոց (color) և բաց միջուկ (core)։ Երկու մասը նկարվում են նույն GraphicsView-ում,
    // որ Android-ում իրարից չշեղվեն (ինչպես սրտի դեպքում)։ core = null → առանց միջուկի (մարած կրակ)։
    public static View Flame(Color color, Color? core, double size) => new GraphicsView
    {
        Drawable = new FlameDrawable(color, core),
        WidthRequest = size,
        HeightRequest = size,
        BackgroundColor = Colors.Transparent,
        InputTransparent = true,
    };

    private sealed class FlameDrawable(Color color, Color? core) : IDrawable
    {
        private static readonly PathF Outer = PathBuilder.Build(FlameData);
        private static readonly PathF Inner = PathBuilder.Build(FlameCoreData);

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            canvas.SaveState();
            canvas.Scale(dirtyRect.Width / 24f, dirtyRect.Height / 24f);
            canvas.FillColor = color;
            canvas.FillPath(Outer);

            if (core is not null)
            {
                canvas.FillColor = core;
                canvas.FillPath(Inner);
            }

            canvas.RestoreState();
        }
    }

    public static Path Snowflake(Color color, double size) => Outline(SnowflakeData, color, size);

    public static Path Map(Color color, double size) => Outline(MapData, color, size);

    public static Path Close(Color color, double size) => Outline(CloseData, color, size);

    public static Path Clock(Color color, double size) => Outline(ClockData, color, size);

    public static Path Telescope(Color color, double size) => Outline(TelescopeData, color, size);

    public static Path Back(Color color, double size) => Outline(BackData, color, size);

    public static Path Cart(Color color, double size) => Outline(CartData, color, size);

    public static Path Study(Color color, double size) => Outline(StudyData, color, size);

    public static Path ChevronLeft(Color color, double size) => Outline(ChevronLeftData, color, size);

    public static Path ChevronRight(Color color, double size) => Outline(ChevronRightData, color, size);

    public static Path ChevronDown(Color color, double size) => Outline(ChevronDownData, color, size);

    public static Path ChevronUp(Color color, double size) => Outline(ChevronUpData, color, size);

    public static Path Bolt(Color color, double size) => Outline(BoltData, color, size);

    public static Path Stairs(Color color, double size) => Outline(StairsData, color, size);

    public static Path Stopwatch(Color color, double size) => Outline(StopwatchData, color, size);

    public static Path Hourglass(Color color, double size) => Outline(HourglassData, color, size);

    public static Path Skull(Color color, double size) => Outline(SkullData, color, size);

    public static Path Step(Color color, double size) => Outline(StepData, color, size);

    public static Path Play(Color color, double size) => Filled(PlayData, color, size);

    public static Path Pause(Color color, double size)
    {
        Path path = Outline(PauseData, color, size);
        path.StrokeThickness = 2.6;
        return path;
    }

    public static Path StepBack(Color color, double size) => Filled(StepBackData, color, size);

    public static Path StepForward(Color color, double size) => Filled(StepForwardData, color, size);

    // Լցված ուրվագիծ (եռանկյունները). նույն գիծը, որ ուղիղ հատվածներն էլ (|) երևան։
    private static Path Filled(string data, Color color, double size)
    {
        Path path = Outline(data, color, size);
        path.Fill = color;
        return path;
    }

    // Փոքր լցված ժապավեն վանդակի անկյունում (այս աշխարհում պահված խնդիր կա)
    private const string RibbonData = "M0,0 L11,0 L11,14 L5.5,10.4 L0,14 Z";

    public static Path Ribbon(Color color, double width) => new()
    {
        Data = Parse(RibbonData),
        Fill = color,
        Aspect = Stretch.Uniform,
        WidthRequest = width,
        HeightRequest = width * 14 / 11,
        InputTransparent = true,
    };

    // filled = true → լցված էջանիշ (խնդիրը պահված է)
    public static Path Bookmark(Color color, double size, bool filled)
    {
        Path path = Outline(BookmarkData, color, size);
        if (filled)
            path.Fill = color;
        return path;
    }

    // Մարդու սիրտ (կյանքեր)։ Մի քանի մաս՝ իրենց գույներով, նույն 24×24 համակարգում։
    // GraphicsView-ով ենք նկարում, ոչ թե մի քանի Path-ով. Android-ում ամեն Path դասավորվում է
    // ԻՐ եզրերով, և մասերը շեղվում էին իրարից։ Canvas-ի վրա բոլորը նկարվում են նույն կոորդինատներով։
    public static View AnatomicalHeart(double size) => new GraphicsView
    {
        Drawable = HeartDrawable.Instance,
        WidthRequest = size,
        HeightRequest = size,
        BackgroundColor = Colors.Transparent,
        InputTransparent = true,
    };

    private sealed class HeartDrawable : IDrawable
    {
        public static HeartDrawable Instance { get; } = new();

        private static readonly (PathF Path, Color? Fill, Color? Stroke, float Thickness)[] Parts =
        [
            (PathBuilder.Build("M10.5,6.2 L10.5,3.2 M14.6,7 L14.6,2.6 C14.6,2 15,1.6 15.6,1.6 L16.8,1.6 C17.4,1.6 17.8,2 17.8,2.6 L17.8,7.6"),
                null, Color.FromArgb("#B8433F"), 1.8f),
            (PathBuilder.Build("M7.6,7.4 L7.6,4.6"), null, Color.FromArgb("#9E3A36"), 1.8f),
            (PathBuilder.Build("M8.6,7 C5.2,7 3,9.7 3,13.1 C3,17.7 7.3,21.3 11.4,22.3 C12.4,22.6 13.4,22.5 14.4,22.1 " +
                "C18.3,20.3 21,16.8 21,12.7 C21,9.4 19,6.6 15.7,6.6 C14.1,6.6 12.9,7.2 12,8.2 C11.2,7.4 10,7 8.6,7 Z"),
                Color.FromArgb("#D9534F"), null, 0),
            (PathBuilder.Build("M12.6,10.8 C13.8,13.1 13.8,16.4 12,19.4 M9,11.5 C8.2,12.8 8,14.3 8.4,15.7"),
                null, Color.FromArgb("#A8403C"), 1.1f),
            (PathBuilder.Build("M5.6,10.4 C6,9.5 6.7,8.9 7.6,8.6"), null, Color.FromArgb("#F2A5A2"), 1f),
        ];

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            canvas.SaveState();
            canvas.Scale(dirtyRect.Width / 24f, dirtyRect.Height / 24f);
            canvas.StrokeLineCap = LineCap.Round;

            foreach (var (path, fill, stroke, thickness) in Parts)
            {
                if (fill is not null)
                {
                    canvas.FillColor = fill;
                    canvas.FillPath(path);
                }

                if (stroke is not null)
                {
                    canvas.StrokeColor = stroke;
                    canvas.StrokeSize = thickness;
                    canvas.DrawPath(path);
                }
            }

            canvas.RestoreState();
        }
    }

    public static Path Restart(Color color, double size) => Outline(RestartData, color, size);

    public static Path Lock(Color color, double size) => Outline(LockData, color, size);

    public static Path Check(Color color, double size) => Outline(CheckData, color, size);

    // Ատամնանիվը լցված է, իսկ մեջտեղի շրջանը «անցք» է (EvenOdd լցման կանոն)։
    public static Path Gear(Color color, double size) => new()
    {
        Data = Parse(GearData),
        Fill = color,
        Aspect = Stretch.Uniform,
        WidthRequest = size,
        HeightRequest = size,
        InputTransparent = true,
    };

    // Նույն ուրվագծային պատկերակները կտավի համար (երբ շատ փոքր պատկերակներ են նկարվում մեկ կտավի վրա,
    // օր. ամսվա տախտակում)։ Չափն ու գծի հաստությունը նույնն են, ինչ Outline-ով Path-ում (Stretch.Uniform)։
    private static readonly PathF CheckShape = PathBuilder.Build(CheckData);
    private static readonly PathF CloseShape = PathBuilder.Build(CloseData);
    private static readonly PathF SnowflakeShape = PathBuilder.Build(SnowflakeData);

    public static void DrawCheck(ICanvas canvas, Color color, PointF center, float size) =>
        DrawOutline(canvas, CheckShape, color, center, size);

    public static void DrawClose(ICanvas canvas, Color color, PointF center, float size) =>
        DrawOutline(canvas, CloseShape, color, center, size);

    public static void DrawSnowflake(ICanvas canvas, Color color, PointF center, float size) =>
        DrawOutline(canvas, SnowflakeShape, color, center, size);

    // Լցված ժապավեն (11 × 14 համամասնությամբ), վերևի ձախ անկյունը՝ topLeft, լայնությունը՝ width։
    private static readonly PathF RibbonShape = PathBuilder.Build(RibbonData);

    public static void DrawRibbon(ICanvas canvas, Color color, PointF topLeft, float width)
    {
        float scale = width / 11;

        canvas.SaveState();
        canvas.Translate(topLeft.X, topLeft.Y);
        canvas.Scale(scale, scale);
        canvas.FillColor = color;
        canvas.FillPath(RibbonShape);
        canvas.RestoreState();
    }

    private static void DrawOutline(ICanvas canvas, PathF shape, Color color, PointF center, float size)
    {
        RectF bounds = shape.GetBoundsByFlattening();
        float scale = size / Math.Max(bounds.Width, bounds.Height);

        canvas.SaveState();
        canvas.Translate(center.X - (bounds.X + bounds.Width / 2) * scale, center.Y - (bounds.Y + bounds.Height / 2) * scale);
        canvas.Scale(scale, scale);
        canvas.StrokeColor = color;
        canvas.StrokeSize = 1.8f / scale;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.DrawPath(shape);
        canvas.RestoreState();
    }

    private static Path Outline(string data, Color color, double size) => new()
    {
        Data = Parse(data),
        Stroke = color,
        StrokeThickness = 1.8,
        StrokeLineJoin = PenLineJoin.Round,
        StrokeLineCap = PenLineCap.Round,
        Aspect = Stretch.Uniform,
        WidthRequest = size,
        HeightRequest = size,
        InputTransparent = true,
    };

    private static Geometry Parse(string data) =>
        (Geometry)new PathGeometryConverter().ConvertFromInvariantString(data)!;

    // Ատամնանիվի ուրվագիծը հաշվում ենք կոդով. 8 ատամ, ամեն մեկը 4 կետ (ներքին-արտաքին-արտաքին-ներքին)։
    // "F0" = EvenOdd. ներսի շրջանը դառնում է անցք։
    // Թվերը գրում ենք InvariantCulture-ով. հայերեն (և այլ) մշակույթներում տասնորդական բաժանիչը
    // ստորակետ է, իսկ Path-ի լեզուն պահանջում է կետ։
    private static string BuildGear()
    {
        const double center = 12, outer = 10.5, inner = 8, hole = 3.4;
        var data = new StringBuilder("F0 ");

        for (int tooth = 0; tooth < 8; tooth++)
        {
            double angle = tooth * 45;
            AppendPoint(data, tooth == 0 ? 'M' : 'L', center, inner, angle - 17);
            AppendPoint(data, 'L', center, outer, angle - 9);
            AppendPoint(data, 'L', center, outer, angle + 9);
            AppendPoint(data, 'L', center, inner, angle + 17);
        }

        data.Append("Z ");
        data.Append(Invariant($"M{center + hole},{center} A{hole},{hole} 0 1 0 {center - hole},{center} "));
        data.Append(Invariant($"A{hole},{hole} 0 1 0 {center + hole},{center} Z"));

        return data.ToString();
    }

    private static void AppendPoint(StringBuilder data, char command, double center, double radius, double degrees)
    {
        double radians = degrees * Math.PI / 180;
        double x = center + radius * Math.Cos(radians);
        double y = center + radius * Math.Sin(radians);
        data.Append(Invariant($"{command}{x:0.##},{y:0.##} "));
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
