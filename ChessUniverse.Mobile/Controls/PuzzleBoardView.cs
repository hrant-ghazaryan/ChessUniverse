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
//   _marksView — նշումներ (ընտրություն, կետեր, վերջին քայլ, օգնություն, սխալ, մատ)՝ մեկ կտավի վրա
//                (BoardMarksDrawable). հպում չեն ընդունում;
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

    private static readonly Color HintColor = Color.FromArgb("#FAC775");

    private readonly Grid _squares = CreateGrid();
    private readonly BoardMarksDrawable _marksDrawable = new();
    private readonly GraphicsView _marksView;
    private readonly Grid _pieces = CreateGrid();
    private readonly Grid _drag = CreateGrid();   // քաշվող խաղաքարի պատճենը. ամենավերևում
    private readonly Dictionary<(int Row, int Col), View> _pieceViews = [];
    private readonly (PieceType Type, PieceColor Color)?[,] _pieceKinds = new (PieceType, PieceColor)?[8, 8];   // ինչ է ցույց տրված ամեն վանդակում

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
        _marksView = new GraphicsView
        {
            Drawable = _marksDrawable,
            BackgroundColor = Colors.Transparent,
            InputTransparent = true,
        };
        _drag.InputTransparent = true;

        // Խաղաքարերի շերտը ինքը հպում չի «կլանում» (դատարկ վանդակների հպումները անցնում են
        // ներքևի շերտին), բայց իր երեխաները՝ խաղաքարերը, հպում ընդունում են։
        _pieces.InputTransparent = true;
        _pieces.CascadeInputTransparent = false;

        Content = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            Content = new Grid { Children = { _squares, _marksView, _pieces, _drag } },
        };
    }

    private double Cell => Width / 8;

    public void Configure(BoardTheme theme, bool flipped)
    {
        _theme = theme;
        _flipped = flipped;
        RedrawAll();
    }

    // Նոր դիրք։ Ամբողջ շերտը նորից չենք ստեղծում. փոխում ենք միայն այն վանդակները, որոնցում
    // խաղաքարը փոխվել է (քայլից հետո սովորաբար 2-3 վանդակ)։ Ամեն խաղաքար մի քանի native View է
    // (Label-ներ, ժեստեր), և բոլոր ~20-ի վերաստեղծումը քայլից անմիջապես հետո կախում էր տալիս։
    public void SetPieces(ChessBoard board)
    {
        _board = board;

        // Ամբողջական նկարում. առաջին անգամ (կամ տախտակը դեռ չափ չուներ) և նոր դիրքի «ծննդի» համար
        // (PiecesHidden), երբ բոլոր խաղաքարերը պետք է ստեղծվեն անտեսանելի։
        if (_pieceViews.Count == 0 || PiecesHidden)
        {
            RedrawPieces();
            return;
        }

        UpdatePieces(board);
    }

    // Համեմատում ենք այն, ինչ ՑՈՒՅՑ Է ՏՐՎԱԾ (_pieceKinds), ոչ թե նախորդ ChessBoard օբյեկտը.
    // այդպես ճիշտ է աշխատում նաև, եթե խաղի տրամաբանությունը նույն օբյեկտը փոխում է տեղում։
    private void UpdatePieces(ChessBoard board)
    {
        if (Width <= 0)
            return;

        _drag.Children.Clear();

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                Piece? piece = board[row, col];
                (PieceType, PieceColor)? kind = piece is null ? null : (piece.Type, piece.Color);
                bool hasView = _pieceViews.TryGetValue((row, col), out View? view);

                // Նույն խաղաքարը նույն վանդակում, և նրա View-ը իր սովորական վիճակում է (SlideAsync-ով չի
                // շարժվել, անիմացիայով չի փոքրացել/մարել) → թողնում ենք։
                if (hasView && _pieceKinds[row, col] == kind && IsAtRest(view!))
                    continue;

                if (hasView)
                {
                    _pieces.Remove(view);
                    _pieceViews.Remove((row, col));
                }

                _pieceKinds[row, col] = kind;
                if (piece is null)
                    continue;

                AddPieceView(piece, row, col);
            }
        }
    }

    private static bool IsAtRest(View view) =>
        view.TranslationX == 0 && view.TranslationY == 0 && view.Scale == 1 && view.Rotation == 0 && view.Opacity == 1;

    private void AddPieceView(Piece piece, int row, int col)
    {
        var position = new PiecePosition(row, col);
        View view = CreateInteractivePiece(piece, position);
        if (PiecesHidden)
        {
            view.Opacity = 0;
            view.Scale = 0;
        }

        AddAt(_pieces, view, position);
        _pieceViews[(row, col)] = view;
        _pieceKinds[row, col] = (piece.Type, piece.Color);
    }

    public void SetMarks(BoardMarks marks)
    {
        _currentMarks = marks;
        RedrawMarks();
    }

    // Մատ. նշումները ցույց են տրվում, իսկ թագավորի կարմիր վանդակը մեղմ «վառվում» է, ոչ թե միանգամից
    // հայտնվում։ Ամեն կադրին միայն կտավն է վերանկարվում (MateAlpha 0 → 1). layout չկա։
    public Task ShowMateAsync(BoardMarks marks, uint durationMs)
    {
        SetMarks(marks);
        if (marks.Mate is null)
            return Task.CompletedTask;

        var done = new TaskCompletionSource();
        _marksDrawable.MateAlpha = 0;
        _marksView.Invalidate();

        new Animation(alpha =>
        {
            _marksDrawable.MateAlpha = (float)alpha;
            _marksView.Invalidate();
        }, 0, 1, Easing.CubicOut).Commit(this, "MateGlow", 16, durationMs, finished: (_, _) => done.TrySetResult());

        return done.Task;
    }

    // Խաղաքարը սահում է from-ից to։ Տախտակի վիճակը չի փոխվում. դա անում է SetPieces-ը հետո։
    public async Task SlideAsync(PiecePosition from, PiecePosition to)
    {
        if (!_pieceViews.TryGetValue((from.Row, from.Col), out View? view))
            return;

        var (fromRow, fromCol) = ToDisplay(from);
        var (toRow, toCol) = ToDisplay(to);

        Raise(view, true);
        await view.TranslateToAsync((toCol - fromCol) * Cell, (toRow - fromRow) * Cell, SlideMs, Easing.CubicOut);
    }

    // Խաղաքարը վերադառնում է իր վանդակ (սխալ քայլից կամ անհաջող քաշումից հետո)։
    public async Task SlideBackAsync(PiecePosition from)
    {
        if (!_pieceViews.TryGetValue((from.Row, from.Col), out View? view))
            return;

        view.Scale = 1;
        await view.TranslateToAsync(0, 0, SlideMs, Easing.CubicOut);
        Raise(view, false);
    }

    // Շարժվող խաղաքարը մյուսներից վեր (որ սահելիս չանցնի նրանց «տակով»)։
    // Android-ում ZIndex-ի փոփոխությունը native View-երը վերադասավորում է (հանում ու նորից ավելացնում),
    // ինչը ամբողջ շերտի նոր դասավորություն է պահանջում հենց անիմացիայի առաջին կադրում, և խաղաքարը
    // տեղից «կմկմալով» էր շարժվում։ TranslationZ-ը միայն նկարելու հերթականությունն է փոխում, layout չի պահանջում։
    private static void Raise(View view, bool raised)
    {
#if ANDROID
        if ((view.Handler as IViewHandler)?.ContainerView is Android.Views.View container)
        {
            container.TranslationZ = raised ? 10 : 0;
            return;
        }
        if (view.Handler?.PlatformView is Android.Views.View platform)
        {
            platform.TranslationZ = raised ? 10 : 0;
            return;
        }
#endif
        view.ZIndex = raised ? 10 : 0;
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

    // Նշումները կտավ են (BoardMarksDrawable). փոխելիս միայն վերանկարում ենք։
    private void RedrawMarks()
    {
        _marksDrawable.Marks = _currentMarks;
        _marksDrawable.Theme = _theme;
        _marksDrawable.Flipped = _flipped;
        _marksDrawable.Board = _board;   // վերցնելու օղակները՝ ըստ այս պահի դիրքի
        _marksDrawable.MateAlpha = 1;
        _marksView.Invalidate();
    }

    private void RedrawPieces()
    {
        if (Width <= 0 || _board is null)
            return;

        _pieces.Children.Clear();
        _drag.Children.Clear();
        _pieceViews.Clear();
        Array.Clear(_pieceKinds);

        for (int row = 0; row < 8; row++)
            for (int col = 0; col < 8; col++)
                if (_board[row, col] is Piece piece)
                    AddPieceView(piece, row, col);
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
        Raise(holder, true);
        holder.TranslationX = (targetCol - col) * Cell;
        holder.TranslationY = (targetRow - row) * Cell;

        PieceDropped?.Invoke(this, (from, target));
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
