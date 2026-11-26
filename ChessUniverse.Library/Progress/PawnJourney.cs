using ChessUniverse.Library.Enums;

namespace ChessUniverse.Library.Progress;

// Խաղացողի զինվորի ճանապարհը. սա է նրա «ռեյտինգը», օր. «Աշխարհ 1 · E5»։
//
// Կանոնները.
//   - սկիզբը A2-ն է (աշխարհ 1, ֆայլ a, շարք 2);
//   - նոր լուծված խնդիր → +1 շարք; մեկնարկից (2-րդ շարք) առանց սխալի → կրկնակի քայլ (4-րդ շարք);
//   - օգնությամբ լուծված → +1 շարք, բայց օգնությունը հաշվվում է այս ֆայլի համար;
//   - թագուհու օգնությամբ բաց թողնված խնդիր → +1 շարք և +1 օգնություն;
//   - արդեն լուծված խնդիրը կրկին լուծելը զինվորին չի շարժում;
//   - 8-րդ շարքում զինվորը սպասում է փոխակերպման. մինչ այդ նոր լուծումները նրան չեն շարժում;
//   - փոխակերպման ընտրությունը կախված է այս ֆայլում վերցված օգնություններից (AllowedPromotions);
//   - փոխակերպումից հետո նոր զինվոր է սկսում հաջորդ ֆայլի 2-րդ շարքից՝ 0 օգնությամբ;
//   - հաջորդ ֆայլում օգնության համար հասանելի է միայն փոխակերպված խաղաքարը (HintPieces);
//   - ամեն օգնական խաղաքար մեկ ֆայլում օգտագործվում է մեկ անգամ (HintTaken, AvailableHintPieces);
//   - h ֆայլից հետո բացվում է հաջորդ աշխարհը, և ամեն ինչ նորից սկսվում է A2-ից։
public sealed class PawnJourney
{
    public const int StartRank = 2;
    public const int PromotionRank = 8;
    public const int FileCount = 8;

    private static readonly PieceType[] AllPromotions =
        [PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight];

    private readonly HashSet<int> _solvedPuzzles = [];
    private readonly List<PieceType> _promotions = [];
    private readonly List<IReadOnlyList<PieceType>> _completedWorlds = [];
    private readonly HashSet<PieceType> _usedHintPieces = [];
    private readonly Dictionary<int, int> _recordedHints = [];   // խնդիր → արդեն հաշված օգնություններ (HintTaken)
    private PieceType? _lastPromotion;

    public int World { get; private set; } = 1;

    public int File { get; private set; }          // 0 = a ... 7 = h

    public int Rank { get; private set; } = StartRank;

    // Այս աշխարհում արդեն փոխակերպված խաղաքարերը՝ ֆայլերի հերթականությամբ (a, b, ...)։
    public IReadOnlyList<PieceType> Promotions => _promotions;

    // Ավարտված աշխարհների 8-րդ շարքերը (աշխարհ 1, 2, ...)։ Աշխարհների էջը սրանով է ցույց տալիս,
    // թե ինչպես է անցել ամեն աշխարհը։
    public IReadOnlyList<IReadOnlyList<PieceType>> CompletedWorlds => _completedWorlds;

    // Ընթացիկ ֆայլում (մեկ զինվորի ճանապարհին) վերցված օգնությունները։ Փոխակերպումից հետո՝ 0։
    public int HintsOnFile { get; private set; }

    // Ինչ խաղաքարերի կարող է փոխակերպվել զինվորը՝ այս ֆայլի օգնություններից կախված։
    public IReadOnlyList<PieceType> AllowedPromotions => PromotionsFor(HintsOnFile);

    // 0 օգնություն → ♕ ♖ ♗ ♘;  1 → ♖ ♗ ♘ (առանց թագուհու);  2 և ավելի → ♗ ♘ (պատահական ընտրությամբ)։
    // static է, որ էջը կարողանա ցույց տալ «ինչ կլինի, եթե վերցնեմ ևս մեկ օգնություն»։
    // Ինչ խաղաքար-օգնություններ ունի խաղացողը այս ֆայլում. նախորդ փոխակերպման խաղաքարը
    // (օր. B8-ում ընտրված փիղը C ֆայլում «օգնական» է)։ Մինչև առաջին փոխակերպումը՝ բոլոր չորսը։
    // Վերջին փոխակերպումը հիշվում է նաև աշխարհների միջև (H8 → հաջորդ աշխարհի A ֆայլ)։
    public IReadOnlyList<PieceType> HintPieces => _lastPromotion is { } piece ? [piece] : AllPromotions;

