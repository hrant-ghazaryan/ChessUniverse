using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Controls;

// Խնդրի տախտակը։ Ինքը ոչինչ չգիտի շախմատի կանոնների մասին. միայն նկարում է և
// հայտնում, թե ինչ արեց խաղացողը (իրադարձություններով)։ Որոշումները կայացնում է էջը։
//
// Հինգ շերտ իրար վրա.
//   _squaresView — վանդակներ և կոորդինատներ՝ մեկ կտավի վրա (SquaresDrawable). ընդունում է հպումները
//                  (SquareTapped). վանդակը հաշվվում է հպման կետից;
//   _marksView — նշումներ (ընտրություն, կետեր, վերջին քայլ, օգնություն, սխալ, մատ)՝ մեկ կտավի վրա
//                (BoardMarksDrawable). հպում չեն ընդունում;
//   _pieces  — խաղաքարեր. ընդունում են հպում և քաշում (DragStarted, PieceDropped);
//   _lift    — քաշվող խաղաքարի պատճենը («ուրվական»), որը շարժվում է մատի հետ, և վանդակը, ուր այն կիջնի;
//   _drag    — ժամանակավոր էֆեկտներ (օգնության թռչող խաղաքար, օղակներ, կայծեր)։
//
// Նշումները և խաղաքարերը թարմացվում են առանձին (SetMarks / SetPieces). այդպես, երբ խաղացողը
// սկսում է քաշել, կետերը երևում են, իսկ քաշվող խաղաքարի View-ը չի վերաստեղծվում։
//
// Արագության կանոնը. native View ստեղծելը և հանելը թանկ է (հատկապես ժեստերով View-երը), իսկ
// թափանցիկությունը, տեղաշարժը (Translation) և կտավի վերանկարումը՝ էժան։ Դրա համար խաղաքարերի View-երը
// նոր դիրքում նորից են օգտագործվում (տես BoardPiece), իսկ «ուրվականը» և թիրախ վանդակը ստեղծվում են
// մեկ անգամ և միայն շարժվում ու թաքնվում են։
public sealed class PuzzleBoardView : ContentView
{
    private const uint SlideMs = 200;

    // Նոր դիրքի անցումը (SwapPositionAsync). հինը հեռանում է, նորը գալիս է։
    private const uint PositionOutMs = 110;
    private const uint PositionInMs = 170;
    private const string PositionAnimation = "PositionSwap";

    // Քաշելիս խաղաքարը բարձրանում է մատից վեր (վանդակի այս մասով), որ մատը չծածկի այն։
    // 0.2. նախկին 0.85-ով խաղաքարը գրեթե մեկ վանդակ վեր էր թռչում և կարծես կտրվում էր մատից։
    // Մեծացումը (DragScale) արդեն թողնում է, որ խաղաքարի վերին մասը երևա մատի կողքից։
    private const double LiftCells = 0.2;
    private const double DragScale = 1.35;
    private const uint LiftMs = 90;

    // Եթե մատը շարժվել է սրանից քիչ (վանդակի մասով), քաշումը համարվում է պատահական (հպման ժամանակ
    // մատը մի փոքր սահեց), և ընտրությունը մնում է, ինչպես սովորական հպման դեպքում։
    private const double DragCancelThreshold = 0.35;

    private static readonly Color HintColor = Color.FromArgb("#FAC775");

    private readonly SquaresDrawable _squaresDrawable = new();
    private readonly GraphicsView _squaresView;
    private readonly BoardMarksDrawable _marksDrawable = new();
    private readonly GraphicsView _marksView;
    private readonly Grid _pieces = CreateGrid();
    private readonly Grid _lift = CreateGrid();   // ուրվականը և թիրախ վանդակը
    private readonly Grid _drag = CreateGrid();   // ժամանակավոր էֆեկտներ. ամենավերևում
    private readonly Dictionary<(int Row, int Col), BoardPiece> _pieceViews = [];
    private readonly Stack<BoardPiece> _spare = [];   // ազատված View-եր. անտեսանելի, սպասում են նոր խաղաքարի
    private readonly (PieceType Type, PieceColor Color)?[,] _pieceKinds = new (PieceType, PieceColor)?[8, 8];   // ինչ է ցույց տրված ամեն վանդակում

