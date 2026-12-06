using System.Collections.Concurrent;
using ChessUniverse.Library;
using ChessUniverse.Library.Enums;

namespace ChessTests;

// Վերջնախաղային «տաբլբեյս» դասերի ստուգման համար։ Հաշվում է ԲՈԼՈՐ դիրքերը մինչև վերջ (ըստ կիսաքայլերի).
// ամեն դիրքի համար հայտնի է՝ հաղթանակ է, թե ոչ-ոքի, և քանի կիսաքայլում է մատը։
//
// Ինչու. վերջնախաղի դասերում ամեն ինչ կախված է «միակ ճիշտ քայլից» (մեկ քայլը հաղթում է, մյուսը՝ ոչ-ոքի),
// իսկ նյութով որոնումը (TacticSearch) դա չի տեսնում։ Աղյուսակը տալիս է ճշգրիտ պատասխանը։
//
// Աղյուսակներ (սպիտակը միշտ ուժեղ կողմն է, սևով դիրքերը շրջվում են հայելային).
//   KQK, KRK, KPK — արքա + թագուհի/նավակ/զինվոր ընդդեմ արքայի (ճշգրիտ). KPK-ում փոխակերպումը տանում է
//                   KQK/KRK (փիղը և ձին՝ ոչ-ոքի);
//   KQKP          — արքա + թագուհի ընդդեմ արքայի և 2-րդ շարքի զինվորի (փոխակերպման շեմին)։ Զինվորը
//                   աղյուսակում անշարժ է (կամ վերցվում է՝ KQK, կամ փոխակերպվում է)։ Երբ սևը վերցնում է
//                   թագուհուն՝ KPK (ճշգրիտ)։ Փոխակերպումից հետո 5 խաղաքար է, ուստի մոտարկում ենք. եթե սպիտակը
//                   անմիջապես վերցնում է նոր խաղաքարը՝ KQK, հակառակ դեպքում՝ ոչ-ոքի։ Այսինքն «հաղթանակը»
//                   միշտ իրական է (փոխակերպման թույլ չտալով), իսկ որոշ «ոչ-ոքիներ» իրականում կարող են տարբեր լինել։
//
// Գնահատականը (score) միշտ քայլողի տեսանկյունից է. 0՝ ոչ-ոքի, Mate - n՝ հաղթում է n կիսաքայլում,
// -(Mate - n)՝ պարտվում է n կիսաքայլում։
internal sealed class EndgameTable
{
    public enum Extra { Queen, Rook, Pawn, QueenVsPawn }

    public const int Mate = 10_000;
    private const int Size = 2 * 64 * 64 * 64;
    private const int Unknown = int.MinValue;
    private const int ExternalBase = 100_000;

    private static readonly Lazy<EndgameTable> KqkTable = new(() => new EndgameTable(Extra.Queen));
    private static readonly Lazy<EndgameTable> KrkTable = new(() => new EndgameTable(Extra.Rook));
    private static readonly Lazy<EndgameTable> KpkTable = new(() => new EndgameTable(Extra.Pawn));
    private static readonly ConcurrentDictionary<int, Lazy<EndgameTable>> KqkpTables = new();

    public static EndgameTable Kqk => KqkTable.Value;
    public static EndgameTable Krk => KrkTable.Value;
    public static EndgameTable Kpk => KpkTable.Value;

    // Սև զինվորը 2-րդ շարքում (a2 = 8 ... h2 = 15)։
    public static EndgameTable Kqkp(int pawn) =>
        pawn is >= 8 and < 16
            ? KqkpTables.GetOrAdd(pawn, square => new Lazy<EndgameTable>(() => new EndgameTable(Extra.QueenVsPawn, square))).Value
            : throw new ArgumentOutOfRangeException(nameof(pawn), "The black pawn must be on the 2nd rank.");

    private readonly Extra _extra;
    private readonly int _pawn;   // KQKP. սև զինվորի վանդակը, այլապես -1
    private readonly int[] _score = new int[Size];

    private EndgameTable(Extra extra, int pawn = -1)
    {
        _extra = extra;
        _pawn = pawn;
        Array.Fill(_score, Unknown);
        Solve();
    }

    // x՝ սպիտակ խաղաքարի (թագուհի, նավակ, զինվոր) վանդակը։ Վանդակներ. a1 = 0, h1 = 7, a8 = 56։
    public static int Index(int stm, int wk, int bk, int x) => ((stm * 64 + wk) * 64 + bk) * 64 + x;

