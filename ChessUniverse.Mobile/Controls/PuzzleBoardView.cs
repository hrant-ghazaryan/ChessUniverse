using ChessUniverse.Library;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Controls;

// Խնդրի տախտակը։ Ինքը ոչինչ չգիտի շախմատի կանոնների մասին. միայն նկարում է և
// հայտնում, թե ինչ արեց խաղացողը (իրադարձություններով)։ Որոշումները կայացնում է էջը։
//
// Երեք շերտ իրար վրա.
//   _squares — վանդակներ և կոորդինատներ. ընդունում են հպումները (SquareTapped);
//   _marks   — նշումներ (ընտրություն, կետեր, վերջին քայլ, օգնություն, սխալ, մատ). հպում չեն ընդունում;
//   _pieces  — խաղաքարեր. ընդունում են հպում և քաշում (DragStarted, PieceDropped)։
//
// Նշումները և խաղաքարերը թարմացվում են առանձին (SetMarks / SetPieces). այդպես, երբ խաղացողը
// սկսում է քաշել, կետերը երևում են, իսկ քաշվող խաղաքարի View-ը չի վերաստեղծվում։
public sealed class PuzzleBoardView : ContentView
{
    private const uint SlideMs = 200;

    private static readonly Color DotColor = Color.FromRgba(0, 0, 0, 0.25);
    private static readonly Color WrongColor = Color.FromArgb("#E24B4A");
    private static readonly Color HintColor = Color.FromArgb("#FAC775");

    private readonly Grid _squares = CreateGrid();
    private readonly Grid _marks = CreateGrid();
    private readonly Grid _pieces = CreateGrid();
    private readonly Dictionary<(int Row, int Col), View> _pieceViews = [];

    private BoardTheme _theme = BoardThemes.Default;
    private bool _flipped;
    private ChessBoard? _board;
    private BoardMarks _currentMarks = BoardMarks.None;
    private double _drawnWidth;

    public event EventHandler<PiecePosition>? SquareTapped;
    public event EventHandler<PiecePosition>? DragStarted;
    public event EventHandler<(PiecePosition From, PiecePosition To)>? PieceDropped;

    public PuzzleBoardView()
    {
        _marks.InputTransparent = true;

        // Խաղաքարերի շերտը ինքը հպում չի «կլանում» (դատարկ վանդակների հպումները անցնում են
        // ներքևի շերտին), բայց իր երեխաները՝ խաղաքարերը, հպում ընդունում են։
        _pieces.InputTransparent = true;
        _pieces.CascadeInputTransparent = false;

        Content = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            Content = new Grid { Children = { _squares, _marks, _pieces } },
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
        _pieceViews.Clear();

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (_board[row, col] is not Piece piece)
                    continue;

                var position = new PiecePosition(row, col);
                View view = CreateInteractivePiece(piece, position);
                AddAt(_pieces, view, position);
                _pieceViews[(row, col)] = view;
            }
        }
    }

    // Խաղաքար, որը կարելի է հպել կամ քաշել։ Նկարը (PieceViews) ինքը հպում չի ընդունում,
    // դրա համար այն դնում ենք թափանցիկ ContentView-ի մեջ, որին կցում ենք ժեստերը։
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

        double startX = 0, startY = 0;
        bool dragging = false;

        var pan = new PanGestureRecognizer();
        pan.PanUpdated += (_, e) =>
        {
            switch (e.StatusType)
            {
                case GestureStatus.Started:
                    dragging = true;
                    startX = holder.TranslationX;
                    startY = holder.TranslationY;
                    holder.ZIndex = 10;
                    holder.Scale = 1.15;
                    DragStarted?.Invoke(this, position);
                    break;

                case GestureStatus.Running when dragging:
                    // Android-ում TotalX/Y-ը հաշվվում է View-ի ընթացիկ դիրքից (իսկ View-ը մենք ինքներս
                    // ենք շարժում), դրա համար այնտեղ գումարում ենք։ Մյուս հարթակներում դա շեղումն է սկզբից։
                    if (DeviceInfo.Platform == DevicePlatform.Android)
                    {
                        holder.TranslationX += e.TotalX;
                        holder.TranslationY += e.TotalY;
                    }
                    else
                    {
                        holder.TranslationX = startX + e.TotalX;
                        holder.TranslationY = startY + e.TotalY;
                    }
                    break;

                case GestureStatus.Completed or GestureStatus.Canceled when dragging:
                    dragging = false;
                    holder.Scale = 1;
                    OnDropped(position, holder.TranslationX, holder.TranslationY);
                    break;
            }
        };
        holder.GestureRecognizers.Add(pan);

        return holder;
    }

    // Քաշումն ավարտվեց. հաշվում ենք, թե որ վանդակի վրա է հիմա խաղաքարի կենտրոնը։
    private void OnDropped(PiecePosition from, double offsetX, double offsetY)
    {
        var (row, col) = ToDisplay(from);
        int targetRow = row + (int)Math.Round(offsetY / Cell);
        int targetCol = col + (int)Math.Round(offsetX / Cell);

        bool onBoard = targetRow is >= 0 and < 8 && targetCol is >= 0 and < 8;
        PiecePosition? target = onBoard ? FromDisplay(targetRow, targetCol) : null;

        if (target is null || target.Equals(from))
        {
            _ = SlideBackAsync(from);
            return;
        }

        PieceDropped?.Invoke(this, (from, target));
    }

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

    private static BoxView Tint(Color color, double opacity) => new() { Color = color, Opacity = opacity };

    private BoxView Dot()
    {
        double size = Cell * 0.3;
        return new BoxView
        {
            Color = DotColor,
            WidthRequest = size,
            HeightRequest = size,
            CornerRadius = size / 2,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
        };
    }

    private Border CaptureRing() => new()
    {
        Stroke = DotColor,
        StrokeThickness = Math.Max(Cell * 0.08, 2),
        StrokeShape = new Ellipse(),
        BackgroundColor = Colors.Transparent,
        Margin = Cell * 0.04,
    };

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
