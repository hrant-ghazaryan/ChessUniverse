using System.Reflection;
using System.Text.Json;
using ChessUniverse.Library.Enums;

namespace ChessUniverse.Library.Study;

// Դասերի բովանդակությունը (դասի էջը քայլ առ քայլ)։
//
// Դասերը կոդ չեն, այլ տվյալ. Study/Data/*.json ֆայլերը ներդրված են գրադարանի մեջ (EmbeddedResource),
// ամեն բաժինը իր ֆայլով։ Դասի բանալին նույնն է, ինչ StudyCurriculum-ում (օր. "Knight")։ Նոր դաս
// ավելացնելու համար բավական է JSON-ում նոր գրառում. էջի կոդը չի փոխվում։ Բոլոր դասերը ստուգվում են
// թեստերով (դիրքերը, քայլերի օրինականությունը, երկու լեզվով տեքստերը)։
//
// Դասը քայլերի շարք է. ամեն քայլ ունի դիրք (FEN), տեքստ և տեսակ.
//   show — ցուցադրում. տեքստ և նշումներ (կետեր, ընդգծված վանդակներ, սլաքներ);
//   tap  — «նշիր վանդակները». խաղացողը պետք է հպի բոլոր ճիշտ վանդակներին (Goal);
//   move — «արա քայլը». ճիշտ է այն քայլը, որը համապատասխանում է նպատակին (MoveGoal);
//   quiz — հարց 2–3 պատասխանով. նշումները երևում են ճիշտ պատասխանից հետո (որ չհուշեն)։
public enum LessonStepKind
{
    Show,
    Tap,
    Move,
    Quiz,
}

// Ինչ քայլ է համարվում ճիշտ (move քայլում).
//   Exact   — հենց Solution-ի քայլերը (հակառակորդի պատասխանները խաղում են ինքնուրույն);
//   Squares — ցանկացած օրինական քայլ, որը ավարտվում է Goal-ի վանդակներից մեկում;
//   Check   — ցանկացած շախ;
//   Mate    — ցանկացած մատ;
//   Any     — ցանկացած օրինական քայլ (օր. «փրկիր արքային շախից». բոլոր օրինական քայլերը փրկում են)։
public enum LessonMoveGoal
{
    Exact,
    Squares,
    Check,
    Mate,
    Any,
}

// Տեքստ մի քանի լեզվով ("hy", "en")։ Եթե լեզուն չկա, անգլերենն է։
public sealed class LessonText(IReadOnlyDictionary<string, string> values)
{
    public const string FallbackLanguage = "en";

    public IReadOnlyDictionary<string, string> Values { get; } = values;

    public string For(string language) =>
        Values.TryGetValue(language, out string? text) ? text
        : Values.TryGetValue(FallbackLanguage, out string? fallback) ? fallback
        : Values.Values.FirstOrDefault() ?? string.Empty;
}

public sealed class LessonStep
{
    public required LessonStepKind Kind { get; init; }

    public required string Fen { get; init; }

    public required LessonText Text { get; init; }

    // Ճիշտ կատարելուց հետո (tap, move, quiz). եթե չկա, էջը ասում է պարզապես «Ճիշտ է»։
    public LessonText? Success { get; init; }

    public IReadOnlyList<PiecePosition> Dots { get; init; } = [];

    public IReadOnlyList<PiecePosition> Highlights { get; init; } = [];

    public IReadOnlyList<(PiecePosition From, PiecePosition To)> Arrows { get; init; } = [];

    // tap. վանդակները, որոնց պետք է հպել. move (Squares). որտեղ պետք է ավարտվի քայլը։
    public IReadOnlyList<PiecePosition> Goal { get; init; } = [];

    // move. Exact-ի դեպքում՝ խաղացողի և հակառակորդի քայլերը հերթով (խաղացողինն է առաջինը և վերջինը)։
    public IReadOnlyList<MoveInfo> Solution { get; init; } = [];

    public LessonMoveGoal MoveGoal { get; init; } = LessonMoveGoal.Exact;

    // move. եթե տրված է, քայլել կարելի է միայն այս խաղաքարով։
    public PiecePosition? Piece { get; init; }

