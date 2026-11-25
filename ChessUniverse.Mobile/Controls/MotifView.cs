using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Settings;

namespace ChessUniverse.Mobile.Controls;

// Թեմայի փոքր դիագրամը («Տեսակներ» ցանկում). 4×4 տախտակի կտոր, մի քանի խաղաքար և ոսկե սլաքներ,
// որոնք ցույց են տալիս թեմայի գաղափարը (պատառաքաղ՝ ձին հարձակվում է երկու խաղաքարի վրա, կապ՝ …)։
// Իրական խնդրի դիրք չէ. սա «պատկերակ» է, որը բացատրում է թեման։
//
// Դիագրամը գրված է կարճ տողով. «խաղաքարեր|սլաքներ».
//   խաղաքար — տառ և սյուն/տող (0…3, տողը վերևից). «N12» = սպիտակ ձի, «k00» = սև արքա;
//             «~»-ով սկսվողը կիսաթափանցիկ է («~Q20»՝ ապագա թագուհին փոխակերպումից հետո);
//   սլաք    — չորս թիվ՝ որտեղից (սյուն, տող) և ուր. «1200» = (1,2) → (0,0)։
public static class MotifView
{
    private static readonly Color Arrow = Color.FromArgb("#FAC775");

    private static readonly Dictionary<string, string> Motifs = new()
    {
        // Մատի ձևեր
        ["A2"] = "k10 K12 Q33|3311",                   // թագուհով մատ
        ["A3"] = "k00 K02 R33|3330",                   // նավակով մատ
        ["A4"] = "k20 p11 p21 p31 R03|0300",           // վերջին շարքի մատ
        ["A5"] = "k00 r10 p01 p11 N33|3312",           // թեթև խաղաքարով (խեղդված)
        ["A6"] = "k00 K20 Q33|3311",                   // արքա և թագուհի
        ["C2"] = "k10 p01 p11 p21 Q33 R23|3311 2320",  // թագուհու զոհ
        ["C3"] = "k20 p11 p21 p31 r00 R03 R13|0300 1310",
        ["C4"] = "k30 r20 p21 p31 N03|0322",           // խեղդված մատ
        ["C5"] = "k30 p20 N02 R03|0333",               // Անաստասիայի մատ
        ["C6"] = "k30 N12 R01|0131",                   // արաբական մատ
        ["F3"] = "k20 r30 n31 B32 B13|1302",           // Բոդենի մատ
        ["F4"] = "k20 b10 p30 N33 R01|0121",           // «կեռ» մատ
        ["F5"] = "k00 p10 B12 B33|3322",               // երկու փղով մատ
        ["F6"] = "k20 p10 p30 R23 B02|2321 0221",      // կրկնակի շախով մատ
        ["F7"] = "k20 p11 p21 p31 Q23 R03|2321 0300",  // զոհ և մատ

        // Տակտիկա
        ["B2"] = "Q03 r30|0330",                       // անպաշտպան խաղաքար
        ["B3"] = "N12 k00 r31|1200 1231",              // պատառաքաղ
        ["B4"] = "B03 n12 k30|0330",                   // կապ
        ["B5"] = "R00 k20 q30|0030",                   // շամփուր
        ["B6"] = "B03 N12 q30|1231 0330",              // բացված հարձակում
        ["B7"] = "R23 B02 k20|2321 0211",              // կրկնակի շախ
        ["D2"] = "R10 q11 k31 r30|1011",               // շեղում
        ["D3"] = "k20 p30 Q13 N03|1321 0322",          // հրապուրում
        ["D4"] = "r00 q30 N22|2210",                   // միջամտություն
        ["D5"] = "R03 B02 k00|0213 0301",              // գծի ազատում
        ["D6"] = "R03 r01 q00|0302",                   // ռենտգեն
        ["D7"] = "Q33 R03 r11|3322 0301",              // ծանրաբեռնում
        ["G2"] = "k00 p01 R33 K22|3323",               // լուռ քայլ
        ["G3"] = "k00 q30 N13 R33|1321 3331",          // միջանկյալ քայլ
        ["G4"] = "K03 r00 R12|1202",                   // պաշտպանական քայլ
        ["G5"] = "n00 P12 P21 B33|3322",               // թակարդված խաղաքար
        ["G6"] = "k30 p21 Q03 B32|0321",               // հարձակում f7-ի վրա
        ["G7"] = "k20 R03 N22 Q33|0301 2210 3322",     // երկար կոմբինացիա
        ["H2"] = "k30 R03 N12 Q33 B02|0301 1220 3322 0211",
        ["H4"] = "k30 q00 Q33|3311",                   // ջախջախիչ քայլ
        ["H5"] = "k30 p21 Q03 R13|0321 1311",          // զոհաբերություն

        // Վերջնախաղ
        ["E2"] = "K12 P11 k31|1110",                   // զինվորային
        ["E3"] = "P21 ~Q20|2120",                      // փոխակերպում
        ["E4"] = "R00 K22 k20 P21|0010",               // նավակային
        ["E5"] = "Q33 K02 k10|3311",                   // թագուհու
        ["E6"] = "K12 P11 k10|",                       // ցուգցվանգ
        ["E7"] = "k01 P21 ~N20|2120",                  // թույլ փոխակերպում
        ["H6"] = "K12 R03 p30 k10|0300",               // խառը վերջնախաղ
    };

