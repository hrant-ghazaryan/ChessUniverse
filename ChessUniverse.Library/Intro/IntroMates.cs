namespace ChessUniverse.Library.Intro;

// Մեկնարկային էջի անիմացիայի դիրքերը։ Յուրաքանչյուրը մատ է մեկ քայլում.
// դա ստուգում է IntroMatesTests թեստը մեր շարժիչով (ChessGame-ով)։
// Նոր դիրք ավելացնելիս բավական է ավելացնել տող այստեղ։
public static class IntroMates
{
    public static IReadOnlyList<IntroMate> All { get; } =
    [
        // Մանկական մատ
        new("r1bqkb1r/pppp1ppp/2n2n2/4p2Q/2B1P3/8/PPPP1PPP/RNB1K1NR w", "h5", "f7"),
        // Վերջին հորիզոնականի մատ
        new("6k1/pp3ppp/8/8/8/8/PPr2PPP/4R1K1 w", "e1", "e8"),
        // Արաբական մատ
        new("7k/R7/1p3N2/2p5/8/8/6PP/6K1 w", "a7", "h7"),
        // Հիմարի մատ (սևերը)
        new("rnbqkbnr/pppp1ppp/8/4p3/6P1/5P2/PPPPP2P/RNBQKBNR b", "d8", "h4"),
        // Անաստասիայի մատ
        new("8/4N1pk/p7/1p1R4/8/8/5PPP/6K1 w", "d5", "h5"),
        // Բոդենի մատ
        new("2kr4/p2n1ppp/8/8/5B2/3B4/5PPP/6K1 w", "d3", "a6"),
        // Օպերային մատ
        new("4kb2/pp3ppp/2p5/6B1/8/8/P4PPP/3R2K1 w", "d1", "d8"),
        // Խեղդված մատ
        new("r5rk/6pp/8/6N1/3q4/1Q6/5PPP/6K1 w", "g5", "f7"),
        // Թագուհու «համբույրը»
        new("4k3/Q7/4K3/8/8/8/8/8 w", "a7", "e7"),
        // Ուսադիրների մատ
        new("3rkr2/pp4pp/8/8/8/8/Q4PPP/6K1 w", "a2", "e6"),
        // Թագուհի + փիղ h7-ում
        new("r4rk1/pp3pp1/8/7Q/8/3B4/5PPP/6K1 w", "h5", "h7"),
        // Երկու նավակների «սանդուղք»
        new("6k1/R7/8/4p3/8/2K5/8/1R6 w", "b1", "b8"),
        // Մորֆիի մատ
        new("3r3k/pp3p1p/8/8/7B/8/PPP5/2K3R1 w", "h4", "f6"),
        // Թագուհի + ձի h7-ում
        new("5r1k/pp4pp/8/6NQ/8/8/5PPP/6K1 w", "h5", "h7"),
        // Նավակ + արքա անկյունում
        new("7k/8/6K1/8/8/8/8/R7 w", "a1", "a8"),
        // Թագուհի + փիղ երկար անկյունագծով
        new("5rk1/p4ppp/8/8/6Q1/8/1B3PPP/6K1 w", "g4", "g7"),
    ];
}
