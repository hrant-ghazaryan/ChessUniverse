using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Settings;
using ChessUniverse.Mobile.Universe;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Controls;

// Տիեզերքի մեծ տախտակը (8 × 7). ամեն վանդակ մի աշխարհ է՝ իր կոորդինատով (A2, C4...),
// ներկված իր գլխի գույնով (ChapterColors), իսկ 8-րդ շարքում՝ ★ (գլխի եզրափակիչ)։
//   անցած   — փոքր ✓ անկյունում;
//   ընթացիկ — զինվորը կանգնած է այնտեղ;
//   փակված  — կոորդինատը թույլ է երևում։
// 1-ին շարքը աշխարհ չէ, դրա համար չի նկարվում։
//
// Control-ը ինքը ոչինչ չի բացում. հպման դեպքում հայտնում է WorldTapped-ով, իսկ էջը որոշում է, թե ինչ անել։
public sealed class UniverseBoardView : ContentView
{
    private const uint StepMs = 110;
    private const int Rows = 7;              // շարքեր 8…2 (UniverseMap-ի Row 0…6)
    private const int MaxAnimatedSteps = 14;   // երկար ճանապարհի դեպքում անիմացիայով ցույց ենք տալիս միայն վերջին քայլերը

    private readonly Grid _squares = new() { RowSpacing = 0, ColumnSpacing = 0 };
    private readonly Grid _board;
    private readonly Border _frame;   // կլորացված շրջանակ տախտակի շուրջ
    private readonly ContentView _pawn = new()
    {
        HorizontalOptions = LayoutOptions.Start,
        VerticalOptions = LayoutOptions.Start,
        InputTransparent = true,
    };
    private readonly Border _selection = new()
    {
        StrokeThickness = 2.5,
        BackgroundColor = Colors.Transparent,
        InputTransparent = true,
        IsVisible = false,
    };

    // Ամեն աշխարհի համար պահում ենք այն երկու View-ն, որոնք փոխվում են վիճակի հետ։
    private readonly Dictionary<int, (View Done, Label Coordinate)> _worlds = [];
    private readonly Dictionary<int, View> _ribbons = [];

    // Աշխարհներ, որտեղ պահված խնդիր կա. դրանց վանդակի անկյունում ոսկեգույն ժապավեն է։
    private IReadOnlySet<int> _savedWorlds = new HashSet<int>();

    private BoardTheme _theme = BoardThemes.Default;
    private BoardTheme? _drawnTheme;   // թեման, որով վանդակները վերջին անգամ ստեղծվել են
    private int _current = 1;        // խաղացողի ընթացիկ աշխարհը
    private int? _shownWorld;        // աշխարհը, որում զինվորը վերջին անգամ նկարվել է
    private int? _selected;
    private int? _pendingStart;      // սպասող անիմացիայի սկիզբը, եթե ShowAsync-ը կանչվել է մինչև չափ ունենալը
    private double _cell;

    public event EventHandler<int>? WorldTapped;

    public UniverseBoardView()
    {
        // 8 սյունակ (գլուխներ A…H) և 7 շարք (8…2). 1-ին շարքը աշխարհ չէ, դրա համար չենք նկարում։
        for (int i = 0; i < 8; i++)
            _squares.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int i = 0; i < Rows; i++)
            _squares.RowDefinitions.Add(new RowDefinition(GridLength.Star));

        // Երեք շերտ իրար վրա. վանդակներ, ընտրության շրջանակ, զինվոր։
        _board = new Grid { Children = { _squares, _selection, _pawn } };

