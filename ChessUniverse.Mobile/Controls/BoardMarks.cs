using ChessUniverse.Library;

namespace ChessUniverse.Mobile.Controls;

// Ինչ նշումներ ցույց տալ տախտակի վրա։ Բոլոր դաշտերը կոորդինատներ են «տրամաբանական» տախտակի
// վրա (row 0 = 8-րդ շարք), անկախ նրանից՝ տախտակը շրջված է, թե ոչ։
//
// record-ը անփոփոխ է. նոր վիճակ ստանալու համար օգտագործում ենք `with`.
//     marks with { Wrong = square }
// սա ստեղծում է պատճեն՝ միայն մեկ դաշտը փոխված։
public sealed record BoardMarks
{
    public static BoardMarks None { get; } = new();

    public PiecePosition? Selected { get; init; }

    public (PiecePosition From, PiecePosition To)? LastMove { get; init; }

    // Ընտրված խաղաքարի հնարավոր քայլերը (կետեր, վերցնելու դեպքում՝ օղակ)։
    public IReadOnlyList<PiecePosition> Targets { get; init; } = [];

    // Ձի. 3×3 գոտին, որտեղ կատարվում է քայլը (մնացած տախտակը մթնում է)։
    public IReadOnlyList<PiecePosition> Zone { get; init; } = [];

    // Փիղ. որ խաղաքարով քայլել։
    public PiecePosition? HintPiece { get; init; }

    // Նավակ. ամբողջ քայլը սլաքով։
    public (PiecePosition From, PiecePosition To)? HintArrow { get; init; }

    public PiecePosition? Wrong { get; init; }

    public PiecePosition? Mate { get; init; }

    // Ճիշտ քայլի վանդակը (կանաչ)։ Օգտագործվում է «Ժամի դեմ» ռեժիմում։
    public PiecePosition? Correct { get; init; }

    // Ուսուցման դասեր. ընդգծված վանդակներ (օր. ձիու «Գ»-ի ճանապարհը), սլաքներ և արդեն գտնված
    // վանդակները «նշիր վանդակները» առաջադրանքում (կանաչ կետեր)։
    public IReadOnlyList<PiecePosition> Highlights { get; init; } = [];

    public IReadOnlyList<(PiecePosition From, PiecePosition To)> Arrows { get; init; } = [];

    public IReadOnlyList<PiecePosition> Found { get; init; } = [];
}
