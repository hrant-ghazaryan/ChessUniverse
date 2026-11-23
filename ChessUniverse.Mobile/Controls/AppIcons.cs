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

    // «Նորից». գրեթե լրիվ շրջան (աղեղ) և սլաքի գլուխ վերևի ծայրին
    private const string RestartData = "M19.5,9 A8,8 0 1 0 20,13 M20,4 L19.5,9 L14.5,8.5";

    private static readonly string GearData = BuildGear();

    public static Path Map(Color color, double size) => Outline(MapData, color, size);

    public static Path Close(Color color, double size) => Outline(CloseData, color, size);

    public static Path Clock(Color color, double size) => Outline(ClockData, color, size);

    public static Path Telescope(Color color, double size) => Outline(TelescopeData, color, size);

    public static Path Back(Color color, double size) => Outline(BackData, color, size);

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
