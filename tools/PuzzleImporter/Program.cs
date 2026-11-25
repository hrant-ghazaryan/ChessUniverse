using System.Text;
using System.Text.Json;
using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Lichess;
using ChessUniverse.Library.Progress;
using ZstdSharp;

// Օգտագործում.
//   dotnet run --project tools/PuzzleImporter -- <lichess_db_puzzle.csv.zst> <ելքային json>
//
// Քայլերը.
//   1. Կարդում ենք CSV-ն հոսքով (5+ միլիոն տող, ամբողջը հիշողության մեջ չենք պահում);
//   2. ամեն տող ստուգում ենք ամեն աշխարհի պայմանների դեմ (վարկանիշ, թեմաներ, որակ) և ամեն
//      աշխարհի համար պահում ենք ամենահայտնի CandidatesPerWorld թեկնածուները;
//   3. աշխարհները հերթով (A2, A3, …) վերցնում են իրենց 48 խնդիրը՝ առանց կրկնությունների,
//      ամեն մեկը ստուգելով մեր շախմատային կանոններով (IsPlayable);
//   4. ամեն աշխարհի 48 խնդիրը դասավորում ենք ըստ վարկանիշի և գրում JSON։

const int PuzzlesPerWorld = 48;
const int CandidatesPerWorld = 400;
const int MinPopularity = 80;
const int MinPlays = 200;
const int MaxRatingDeviation = 90;

// Լրացում հազվադեպ թեմաների համար (օր. Բոդենի մատ). եթե խիստ պայմաններով 48 չի հավաքվում,
// վերցնում ենք նույն թեմայի խնդիրներ ավելի լայն վարկանիշից (±RelaxedRatingRange)՝ ամենամոտերը առաջինը։
const int RelaxedRatingRange = 800;
const int RelaxedMinPopularity = 50;
const int RelaxedMinPlays = 100;

if (args.Length != 2)
{
    Console.Error.WriteLine("usage: PuzzleImporter <lichess_db_puzzle.csv.zst> <output.json>");
    return 1;
}

var candidates = UniversePlan.Worlds.ToDictionary(plan => plan.World, _ => new PriorityQueue<Row, (int, int)>());
var relaxed = UniversePlan.Worlds.ToDictionary(plan => plan.World, _ => new PriorityQueue<Row, int>());
long total = 0, quality = 0;

using (var file = File.OpenRead(args[0]))
using (var zstd = new DecompressionStream(file))
using (var reader = new StreamReader(zstd, Encoding.UTF8))
{
    reader.ReadLine();   // վերնագիր

    while (reader.ReadLine() is { } line)
    {
        total++;
        if (total % 500_000 == 0)
            Console.WriteLine($"  {total:N0} rows…");

        Row? row = Row.Parse(line);
        if (row is null || row.Popularity < RelaxedMinPopularity || row.Plays < RelaxedMinPlays || row.RatingDeviation > MaxRatingDeviation)
            continue;

        bool strictQuality = row.Popularity >= MinPopularity && row.Plays >= MinPlays;
        if (strictQuality)
            quality++;

        foreach (WorldPlan plan in UniversePlan.Worlds)
        {
            if (!Matches(plan, row, tolerance: RelaxedRatingRange))
                continue;

            if (strictQuality && Matches(plan, row, tolerance: 0))
            {
                // Min-heap ըստ (հայտնիություն, խաղեր). պահում ենք լավագույն CandidatesPerWorld-ը։
                var queue = candidates[plan.World];
                queue.Enqueue(row, (row.Popularity, row.Plays));
                if (queue.Count > CandidatesPerWorld)
                    queue.Dequeue();
            }
            else
            {
                // Լրացման թեկնածուներ. min-heap ըստ (−հեռավորություն), պահում ենք ամենամոտերը։
                int middle = (plan.RatingFrom + plan.RatingTo) / 2;
                var queue = relaxed[plan.World];
                queue.Enqueue(row, -Math.Abs(row.Rating - middle));
                if (queue.Count > CandidatesPerWorld)
                    queue.Dequeue();
            }
        }
    }
}

Console.WriteLine($"Read {total:N0} puzzles, {quality:N0} passed the quality filter.");

