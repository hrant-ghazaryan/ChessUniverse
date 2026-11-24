namespace ChessUniverse.Mobile.Progress;

// Խաղացողի պահած (էջանշած) խնդիրները՝ id-ների բազմություն։
//
// ՆԱԽՆԱԿԱՆ ՏԱՐԲԵՐԱԿ. պահում ենք Preferences-ում որպես մեկ տող («12,105,203»)։ Սա առաջընթաց չէ
// (զինվորին չի շարժում), դրա համար progress.json-ի իրադարձությունների մեջ չենք դնում։
// Պահված խնդիրների ցանկի էջը կավելացնենք հետո։
public static class SavedPuzzlesStore
{
    private const string Key = "saved_puzzles";

    public static IReadOnlySet<int> All => Load();

    public static bool IsSaved(int puzzleId) => Load().Contains(puzzleId);

    // Պահում է, եթե պահված չէր, և հանում է, եթե պահված էր։ Վերադարձնում է նոր վիճակը։
    public static bool Toggle(int puzzleId)
    {
        HashSet<int> ids = Load();
        bool saved = ids.Add(puzzleId) || !ids.Remove(puzzleId);

        Preferences.Default.Set(Key, string.Join(",", ids.Order()));
        return saved;
    }

    private static HashSet<int> Load()
    {
        string text = Preferences.Default.Get(Key, string.Empty);

        return [.. text.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => int.TryParse(part, out int id) ? id : 0)
            .Where(id => id > 0)];
    }
}