    // Քաշելու ուրվականը և թիրախ վանդակը։ Երկուսն էլ _lift-ի (0, 0) վանդակում են և տեղաշարժվում են
    // միայն Translation-ով, որ քաշելու ընթացքում layout չլինի։
    private readonly PieceViews.PieceDrawable _ghostLook = new();
    private readonly GraphicsView _ghost;
    private readonly Border _hover;
    private Point _ghostOrigin;
    private BoardPiece? _dragOwner;   // որ խաղաքարն է հիմա քաշվում

    private BoardTheme _theme = BoardThemes.Default;
    private bool _configured;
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
        _squaresView = new GraphicsView { Drawable = _squaresDrawable, BackgroundColor = Colors.Transparent };
        var squareTap = new TapGestureRecognizer();
        squareTap.Tapped += OnSquaresTapped;
        _squaresView.GestureRecognizers.Add(squareTap);

        _marksView = new GraphicsView
        {
            Drawable = _marksDrawable,
            BackgroundColor = Colors.Transparent,
            InputTransparent = true,
        };
        _drag.InputTransparent = true;

        _ghost = new GraphicsView
        {
            Drawable = _ghostLook,
            BackgroundColor = Colors.Transparent,
            Scale = DragScale,
            Opacity = 0,
            InputTransparent = true,
        };
        _hover = new Border { Opacity = 0, InputTransparent = true };
        _lift.InputTransparent = true;
        _lift.Add(_hover);   // թիրախ վանդակը ուրվականի տակ
        _lift.Add(_ghost);

        // Խաղաքարերի շերտը ինքը հպում չի «կլանում» (դատարկ վանդակների հպումները անցնում են
        // ներքևի շերտին), բայց իր երեխաները՝ խաղաքարերը, հպում ընդունում են։
        _pieces.InputTransparent = true;
        _pieces.CascadeInputTransparent = false;

