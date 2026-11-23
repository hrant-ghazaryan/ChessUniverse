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
public abstract record ProgressEvent(DateTime AtUtc);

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
