using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using ChessUniverse.Library.Progress;

namespace ChessUniverse.Library.Lichess;

// Տիեզերքի աշխարհների իրական խնդիրները (Lichess-ի բազայից, CC0 լիցենզիա)։
//
// Ֆայլը (Data/universe_puzzles.json) ստեղծում է tools/PuzzleImporter գործիքը՝ ըստ UniversePlan-ի.
// ամեն աշխարհի համար 48 խնդիր՝ ճիշտ թեմայով և վարկանիշով, դասավորված հեշտից դժվար։
// Ֆայլը ներդրված է գրադարանի մեջ (EmbeddedResource), դրա համար հավելվածը աշխատում է առանց ինտերնետի։
//
// Խնդրի id-ն = 100000 + աշխարհ · 100 + համար (1…48), օր. A2-ի 3-րդ խնդիրը՝ 100103։
// Այդպես id-ները չեն խառնվում նախկին կատալոգի (1…, 101…) և «Ժամի դեմ»-ի (9001…) id-ների հետ։
public static class UniversePuzzles
{
    public const int FirstId = 100000;

    private const string ResourceName = "ChessUniverse.Library.Lichess.Data.universe_puzzles.json";

    private static readonly Lazy<IReadOnlyDictionary<int, IReadOnlyList<ChessPuzzle>>> ByWorld = new(Load);

    public static bool IsAvailable => ByWorld.Value.Count > 0;

    public static IReadOnlyList<ChessPuzzle> ForWorld(int world) =>
        ByWorld.Value.TryGetValue(world, out var puzzles) ? puzzles : [];

    public static ChessPuzzle? Find(int id)
    {
        if (id <= FirstId)
            return null;

        int world = (id - FirstId) / 100;
        return ForWorld(world).FirstOrDefault(puzzle => puzzle.Id == id);
    }

    public static int IdFor(int world, int number) => FirstId + world * 100 + number;

    // Ֆայլի մեկ գրառումը (կարճ անուններ, որ ֆայլը փոքր լինի)։
    public sealed record Entry(
        [property: JsonPropertyName("w")] int World,
        [property: JsonPropertyName("n")] int Number,
        [property: JsonPropertyName("l")] string LichessId,
        [property: JsonPropertyName("r")] int Rating,
        [property: JsonPropertyName("f")] string Fen,
        [property: JsonPropertyName("m")] string Moves);

    private static IReadOnlyDictionary<int, IReadOnlyList<ChessPuzzle>> Load()
    {
        using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName);
        if (stream is null)
            return new Dictionary<int, IReadOnlyList<ChessPuzzle>>();

        List<Entry> entries = JsonSerializer.Deserialize<List<Entry>>(stream) ?? [];

        return entries
            .Select(entry =>
            {
                WorldPlan plan = UniversePlan.ForWorld(entry.World);
                return LichessPuzzleConverter.Create(
                    IdFor(entry.World, entry.Number), entry.World, entry.Number,
                    plan.Category, entry.Rating, entry.Fen, entry.Moves);
            })
            .OfType<ChessPuzzle>()
            .GroupBy(puzzle => puzzle.WorldId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<ChessPuzzle>)[.. group.OrderBy(puzzle => puzzle.LevelNumber)]);
    }
}