    public IReadOnlyList<LessonText> Options { get; init; } = [];

    public int Answer { get; init; }

    // Ամեն անգամ նոր դիրք (տախտակը քայլերից փոխվում է, իսկ քայլը կարելի է սկսել նորից)։
    public FenPosition StartPosition() => FenNotation.ParsePosition(Fen);
}

public sealed class StudyLessonContent
{
    public required string Key { get; init; }

    // Դասի գլխավոր միտքը մեկ տողով (ավարտի էջում)։
    public required LessonText Summary { get; init; }

    public required IReadOnlyList<LessonStep> Steps { get; init; }
}

public static class StudyLessons
{
    private const string ResourcePrefix = "ChessUniverse.Library.Study.Data.";

    private static readonly Lazy<IReadOnlyDictionary<string, StudyLessonContent>> Loaded = new(Load);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static IReadOnlyCollection<StudyLessonContent> All => [.. Loaded.Value.Values];

    public static StudyLessonContent? Find(string key) => Loaded.Value.GetValueOrDefault(key);

    public static bool Has(string key) => Loaded.Value.ContainsKey(key);

    // Ծրագրի հերթականությամբ հաջորդ դասը, որը բովանդակություն ունի (null՝ եթե այդպիսին չկա)։
    public static StudyLesson? NextAfter(string key) =>
        StudyCurriculum.AllLessons
            .SkipWhile(lesson => lesson.Key != key)
            .Skip(1)
            .FirstOrDefault(lesson => Has(lesson.Key));

