using System.Text.Json.Serialization;
using ChessUniverse.Library.Enums;

namespace ChessUniverse.Library.Progress;

// Խաղացողի առաջընթացը պահվում է որպես իրադարձությունների ցուցակ (event sourcing)։
// Զինվորի դիրքը, փոխակերպված խաղաքարերը և աշխարհը չեն պահվում. դրանք հաշվվում են
// այս ցուցակից PawnJourney.Replay-ով։ Այդպես վիճակը երբեք չի կարող «շեղվել»։
//
// [JsonPolymorphic]-ը թույլ է տալիս JSON-ում պահել տարբեր տիպեր նույն ցուցակում.
// ամեն գրառում ստանում է "type" դաշտ ("solved" կամ "promoted"), որով կարդալիս
// System.Text.Json-ը գիտի, թե որ դասը ստեղծել։
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(PuzzleSolved), "solved")]
[JsonDerivedType(typeof(PawnPromoted), "promoted")]
public abstract record ProgressEvent(DateTime AtUtc);

public sealed record PuzzleSolved(int PuzzleId, SolveGrade Grade, DateTime AtUtc) : ProgressEvent(AtUtc);

public sealed record PawnPromoted(PieceType Piece, DateTime AtUtc) : ProgressEvent(AtUtc);
