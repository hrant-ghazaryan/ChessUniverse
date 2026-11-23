namespace ChessUniverse.Library.Progress;

// Տիեզերքի մեծ տախտակը. ամեն վանդակ մի աշխարհ է։
//
// Աշխարհները դասավորված են նույն ճանապարհով, ինչով զինվորը քայլում է աշխարհի ներսում.
// a ֆայլ՝ 2-րդից 8-րդ շարք (աշխարհներ 1–7), հետո b ֆայլ (8–14) և այդպես մինչև h8 (56)։
// 1-ին շարքը աշխարհ չէ. այնտեղ տեղադրման վանդակներն են։
//
// Սա մաքուր հաշվարկ է (static class, առանց վիճակի). աշխարհի համարից ստանում ենք վանդակը և հակառակը։
public static class UniverseMap
{
    // Մեկ ֆայլում 7 աշխարհ է (2, 3, ..., 8 շարքեր)։
    public const int WorldsPerFile = PawnJourney.PromotionRank - PawnJourney.StartRank + 1;

    public const int WorldCount = WorldsPerFile * PawnJourney.FileCount;   // 56

    // Աշխարհի ներսում խնդիրների քանակը. ամեն ֆայլ 6 քայլ է, 8 ֆայլ։
    public const int PuzzlesPerWorld =
        (PawnJourney.PromotionRank - PawnJourney.StartRank) * PawnJourney.FileCount;   // 48

    public static bool IsWorld(int world) => world is >= 1 and <= WorldCount;

    // Աշխարհի վանդակը (row 0 = 8-րդ շարք, ինչպես ամբողջ գրադարանում)։ Օր. 17 → C4։
    public static PiecePosition SquareOf(int world)
    {
        if (!IsWorld(world))
            throw new ArgumentOutOfRangeException(nameof(world), world, null);

        int index = world - 1;
        int file = index / WorldsPerFile;
        int rank = PawnJourney.StartRank + index % WorldsPerFile;
        return new PiecePosition(8 - rank, file);
    }

    // Վանդակի աշխարհը կամ null, եթե վանդակը աշխարհ չէ (1-ին շարք)։
    public static int? WorldAt(PiecePosition square)
    {
        int rank = 8 - square.Row;
        if (rank < PawnJourney.StartRank)
            return null;

        return square.Col * WorldsPerFile + (rank - PawnJourney.StartRank) + 1;
    }

    // Քանի խնդիր է արդեն անցել զինվորը ընթացիկ աշխարհում (0-ից 48)։
    public static int PuzzlesDone(PawnJourney journey) =>
        journey.File * (PawnJourney.PromotionRank - PawnJourney.StartRank) + (journey.Rank - PawnJourney.StartRank);
}
