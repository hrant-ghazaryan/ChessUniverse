namespace ChessUniverse.Library.Intro;

// Մեկնարկային անիմացիայի մեկ դիրք. FEN-ով դիրքը և մատ տվող վերջին քայլը։
// record-ը անփոփոխ (immutable) տվյալների դաս է. կոմպիլյատորը ինքն է ստեղծում
// կոնստրուկտորը, հատկությունները և Equals/GetHashCode-ը։
public sealed record IntroMate(string Fen, string From, string To)
{
    public MoveInfo Move => new(PiecePosition.Parse(From), PiecePosition.Parse(To));
}
