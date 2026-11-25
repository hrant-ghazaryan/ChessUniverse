namespace ChessUniverse.Library.Enums;

// Խնդրի նպատակը։ Նոր արժեքները ավելացնում ենք միայն վերջում, որ եղածների թվային արժեքները չփոխվեն։
public enum PuzzleCategory
{
    MateInOne,
    MateInTwo,
    MateInThree,

    // Մատ չկա. պետք է գտնել դիրքի լավագույն քայլը (նյութ շահել, վտանգից փրկվել, ուժեղացնել դիրքը)։
    BestMove,
}