    // Ամեն օգնական մեկ ֆայլում օգտագործվում է մեկ անգամ։ Օգտագործվածները մաքրվում են փոխակերպման ժամանակ։
    public IReadOnlyList<PieceType> AvailableHintPieces =>
        HintPieces.Where(piece => !_usedHintPieces.Contains(piece)).ToArray();

    public bool IsHintPieceUsed(PieceType piece) => _usedHintPieces.Contains(piece);

    public static IReadOnlyList<PieceType> PromotionsFor(int hints) => hints switch
    {
        <= 0 => AllPromotions,
        1 => [PieceType.Rook, PieceType.Bishop, PieceType.Knight],
        _ => [PieceType.Bishop, PieceType.Knight],
    };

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
        PuzzleSkipped skipped => ApplySkipped(skipped),
        PawnPromoted promoted => ApplyPromoted(promoted),
        HintTaken hint => ApplyHint(hint),
        DailyPlayed => false,   // օրվա խնդիրը զինվորի ճանապարհից անկախ է
        PracticeSolved => false,   // վարժությունը զինվորին չի քայլեցնում
        _ => throw new ArgumentOutOfRangeException(nameof(progressEvent), progressEvent, null),
    };

    // Օգնությունը հաշվվում է ՎԵՐՑՆԵԼՈՒ պահին. եթե խաղացողը հետո դուրս գա խնդրից առանց լուծելու,
    // օգնությունը միևնույն է ազդում է փոխակերպման վրա։ Վերադարձնում է false, եթե օգնականն
    // արդեն օգտագործված էր այս ֆայլում։
    private bool ApplyHint(HintTaken hint)
    {
        if (!_usedHintPieces.Add(hint.Piece))
            return false;

        HintsOnFile++;
        _recordedHints[hint.PuzzleId] = _recordedHints.GetValueOrDefault(hint.PuzzleId) + 1;
        return true;
    }

    private bool ApplySolved(PuzzleSolved solved)
    {
        // HashSet.Add-ը վերադարձնում է false, եթե խնդիրը արդեն լուծված էր։
        if (!_solvedPuzzles.Add(solved.PuzzleId))
            return false;

        // Լուծելիս ավելացնում ենք միայն այն օգնությունները, որոնք դեռ չեն գրանցվել HintTaken-ով։
        // Հին ֆայլերում HintTaken չկար. այնտեղ օգնությամբ լուծվածը հաշվվում է առնվազն 1 օգնություն։
        if (solved.Grade == SolveGrade.Assisted)
        {
            int recorded = _recordedHints.GetValueOrDefault(solved.PuzzleId);
            HintsOnFile += recorded > 0
                ? Math.Max(solved.HintsUsed - recorded, 0)
                : Math.Max(solved.HintsUsed, 1);
        }

        bool doubleStep = Rank == StartRank && solved.Grade == SolveGrade.Brilliant;
        Advance(doubleStep ? 2 : 1);
        return true;
    }

    // Թագուհի. խնդիրը համարվում է անցած, զինվորը քայլում է, իսկ թագուհին ինքը +1 օգնություն է։
    private bool ApplySkipped(PuzzleSkipped skipped)
    {
        if (!_solvedPuzzles.Add(skipped.PuzzleId))
            return false;

        int recorded = _recordedHints.GetValueOrDefault(skipped.PuzzleId);
        HintsOnFile += Math.Max(skipped.HintsUsed - recorded, 0) + 1;
        _usedHintPieces.Add(PieceType.Queen);
        Advance(1);
        return true;
    }

    // 8-րդ շարքում զինվորը սպասում է փոխակերպման և չի շարժվում։
    private void Advance(int steps)
    {
        if (!IsAwaitingPromotion)
            Rank = Math.Min(Rank + steps, PromotionRank);
    }

    private bool ApplyPromoted(PawnPromoted promoted)
    {
        // Փոխակերպումը հնարավոր է միայն 8-րդ շարքում և միայն թույլատրված խաղաքարով։
        if (!IsAwaitingPromotion || !AllowedPromotions.Contains(promoted.Piece))
            return false;

        _promotions.Add(promoted.Piece);
        _lastPromotion = promoted.Piece;   // հաջորդ ֆայլի օգնականը
        Rank = StartRank;
        HintsOnFile = 0;   // նոր զինվորը սկսում է «մաքուր»
        _usedHintPieces.Clear();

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
