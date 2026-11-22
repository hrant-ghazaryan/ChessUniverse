using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Intro;
using System.Text;

namespace ChessUniverse.Library;

// ԺԱՄԱՆԱԿԱՎՈՐ. փորձնական աշխարհներ՝ զինվորի ճանապարհը և էջերը փորձարկելու համար,
// մինչև իրական խնդիրների բազան (օր. Lichess) ավելացնենք։ Հրապարակելուց առաջ
// PuzzleCatalog.IncludeTestWorlds-ը դարձրու false կամ ջնջիր այս ֆայլը։
//
// Աղբյուրը մեկնարկային էջի 16 մատերն են (IntroMates), որոնք արդեն ստուգված են թեստով.
//   Աշխարհ 2 — դիրքերը իրենց սկզբնական տեսքով;
//   Աշխարհ 3 — նույն դիրքերը հայելային շրջված ըստ ֆայլերի (a ↔ h)։
// Ֆայլերի հայելին շախմատում նույնպես օրինական դիրք է տալիս (փոխատեղման իրավունքները կորչում են,
// բայց այս դիրքերում դրանք պետք չեն), և մատը մնում է մատ։
public static class TestWorlds
{
    public static IReadOnlyList<ChessWorld> Create() =>
    [
        CreateWorld(id: 2, title: "Փորձնական աշխարհ 2", firstPuzzleId: 101, mirrorFiles: false),
        CreateWorld(id: 3, title: "Փորձնական աշխարհ 3", firstPuzzleId: 201, mirrorFiles: true),
    ];

    private static ChessWorld CreateWorld(int id, string title, int firstPuzzleId, bool mirrorFiles)
    {
        var puzzles = new List<ChessPuzzle>();
        var levelInDifficulty = new Dictionary<PuzzleDifficulty, int>();

        for (int i = 0; i < IntroMates.All.Count; i++)
        {
            IntroMate mate = IntroMates.All[i];

            string fen = mirrorFiles ? MirrorFiles(mate.Fen) : mate.Fen;
            string from = mirrorFiles ? MirrorFile(mate.From) : mate.From;
            string to = mirrorFiles ? MirrorFile(mate.To) : mate.To;

            // Առաջին 6-ը՝ հեշտ, հաջորդ 5-ը՝ միջին, մնացածը՝ դժվար (միայն ցուցակների համար)։
            PuzzleDifficulty difficulty = i < 6 ? PuzzleDifficulty.Easy
                : i < 11 ? PuzzleDifficulty.Medium
                : PuzzleDifficulty.Hard;

            // Մակարդակի համարը եզակի է ամեն բարդության ներսում (ChessWorld-ը դա ստուգում է)։
            int level = levelInDifficulty.GetValueOrDefault(difficulty) + 1;
            levelInDifficulty[difficulty] = level;

            FenPosition position = FenNotation.ParsePosition(fen);

            puzzles.Add(new ChessPuzzle(
                id: firstPuzzleId + i,
                worldId: id,
                levelNumber: level,
                category: PuzzleCategory.MateInOne,
                difficulty: difficulty,
                title: title,
                initialBoard: position.Board,
                activeTurn: position.ActiveTurn,
                solutionMoves: [new MoveInfo(PiecePosition.Parse(from), PiecePosition.Parse(to))]));
        }

        return new ChessWorld(id, title, puzzles);
    }

    // "e4" → "d4". ֆայլը շրջվում է (a ↔ h, b ↔ g, ...), շարքը մնում է։
    private static string MirrorFile(string square) =>
        $"{(char)('a' + 'h' - square[0])}{square[1]}";

    // FEN-ի դիրքի մասում ամեն շարք կարդում ենք ձախից աջ, շրջում ենք և նորից սեղմում թվերով։
    // Օր. "6k1" → "1k6"։ Մնացած դաշտերը (հերթը) չեն փոխվում։
    private static string MirrorFiles(string fen)
    {
        string[] parts = fen.Split(' ');
        string[] ranks = parts[0].Split('/');

        for (int i = 0; i < ranks.Length; i++)
        {
            char[] squares = Expand(ranks[i]);
            Array.Reverse(squares);
            ranks[i] = Compress(squares);
        }

        parts[0] = string.Join('/', ranks);
        return string.Join(' ', parts);
    }

    // "2k5" → ['.', '.', 'k', '.', '.', '.', '.', '.']
    private static char[] Expand(string rank)
    {
        var squares = new StringBuilder();

        foreach (char symbol in rank)
        {
            if (char.IsDigit(symbol))
                squares.Append('.', symbol - '0');
            else
                squares.Append(symbol);
        }

        return squares.ToString().ToCharArray();
    }

    private static string Compress(char[] squares)
    {
        var rank = new StringBuilder();
        int empty = 0;

        foreach (char square in squares)
        {
            if (square == '.')
            {
                empty++;
                continue;
            }

            if (empty > 0)
            {
                rank.Append(empty);
                empty = 0;
            }

            rank.Append(square);
        }

        if (empty > 0)
            rank.Append(empty);

        return rank.ToString();
    }
}