    public static bool Has(string key) => Motifs.ContainsKey(key);

    public static View Create(string key, BoardTheme theme, double size) => new GraphicsView
    {
        Drawable = new MotifDrawable(Motifs.GetValueOrDefault(key, "|"), theme),
        WidthRequest = size,
        HeightRequest = size,
        InputTransparent = true,
    };

    private sealed class MotifDrawable(string motif, BoardTheme theme) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            float cell = rect.Width / 4;
            string[] parts = motif.Split('|');

            // Կլորացված անկյուններ. ամբողջ տախտակը կտրում ենք կլորացված ուղղանկյունով։
            var clip = new PathF();
            clip.AppendRoundedRectangle(rect, cell * 0.22f);
            canvas.ClipPath(clip);

            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    canvas.FillColor = (row + col) % 2 == 0 ? theme.Light : theme.Dark;
                    canvas.FillRectangle(rect.X + col * cell, rect.Y + row * cell, cell, cell);
                }
            }

            foreach (string token in parts[0].Split(' ', StringSplitOptions.RemoveEmptyEntries))
                DrawToken(canvas, token, rect, cell);

            if (parts.Length > 1)
                foreach (string token in parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries))
                    DrawArrow(canvas, token, rect, cell);
        }

        private static void DrawToken(ICanvas canvas, string token, RectF rect, float cell)
        {
            bool ghost = token[0] == '~';
            if (ghost)
                token = token[1..];

            char letter = token[0];
            int col = token[1] - '0', row = token[2] - '0';
            PieceColor color = char.IsUpper(letter) ? PieceColor.White : PieceColor.Black;
            PieceType type = char.ToLowerInvariant(letter) switch
            {
                'k' => PieceType.King,
                'q' => PieceType.Queen,
                'r' => PieceType.Rook,
                'b' => PieceType.Bishop,
                'n' => PieceType.Knight,
                _ => PieceType.Pawn,
            };

            // Փոքր դիագրամում խաղաքարը նկարում ենք վանդակից մի քիչ մեծ (×1.3), որ սլաքների կողքին երևա։
            float grow = cell * 0.15f;
            canvas.SaveState();
            if (ghost)
                canvas.Alpha = 0.45f;
            MiniBoardView.DrawPiece(canvas, type, color,
                new RectF(rect.X + col * cell - grow, rect.Y + row * cell - grow, cell + 2 * grow, cell + 2 * grow));
            canvas.RestoreState();
        }

        // Սլաք վանդակի կենտրոնից կենտրոն. ծայրերը մի քիչ կարճացված են, որ խաղաքարերը չծածկեն։
        private static void DrawArrow(ICanvas canvas, string token, RectF rect, float cell)
        {
            float x1 = rect.X + (token[0] - '0' + 0.5f) * cell, y1 = rect.Y + (token[1] - '0' + 0.5f) * cell;
            float x2 = rect.X + (token[2] - '0' + 0.5f) * cell, y2 = rect.Y + (token[3] - '0' + 0.5f) * cell;
            float dx = x2 - x1, dy = y2 - y1, length = MathF.Sqrt(dx * dx + dy * dy);
            if (length < 1)
                return;

            float ux = dx / length, uy = dy / length;
            float start = cell * 0.42f, end = cell * 0.36f, head = cell * 0.3f, width = Math.Max(1.2f, cell * 0.085f);

            float sx = x1 + ux * start, sy = y1 + uy * start;
            float tipX = x2 - ux * end, tipY = y2 - uy * end;
            float baseX = tipX - ux * head, baseY = tipY - uy * head;

            canvas.StrokeColor = Arrow;
            canvas.StrokeSize = width;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.DrawLine(sx, sy, baseX, baseY);

            var arrowHead = new PathF();
            arrowHead.MoveTo(tipX, tipY);
            arrowHead.LineTo(baseX - uy * head * 0.55f, baseY + ux * head * 0.55f);
            arrowHead.LineTo(baseX + uy * head * 0.55f, baseY - ux * head * 0.55f);
            arrowHead.Close();
            canvas.FillColor = Arrow;
            canvas.FillPath(arrowHead);
        }
    }
}
