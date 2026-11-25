namespace ChessUniverse.Library.Progress;

// Խնդիրների տեսակները («Տեսակներ» մենյուն)։
//
// Նոր տվյալներ պետք չեն. Տիեզերքի ամեն աշխարհ արդեն մեկ թեմայից է (UniversePlan), դրա համար տեսակը
// պարզապես աշխարհների ցուցակ է.
//   - մատ ըստ քայլերի — ամբողջ գլուխը (Մատ 1 քայլում = A2…A8, Մատ 2 = C2…C8, Մատ 3 = F2…F8, Մատ 4+ = H3);
//   - մնացածը — մեկ աշխարհ (Պատառաքաղ = B3, Խեղդված մատ = C4, …)։
// Խառը աշխարհները (եզրափակիչները, A7, C7, H7, H8) թեմա չունեն, դրա համար մնում են միայն քարտեզում
// (մատերը՝ նաև «Մատ N քայլում» սալիկներում)։
//
// Key-ը աշխարհի վանդակն է («B3») կամ «Mate1»…«Mate4». Mobile-ը դրանով է գտնում անունն ու դիագրամը։
public sealed record PuzzleType(string Key, IReadOnlyList<int> Worlds);

// Տեսակների խումբ՝ Տիեզերքի մեկ գլուխ (B՝ Նյութ շահել, D՝ Տակտիկա, …)։ H գլխի տեսակները
// բաժանված են տակտիկայի և վերջնախաղի միջև, դրա համար նույն տառով խումբ կարող է լինել երկու բաժնում։
public sealed record PuzzleTypeGroup(char Chapter, IReadOnlyList<PuzzleType> Types)
{
    public int RatingFrom => Types.SelectMany(type => type.Worlds).Min(world => UniversePlan.ForWorld(world).RatingFrom);

    public int RatingTo => Types.SelectMany(type => type.Worlds).Max(world => UniversePlan.ForWorld(world).RatingTo);
}

public enum PuzzleTypeSection
{
    MatePatterns,
    Tactics,
    Endgame,
}

public static class PuzzleTypes
{
    public static IReadOnlyList<PuzzleType> MatesByMoves { get; } =
    [
        new("Mate1", Chapter('A')),
        new("Mate2", Chapter('C')),
        new("Mate3", Chapter('F')),
        new("Mate4", [WorldAt("H3")]),
    ];

    public static IReadOnlyList<(PuzzleTypeSection Section, IReadOnlyList<PuzzleTypeGroup> Groups)> Sections { get; } =
    [
        (PuzzleTypeSection.MatePatterns,
        [
            Group('A', "A2", "A3", "A4", "A5", "A6"),
            Group('C', "C2", "C3", "C4", "C5", "C6"),
            Group('F', "F3", "F4", "F5", "F6", "F7"),
        ]),
        (PuzzleTypeSection.Tactics,
        [
            Group('B', "B2", "B3", "B4", "B5", "B6", "B7"),
            Group('D', "D2", "D3", "D4", "D5", "D6", "D7"),
            Group('G', "G2", "G3", "G4", "G5", "G6", "G7"),
            Group('H', "H2", "H4", "H5"),
        ]),
        (PuzzleTypeSection.Endgame,
        [
            Group('E', "E2", "E3", "E4", "E5", "E6", "E7", "H6"),
        ]),
    ];

    public static IEnumerable<PuzzleType> All =>
        MatesByMoves.Concat(Sections.SelectMany(section => section.Groups).SelectMany(group => group.Types));

    public static PuzzleType? Find(string key) => All.FirstOrDefault(type => type.Key == key);

    // «B3» → աշխարհի համարը։
    public static int WorldAt(string square) =>
        UniversePlan.Worlds.First(world => world.Square.ToString() == square).World;

    private static PuzzleTypeGroup Group(char chapter, params string[] squares) =>
        new(chapter, [.. squares.Select(square => new PuzzleType(square, [WorldAt(square)]))]);

    // Գլխի բոլոր 7 աշխարհը (2…8 շարքերը)՝ քարտեզի հերթականությամբ։
    private static int[] Chapter(char letter) =>
        [.. UniversePlan.Worlds.Where(world => world.Chapter == letter).Select(world => world.World).Order()];
}