    // Ամենաերկար հաղթանակը (կիսաքայլերով), երբ քայլում է սպիտակը։
    public int LongestWhiteWin()
    {
        int longest = 0;
        for (int index = 0; index < Size / 2; index++)
        {
            if (_score[index] > 0)
                longest = Math.Max(longest, Mate - _score[index]);
        }

        return longest;
    }

    // ---------------------------------------------------------------
    // Դիրքի վերլուծություն
    // ---------------------------------------------------------------

    public sealed record MoveResult(string Move, int Score)
    {
        // Արդյունքը քայլողի տեսանկյունից. 1՝ հաղթանակ, 0՝ ոչ-ոքի, -1՝ պարտություն։
        public int Outcome => Math.Sign(Score);

        public override string ToString() =>
            $"{Move}:{(Score > 0 ? $"W{Mate - Score}" : Score < 0 ? $"L{Mate + Score}" : "D")}";
    }

    // Դիրքի (FEN) բոլոր քայլերը՝ ամեն մեկի արդյունքով (քայլողի տեսանկյունից), լավագույնից։
    public static IReadOnlyList<MoveResult> Analyze(string fen)
    {
        (EndgameTable table, bool mirror, int stm, int wk, int bk, int x) = Locate(fen);

        var results = new List<MoveResult>();
        foreach (Successor successor in table.Successors(stm, wk, bk, x))
        {
            int value = successor.External ?? table._score[successor.Index];
            int score = -value;
            string from = Name(mirror ? Flip(successor.From) : successor.From);
            string to = Name(mirror ? Flip(successor.To) : successor.To);
            results.Add(new MoveResult(from + to + successor.Promotion, score > 0 ? score - 1 : score < 0 ? score + 1 : 0));
        }

        return [.. results.OrderByDescending(result => result.Score)];
    }

    // Դիրքի գնահատականը քայլողի տեսանկյունից (Mate - n, 0 կամ -(Mate - n))։
    public static int Evaluate(string fen)
    {
        (EndgameTable table, _, int stm, int wk, int bk, int x) = Locate(fen);
        return table._score[Index(stm, wk, bk, x)];
    }

    // Արդյոք դիրքը կա աղյուսակներում (K+Q/R/P ընդդեմ K, կամ K+Q ընդդեմ K+P, որտեղ զինվորը 7-րդ շարքում է)։
    public static bool Covers(string fen)
    {
        try
        {
            Locate(fen);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static (EndgameTable Table, bool Mirror, int Stm, int Wk, int Bk, int X) Locate(string fen)
    {
        FenPosition position = FenNotation.ParsePosition(fen);
        var others = new List<(int Square, Piece Piece)>();
        int whiteKing = -1, blackKing = -1;

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (position.Board[row, col] is not { } piece)
                    continue;

                int square = (7 - row) * 8 + col;
                if (piece.Type == PieceType.King)
                {
                    if (piece.Color == PieceColor.White) whiteKing = square; else blackKing = square;
                }
                else
                {
                    others.Add((square, piece));
                }
            }
        }

        if (whiteKing < 0 || blackKing < 0 || others.Count is not (1 or 2))
            throw new ArgumentException($"Not a supported endgame: {fen}");

        // Ուժեղ կողմը՝ նա, ով ունի թագուհի/նավակ (կամ միակ զինվորը)։
        (int Square, Piece Piece) strong = others.OrderByDescending(other => other.Piece.Type == PieceType.Pawn ? 0 : 1).First();
        bool mirror = strong.Piece.Color == PieceColor.Black;
        int stm = position.ActiveTurn == PieceColor.White ? 0 : 1;
        int wk = whiteKing, bk = blackKing, x = strong.Square;
        if (mirror)
        {
            (wk, bk) = (Flip(blackKing), Flip(whiteKing));
            x = Flip(x);
            stm = 1 - stm;
        }

        EndgameTable table;
        if (others.Count == 1)
        {
            table = strong.Piece.Type switch
            {
                PieceType.Queen => Kqk,
                PieceType.Rook => Krk,
                PieceType.Pawn => Kpk,
                _ => throw new ArgumentException($"Unsupported piece {strong.Piece.Type}: {fen}"),
            };
        }
        else
        {
            (int Square, Piece Piece) weak = others.First(other => other != strong);
            int pawn = mirror ? Flip(weak.Square) : weak.Square;
            if (strong.Piece.Type != PieceType.Queen || weak.Piece.Type != PieceType.Pawn ||
                weak.Piece.Color == strong.Piece.Color || pawn is < 8 or >= 16)
                throw new ArgumentException($"Not a supported endgame: {fen}");

            table = Kqkp(pawn);
        }

        if (!table.IsValid(stm, wk, bk, x))
            throw new ArgumentException($"Illegal position: {fen}");

        return (table, mirror, stm, wk, bk, x);
    }

