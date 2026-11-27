using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Controls;

// Խնդրի տախտակը։ Ինքը ոչինչ չգիտի շախմատի կանոնների մասին. միայն նկարում է և
// հայտնում, թե ինչ արեց խաղացողը (իրադարձություններով)։ Որոշումները կայացնում է էջը։
//
// Չորս շերտ իրար վրա.
//   _squares — վանդակներ և կոորդինատներ. ընդունում են հպումները (SquareTapped);
//   _marks   — նշումներ (ընտրություն, կետեր, վերջին քայլ, օգնություն, սխալ, մատ). հպում չեն ընդունում;
//   _pieces  — խաղաքարեր. ընդունում են հպում և քաշում (DragStarted, PieceDropped);
//   _drag    — քաշվող խաղաքարի պատճենը («ուրվական»), որը շարժվում է մատի հետ։
//
// Նշումները և խաղաքարերը թարմացվում են առանձին (SetMarks / SetPieces). այդպես, երբ խաղացողը
// սկսում է քաշել, կետերը երևում են, իսկ քաշվող խաղաքարի View-ը չի վերաստեղծվում։
public sealed class PuzzleBoardView : ContentView
{
    private const uint SlideMs = 200;

    // Քաշելիս խաղաքարը բարձրանում է մատից վեր (վանդակի այս մասով), որ մատը չծածկի այն։
    private const double LiftCells = 0.85;
    private const double DragScale = 1.35;
    private const uint LiftMs = 90;

    // Եթե մատը շարժվել է սրանից քիչ (վանդակի մասով), քաշումը համարվում է պատահական (հպման ժամանակ
    // մատը մի փոքր սահեց), և ընտրությունը մնում է, ինչպես սովորական հպման դեպքում։
    private const double DragCancelThreshold = 0.35;

    private static readonly Color DotColor = Color.FromRgba(0, 0, 0, 0.25);
    private static readonly Color WrongColor = Color.FromArgb("#E24B4A");
    private static readonly Color HintColor = Color.FromArgb("#FAC775");
    private static readonly Color CorrectColor = Color.FromArgb("#5DCAA5");

    private readonly Grid _squares = CreateGrid();
    private readonly Grid _marks = CreateGrid();
    private readonly Grid _pieces = CreateGrid();
    private readonly Grid _drag = CreateGrid();   // քաշվող խաղաքարի պատճենը. ամենավերևում
    private readonly Dictionary<(int Row, int Col), View> _pieceViews = [];

    private BoardTheme _theme = BoardThemes.Default;
    private bool _flipped;
    private ChessBoard? _board;
    private BoardMarks _currentMarks = BoardMarks.None;
    private double _drawnWidth;

    public event EventHandler<PiecePosition>? SquareTapped;
    public event EventHandler<PiecePosition>? DragStarted;
    public event EventHandler<(PiecePosition From, PiecePosition To)>? PieceDropped;

    // Խաղաքարը քաշեցին և բաց թողեցին իր իսկ վանդակում (կամ տախտակից դուրս). էջը հանում է ընտրությունը։
    public event EventHandler<PiecePosition>? DragCanceled;

    // Էջը որոշում է, թե որ խաղաքարերը կարելի է քաշել (միայն խաղացողինը)։
    // Predicate<T>-ն պատրաստի delegate է. ֆունկցիա, որը ստանում է T և վերադարձնում bool։
    public Predicate<PiecePosition>? CanDrag { get; set; }

