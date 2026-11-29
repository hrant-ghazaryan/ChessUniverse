using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Intro;

namespace ChessUniverse.Mobile.Controls;

// Տախտակ, որը անվերջ ցույց է տալիս IntroMates-ի դիրքերը.
// ամեն դիրքում կատարվում է մատ տվող քայլը, արքայի վանդակը կարմրում է, և անցնում ենք հաջորդին։
//
// Կառուցվածքը երկու շերտ է, դրված իրար վրա նույն Grid-ի մեջ.
//   1) _squares — 64 վանդակները. երբեք չեն շարժվում (դրա համար տախտակը չի «դղրդում»);
//   2) _pieces  — խաղաքարերը և կարմիր նշանը. միայն այս շերտն է մարում/հայտնվում։
//
// Գույները միշտ «Տիեզերք» թեմայի են. մեկնարկային էջը ապրանքանիշի մաս է և չի կախված կարգավորումներից։
public sealed class MateMontageView : ContentView
{
    private static readonly Color LightSquare = Color.FromArgb("#CECBF6");
    private static readonly Color DarkSquare = Color.FromArgb("#534AB7");
    private static readonly Color MateSquare = Color.FromArgb("#E24B4A");

    // Ժամանակները միլիվայրկյաններով. նույնն են, ինչ նախադիտման մեջ։
    private const uint FadeInMs = 60;
    private const int HoldBeforeMoveMs = 110;
    private const uint MoveMs = 130;
    private const int HoldOnMateMs = 200;
    private const uint FadeOutMs = 70;

    private readonly Grid _squares = CreateEightByEightGrid();
    private readonly Grid _pieces = CreateEightByEightGrid();
    private readonly BoxView _mateMark = new() { Color = MateSquare, Opacity = 0 };

    // Վանդակ → այդ վանդակի խաղաքարի View-ը։ Պետք է, որ գտնենք՝ որ խաղաքարն ենք շարժում։
    private readonly Dictionary<(int Row, int Col), View> _pieceViews = [];

    private CancellationTokenSource? _cts;

    public MateMontageView()
    {
        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                var square = new BoxView { Color = (row + col) % 2 == 0 ? LightSquare : DarkSquare };
                _squares.Add(square, col, row);
            }
        }

        _pieces.Opacity = 0;
        _pieces.InputTransparent = true;

        Content = new Grid { Children = { _squares, _pieces } };
    }

    // Տախտակը միշտ քառակուսի է. բարձրությունը հավասարեցնում ենք լայնությանը։
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        if (width > 0 && Math.Abs(HeightRequest - width) > 0.5)
            HeightRequest = width;
    }

    public void Start()
    {
        Stop();
        _cts = new CancellationTokenSource();
        _ = RunAsync(_cts.Token);   // «fire and forget». ցիկլը աշխատում է, մինչև Stop()
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    private async Task RunAsync(CancellationToken token)
    {
        try
        {
            // Սպասում ենք, մինչև տախտակը չափ ստանա (layout), այլապես վանդակի չափը կլինի 0։
            while (_pieces.Width <= 0)
                await Task.Delay(16, token);

            while (true)
            {
                foreach (IntroMate mate in IntroMates.All)
                    await ShowMateAsync(mate, token);
            }
        }
        catch (OperationCanceledException)
        {
            // Stop()-ը կանչվեց. նորմալ ավարտ։
        }
    }

    private async Task ShowMateAsync(IntroMate mate, CancellationToken token)
    {
        FenPosition position = FenNotation.ParsePosition(mate.Fen);
        MoveInfo move = mate.Move;

        DrawPieces(position.Board);
        await _pieces.FadeToAsync(1, FadeInMs);
        await Task.Delay(HoldBeforeMoveMs, token);

        PiecePosition from = move.Start!;
        PiecePosition to = move.Target!;
        View mover = _pieceViews[(from.Row, from.Col)];
        _pieceViews.TryGetValue((to.Row, to.Col), out View? captured);

        // TranslateTo-ն տեղաշարժում է View-ը պիքսելներով՝ առանց Grid-ի բջիջը փոխելու։
        double cell = _pieces.Width / 8;
        mover.ZIndex = 1;   // շարժվող խաղաքարը միշտ վերցվողի վրայից անցնի
        await mover.TranslateToAsync((to.Col - from.Col) * cell, (to.Row - from.Row) * cell, MoveMs, Easing.CubicInOut);

        if (captured is not null)
            captured.IsVisible = false;

        // Մատի մեջ է այն կողմի արքան, որը քայլ չէր անում։
        PiecePosition king = FindKing(position.Board, ChessRules.Opposite(position.ActiveTurn));
        Grid.SetRow(_mateMark, king.Row);
        Grid.SetColumn(_mateMark, king.Col);
        _mateMark.Opacity = 0.85;

        await Task.Delay(HoldOnMateMs, token);
        await _pieces.FadeToAsync(0, FadeOutMs);
        _mateMark.Opacity = 0;
    }

    private void DrawPieces(ChessBoard board)
    {
        _pieces.Children.Clear();
        _pieceViews.Clear();
        _pieces.Add(_mateMark);   // առաջինը ավելացվածը ներքևում է՝ խաղաքարերի տակ

        double cell = Math.Max(_pieces.Width / 8, 16);

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (board[row, col] is not Piece piece)
                    continue;

                View view = PieceViews.Create(piece.Type, piece.Color, cell);
                _pieces.Add(view, col, row);
                _pieceViews[(row, col)] = view;
            }
        }
    }

    private static PiecePosition FindKing(ChessBoard board, PieceColor color)
    {
        for (int row = 0; row < 8; row++)
            for (int col = 0; col < 8; col++)
                if (board[row, col] is { Type: PieceType.King } king && king.Color == color)
                    return new PiecePosition(row, col);

        throw new InvalidOperationException($"No {color} king on the board.");
    }

    private static Grid CreateEightByEightGrid()
    {
        var grid = new Grid { RowSpacing = 0, ColumnSpacing = 0 };

        for (int i = 0; i < 8; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        return grid;
    }
}