    private static int Flip(int square) => (7 - (square >> 3)) * 8 + (square & 7);

    private static string Name(int square) => $"{(char)('a' + (square & 7))}{(square >> 3) + 1}";

    // ---------------------------------------------------------------
    // Լուծում
    // ---------------------------------------------------------------

    private void Solve()
    {
        // Ամեն դիրքի հաջորդ դիրքերը՝ CSR ձևով (offsets + codes). code >= 0՝ այս աղյուսակի ինդեքս,
        // code < 0՝ արտաքին արդյունք (ոչ-ոքի կամ այլ աղյուսակի գնահատական)։
        var offsets = new int[Size + 1];
        var flat = new List<int>(Size * 8);
        var valid = new bool[Size];
        int maxExternal = 0;

        for (int index = 0; index < Size; index++)
        {
            offsets[index] = flat.Count;
            int x = index & 63, bk = (index >> 6) & 63, wk = (index >> 12) & 63, stm = index >> 18;
            if (!IsValid(stm, wk, bk, x))
                continue;

            valid[index] = true;
            int count = 0;
            foreach (Successor successor in Successors(stm, wk, bk, x))
            {
                count++;
                if (successor.External is { } external)
                {
                    flat.Add(-(external + ExternalBase));
                    if (external != 0)
                        maxExternal = Math.Max(maxExternal, Mate - Math.Abs(external));
                }
                else
                {
                    flat.Add(successor.Index);
                }
            }

            if (count == 0)
                _score[index] = InCheck(stm, wk, bk, x) ? -Mate : 0;
        }

        offsets[Size] = flat.Count;
        int[] codes = [.. flat];

        // n կիսաքայլում լուծվող դիրքը միշտ ունի n-1-ում լուծված հաջորդ դիրք (կամ արտաքին արդյունք n-1),
        // ուստի կանգ ենք առնում, երբ երկուսն էլ սպառված են։
        int lastChange = 0;
        for (int n = 1; n <= Math.Max(lastChange, maxExternal) + 1; n++)
        {
            int winScore = Mate - n, lossOfOpponent = -(Mate - (n - 1));
            var resolved = new List<(int Index, int Score)>();

            for (int index = 0; index < Size; index++)
            {
                if (!valid[index] || _score[index] != Unknown)
                    continue;

                bool win = false, allOpponentWins = true;
                int longest = 0;
                for (int i = offsets[index]; i < offsets[index + 1]; i++)
                {
                    int code = codes[i];
                    int value = code >= 0 ? _score[code] : -code - ExternalBase;
                    if (value == Unknown) { allOpponentWins = false; continue; }
                    if (value == lossOfOpponent) { win = true; break; }
                    if (value <= 0) { allOpponentWins = false; continue; }
                    longest = Math.Max(longest, Mate - value);
                }

                if (win)
                    resolved.Add((index, winScore));
                else if (allOpponentWins && longest == n - 1)
                    resolved.Add((index, -winScore));
            }

            // Ամբողջ կիսաքայլից հետո, որ նույն n-ում արդյունքները իրար վրա չազդեն։
            foreach ((int index, int score) in resolved)
                _score[index] = score;

            if (resolved.Count > 0)
                lastChange = n;
        }

        for (int index = 0; index < Size; index++)
        {
            if (valid[index] && _score[index] == Unknown)
                _score[index] = 0;
        }
    }

    // ---------------------------------------------------------------
    // Կանոններ
    // ---------------------------------------------------------------

    private readonly record struct Successor(int From, int To, string Promotion, int Index, int? External);

    private bool IsValid(int stm, int wk, int bk, int x)
    {
        if (wk == bk || x == wk || x == bk || Adjacent(wk, bk))
            return false;
        if (_extra == Extra.Pawn && (x < 8 || x >= 56))
            return false;
        if (_extra == Extra.QueenVsPawn && (_pawn == wk || _pawn == bk || _pawn == x))
            return false;

        // Քայլողի հակառակորդը չի կարող շախի տակ լինել։
        return stm == 0
            ? !Attacks(x, bk, wk)
            : _extra != Extra.QueenVsPawn || !PawnAttacks(wk);
    }