    private static IReadOnlyDictionary<string, StudyLessonContent> Load()
    {
        var lessons = new Dictionary<string, StudyLessonContent>();
        Assembly assembly = typeof(StudyLessons).Assembly;

        foreach (string name in assembly.GetManifestResourceNames().Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal)).Order())
        {
            using Stream stream = assembly.GetManifestResourceStream(name)!;
            List<LessonDto> dtos = JsonSerializer.Deserialize<List<LessonDto>>(stream, JsonOptions) ?? [];

            foreach (LessonDto dto in dtos)
                lessons[dto.Key] = Convert(dto);
        }

        return lessons;
    }

    // ---------------------------------------------------------------
    // JSON → մոդել
    // ---------------------------------------------------------------

    private static StudyLessonContent Convert(LessonDto dto) => new()
    {
        Key = dto.Key,
        Summary = new LessonText(dto.Summary),
        Steps = [.. dto.Steps.Select((step, index) => Convert(step, $"{dto.Key}[{index}]"))],
    };

    private static LessonStep Convert(StepDto dto, string where)
    {
        LessonStepKind kind = Enum.TryParse(dto.Kind, ignoreCase: true, out LessonStepKind parsed)
            ? parsed
            : throw new FormatException($"{where}: unknown step kind '{dto.Kind}'.");

        // «line». դիրքը տրված է ոչ թե FEN-ով, այլ սկզբնական դիրքից խաղացված քայլերով (սկզբնախաղեր)։
        string fen = dto.Line is null ? dto.Fen
            : dto.Fen.Length == 0 ? FenAfter(dto.Line, where)
            : throw new FormatException($"{where}: both 'fen' and 'line'.");
        FenPosition position = FenNotation.ParsePosition(fen);

        // «movesOf». կետերը՝ տվյալ խաղաքարի բոլոր քայլերը (հաշվվում են, որ ձեռքով չգրենք և չսխալվենք)։
        List<PiecePosition> dots = Squares(dto.Dots, where);
        if (dto.MovesOf is { } movesOf)
            dots.AddRange(LessonMoves.TargetsOf(position.Board, Square(movesOf, where), position.PreviousMove));

        // tap. եթե Goal չկա, բայց Piece կա՝ Goal-ը այդ խաղաքարի բոլոր քայլերն են։
        List<PiecePosition> goal = Squares(dto.Goal, where);
        if (kind == LessonStepKind.Tap && goal.Count == 0 && dto.Piece is { } tapPiece)
            goal.AddRange(LessonMoves.TargetsOf(position.Board, Square(tapPiece, where), position.PreviousMove));

        return new LessonStep
        {
            Kind = kind,
            Fen = fen,
            Text = new LessonText(dto.Text),
            Success = dto.Success is null ? null : new LessonText(dto.Success),
            Dots = dots,
            Highlights = Squares(dto.Highlight, where),
            Arrows = [.. (dto.Arrows ?? []).Select(arrow => Arrow(arrow, where))],
            Goal = goal,
            Solution = [.. (dto.Solution ?? []).Select(move => Uci(move, where))],
            MoveGoal = dto.Accept is null ? LessonMoveGoal.Exact
                : Enum.TryParse(dto.Accept, ignoreCase: true, out LessonMoveGoal accept) ? accept
                : throw new FormatException($"{where}: unknown accept '{dto.Accept}'."),
            Piece = kind == LessonStepKind.Move && dto.Piece is { } piece ? Square(piece, where) : null,
            Options = [.. (dto.Options ?? []).Select(option => new LessonText(option))],
            Answer = dto.Answer,
        };
    }

    private static PiecePosition Square(string text, string where) =>
        PiecePosition.TryParse(text, out PiecePosition? square) ? square! : throw new FormatException($"{where}: bad square '{text}'.");

    private static List<PiecePosition> Squares(List<string>? texts, string where) =>
        [.. (texts ?? []).Select(text => Square(text, where))];

    // "d4-e6"
    private static (PiecePosition, PiecePosition) Arrow(string text, string where)
    {
        string[] parts = text.Split('-');
        return parts.Length == 2
            ? (Square(parts[0], where), Square(parts[1], where))
            : throw new FormatException($"{where}: bad arrow '{text}'.");
    }

    private const string StartFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    // "e2e4 e7e5 g1f3" → FEN սկզբնական դիրքից այս քայլերից հետո։ Ամեն քայլ պետք է լինի օրինական և
    // հերթով (սպիտակ, սև, …), այլապես դասը չի բեռնվում։
    private static string FenAfter(string line, string where)
    {
        ChessBoard board = FenNotation.ParsePosition(StartFen).Board;
        PieceColor turn = PieceColor.White;
        MoveInfo? previous = null;
        int plies = 0;

        foreach (string text in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            MoveInfo move = Uci(text, where);
            if (board[move.Start!]?.Color != turn || !LessonMoves.TryPlay(board, move, previous, out ChessBoard after))
                throw new FormatException($"{where}: illegal move '{text}' in line.");

            board = after;
            previous = move;
            turn = ChessRules.Opposite(turn);
            plies++;
        }

        return FenNotation.ToFen(board, turn, previous, 0, 1 + plies / 2);
    }

    // "e2e4", "e7e8q"
    private static MoveInfo Uci(string text, string where)
    {
        if (text.Length is not (4 or 5))
            throw new FormatException($"{where}: bad move '{text}'.");

        var move = new MoveInfo(Square(text[..2], where), Square(text[2..4], where));
        if (text.Length == 5)
        {
            move.PromotionType = char.ToLowerInvariant(text[4]) switch
            {
                'q' => PieceType.Queen,
                'r' => PieceType.Rook,
                'b' => PieceType.Bishop,
                'n' => PieceType.Knight,
                _ => throw new FormatException($"{where}: bad promotion in '{text}'."),
            };
        }

        return move;
    }

    private sealed class LessonDto
    {
        public string Key { get; set; } = string.Empty;
        public Dictionary<string, string> Summary { get; set; } = [];
        public List<StepDto> Steps { get; set; } = [];
    }

    private sealed class StepDto
    {
        public string Kind { get; set; } = string.Empty;
        public string Fen { get; set; } = string.Empty;
        public string? Line { get; set; }
        public Dictionary<string, string> Text { get; set; } = [];
        public Dictionary<string, string>? Success { get; set; }
        public List<string>? Dots { get; set; }
        public string? MovesOf { get; set; }
        public List<string>? Highlight { get; set; }
        public List<string>? Arrows { get; set; }
        public List<string>? Goal { get; set; }
        public string? Piece { get; set; }
        public List<string>? Solution { get; set; }
        public string? Accept { get; set; }
        public List<Dictionary<string, string>>? Options { get; set; }
        public int Answer { get; set; }
    }
}
