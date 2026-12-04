using System.Globalization;
using System.Text.Json;

namespace ChessUniverse.Mobile.Progress;

// Խաղացողի պահած (էջանշած) խնդիրները. խնդրի id → Տիեզերքի աշխարհը, որում այն պահվել է։
//
// Աշխարհը պահում ենք խնդրի հետ, որովհետև կատալոգի խնդիրները դեռ կապված չեն Տիեզերքի 56
// աշխարհի հետ (դա կլինի իրական բովանդակությունը ավելացնելիս)։ Այդպես քարտեզի ժապավենները և
// աշխարհի վահանակի ցանկը ճիշտ են հենց հիմա։
//
// ՆԱԽՆԱԿԱՆ ՏԱՐԲԵՐԱԿ. պահում ենք Preferences-ում որպես մեկ տող՝ «id:աշխարհ» զույգերով
// («12:1,105:1,203:9»)։ Սա առաջընթաց չէ (զինվորին չի շարժում), դրա համար progress.json-ում չէ։
// Հին ձևաչափը («12,105»)՝ առանց աշխարհի, կարդացվում է որպես աշխարհ 1։
//
// Ամեն պահված խնդրի համար պահվում է նաև երբ է այն պահվել և խաղացողի նշումը (պահված խնդրի էջի
// ներքևում)։ Դրանք առանձին բանալիում են (JSON. {"105": {"day": "2026-12-04", "note": "…"}}), որ հին
// «id:աշխարհ» տողի ձևաչափը չփոխվի։ Մինչ այս պահված խնդիրները ամսաթիվ չունեն։
public static class SavedPuzzlesStore
{
    private const string Key = "saved_puzzles";
    public const string NotesKey = "saved_puzzle_notes";

    private sealed class SavedInfo
    {
        public string? Day { get; set; }
        public string? Note { get; set; }
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    // Երբ է պահվել (null՝ անհայտ, եթե պահվել է նախքան ամսաթիվ պահելը)։
    public static DateOnly? SavedOn(int puzzleId) =>
        LoadInfo().TryGetValue(puzzleId, out SavedInfo? info) &&
        DateOnly.TryParseExact(info.Day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly day)
            ? day
            : null;

    public static string Note(int puzzleId) =>
        LoadInfo().TryGetValue(puzzleId, out SavedInfo? info) ? info.Note ?? string.Empty : string.Empty;

    // Նշումը պահվում է միայն պահված խնդրի համար։ Դատարկ տեքստը ջնջում է նշումը։
    public static void SetNote(int puzzleId, string note)
    {
        if (!IsSaved(puzzleId))
            return;

        Dictionary<int, SavedInfo> all = LoadInfo();
        SavedInfo info = all.TryGetValue(puzzleId, out SavedInfo? existing) ? existing : (all[puzzleId] = new SavedInfo());
        string trimmed = note.Trim();

        if (string.Equals(info.Note ?? string.Empty, trimmed, StringComparison.Ordinal))
            return;

        info.Note = trimmed.Length == 0 ? null : trimmed;
        SaveInfo(all);
    }

    private static void Stamp(int puzzleId)
    {
        Dictionary<int, SavedInfo> all = LoadInfo();
        all[puzzleId] = new SavedInfo { Day = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) };
        SaveInfo(all);
    }

    private static void Forget(int puzzleId)
    {
        Dictionary<int, SavedInfo> all = LoadInfo();
        if (all.Remove(puzzleId))
            SaveInfo(all);
    }

    private static Dictionary<int, SavedInfo> LoadInfo()
    {
        string json = Preferences.Default.Get(NotesKey, string.Empty);
        if (json.Length == 0)
            return [];

        try
        {
            return JsonSerializer.Deserialize<Dictionary<int, SavedInfo>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];   // վնասված տող. նշումները կորչում են, բայց պահված խնդիրները մնում են
        }
    }

    private static void SaveInfo(Dictionary<int, SavedInfo> all)
    {
        if (all.Count == 0)
            Preferences.Default.Remove(NotesKey);
        else
            Preferences.Default.Set(NotesKey, JsonSerializer.Serialize(all, JsonOptions));
    }

    // id → աշխարհ
    public static IReadOnlyDictionary<int, int> All => Load();

    public static bool IsSaved(int puzzleId) => Load().ContainsKey(puzzleId);

    public static IReadOnlySet<int> Worlds => Load().Values.ToHashSet();

    public static IReadOnlyList<int> InWorld(int world) =>
        [.. Load().Where(pair => pair.Value == world).Select(pair => pair.Key).Order()];

    // Պահում է (տրված աշխարհով), եթե պահված չէր, և հանում է, եթե պահված էր։ Վերադարձնում է նոր վիճակը։
    public static bool Toggle(int puzzleId, int world)
    {
        Dictionary<int, int> saved = Load();
        bool nowSaved = !saved.Remove(puzzleId);
        if (nowSaved)
            saved[puzzleId] = world;

        Save(saved);

        // Պահելիս՝ այսօրվա ամսաթիվը, հանելիս՝ ամսաթիվը և նշումը ջնջվում են։
        if (nowSaved)
            Stamp(puzzleId);
        else
            Forget(puzzleId);

        return nowSaved;
    }

    public static void Remove(int puzzleId)
    {
        Dictionary<int, int> saved = Load();
        if (saved.Remove(puzzleId))
            Save(saved);

        Forget(puzzleId);
    }

    private static void Save(Dictionary<int, int> saved) =>
        Preferences.Default.Set(Key, string.Join(",", saved.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}:{pair.Value}")));

    private static Dictionary<int, int> Load()
    {
        var saved = new Dictionary<int, int>();
        string text = Preferences.Default.Get(Key, string.Empty);

        foreach (string part in text.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] pieces = part.Split(':');
            if (!int.TryParse(pieces[0], out int id) || id <= 0)
                continue;

            int world = pieces.Length > 1 && int.TryParse(pieces[1], out int w) && w > 0 ? w : 1;
            saved[id] = world;
        }

        return saved;
    }
}