var used = new HashSet<string>();
var output = new List<UniversePuzzles.Entry>();
int shortWorlds = 0;

foreach (WorldPlan plan in UniversePlan.Worlds)
{
    var queue = candidates[plan.World];
    List<Row> best = [];
    while (queue.Count > 0)
        best.Add(queue.Dequeue());
    best.Reverse();   // ամենահայտնին առաջինը

    // Խիստ թեկնածուներից հետո՝ լրացումը (վարկանիշով ամենամոտը առաջինը)։
    var extraQueue = relaxed[plan.World];
    List<Row> extra = [];
    while (extraQueue.Count > 0)
        extra.Add(extraQueue.Dequeue());
    extra.Reverse();
    int strictCount = best.Count;
    best.AddRange(extra);

    List<(Row Row, ChessPuzzle Puzzle)> chosen = [];
    foreach (Row row in best)
    {
        if (chosen.Count == PuzzlesPerWorld)
            break;
        if (used.Contains(row.Id))
            continue;

        ChessPuzzle? puzzle = Convert(plan, row, 1);
        if (puzzle is null || !PieceRuleOk(plan, puzzle) || !LichessPuzzleConverter.IsPlayable(puzzle))
            continue;

        chosen.Add((row, puzzle));
        used.Add(row.Id);
    }

    if (chosen.Count < PuzzlesPerWorld)
        shortWorlds++;

    int number = 1;
    foreach (var (row, _) in chosen.OrderBy(item => item.Row.Rating))
        output.Add(new UniversePuzzles.Entry(plan.World, number++, row.Id, row.Rating, row.Fen, row.Moves));

    int fromExtra = chosen.Count(item => item.Row.Rating < plan.RatingFrom || item.Row.Rating > plan.RatingTo || item.Row.Popularity < MinPopularity || item.Row.Plays < MinPlays);
    Console.WriteLine($"{plan.Square} {plan.Chapter} {string.Join('+', plan.LichessThemes),-28} {plan.RatingFrom}-{plan.RatingTo}: {chosen.Count}/{PuzzlesPerWorld} (strict {strictCount}, filled {fromExtra})");
}

Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[1]))!);
await File.WriteAllTextAsync(args[1], JsonSerializer.Serialize(output));
Console.WriteLine($"Wrote {output.Count} puzzles to {args[1]}; worlds with fewer than {PuzzlesPerWorld}: {shortWorlds}.");
return 0;

// Արդյոք Lichess-ի խնդիրը համապատասխանում է աշխարհին.
//   - վարկանիշը աշխարհի միջակայքում է;
//   - մատային աշխարհում՝ ճիշտ «mateInN» թեմա, «լավագույն քայլ» աշխարհում՝ ոչ կարճ մատ;
//   - ենթաթեմայում՝ բոլոր թեմաները (mateInN-երը՝ «կամ»), եզրափակիչում՝ որևէ մեկը, «mix»-ում՝ առանց թեմայի պայմանի։
static bool Matches(WorldPlan plan, Row row, int tolerance)
{
    if (row.Rating < plan.RatingFrom - tolerance || row.Rating > plan.RatingTo + tolerance)
        return false;

    if (!PieceRuleFromFen(plan, row))
        return false;

    bool categoryOk = plan.Category switch
    {
        PuzzleCategory.MateInOne => row.Themes.Contains("mateIn1"),
        PuzzleCategory.MateInTwo => row.Themes.Contains("mateIn2"),
        PuzzleCategory.MateInThree => row.Themes.Contains("mateIn3"),
        _ => plan.LichessThemes.Any(theme => theme.StartsWith("mateIn"))
             || !(row.Themes.Contains("mateIn1") || row.Themes.Contains("mateIn2") || row.Themes.Contains("mateIn3")),
    };
    if (!categoryOk)
        return false;

    if (plan.LichessThemes is ["mix"])
        return true;

    if (plan.IsFinal)
        return plan.LichessThemes.Any(row.Themes.Contains);

    string[] mates = [.. plan.LichessThemes.Where(theme => theme.StartsWith("mateIn"))];
    string[] others = [.. plan.LichessThemes.Where(theme => !theme.StartsWith("mateIn"))];

    return (mates.Length == 0 || mates.Any(row.Themes.Contains)) && others.All(row.Themes.Contains);
}