        _frame = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            Content = _board,
        };

        Content = _frame;
    }

    // Ցույց է տալիս տախտակը։ Եթե զինվորը նոր աշխարհ է հասել (կամ տախտակը առաջին անգամ է երևում),
    // զինվորը անիմացիայով անցնում է իր ճանապարհով մինչև ընթացիկ աշխարհը։
    public async Task ShowAsync(int currentWorld, BoardTheme theme)
    {
        currentWorld = Math.Clamp(currentWorld, 1, UniverseMap.WorldCount);

        int start = _shownWorld is int shown && shown <= currentWorld
            ? shown
            : Math.Max(1, currentWorld - MaxAnimatedSteps);

        _theme = theme;
        _current = currentWorld;

        // Ներդիրը առաջին անգամ բացելիս տախտակը դեռ չափ չունի (Width = 0)։ Այդ դեպքում անիմացիան
        // հետաձգում ենք մինչև OnSizeAllocated, որ այն չկորչի։
        if (Width <= 0)
        {
            _pendingStart = start;
            return;
        }

        await WalkAsync(start);
    }

    private async Task WalkAsync(int start)
    {
        Redraw(reached: start);

        for (int world = start + 1; world <= _current; world++)
        {
            SetState(world - 1, reached: world);
            await MovePawnAsync(world, StepMs);
            SetState(world, reached: world);
        }
    }

    public void SetSavedWorlds(IReadOnlySet<int> worlds)
    {
        _savedWorlds = worlds;
        foreach (var (world, ribbon) in _ribbons)
            ribbon.IsVisible = worlds.Contains(world);
    }

    public void Select(int? world)
    {
        _selected = world;
        UpdateSelection();
    }

    // «Մտնել»-ի անցման սկզբնական պատկերը (ConstellationTransition). բոլոր վանդակները իրենց գույնով և
    // զինվորի քառակուսին՝ ancestor-ի կոորդինատներով։ Վանդակները նույն չափի են, ինչ Square-ում (Margin 1),
    // իսկ զինվորը՝ նույն չափի, ինչ _pawn-ում (վանդակի 1.15-ը)։
    public EnterScene EnterGeometry(VisualElement ancestor)
    {
        Point origin = ViewGeometry.PositionIn(_frame, ancestor);
        float cell = (float)_cell;
        var squares = new List<(RectF, Color)>(Rows * 8);

        for (int row = 0; row < Rows; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                var rect = new RectF((float)origin.X + col * cell + 1, (float)origin.Y + row * cell + 1, cell - 2, cell - 2);
                squares.Add((rect, ChapterColors.Background(col)));
            }
        }

        PiecePosition square = UniverseMap.SquareOf(_current);
        float pawnSize = cell * 1.15f;
        var center = new PointF((float)origin.X + (square.Col + 0.5f) * cell, (float)origin.Y + (square.Row + 0.5f) * cell);

        return new EnterScene(squares, new RectF(center.X - pawnSize / 2, center.Y - pawnSize / 2, pawnSize, pawnSize));
    }
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        // Վանդակները քառակուսի են. 8 սյունակ × 7 շարք։
        if (width > 0 && Math.Abs(HeightRequest - width * Rows / 8) > 0.5)
            HeightRequest = width * Rows / 8;

        if (width <= 0)
            return;

        if (_pendingStart is int start)
        {
            _pendingStart = null;
            _ = WalkAsync(start);
        }
        else if (Math.Abs(width / 8 - _cell) > 0.1)
        {
            Redraw(reached: _current);
        }
    }

    // Վանդակները (64 Grid՝ պիտակներով, ժապավեններով և ժեստերով) նորից ենք ստեղծում ՄԻԱՅՆ երբ
    // փոխվել է թեման կամ չափը։ Այլապես միայն թարմացնում ենք վիճակը (անցած/ընթացիկ/փակ), զինվորի
    // դիրքը և ընտրությունը։ Առաջ Redraw-ը ամեն անգամ ամեն ինչ նորից էր ստեղծում, իսկ այն կանչվում է
    // ամեն անգամ, երբ Տիեզերքը երևում է (նաև «հետ» սեղմելիս), և էկրանը ~0.6 վ սառչում էր։
    private void Redraw(int reached)
    {
        if (Width <= 0)
            return;

        double cell = Width / 8;
        bool rebuild = _squares.Children.Count == 0 || !ReferenceEquals(_drawnTheme, _theme) || Math.Abs(cell - _cell) > 0.1;
        _cell = cell;

        if (rebuild)
        {
            _drawnTheme = _theme;
            _squares.Children.Clear();
            _worlds.Clear();
            _ribbons.Clear();

            for (int row = 0; row < Rows; row++)
            {
                for (int col = 0; col < 8; col++)
                    _squares.Add(Square(new PiecePosition(row, col)), col, row);
            }

            _pawn.WidthRequest = _cell;
            _pawn.HeightRequest = _cell;
            _pawn.Content = PieceViews.Create(PieceType.Pawn, PieceColor.White, _cell * 1.15);
            _selection.Stroke = _theme.Highlight;
            _selection.WidthRequest = _cell;
            _selection.HeightRequest = _cell;
            _selection.HorizontalOptions = LayoutOptions.Start;
            _selection.VerticalOptions = LayoutOptions.Start;
        }

        foreach (int world in _worlds.Keys)
            SetState(world, reached);

        PiecePosition pawnSquare = UniverseMap.SquareOf(reached);
        _pawn.TranslationX = pawnSquare.Col * _cell;
        _pawn.TranslationY = pawnSquare.Row * _cell;
        UpdateSelection();
        _shownWorld = _current;
    }

    // Վանդակի գույնը գլխինն է (ֆայլ A…H), ոչ թե շախմատային. բացից մուգ՝ վարկանիշի աճով։
    // 8-րդ շարքը (գլխի եզրափակիչը) կոորդինատի փոխարեն ★ ունի։
    private View Square(PiecePosition position)
    {
        if (UniverseMap.WorldAt(position) is not int world)
            return new Grid();

        Color ink = ChapterColors.Ink(position.Col);
        bool final = position.Row == 0;

        var square = new Border
        {
            BackgroundColor = ChapterColors.Background(position.Col),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 4 },
            // Վանդակների միջև փոքր բաց. Margin-ով, ոչ թե Grid-ի spacing-ով, որ զինվորի և ընտրության
            // դիրքը նախկինի պես լինի col · cell, row · cell։
            Margin = new Thickness(1),
        };
        var content = new Grid();
        square.Content = content;

        var coordinate = new Label
        {
            Text = final ? "★" : position.ToString(),
            TextColor = ink,
            FontSize = Math.Max(_cell * (final ? 0.3 : 0.24), 9),
            FontAttributes = FontAttributes.Bold,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true,
        };

        // Անցած աշխարհ. փոքր ✓ ձախ վերևի անկյունում (կիսաթափանցիկ շերտ չենք դնում.
        // Android-ում այն ճիշտ չի խառնվում տակի գույնի հետ)։
        View done = AppIcons.Check(ink, Math.Max(_cell * 0.26, 9));
        done.HorizontalOptions = LayoutOptions.Start;
        done.VerticalOptions = LayoutOptions.Start;
        done.Margin = new Thickness(_cell * 0.06, _cell * 0.04, 0, 0);

        content.Add(coordinate);
        content.Add(done);
        _worlds[world] = (done, coordinate);

        View ribbon = AppIcons.Ribbon(Color.FromArgb("#FAC775"), Math.Max(_cell * 0.2, 7));
        ribbon.HorizontalOptions = LayoutOptions.End;
        ribbon.VerticalOptions = LayoutOptions.Start;
        ribbon.Margin = new Thickness(0, 0, _cell * 0.08, 0);
        ribbon.IsVisible = _savedWorlds.Contains(world);
        content.Add(ribbon);
        _ribbons[world] = ribbon;

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => WorldTapped?.Invoke(this, world);
        square.GestureRecognizers.Add(tap);

        return square;
    }

    // Վանդակի տեսքը կախված է նրանից, թե զինվորը որ աշխարհին է հասել (reached)։
    private void SetState(int world, int reached)
    {
        if (!_worlds.TryGetValue(world, out var views))
            return;

        views.Done.IsVisible = world < reached;
        views.Coordinate.Opacity = world > reached ? 0.35 : world == reached ? 0 : 1;
    }

    private Task MovePawnAsync(int world, uint duration)
    {
        PiecePosition square = UniverseMap.SquareOf(world);
        return _pawn.TranslateToAsync(square.Col * _cell, square.Row * _cell, duration, Easing.Linear);
    }

    private void UpdateSelection()
    {
        if (_selected is not int world || _cell <= 0)
        {
            _selection.IsVisible = false;
            return;
        }

        PiecePosition square = UniverseMap.SquareOf(world);
        _selection.TranslationX = square.Col * _cell;
        _selection.TranslationY = square.Row * _cell;
        _selection.IsVisible = true;
    }
}