        Content = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            Content = new Grid { Children = { _squaresView, _marksView, _pieces, _lift, _drag } },
        };
    }

    private double Cell => Width / 8;

    // Թեման և կողմը։ Արագ ռեժիմում սա կանչվում է ամեն նոր խնդրի համար, իսկ սովորաբար ոչինչ չի փոխվում.
    // այդ դեպքում ոչինչ չենք անում (նախկինում ամեն կանչ բոլոր խաղաքարերը նորից էր ստեղծում)։
    public void Configure(BoardTheme theme, bool flipped)
    {
        if (_configured && theme == _theme && flipped == _flipped)
            return;

        bool flipChanged = flipped != _flipped;
        _configured = true;
        _theme = theme;
        _flipped = flipped;
        _hover.Stroke = theme.Highlight;
        _hover.BackgroundColor = theme.Highlight.WithAlpha(0.35f);

        RedrawSquares();
        RedrawMarks();
        if (flipChanged)
            RedrawPieces();   // շրջված տախտակում խաղաքարերը այլ վանդակներում են
    }

    // Նոր դիրք։ Փոխում ենք միայն այն վանդակները, որոնցում խաղաքարը փոխվել է (քայլից հետո սովորաբար
    // 2-3 վանդակ, նոր խնդրում՝ գրեթե բոլորը)։ Փոխվող վանդակների View-երը չեն ստեղծվում նորից. ազատվածները
    // նորից են օգտագործվում (Release / Place), որ նոր խնդիր բեռնելը UI թելը չկանգնեցնի։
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
    // Երկու անցում. նախ ազատում ենք բոլոր «սխալ» View-երը, հետո նոր խաղաքարերը դնում ենք՝ նախ ազատվածներից։
    // Մեկ անցումով նոր View կստեղծվեր, իսկ ազատվելիքը (տախտակի ավելի ներքևի վանդակում) դեռ զբաղված կլիներ։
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

                if (_pieceViews.TryGetValue((row, col), out BoardPiece? view))
                {
                    // Նույն խաղաքարը նույն վանդակում, և նրա View-ը իր սովորական վիճակում է (SlideAsync-ով չի
                    // շարժվել, անիմացիայով չի փոքրացել/մարել) → թողնում ենք։
                    if (_pieceKinds[row, col] == kind && IsAtRest(view))
                        continue;

                    Release(view);
                    _pieceViews.Remove((row, col));
                }

                _pieceKinds[row, col] = null;
            }
        }

        for (int row = 0; row < 8; row++)
            for (int col = 0; col < 8; col++)
                if (board[row, col] is Piece piece && !_pieceViews.ContainsKey((row, col)))
                    Place(piece, row, col);
    }

    private static bool IsAtRest(View view) =>
        view.TranslationX == 0 && view.TranslationY == 0 && view.Scale == 1 && view.Rotation == 0 && view.Opacity == 1;

    // Խաղաքարը դնում ենք վանդակում. վերցնում ենք ազատված View (կամ, եթե չկա, ստեղծում նորը), փոխում ենք
    // նրա նկարը (կտավի վերանկարում) և վանդակը (Grid.Row/Column)։ Բոլոր փոփոխությունները կիրառվում են
    // նույն կադրում, դրա համար հին նկարը նոր վանդակում (կամ հակառակը) երբեք չի երևում։
    private void Place(Piece piece, int row, int col)
    {
        BoardPiece view = _spare.Count > 0 ? _spare.Pop() : CreatePiece();
        var position = new PiecePosition(row, col);
        var (displayRow, displayCol) = ToDisplay(position);

        if (view.Look.Type != piece.Type || view.Look.Color != piece.Color)
        {
            view.Look.Type = piece.Type;
            view.Look.Color = piece.Color;
            view.Invalidate();
        }

        // BindableProperty-ն նույն արժեքի դեպքում ոչինչ չի անում, դրա համար layout լինում է միայն,
        // եթե View-ը իսկապես այլ վանդակ է գնում։
        Grid.SetRow(view, displayRow);
        Grid.SetColumn(view, displayCol);

        view.Opacity = PiecesHidden ? 0 : 1;
        view.Scale = PiecesHidden ? 0 : 1;
        view.Square = position;
        view.Active = true;
        view.IsVisible = true;

        _pieceViews[(row, col)] = view;
        _pieceKinds[row, col] = (piece.Type, piece.Color);
    }

    // View-ը այլևս խաղաքար չի ցույց տալիս. թաքցնում ենք (թաքնված View-ը հպում չի ստանում և չի նկարվում),
    // վերադարձնում ենք սովորական վիճակին և պահում հաջորդ անգամվա համար։
    private void Release(BoardPiece view)
    {
        if (_dragOwner == view)
        {
            _dragOwner = null;
            HideGhost();
        }

        view.Active = false;
        view.CancelAnimations();
        view.IsVisible = false;
        view.TranslationX = 0;
        view.TranslationY = 0;
        view.Scale = 1;
        view.Rotation = 0;
        if (view.ZIndex != 0)
            view.ZIndex = 0;
        Raise(view, false);

        _spare.Push(view);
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

    // Նոր դիրք՝ անցումով (ժամի դեմ ռեժիմ)։ Նշումները և խաղաքարերը միասին մարելով սահում են direction-ի կողմը
    // (+1՝ աջ, -1՝ ձախ), load-ը դնում է նոր դիրքը, և այն մեղմ գալիս է ՀԱԿԱՌԱԿ կողմից, որ շարժումը մեկ հոսք
    // թվա։ Վանդակները տեղում են մնում. փոխվում է միայն «դիրքը»։
    //
    // Մեթոդը վերադառնում է, երբ նոր դիրքն արդեն դրված է. հայտնվելու անիմացիային չենք սպասում, որ խաղացողը
    // կարողանա քայլել անմիջապես (ժամացույցը չի կանգնում անիմացիայի համար)։ Հպումները ճիշտ են աշխատում նաև
    // այդ ընթացքում. խաղաքարը հպվում է այնտեղ, որտեղ երևում է, իսկ վանդակները չեն շարժվում։
    public async Task SwapPositionAsync(int direction, Action load)
    {
        double shift = Cell / 2;

        this.AbortAnimation(PositionAnimation);
        await AnimatePositionAsync(0, direction * shift, 1, 0, PositionOutMs, Easing.CubicIn);

        load();
        _ = AnimatePositionAsync(-direction * shift, 0, 0, 1, PositionInMs, Easing.CubicOut);
    }

    // Երկու շերտը (նշումներ և խաղաքարեր) շարժվում են ՄԵԿ Animation-ով, որ ամեն կադրի նրանց դիրքը և
    // թափանցիկությունը ճիշտ նույնը լինեն։ Փոխվում են միայն TranslationX-ը և Opacity-ն, layout չկա։
    private Task AnimatePositionAsync(double fromX, double toX, double fromOpacity, double toOpacity,
        uint durationMs, Easing easing)
    {
        var done = new TaskCompletionSource();

        new Animation(t =>
        {
            double x = fromX + (toX - fromX) * t;
            double opacity = fromOpacity + (toOpacity - fromOpacity) * t;

            _marksView.TranslationX = x;
            _pieces.TranslationX = x;
            _marksView.Opacity = opacity;
            _pieces.Opacity = opacity;
        }, 0, 1, easing).Commit(this, PositionAnimation, 16, durationMs, finished: (_, _) => done.TrySetResult());

        return done.Task;
    }

    // Խաղաքարը սահում է from-ից to։ Տախտակի վիճակը չի փոխվում. դա անում է SetPieces-ը հետո։
    public async Task SlideAsync(PiecePosition from, PiecePosition to)
    {
        if (!_pieceViews.TryGetValue((from.Row, from.Col), out BoardPiece? view))
            return;

        var (fromRow, fromCol) = ToDisplay(from);
        var (toRow, toCol) = ToDisplay(to);

        Raise(view, true);
        await view.TranslateToAsync((toCol - fromCol) * Cell, (toRow - fromRow) * Cell, SlideMs, Easing.CubicOut);
    }

    // Խաղաքարը վերադառնում է իր վանդակ (սխալ քայլից կամ անհաջող քաշումից հետո)։
    public async Task SlideBackAsync(PiecePosition from)
    {
        if (!_pieceViews.TryGetValue((from.Row, from.Col), out BoardPiece? view))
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
            _hover.StrokeThickness = Math.Max(width / 8 * 0.07, 2);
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

    // Վանդակներն ու կոորդինատները կտավ են (SquaresDrawable). փոխելիս միայն վերանկարում ենք։
    private void RedrawSquares()
    {
        _squaresDrawable.Theme = _theme;
        _squaresDrawable.Flipped = _flipped;
        _squaresView.Invalidate();
    }

    // Վանդակի հպում. մեկ ժեստ ամբողջ կտավի վրա, իսկ վանդակը հաշվում ենք հպման կետից։
    private void OnSquaresTapped(object? sender, TappedEventArgs e)
    {
        if (Width <= 0 || e.GetPosition(_squaresView) is not Point point)
            return;

        int col = Math.Clamp((int)(point.X / Cell), 0, 7);
        int row = Math.Clamp((int)(point.Y / Cell), 0, 7);
        SquareTapped?.Invoke(this, FromDisplay(row, col));
    }

    // Վանդակները և կոորդինատները։ Նախկինում սա 64 BoxView էր (ամեն մեկը իր հպման ժեստով) և 16 Label,
    // այսինքն ~150 native օբյեկտ, որոնց ստեղծումը խնդրի էջի բացումը ամենից շատ էր դանդաղեցնում։
    private sealed class SquaresDrawable : IDrawable
    {
        public BoardTheme Theme { get; set; } = BoardThemes.Default;
        public bool Flipped { get; set; }

        public void Draw(ICanvas canvas, RectF rect)
        {
            float cell = rect.Width / 8;
            canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
            canvas.FontSize = Math.Max(cell * 0.22f, 8);

            for (int row = 0; row < 8; row++)
            {
                for (int col = 0; col < 8; col++)
                {
                    int displayRow = Flipped ? 7 - row : row;
                    int displayCol = Flipped ? 7 - col : col;
                    var square = new RectF(rect.X + displayCol * cell, rect.Y + displayRow * cell, cell, cell);
                    bool light = (row + col) % 2 == 0;

                    canvas.FillColor = light ? Theme.Light : Theme.Dark;
                    canvas.FillRectangle(square);

                    // Տառերը՝ ներքևի շարքում (աջ ներքևում), թվերը՝ ձախ սյունակում (ձախ վերևում)։
                    if (displayRow != 7 && displayCol != 0)
                        continue;

                    canvas.FontColor = light ? Theme.Dark : Theme.Light;
                    RectF label = square.Inflate(-2, 0);

                    if (displayRow == 7)
                        canvas.DrawString(((char)('a' + col)).ToString(), label, HorizontalAlignment.Right, VerticalAlignment.Bottom);

                    if (displayCol == 0)
                        canvas.DrawString((8 - row).ToString(), label, HorizontalAlignment.Left, VerticalAlignment.Top);
                }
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

        _drag.Children.Clear();
        foreach (BoardPiece view in _pieceViews.Values)
            Release(view);
        _pieceViews.Clear();
        Array.Clear(_pieceKinds);

        for (int row = 0; row < 8; row++)
            for (int col = 0; col < 8; col++)
                if (_board[row, col] is Piece piece)
                    Place(piece, row, col);
    }

    // Տախտակի խաղաքարի View-ը՝ մեկ կտավ (PieceViews.PieceDrawable)՝ հպման և քաշելու ժեստերով։
    // Այն նորից է օգտագործվում. նոր դիրքում նույն View-ը կարող է ցույց տալ այլ խաղաքար այլ վանդակում։
    // Դրա համար ժեստերը կարդում են ընթացիկ Square-ը և Look-ը, ոչ թե ստեղծման պահի արժեքները։
    private sealed class BoardPiece : GraphicsView
    {
        public BoardPiece()
        {
            Drawable = Look;
            BackgroundColor = Colors.Transparent;
        }

        public PieceViews.PieceDrawable Look { get; } = new();
        public PiecePosition Square { get; set; } = new(0, 0);

        // false՝ View-ը ազատված է (թաքնված, սպասում է նոր խաղաքարի)։
        public bool Active { get; set; }
    }

    // Քաշելը «ուրվականով» է. ժեստը կցված է խաղաքարին, որը քաշելու ընթացքում ՉԻ շարժվում,
    // իսկ մատի տակ շարժվում է խաղաքարի պատճենը (_ghost)։
    // Ինչու. Android-ում TotalX/Y-ը հաշվվում է այն View-ի նկատմամբ, որին կցված է ժեստը։
    // Եթե այդ View-ը ինքն էլ շարժվի, ամեն նոր արժեք հաշվվում է արդեն տեղաշարժված դիրքից,
    // և խաղաքարը «թռչկոտում» է կամ հայտնվում սխալ վանդակում։ Անշարժ View-ի դեպքում
    // TotalX/Y-ը միշտ մատի իսկական շեղումն է սկզբից, բոլոր հարթակներում նույն ձևով։
    private BoardPiece CreatePiece()
    {
        var view = new BoardPiece();

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            if (view.Active)
                SquareTapped?.Invoke(this, view.Square);
        };
        view.GestureRecognizers.Add(tap);

        PiecePosition from = view.Square;   // որտեղից սկսվեց քաշումը
        double lastX = 0, lastY = 0, farthest = 0;

        var pan = new PanGestureRecognizer();
        pan.PanUpdated += (_, e) =>
        {
            switch (e.StatusType)
            {
                case GestureStatus.Started:
                    // Հակառակորդի խաղաքարը չի քաշվում (որոշում է էջը CanDrag-ով)։
                    if (!view.Active || (CanDrag is { } canDrag && !canDrag(view.Square)))
                        return;

                    // Ուրվականը մեկն է. եթե երկրորդ մատով այլ խաղաքար են վերցնում, առաջին քաշումը չեղարկվում է։
                    if (_dragOwner is { } other)
                        other.Opacity = 1;

                    _dragOwner = view;
                    from = view.Square;
                    lastX = lastY = farthest = 0;
                    ShowGhost(view.Look, from);
                    view.Opacity = 0.3;
                    DragStarted?.Invoke(this, from);
                    break;

                // _dragOwner-ի ստուգումը. քաշումը կարող է ընդհատվել (View-ը ազատվեց նոր դիրքի համար
                // կամ երկրորդ մատը վերցրեց այլ խաղաքար). այդ դեպքում մնացած իրադարձությունները անտեսում ենք։
                case GestureStatus.Running when _dragOwner == view:
                    lastX = e.TotalX;
                    lastY = e.TotalY;
                    farthest = Math.Max(farthest, Math.Sqrt(lastX * lastX + lastY * lastY));
                    MoveGhost(lastX, lastY);
                    MoveHover(from, lastX, lastY, farthest);
                    break;

                // Completed-ի ժամանակ Android-ը TotalX/Y = 0 է ուղարկում, դրա համար
                // օգտագործում ենք Running-ի վերջին արժեքները։
                case GestureStatus.Completed or GestureStatus.Canceled when _dragOwner == view:
                    _dragOwner = null;
                    HideGhost();
                    view.Opacity = 1;
                    OnDropped(from, view, lastX, lastY, farthest);
                    break;
            }
        };
        view.GestureRecognizers.Add(pan);

        _pieces.Add(view);
        return view;
    }

    // Մատի հետ շարժվող պատճենը. մեծացված և բարձրացված մատից վեր, որ մատը չծածկի այն։
    // Բարձրանում է կարճ անիմացիայով, որ պարզ լինի, թե որ խաղաքարն է «վերցվել»։
    // Ուրվականը _lift-ի (0, 0) վանդակում է, իսկ իր տեղը միայն Translation է՝ վանդակի անկյունից։
    private void ShowGhost(PieceViews.PieceDrawable look, PiecePosition from)
    {
        if (_ghostLook.Type != look.Type || _ghostLook.Color != look.Color)
        {
            _ghostLook.Type = look.Type;
            _ghostLook.Color = look.Color;
            _ghost.Invalidate();
        }

        var (row, col) = ToDisplay(from);
        _ghostOrigin = new Point(col * Cell, row * Cell);

        _ghost.CancelAnimations();
        _ghost.TranslationX = _ghostOrigin.X;
        _ghost.TranslationY = _ghostOrigin.Y;
        _ghost.Opacity = 1;
        _ = _ghost.TranslateToAsync(_ghostOrigin.X, _ghostOrigin.Y - LiftCells * Cell, LiftMs, Easing.CubicOut);
    }

    private void MoveGhost(double offsetX, double offsetY)
    {
        // Բարձրացման անիմացիան դեռ կարող է ընթանալ. կանգնեցնում ենք, որ այն չվիճի մատի հետ։
        _ghost.CancelAnimations();
        _ghost.TranslationX = _ghostOrigin.X + offsetX;
        _ghost.TranslationY = _ghostOrigin.Y + offsetY - LiftCells * Cell;
    }

    private void HideGhost()
    {
        _ghost.CancelAnimations();
        _ghost.Opacity = 0;
        _hover.Opacity = 0;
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

    // Վանդակը, որի վրա է բարձրացված խաղաքարը (այնտեղ այն կիջնի)։ Ուրվականի պես՝ միայն Translation և
    // թափանցիկություն, որ մատը վանդակից վանդակ տանելիս layout չլինի։
    private void MoveHover(PiecePosition from, double offsetX, double offsetY, double farthest)
    {
        (int Row, int Col)? cell = DropCell(from, offsetX, offsetY, farthest);
        if (cell is not { } target || target == ToDisplay(from))
        {
            _hover.Opacity = 0;
            return;
        }

        _hover.TranslationX = target.Col * Cell;
        _hover.TranslationY = target.Row * Cell;
        _hover.Opacity = 1;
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

        GraphicsView flyer = PieceViews.CreateCanvas(type, color);
        flyer.InputTransparent = true;
        flyer.Scale = 0.2;
        flyer.Opacity = 0;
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

        View queen = Centered(PieceViews.CreateCanvas(type, color), cell);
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