    public PuzzleBoardView()
    {
        _marks.InputTransparent = true;
        _drag.InputTransparent = true;

        // Խաղաքարերի շերտը ինքը հպում չի «կլանում» (դատարկ վանդակների հպումները անցնում են
        // ներքևի շերտին), բայց իր երեխաները՝ խաղաքարերը, հպում ընդունում են։
        _pieces.InputTransparent = true;
        _pieces.CascadeInputTransparent = false;

        Content = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            Content = new Grid { Children = { _squares, _marks, _pieces, _drag } },
        };
    }

    private double Cell => Width / 8;

    public void Configure(BoardTheme theme, bool flipped)
    {
        _theme = theme;
        _flipped = flipped;
        RedrawAll();
    }

    public void SetPieces(ChessBoard board)
    {
        _board = board;
        RedrawPieces();
    }

    public void SetMarks(BoardMarks marks)
    {
        _currentMarks = marks;
        RedrawMarks();
    }

    // Խաղաքարը սահում է from-ից to։ Տախտակի վիճակը չի փոխվում. դա անում է SetPieces-ը հետո։
    public async Task SlideAsync(PiecePosition from, PiecePosition to)
    {
        if (!_pieceViews.TryGetValue((from.Row, from.Col), out View? view))
            return;

        var (fromRow, fromCol) = ToDisplay(from);
        var (toRow, toCol) = ToDisplay(to);

        view.ZIndex = 10;
        await view.TranslateTo((toCol - fromCol) * Cell, (toRow - fromRow) * Cell, SlideMs, Easing.CubicOut);
    }

    // Խաղաքարը վերադառնում է իր վանդակ (սխալ քայլից կամ անհաջող քաշումից հետո)։
    public async Task SlideBackAsync(PiecePosition from)
    {
        if (!_pieceViews.TryGetValue((from.Row, from.Col), out View? view))
            return;

        view.Scale = 1;
        await view.TranslateTo(0, 0, SlideMs, Easing.CubicOut);
        view.ZIndex = 0;
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        if (width > 0 && Math.Abs(HeightRequest - width) > 0.5)
            HeightRequest = width;

        if (width > 0 && Math.Abs(width - _drawnWidth) > 0.5)
        {
            _drawnWidth = width;
            RedrawAll();
        }
    }

    private void RedrawAll()
    {
        RedrawSquares();
        RedrawMarks();
        RedrawPieces();
    }

    // Տրամաբանական վանդակ → էկրանի վանդակ։ Շրջված տախտակի դեպքում (սևերով) 180° պտույտ։
    private (int Row, int Col) ToDisplay(PiecePosition position) =>
        _flipped ? (7 - position.Row, 7 - position.Col) : (position.Row, position.Col);

    private PiecePosition FromDisplay(int row, int col) =>
        _flipped ? new PiecePosition(7 - row, 7 - col) : new PiecePosition(row, col);

    private void AddAt(Grid grid, View view, PiecePosition position)
    {
        var (row, col) = ToDisplay(position);
        grid.Add(view, col, row);
    }

    private void RedrawSquares()
    {
        if (Width <= 0)
            return;

        _squares.Children.Clear();

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                var position = new PiecePosition(row, col);
                bool light = (row + col) % 2 == 0;

                var square = new BoxView { Color = light ? _theme.Light : _theme.Dark };
                var tap = new TapGestureRecognizer();
                tap.Tapped += (_, _) => SquareTapped?.Invoke(this, position);
                square.GestureRecognizers.Add(tap);
                AddAt(_squares, square, position);

                var (displayRow, displayCol) = ToDisplay(position);
                Color coordinateColor = light ? _theme.Dark : _theme.Light;

                if (displayRow == 7)
                    AddAt(_squares, Coordinate(((char)('a' + col)).ToString(), coordinateColor,
                        LayoutOptions.End, LayoutOptions.End), position);

                if (displayCol == 0)
                    AddAt(_squares, Coordinate((8 - row).ToString(), coordinateColor,
                        LayoutOptions.Start, LayoutOptions.Start), position);
            }
        }
    }

    private void RedrawMarks()
    {
        if (Width <= 0)
            return;

        _marks.Children.Clear();
        BoardMarks marks = _currentMarks;

        if (marks.LastMove is { } last)
        {
            AddAt(_marks, Tint(_theme.Highlight, 0.35), last.From);
            AddAt(_marks, Tint(_theme.Highlight, 0.35), last.To);
        }

        if (marks.Selected is { } selected)
            AddAt(_marks, Tint(_theme.Highlight, 0.75), selected);

        if (marks.Wrong is { } wrong)
            AddAt(_marks, Tint(WrongColor, 0.85), wrong);

        if (marks.Mate is { } mate)
            AddAt(_marks, Tint(WrongColor, 0.85), mate);

        if (marks.Correct is { } correct)
            AddAt(_marks, Tint(CorrectColor, 0.8), correct);

        if (marks.Zone.Count > 0)
            AddZone(marks.Zone);

        if (marks.HintPiece is { } hintPiece)
        {
            AddAt(_marks, new Border
            {
                Stroke = HintColor,
                StrokeThickness = 3,
                StrokeShape = new RoundRectangle { CornerRadius = 4 },
                BackgroundColor = Colors.Transparent,
            }, hintPiece);
        }

        foreach (PiecePosition target in marks.Targets)
            AddAt(_marks, _board?[target] is null ? Dot() : CaptureRing(), target);

        if (marks.HintArrow is { } arrow)
            AddArrow(arrow.From, arrow.To);
    }

    private void RedrawPieces()
    {
        if (Width <= 0 || _board is null)
            return;

        _pieces.Children.Clear();
        _drag.Children.Clear();
        _pieceViews.Clear();

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (_board[row, col] is not Piece piece)
                    continue;

                var position = new PiecePosition(row, col);
                View view = CreateInteractivePiece(piece, position);
                if (PiecesHidden)
                {
                    view.Opacity = 0;
                    view.Scale = 0;
                }

                AddAt(_pieces, view, position);
                _pieceViews[(row, col)] = view;
            }
        }
    }

    // Խաղաքար, որը կարելի է հպել կամ քաշել։ Նկարը (PieceViews) ինքը հպում չի ընդունում,
    // դրա համար այն դնում ենք թափանցիկ ContentView-ի մեջ, որին կցում ենք ժեստերը։
    //
    // Քաշելը «ուրվականով» է. ժեստը կցված է holder-ին, որը քաշելու ընթացքում ՉԻ շարժվում,
    // իսկ մատի տակ շարժվում է խաղաքարի պատճենը (_dragLayer շերտում)։
    // Ինչու. Android-ում TotalX/Y-ը հաշվվում է այն View-ի նկատմամբ, որին կցված է ժեստը։
    // Եթե այդ View-ը ինքն էլ շարժվի, ամեն նոր արժեք հաշվվում է արդեն տեղաշարժված դիրքից,
    // և խաղաքարը «թռչկոտում» է կամ հայտնվում սխալ վանդակում։ Անշարժ View-ի դեպքում
    // TotalX/Y-ը միշտ մատի իսկական շեղումն է սկզբից, բոլոր հարթակներում նույն ձևով։
    private View CreateInteractivePiece(Piece piece, PiecePosition position)
    {
        var holder = new ContentView
        {
            BackgroundColor = Colors.Transparent,
            Content = PieceViews.Create(piece.Type, piece.Color, Cell),
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => SquareTapped?.Invoke(this, position);
        holder.GestureRecognizers.Add(tap);

        View? ghost = null;
        Border? hover = null;
        double lastX = 0, lastY = 0, farthest = 0;

        var pan = new PanGestureRecognizer();
        pan.PanUpdated += (_, e) =>
        {
            switch (e.StatusType)
            {
                case GestureStatus.Started:
                    // Հակառակորդի խաղաքարը չի քաշվում (որոշում է էջը CanDrag-ով)։
                    if (CanDrag is { } canDrag && !canDrag(position))
                        return;

                    lastX = lastY = farthest = 0;
                    hover = CreateHover();
                    ghost = CreateGhost(piece, position);
                    holder.Opacity = 0.3;
                    DragStarted?.Invoke(this, position);
                    break;

                case GestureStatus.Running when ghost is not null:
                    lastX = e.TotalX;
                    lastY = e.TotalY;
                    farthest = Math.Max(farthest, Math.Sqrt(lastX * lastX + lastY * lastY));

                    // Բարձրացման անիմացիան դեռ կարող է ընթանալ. կանգնեցնում ենք, որ այն չվիճի մատի հետ։
                    ghost.CancelAnimations();
                    ghost.TranslationX = lastX;
                    ghost.TranslationY = lastY - LiftCells * Cell;
                    MoveHover(hover, position, lastX, lastY, farthest);
                    break;

                // Completed-ի ժամանակ Android-ը TotalX/Y = 0 է ուղարկում, դրա համար
                // օգտագործում ենք Running-ի վերջին արժեքները։
                case GestureStatus.Completed or GestureStatus.Canceled when ghost is not null:
                    _drag.Remove(ghost);
                    if (hover is not null)
                        _drag.Remove(hover);
                    ghost = null;
                    hover = null;
                    holder.Opacity = 1;
                    OnDropped(position, holder, lastX, lastY, farthest);
                    break;
            }
        };
        holder.GestureRecognizers.Add(pan);

        return holder;
    }

    // Մատի հետ շարժվող պատճենը. մեծացված և բարձրացված մատից վեր, որ մատը չծածկի այն։
    // Բարձրանում է կարճ անիմացիայով, որ պարզ լինի, թե որ խաղաքարն է «վերցվել»։
    private View CreateGhost(Piece piece, PiecePosition position)
    {
        var ghost = new ContentView
        {
            Content = PieceViews.Create(piece.Type, piece.Color, Cell),
            Scale = DragScale,
            InputTransparent = true,
        };
        AddAt(_drag, ghost, position);
        _ = ghost.TranslateToAsync(0, -LiftCells * Cell, LiftMs, Easing.CubicOut);
        return ghost;
    }

    // Վանդակը, որի վրա է բարձրացված խաղաքարը (այնտեղ այն կիջնի)։ Ավելացվում է ուրվականից առաջ,
    // որ լինի նրա տակ։
    private Border CreateHover()
    {
        var hover = new Border
        {
            Stroke = _theme.Highlight,
            StrokeThickness = Math.Max(Cell * 0.07, 2),
            BackgroundColor = _theme.Highlight.WithAlpha(0.35f),
            InputTransparent = true,
            IsVisible = false,
        };
        _drag.Add(hover);
        return hover;
    }

    // Էկրանի վանդակը, որի վրա է բարձրացված խաղաքարի կենտրոնը (մատից LiftCells վեր)։ Խաղաքարն իջնում է
    // հենց այնտեղ, որտեղ երևում է։ Բացառություն. եթե մատը դեռ համարյա չի շարժվել, վանդակը սկզբնականն է,
    // այլապես պարզապես վերցնել-բաց թողնելը խաղաքարը կտաներ մեկ վանդակ վեր։
    // null՝ տախտակից դուրս։
    private (int Row, int Col)? DropCell(PiecePosition from, double offsetX, double offsetY, double farthest)
    {
        var (row, col) = ToDisplay(from);
        if (farthest < DragCancelThreshold * Cell)
            return (row, col);

        int targetRow = row + (int)Math.Round((offsetY - LiftCells * Cell) / Cell);
        int targetCol = col + (int)Math.Round(offsetX / Cell);
        return targetRow is >= 0 and < 8 && targetCol is >= 0 and < 8 ? (targetRow, targetCol) : null;
    }

    private void MoveHover(Border? hover, PiecePosition from, double offsetX, double offsetY, double farthest)
    {
        if (hover is null)
            return;

        (int Row, int Col)? cell = DropCell(from, offsetX, offsetY, farthest);
        bool show = cell is { } target && target != ToDisplay(from);

        hover.IsVisible = show;
        if (show && (Grid.GetRow(hover) != cell!.Value.Row || Grid.GetColumn(hover) != cell.Value.Col))
        {
            Grid.SetRow(hover, cell.Value.Row);
            Grid.SetColumn(hover, cell.Value.Col);
        }
    }

    // Քաշումն ավարտվեց. խաղաքարն իջնում է այն վանդակում, որտեղ երևում էր (DropCell)։
    private void OnDropped(PiecePosition from, View holder, double offsetX, double offsetY, double farthest)
    {
        var (row, col) = ToDisplay(from);
        (int Row, int Col)? cell = DropCell(from, offsetX, offsetY, farthest);
        PiecePosition? target = cell is { } c ? FromDisplay(c.Row, c.Col) : null;

        // Նույն վանդակում (կամ տախտակից դուրս) բաց թողնելը.
        //   - եթե մատը իսկապես քաշել էր խաղաքարը, հետո վերադարձրեց → ընտրությունը հանվում է (կետերն անհետանում են);
        //   - եթե մատը համարյա չէր շարժվել (հպման ժամանակ մի փոքր սահեց) → սովորական հպում, ընտրությունը մնում է։
        if (target is null || target.Equals(from))
        {
            if (farthest >= DragCancelThreshold * Cell)
                DragCanceled?.Invoke(this, from);
            return;
        }

        int targetRow = cell!.Value.Row;
        int targetCol = cell.Value.Col;

        // Իսկական խաղաքարը միանգամից դնում ենք նոր վանդակում, որ SlideAsync-ը նրան նորից
        // չտանի սկզբնական վանդակից։ Սխալ քայլի դեպքում էջը կկանչի SlideBackAsync։
        holder.ZIndex = 10;
        holder.TranslationX = (targetCol - col) * Cell;
        holder.TranslationY = (targetRow - row) * Cell;

        PieceDropped?.Invoke(this, (from, target));
    }

    // Ձիու գոտի. գոտուց դուրս վանդակները մթնում են, իսկ գոտին ստանում է ոսկեգույն շրջանակ։
    // Մթնեցումը թափանցիկ գույնով է (WithAlpha), ոչ թե View-ի Opacity-ով. Android-ում Opacity-ով
    // շերտը նկարվում էր էջի ֆոնի վրա, ոչ թե վանդակի։
    private void AddZone(IReadOnlyList<PiecePosition> zone)
    {
        var inside = new HashSet<(int, int)>(zone.Select(square => ToDisplay(square)));

        for (int row = 0; row < 8; row++)
            for (int col = 0; col < 8; col++)
                if (!inside.Contains((row, col)))
                    _marks.Add(Tint(Colors.Black, 0.5), col, row);

        int top = inside.Min(square => square.Item1);
        int left = inside.Min(square => square.Item2);
        int size = inside.Max(square => square.Item1) - top + 1;

        var frame = new Border
        {
            Stroke = HintColor,
            StrokeThickness = 3,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            BackgroundColor = Colors.Transparent,
        };
        Grid.SetRow(frame, top);
        Grid.SetColumn(frame, left);
        Grid.SetRowSpan(frame, size);
        Grid.SetColumnSpan(frame, size);
        _marks.Add(frame);
    }

    // Օգնության անիմացիա. խաղաքարի նկարը «թռչում» է տախտակի վրայով տրված վանդակներով։
    //   hop = true  → ամեն քայլին ցատկում է (մեծանում-փոքրանում), ինչպես ձին;
    //   hop = false → սահում է ուղիղ (փիղ, նավակ)։
    // Վերջում անհետանում է, իսկ օգնության նշումը (SetMarks) էջն է ցույց տալիս։
    public async Task FlyAsync(PieceType type, PieceColor color, IReadOnlyList<PiecePosition> path,
        uint stepMs, bool hop)
    {
        if (path.Count == 0 || Width <= 0)
            return;

        var flyer = new ContentView
        {
            Content = PieceViews.Create(type, color, Cell),
            InputTransparent = true,
            Scale = 0.2,
            Opacity = 0,
        };
        AddAt(_drag, flyer, path[0]);

        var (startRow, startCol) = ToDisplay(path[0]);

        await Task.WhenAll(flyer.ScaleToAsync(1.15, 220, Easing.CubicOut), flyer.FadeToAsync(1, 180));

        for (int i = 1; i < path.Count; i++)
        {
            var (row, col) = ToDisplay(path[i]);
            double x = (col - startCol) * Cell;
            double y = (row - startRow) * Cell;

            if (hop)
            {
                // Ցատկ. ճանապարհի կեսին մեծանում է, վերջում փոքրանում։
                await Task.WhenAll(
                    flyer.TranslateToAsync(x, y, stepMs, Easing.CubicInOut),
                    HopAsync(flyer, stepMs));
            }
            else
            {
                await flyer.TranslateToAsync(x, y, stepMs, Easing.CubicInOut);
            }
        }

        await Task.WhenAll(flyer.ScaleToAsync(1.4, 200), flyer.FadeToAsync(0, 200));
        _drag.Remove(flyer);
    }

    private static async Task HopAsync(VisualElement view, uint stepMs)
    {
        await view.ScaleToAsync(1.45, stepMs / 2, Easing.CubicOut);
        await view.ScaleToAsync(1.15, stepMs / 2, Easing.CubicIn);
    }

    // ---------------------------------------------------------------
    // Թագուհու «չեզոքացում» և նոր դիրքի «ծնունդը»
    // ---------------------------------------------------------------

    // true → խաղաքարերը ստեղծվում են անտեսանելի և սպասում են RevealAsync-ին
    // (նոր խնդրի էջը բացվում է դատարկ տախտակով, հետո խաղաքարերը «ծնվում» են)։
    public bool PiecesHidden { get; set; }

    // Թագուհին իջնում է տախտակի կենտրոն, նրանից ոսկե ալիք է տարածվում, և ալիքի հասնելուն պես
    // ամեն խաղաքար նախ «մարում» է (կիսաթափանցիկ), հետո պտտվելով փոքրանում ու ցնդում է։
    // Ուշացումը կախված է կենտրոնից հեռավորությունից, դրա համար ալիքը և խաղաքարերը համընկնում են։
    public async Task DissolveAsync(PieceType type, PieceColor color)
    {
        if (Width <= 0)
            return;

        SetMarks(BoardMarks.None);
        double cell = Cell;

        View queen = Centered(new ContentView { Content = PieceViews.Create(type, color, cell) }, cell);
        queen.TranslationY = -Width / 2;
        queen.Opacity = 0;
        queen.Scale = 0.6;
        _drag.Add(queen);

        await Task.WhenAll(
            queen.TranslateToAsync(0, 0, 420, Easing.CubicOut),
            queen.FadeToAsync(1, 200),
            queen.ScaleToAsync(1.3, 420, Easing.CubicOut));

        // «Զարկ». թագուհին մի պահ մեծանում է, և հենց այդ պահին սկսվում է ալիքը։
        await queen.ScaleToAsync(1.55, 120, Easing.CubicOut);
        _ = queen.ScaleToAsync(1.25, 200, Easing.CubicIn);

        var animations = new List<Task> { RingAsync(Width, 750) };

        foreach (var ((row, col), view) in _pieceViews)
        {
            var (displayRow, displayCol) = ToDisplay(new PiecePosition(row, col));
            int delay = (int)(DistanceFromCenter(displayRow, displayCol) * 95);
            double spin = (displayRow + displayCol) % 2 == 0 ? 30 : -30;
            animations.Add(DissolvePieceAsync(view, displayRow, displayCol, delay, spin));
        }

        await Task.WhenAll(animations);

        await Task.WhenAll(queen.ScaleToAsync(1.9, 260, Easing.CubicIn), queen.FadeToAsync(0, 260));
        _drag.Remove(queen);
    }

    private async Task DissolvePieceAsync(View view, int displayRow, int displayCol, int delayMs, double spin)
    {
        await Task.Delay(delayMs);
        _ = SparkAsync(displayRow, displayCol);

        view.ZIndex = 5;
        await Task.WhenAll(view.FadeToAsync(0.45, 120), view.ScaleToAsync(1.18, 120, Easing.CubicOut));
        await Task.WhenAll(
            view.ScaleToAsync(0, 320, Easing.CubicIn),
            view.RotateToAsync(spin, 320, Easing.CubicIn),
            view.TranslateToAsync(0, -Cell * 0.45, 320, Easing.CubicIn),
            view.FadeToAsync(0, 320));
    }

    // Նոր դիրքը. խաղաքարերը «ծնվում» են կենտրոնից դեպի եզրերը՝ զսպանակով (մի փոքր մեծանում են ու տեղավորվում)։
    public async Task RevealAsync()
    {
        // Էջը նոր է բացվել. սպասում ենք, մինչև տախտակը ստանա իր չափը և նկարի խաղաքարերը։
        for (int i = 0; i < 120 && (Width <= 0 || _pieceViews.Count == 0); i++)
            await Task.Delay(16);

        var animations = new List<Task> { RingAsync(Width * 0.9, 600) };

        foreach (var ((row, col), view) in _pieceViews)
        {
            var (displayRow, displayCol) = ToDisplay(new PiecePosition(row, col));
            int delay = 80 + (int)(DistanceFromCenter(displayRow, displayCol) * 75);
            animations.Add(RevealPieceAsync(view, displayRow, displayCol, delay));
        }

        await Task.WhenAll(animations);
        PiecesHidden = false;
    }

    private async Task RevealPieceAsync(View view, int displayRow, int displayCol, int delayMs)
    {
        await Task.Delay(delayMs);
        _ = SparkAsync(displayRow, displayCol);

        await Task.WhenAll(view.FadeToAsync(1, 200), view.ScaleToAsync(1.18, 220, Easing.CubicOut));
        await view.ScaleToAsync(1, 160, Easing.CubicInOut);
    }

    // Ոսկե օղակ, որը տարածվում է տախտակի կենտրոնից և մարում։
    private async Task RingAsync(double size, uint durationMs)
    {
        var ring = Centered(new Ellipse { Stroke = HintColor, StrokeThickness = 3 }, size);
        ring.Scale = 0.05;
        ring.Opacity = 0.9;
        _drag.Add(ring);

        await Task.WhenAll(
            ring.ScaleToAsync(1.6, durationMs, Easing.CubicOut),
            ring.FadeToAsync(0, durationMs, Easing.CubicIn));
        _drag.Remove(ring);
    }

    // Փոքր ոսկե «կայծ» վանդակում. օղակ, որը արագ մեծանում ու մարում է։
    private async Task SparkAsync(int displayRow, int displayCol)
    {
        var spark = new Ellipse
        {
            Stroke = HintColor,
            StrokeThickness = 2,
            WidthRequest = Cell * 0.9,
            HeightRequest = Cell * 0.9,
            Scale = 0.3,
            Opacity = 0.9,
            InputTransparent = true,
        };
        _drag.Add(spark, displayCol, displayRow);

        await Task.WhenAll(spark.ScaleToAsync(1.3, 380, Easing.CubicOut), spark.FadeToAsync(0, 380));
        _drag.Remove(spark);
    }

    // View տախտակի ճիշտ կենտրոնում (կենտրոնը երկու վանդակի միջև է, դրա համար զբաղեցնում ենք ամբողջ 8×8-ը)։
    private static View Centered(View view, double size)
    {
        view.WidthRequest = size;
        view.HeightRequest = size;
        view.HorizontalOptions = LayoutOptions.Center;
        view.VerticalOptions = LayoutOptions.Center;
        view.InputTransparent = true;
        Grid.SetRowSpan(view, 8);
        Grid.SetColumnSpan(view, 8);
        return view;
    }

    private static double DistanceFromCenter(int row, int col) =>
        Math.Sqrt((row - 3.5) * (row - 3.5) + (col - 3.5) * (col - 3.5));

    private void AddArrow(PiecePosition from, PiecePosition to)
    {
        var (fromRow, fromCol) = ToDisplay(from);
        var (toRow, toCol) = ToDisplay(to);
        double cell = Cell;

        double x1 = (fromCol + 0.5) * cell, y1 = (fromRow + 0.5) * cell;
        double x2 = (toCol + 0.5) * cell, y2 = (toRow + 0.5) * cell;

        // Ուղղության միավոր վեկտորը (dx, dy) և դրան ուղղահայացը (-dy, dx)՝ սլաքի «գլխի» համար։
        double length = Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1));
        double dx = (x2 - x1) / length, dy = (y2 - y1) / length;
        double head = cell * 0.4, halfWidth = cell * 0.22;

        double baseX = x2 - dx * head, baseY = y2 - dy * head;

        var line = new Line
        {
            X1 = x1, Y1 = y1, X2 = baseX, Y2 = baseY,
            Stroke = HintColor,
            StrokeThickness = cell * 0.16,
            StrokeLineCap = PenLineCap.Round,
            Opacity = 0.85,
        };

        var arrowHead = new Polygon
        {
            Points =
            [
                new Point(x2, y2),
                new Point(baseX - dy * halfWidth, baseY + dx * halfWidth),
                new Point(baseX + dy * halfWidth, baseY - dx * halfWidth),
            ],
            Fill = HintColor,
            Opacity = 0.85,
        };

        // Գիծը և սլաքի գլուխը զբաղեցնում են ամբողջ տախտակը, որ կոորդինատները լինեն պիքսելներով։
        foreach (View shape in new View[] { line, arrowHead })
        {
            Grid.SetRowSpan(shape, 8);
            Grid.SetColumnSpan(shape, 8);
            _marks.Add(shape);
        }
    }

    // Կիսաթափանցիկ գունավոր շերտ վանդակի վրա։ BoxView չենք օգտագործում. Android-ում կիսաթափանցիկ
    // BoxView-ը չի խառնվում տակի վանդակի հետ (վանդակը «անհետանում» է, և երևում է էջի ֆոնը)։
    // Border-ի կիսաթափանցիկ ֆոնը ճիշտ է խառնվում բոլոր հարթակներում։
    private static Border Tint(Color color, double opacity) => new()
    {
        BackgroundColor = color.WithAlpha((float)opacity),
        StrokeThickness = 0,
        InputTransparent = true,
    };

    // Դատարկ վանդակ, ուր կարելի է գնալ. փոքր կլոր կետ մեջտեղում։
    // Ellipse ձևն ենք օգտագործում, ոչ թե BoxView CornerRadius-ով. BoxView-ի կլորացումը
    // Android-ում միշտ չէ, որ ճիշտ է նկարվում, իսկ Ellipse-ը բոլոր հարթակներում իսկական շրջան է։
    private Ellipse Dot()
    {
        double size = Cell * 0.32;
        return new Ellipse
        {
            Fill = DotColor,
            WidthRequest = size,
            HeightRequest = size,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
        };
    }

    // Հակառակորդի խաղաքար, որը կարելի է վերցնել. կլոր օղակ վանդակի եզրերով։
    private Ellipse CaptureRing()
    {
        double thickness = Math.Max(Cell * 0.08, 2);
        double size = Cell - thickness;
        return new Ellipse
        {
            Stroke = DotColor,
            StrokeThickness = thickness,
            WidthRequest = size,
            HeightRequest = size,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
        };
    }

    private Label Coordinate(string text, Color color, LayoutOptions horizontal, LayoutOptions vertical) => new()
    {
        Text = text,
        TextColor = color,
        FontSize = Math.Max(Cell * 0.22, 8),
        FontAttributes = FontAttributes.Bold,
        HorizontalOptions = horizontal,
        VerticalOptions = vertical,
        Margin = new Thickness(2, 0),
        InputTransparent = true,
    };

    private static Grid CreateGrid()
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
