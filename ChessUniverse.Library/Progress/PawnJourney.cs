using ChessUniverse.Library.Enums;

namespace ChessUniverse.Library.Progress;

// Խաղացողի զինվորի ճանապարհը. սա է նրա «ռեյտինգը», օր. «Աշխարհ 1 · E5»։
//
// Կանոնները.
//   - սկիզբը A2-ն է (աշխարհ 1, ֆայլ a, շարք 2);
//   - նոր լուծված խնդիր → +1 շարք; մեկնարկից (2-րդ շարք) առանց սխալի → կրկնակի քայլ (4-րդ շարք);
//   - օգնությամբ լուծված → մնում է տեղում;
//   - արդեն լուծված խնդիրը կրկին լուծելը զինվորին չի շարժում;
//   - 8-րդ շարքում զինվորը սպասում է փոխակերպման. մինչ այդ նոր լուծումները նրան չեն շարժում;
//   - փոխակերպումից հետո նոր զինվոր է սկսում հաջորդ ֆայլի 2-րդ շարքից;
//   - h ֆայլից հետո բացվում է հաջորդ աշխարհը, և ամեն ինչ նորից սկսվում է A2-ից։
public sealed class PawnJourney
{
    public const int StartRank = 2;
    public const int PromotionRank = 8;
    public const int FileCount = 8;

    private readonly HashSet<int> _solvedPuzzles = [];
    private readonly List<PieceType> _promotions = [];
    private readonly List<IReadOnlyList<PieceType>> _completedWorlds = [];

    public int World { get; private set; } = 1;

    public int File { get; private set; }          // 0 = a ... 7 = h

    public int Rank { get; private set; } = StartRank;

    // Այս աշխարհում արդեն փոխակերպված խաղաքարերը՝ ֆայլերի հերթականությամբ (a, b, ...)։
    public IReadOnlyList<PieceType> Promotions => _promotions;

    // Ավարտված աշխարհների 8-րդ շարքերը (աշխարհ 1, 2, ...)։ Աշխարհների էջը սրանով է ցույց տալիս,
    // թե ինչպես է անցել ամեն աշխարհը։
    public IReadOnlyList<IReadOnlyList<PieceType>> CompletedWorlds => _completedWorlds;

    public bool IsAwaitingPromotion => Rank == PromotionRank;

    public int StepsToPromotion => PromotionRank - Rank;

    // Զինվորի վանդակը տախտակի կոորդինատներով (row 0 = 8-րդ շարք)։
    public PiecePosition Square => new(PromotionRank - Rank, File);

    // Օր. "E5"։
    public string SquareName => Square.ToString();

    public bool IsSolved(int puzzleId) => _solvedPuzzles.Contains(puzzleId);

    // Ստեղծում է վիճակը՝ հերթով կիրառելով բոլոր իրադարձությունները։
    public static PawnJourney Replay(IEnumerable<ProgressEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);

        var journey = new PawnJourney();
        foreach (ProgressEvent progressEvent in events)
            journey.Apply(progressEvent);

        return journey;
    }

    // Վերադարձնում է true, եթե իրադարձությունը փոխեց վիճակը։
    // `switch` արտահայտությունը ընտրում է մշակիչը ըստ իրադարձության տիպի (type pattern)։
    public bool Apply(ProgressEvent progressEvent) => progressEvent switch
    {
        PuzzleSolved solved => ApplySolved(solved),
        PawnPromoted promoted => ApplyPromoted(promoted),
        _ => throw new ArgumentOutOfRangeException(nameof(progressEvent), progressEvent, null),
    };

    private bool ApplySolved(PuzzleSolved solved)
    {
        // HashSet.Add-ը վերադարձնում է false, եթե խնդիրը արդեն լուծված էր։
        if (!_solvedPuzzles.Add(solved.PuzzleId))
            return false;

        if (IsAwaitingPromotion || solved.Grade == SolveGrade.Assisted)
            return true;   // լուծումը գրանցված է, բայց զինվորը չի շարժվում

        bool doubleStep = Rank == StartRank && solved.Grade == SolveGrade.Brilliant;
        Rank = Math.Min(Rank + (doubleStep ? 2 : 1), PromotionRank);
        return true;
    }

    private bool ApplyPromoted(PawnPromoted promoted)
    {
        // Փոխակերպումը հնարավոր է միայն 8-րդ շարքում, և արքայի չի կարելի փոխակերպվել։
        if (!IsAwaitingPromotion ||
            promoted.Piece is PieceType.King or PieceType.Pawn)
        {
            return false;
        }

        _promotions.Add(promoted.Piece);
        Rank = StartRank;

        if (File == FileCount - 1)
        {
            _completedWorlds.Add(_promotions.ToArray());   // պատճեն, որովհետև _promotions-ը մաքրվելու է
            World++;
            File = 0;
            _promotions.Clear();
        }
        else
        {
            File++;
        }

        return true;
    }
}