// A գլխի ենթաթեմաները տարբերվում են մատ տվող խաղաքարով (Lichess-ում առանձին թեմա չունեն)։
//   A2՝ թագուհի, A3՝ նավակ, A5՝ փիղ կամ ձի, A6՝ թագուհի և քիչ խաղաքարեր (≤ 8)։
static bool PieceRuleOk(WorldPlan plan, ChessPuzzle puzzle)
{
    if (plan.Chapter != 'A' || plan.IsFinal)
        return true;

    MoveInfo mate = puzzle.SolutionMoves[^1];
    PieceType? piece = puzzle.InitialBoard[mate.Start!.Row, mate.Start.Col]?.Type;
    int pieces = Enumerable.Range(0, 64).Count(i => puzzle.InitialBoard[i / 8, i % 8] is not null);

    return plan.Theme switch
    {
        0 => piece == PieceType.Queen,
        1 => piece == PieceType.Rook,
        3 => piece is PieceType.Bishop or PieceType.Knight,
        4 => piece == PieceType.Queen && pieces <= 8,
        _ => true,
    };
}

// Նույն կանոնը, բայց արագ՝ անմիջապես FEN-ից (թեկնածուներ ընտրելիս, մինչև խնդիրը կառուցելը)։
// Մատ մեկ քայլում. մատային քայլը Moves-ի երկրորդն է, և դրա սկզբի վանդակում մեր խաղաքարն է
// (հակառակորդի առաջին քայլը այն չի կարող փոխել)։
static bool PieceRuleFromFen(WorldPlan plan, Row row)
{
    if (plan.Chapter != 'A' || plan.IsFinal || plan.Theme is not (0 or 1 or 3 or 4))
        return true;

    string[] moves = row.Moves.Split(' ');
    if (moves.Length < 2 || moves[1].Length < 2)
        return false;

    string placement = row.Fen.Split(' ')[0];
    int file = moves[1][0] - 'a', rank = moves[1][1] - '1';
    string[] ranks = placement.Split('/');            // ranks[0] = 8-րդ շարք
    if (rank is < 0 or > 7 || file is < 0 or > 7 || ranks.Length != 8)
        return false;

    char piece = ' ';
    int col = 0;
    foreach (char c in ranks[7 - rank])
    {
        if (char.IsDigit(c)) { col += c - '0'; continue; }
        if (col == file) { piece = char.ToLowerInvariant(c); break; }
        col++;
    }

    int pieces = placement.Count(char.IsLetter);
    return plan.Theme switch
    {
        0 => piece == 'q',
        1 => piece == 'r',
        3 => piece is 'b' or 'n',
        _ => piece == 'q' && pieces <= 8,
    };
}

static ChessPuzzle? Convert(WorldPlan plan, Row row, int number)
{
    try
    {
        return LichessPuzzleConverter.Create(
            UniversePuzzles.IdFor(plan.World, number), plan.World, number,
            plan.Category, row.Rating, row.Fen, row.Moves);
    }
    catch (Exception)
    {
        return null;   // մեր FEN/կանոնների հետ անհամատեղելի խնդիր
    }
}

// CSV տող. PuzzleId,FEN,Moves,Rating,RatingDeviation,Popularity,NbPlays,Themes,GameUrl,OpeningTags
sealed record Row(string Id, string Fen, string Moves, int Rating, int RatingDeviation, int Popularity, int Plays, HashSet<string> Themes)
{
    public static Row? Parse(string line)
    {
        string[] f = line.Split(',');
        if (f.Length < 8
            || !int.TryParse(f[3], out int rating)
            || !int.TryParse(f[4], out int deviation)
            || !int.TryParse(f[5], out int popularity)
            || !int.TryParse(f[6], out int plays))
            return null;

        return new Row(f[0], f[1], f[2], rating, deviation, popularity, plays, [.. f[7].Split(' ', StringSplitOptions.RemoveEmptyEntries)]);
    }
}
