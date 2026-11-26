using System.Text.Json.Serialization;
using ChessUniverse.Library.Enums;

namespace ChessUniverse.Library.Progress;

// Խաղացողի առաջընթացը պահվում է որպես իրադարձությունների ցուցակ (event sourcing)։
// Զինվորի դիրքը, փոխակերպված խաղաքարերը և աշխարհը չեն պահվում. դրանք հաշվվում են
// այս ցուցակից PawnJourney.Replay-ով։ Այդպես վիճակը երբեք չի կարող «շեղվել»։
//
// [JsonPolymorphic]-ը թույլ է տալիս JSON-ում պահել տարբեր տիպեր նույն ցուցակում.
// ամեն գրառում ստանում է "type" դաշտ ("solved", "skipped" կամ "promoted"), որով կարդալիս
// System.Text.Json-ը գիտի, թե որ դասը ստեղծել։ 
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(PuzzleSolved), "solved")]
[JsonDerivedType(typeof(PuzzleSkipped), "skipped")]
[JsonDerivedType(typeof(PawnPromoted), "promoted")]
[JsonDerivedType(typeof(HintTaken), "hint")]
[JsonDerivedType(typeof(DailyPlayed), "daily")]
[JsonDerivedType(typeof(PracticeSolved), "practice")]
public abstract record ProgressEvent(DateTime AtUtc);

// Օրվա խնդիրը խաղացված է (Day-ը խաղացողի տեղական օրացույցով)։ Զինվորի ճանապարհի վրա չի ազդում.
// սրանից հաշվվում է միայն շարքը (DailyLog, DailyStreak)։ Նույն օրվա համար կարող են լինել մի քանի
// գրառում (օր. նախ Played, հետո Solved). հաշվվում է լավագույնը։
// PuzzleId-ն ավելացվեց հետո (արխիվից «Նորից խաղալ»-ի համար). հին գրառումներում այն չկա, և JSON-ից
// կարդալիս ստանում է լռելյայն null արժեքը, դրա համար հին ֆայլերը շարունակում են աշխատել։
// Վարժություն. խնդիր, որը լուծվել է զինվորի ընթացիկ աշխարհից դուրս (օր. «Բոլոր խնդիրները»-ից կամ
// «Տեսակներ»-ից)։ Զինվորի ճանապարհի վրա ԵՐԲԵՔ չի ազդում (PawnJourney-ն այն անտեսում է), պահվում է միայն
// տեսակների էջի առաջընթացի և «!!», «!» նշանների համար (PuzzleResults)։
public sealed record PracticeSolved(int PuzzleId, SolveGrade Grade, DateTime AtUtc) : ProgressEvent(AtUtc);

public sealed record DailyPlayed(DateOnly Day, DailyResult Result, DateTime AtUtc, int? PuzzleId = null) : ProgressEvent(AtUtc);

public enum DailyResult
{
    Played,     // խաղացողը մտավ և քայլ արեց (օրը հաշվվում է շարքում)
    Solved,     // լուծեց, բայց սխալներով
    Flawless,   // լուծեց առանց սխալի (օրվա նվերը)
}

// Խաղացողը վերցրեց խաղաքար-օգնություն (ձի, փիղ կամ նավակ)։ Պահվում է հենց այդ պահին, ոչ թե
// լուծելուց հետո. այդպես խնդրից դուրս գալն ու նորից մտնելը չի «վերականգնում» օգտագործված օգնականը։
// Օգնությունների ՔԱՆԱԿԸ (փոխակերպման համար) դեռ հաշվվում է PuzzleSolved.HintsUsed-ից։
public sealed record HintTaken(int PuzzleId, PieceType Piece, DateTime AtUtc) : ProgressEvent(AtUtc);

// Խնդիրը լուծված է։ HintsUsed-ը՝ քանի անգամ է խաղացողը օգնություն վերցրել այս խնդրում։
// Լռելյայն արժեքը (= 0) թույլ է տալիս կարդալ հին ֆայլերը, որտեղ այս դաշտը դեռ չկար։
public sealed record PuzzleSolved(int PuzzleId, SolveGrade Grade, DateTime AtUtc, int HintsUsed = 0)
    : ProgressEvent(AtUtc);

// Խնդիրը բաց է թողնված թագուհու օգնությամբ։ HintsUsed-ը՝ թագուհուց առաջ այս խնդրում
// վերցված մյուս օգնությունները (թագուհին ինքը հաշվվում է առանձին)։
public sealed record PuzzleSkipped(int PuzzleId, int HintsUsed, DateTime AtUtc) : ProgressEvent(AtUtc);

public sealed record PawnPromoted(PieceType Piece, DateTime AtUtc) : ProgressEvent(AtUtc);