    private bool InCheck(int stm, int wk, int bk, int x) =>
        stm == 1 ? Attacks(x, bk, wk) : _extra == Extra.QueenVsPawn && PawnAttacks(wk);

    private IEnumerable<Successor> Successors(int stm, int wk, int bk, int x) =>
        stm == 0 ? WhiteMoves(wk, bk, x) : BlackMoves(wk, bk, x);

    private IEnumerable<Successor> WhiteMoves(int wk, int bk, int x)
    {
        bool inCheck = _extra == Extra.QueenVsPawn && PawnAttacks(wk);

        foreach (int to in KingTargets(wk))
        {
            if (to == x || to == bk || Adjacent(to, bk))
                continue;

            if (_extra == Extra.QueenVsPawn)
            {
                if (PawnAttacks(to))
                    continue;
                if (to == _pawn)
                {
                    // Արքան վերցնում է զինվորին՝ KQK, սևի քայլը։
                    yield return new Successor(wk, to, "", 0, Kqk._score[Index(1, to, bk, x)]);
                    continue;
                }
            }

            yield return new Successor(wk, to, "", Index(1, to, bk, x), null);
        }

        if (_extra == Extra.Pawn)
        {
            foreach (Successor successor in PawnMoves(wk, bk, x))
                yield return successor;

            yield break;
        }

        foreach (int to in SliderTargets(x, wk, bk))
        {
            if (to == _pawn)
                yield return new Successor(x, to, "", 0, Kqk._score[Index(1, wk, bk, to)]);
            else if (!inCheck)   // զինվորի շախից թագուհին չի կարող փակել, միայն վերցնել
                yield return new Successor(x, to, "", Index(1, wk, bk, to), null);
        }
    }

    private IEnumerable<Successor> BlackMoves(int wk, int bk, int x)
    {
        foreach (int to in KingTargets(bk))
        {
            if (to == wk || to == _pawn || Adjacent(to, wk))
                continue;

            if (to == x)
            {
                // Սև արքան վերցնում է անպաշտպան խաղաքարը. արքա ընդդեմ արքայի (ոչ-ոքի),
                // իսկ KQKP-ում մնում է սև զինվորը՝ KPK (հայելային. սևը դառնում է «սպիտակ», քայլում է մեր սպիտակը)։
                int? value = _extra == Extra.QueenVsPawn ? Kpk._score[Index(1, Flip(to), Flip(wk), Flip(_pawn))] : 0;
                yield return new Successor(bk, to, "", 0, value);
                continue;
            }

            if (!Attacks(x, to, wk))
                yield return new Successor(bk, to, "", Index(0, wk, to, x), null);
        }

        if (_extra != Extra.QueenVsPawn)
            yield break;

        // Սև զինվորը 2-րդ շարքից փոխակերպվում է (առաջ կամ վերցնելով թագուհուն)։
        int file = _pawn & 7;
        int forward = _pawn - 8;

        // Առաջ քայլը օրինական է, եթե դրանից հետո թագուհին սև արքային շախ չի տալիս (զինվորը կապված չէ, կամ
        // նոր խաղաքարը փակում է շախի գիծը)։ Թագուհուն վերցնելը միշտ օրինական է՝ այլ հարձակվող չկա։
        if (forward != wk && forward != bk && forward != x && !SlidesTo(x, bk, wk, forward))
        {
            foreach (string piece in (string[])["q", "r", "b", "n"])
                yield return new Successor(_pawn, forward, piece, 0, AfterQuietPromotion(wk, bk, x, forward));
        }

        foreach (int target in (int[])[file > 0 ? _pawn - 9 : -1, file < 7 ? _pawn - 7 : -1])
        {
            if (target != x)
                continue;

            // Վերցնում է թագուհուն և փոխակերպվում. սպիտակի մոտ մնում է միայն արքան (հայելային KQK/KRK)։
            int mirrored = Index(1, Flip(bk), Flip(wk), Flip(target));
            yield return new Successor(_pawn, target, "q", 0, Kqk._score[mirrored]);
            yield return new Successor(_pawn, target, "r", 0, Krk._score[mirrored]);
            yield return new Successor(_pawn, target, "b", 0, 0);
            yield return new Successor(_pawn, target, "n", 0, 0);
        }
    }

