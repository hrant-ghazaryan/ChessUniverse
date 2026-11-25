using ChessUniverse.Library.Lichess;
using ChessUniverse.Library.Progress;
using ChessUniverse.Library.Timed;

namespace ChessUniverse.Library.Daily;

// Օրվա խնդիրը։ Ընտրվում է ամսաթվից (և գլխից), առանց պատահականության.
// նույն օրը նույն գլխում գտնվող բոլոր խաղացողները ստանում են նույն խնդիրը։
//
// System.Random(seed)-ը չենք օգտագործում. .NET-ի տարբեր տարբերակներում նույն seed-ը կարող է տալ
// տարբեր թվեր, իսկ օրվա խնդիրը պետք է նույնը լինի բոլոր սարքերում։ Դրա փոխարեն՝ ֆիքսված
// «խառնիչ» ֆունկցիա (SplitMix64), որի արդյունքը կախված է միայն մուտքից։
public static class DailyPuzzles
{
    // Գլուխը, որի խնդիրներից ընտրվում է օրվա խնդիրը (խաղացողի ընթացիկ աշխարհի գլուխը)։
    public static char ChapterFor(int world) => UniversePlan.ForWorld(world).Chapter;

    public static ChessPuzzle? For(DateOnly day, char chapter)
    {
        IReadOnlyList<ChessPuzzle> pool = Pool(chapter);
        return pool.Count == 0 ? null : pool[Index(day, chapter, pool.Count)];
    }

    // Գլխի բոլոր աշխարհների խնդիրները (7 աշխարհ × 48)։ Եթե Տիեզերքի խնդիրները չկան, կարճ խնդիրները։
    private static IReadOnlyList<ChessPuzzle> Pool(char chapter)
    {
        if (!UniversePuzzles.IsAvailable)
            return TimedPuzzles.All;

        return
        [
            .. UniversePlan.Worlds
                .Where(world => world.Chapter == chapter)
                .SelectMany(world => UniversePuzzles.ForWorld(world.World)),
        ];
    }

    public static int Index(DateOnly day, char chapter, int count)
    {
        ulong mixed = SplitMix64((ulong)day.DayNumber * 31 + chapter);
        return (int)(mixed % (ulong)count);
    }

    private static ulong SplitMix64(ulong x)
    {
        x += 0x9E3779B97F4A7C15;
        x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9;
        x = (x ^ (x >> 27)) * 0x94D049BB133111EB;
        return x ^ (x >> 31);
    }
}