    // Սևը փոխակերպվեց promoted վանդակում (թագուհին մնաց)։ Մոտարկում. եթե սպիտակը անմիջապես վերցնում է
    // նոր խաղաքարը (թագուհով կամ արքայով, և այն պաշտպանված չէ)՝ KQK, հակառակ դեպքում՝ ոչ-ոքի։
    private int AfterQuietPromotion(int wk, int bk, int x, int promoted)
    {
        if (Adjacent(promoted, bk))
            return 0;

        int best = 0;
        if (QueenReaches(x, promoted, wk, bk))
            best = Math.Max(best, OneMoveLater(Kqk._score[Index(1, wk, bk, promoted)]));
        if (Adjacent(wk, promoted))
            best = Math.Max(best, OneMoveLater(Kqk._score[Index(1, promoted, bk, x)]));

        return best;
    }

    // Հաջորդ դիրքի (հակառակորդի քայլ) գնահատականից՝ այս դիրքի գնահատականը։
    private static int OneMoveLater(int value) => value < 0 ? -value - 1 : value > 0 ? -value + 1 : 0;

    private IEnumerable<Successor> PawnMoves(int wk, int bk, int x)
    {
        int one = x + 8;
        if (one == wk || one == bk)
            yield break;

        if (one >= 56)
        {
            yield return new Successor(x, one, "q", 0, Kqk._score[Index(1, wk, bk, one)]);
            yield return new Successor(x, one, "r", 0, Krk._score[Index(1, wk, bk, one)]);
            yield return new Successor(x, one, "b", 0, 0);
            yield return new Successor(x, one, "n", 0, 0);
            yield break;
        }

        yield return new Successor(x, one, "", Index(1, wk, bk, one), null);

        int two = x + 16;
        if (x < 16 && two != wk && two != bk)
            yield return new Successor(x, two, "", Index(1, wk, bk, two), null);
    }

    // Սև զինվորը հարձակվում է վանդակի վրա (անկյունագծով ներքև)։
    private bool PawnAttacks(int square)
    {
        int file = _pawn & 7;
        return (file > 0 && square == _pawn - 9) || (file < 7 && square == _pawn - 7);
    }

    // Արդյոք x-ի սպիտակ խաղաքարը հարձակվում է target-ի վրա։ Գիծը փակում են սպիտակ արքան և սև զինվորը.
    // սև արքային չենք հաշվում (նա է քայլում կամ հենց target-ն է)։
    private bool Attacks(int x, int target, int wk)
    {
        if (_extra == Extra.Pawn)
        {
            int file = x & 7;
            return (file > 0 && target == x + 7) || (file < 7 && target == x + 9);
        }

        return SlidesTo(x, target, wk, _pawn);
    }

    private bool QueenReaches(int x, int target, int wk, int bk) => SlidesTo(x, target, wk, bk);

    private bool SlidesTo(int x, int target, int blockerA, int blockerB)
    {
        int dx = (target & 7) - (x & 7), dy = (target >> 3) - (x >> 3);
        bool straight = dx == 0 || dy == 0;
        bool diagonal = Math.Abs(dx) == Math.Abs(dy);
        if ((dx == 0 && dy == 0) || !(straight || (_extra != Extra.Rook && diagonal)))
            return false;

        int step = Math.Sign(dy) * 8 + Math.Sign(dx);
        for (int square = x + step; ; square += step)
        {
            if (square == target)
                return true;
            if (square == blockerA || square == blockerB)
                return false;
        }
    }

    // Թագուհու/նավակի քայլերը. կանգ է առնում արքաների վրա, իսկ սև զինվորին կարող է վերցնել։
    private IEnumerable<int> SliderTargets(int x, int wk, int bk)
    {
        int[] directions = _extra == Extra.Rook
            ? [1, -1, 8, -8]
            : [1, -1, 8, -8, 9, 7, -7, -9];

        foreach (int direction in directions)
        {
            int stepX = direction is 1 or 9 or -7 ? 1 : direction is -1 or 7 or -9 ? -1 : 0;
            int square = x;
            while (true)
            {
                int file = square & 7;
                if ((stepX == 1 && file == 7) || (stepX == -1 && file == 0))
                    break;

                square += direction;
                if (square < 0 || square >= 64 || square == wk || square == bk)
                    break;

                yield return square;
                if (square == _pawn)
                    break;
            }
        }
    }

    private static IEnumerable<int> KingTargets(int square)
    {
        int file = square & 7, rank = square >> 3;
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if ((dx != 0 || dy != 0) && file + dx is >= 0 and < 8 && rank + dy is >= 0 and < 8)
                    yield return (rank + dy) * 8 + file + dx;
            }
        }
    }

    private static bool Adjacent(int a, int b) =>
        Math.Abs((a & 7) - (b & 7)) <= 1 && Math.Abs((a >> 3) - (b >> 3)) <= 1;
}
