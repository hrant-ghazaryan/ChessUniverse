using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Controls;

// Տիեզերքի մեծ տախտակը. ամեն վանդակում իր կոորդինատն է (A2, C4...), իսկ վանդակը մի աշխարհ է։
//   անցած   — ոսկեգույն շերտ;
//   ընթացիկ — զինվորը կանգնած է այնտեղ;
//   փակված  — կոորդինատը թույլ է երևում։
// 1-ին շարքը աշխարհ չէ, դրա համար մուգ է և հպում չի ընդունում։
//
// Control-ը ինքը ոչինչ չի բացում. հպման դեպքում հայտնում է WorldTapped-ով, իսկ էջը որոշում է, թե ինչ անել։
public sealed class UniverseBoardView : ContentView
{
    private const uint StepMs = 110;
    private const int MaxAnimatedSteps = 14;   // երկար ճանապարհի դեպքում անիմացիայով ցույց ենք տալիս միայն վերջին քայլերը

    private readonly Grid _squares = new() { RowSpacing = 0, ColumnSpacing = 0 };
    private readonly Grid _board;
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
    private readonly Dictionary<int, (BoxView Done, Label Coordinate)> _worlds = [];

    private BoardTheme _theme = BoardThemes.Default;
    private int _current = 1;        // խաղացողի ընթացիկ աշխարհը
    private int? _shownWorld;        // աշխարհը, որում զինվորը վերջին անգամ նկարվել է
    private int? _selected;
    private int? _pendingStart;      // սպասող անիմացիայի սկիզբը, եթե ShowAsync-ը կանչվել է մինչև չափ ունենալը
    private double _cell;

    public event EventHandler<int>? WorldTapped;

    public UniverseBoardView()
    {
        for (int i = 0; i < 8; i++)
        {
            _squares.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            _squares.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        // Երեք շերտ իրար վրա. վանդակներ, ընտրության շրջանակ, զինվոր։
        _board = new Grid { Children = { _squares, _selection, _pawn } };

        Content = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            Content = _board,
        };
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

    public void Select(int? world)
    {
        _selected = world;
        UpdateSelection();
    }

    // «Մտնել». տախտակը մեծանում է ընտրված վանդակից և անհետանում, կարծես մտնում ենք աշխարհի ներսը։
    // AnchorX/AnchorY-ը մեծացման կենտրոնն է (0..1 տախտակի չափի համեմատ)։
    public async Task ZoomIntoAsync(int world)
    {
        PiecePosition square = UniverseMap.SquareOf(world);
        _board.AnchorX = (square.Col + 0.5) / 8;
        _board.AnchorY = (square.Row + 0.5) / 8;

        await Task.WhenAll(
            _board.ScaleToAsync(8, 450, Easing.CubicIn),
            _board.FadeToAsync(0, 450, Easing.CubicIn));
    }

    public void ResetZoom()
    {
        _board.Scale = 1;
        _board.Opacity = 1;
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        if (width > 0 && Math.Abs(HeightRequest - width) > 0.5)
            HeightRequest = width;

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

    private void Redraw(int reached)
    {
        if (Width <= 0)
            return;

        _cell = Width / 8;
        _squares.Children.Clear();
        _worlds.Clear();

        for (int row = 0; row < 8; row++)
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

        foreach (int world in _worlds.Keys)
            SetState(world, reached);

        PiecePosition pawnSquare = UniverseMap.SquareOf(reached);
        _pawn.TranslationX = pawnSquare.Col * _cell;
        _pawn.TranslationY = pawnSquare.Row * _cell;
        UpdateSelection();
        _shownWorld = _current;
    }

    private View Square(PiecePosition position)
    {
        bool light = (position.Row + position.Col) % 2 == 0;
        Color background = light ? _theme.Light : _theme.Dark;

        var square = new Grid { BackgroundColor = background };

        var coordinate = new Label
        {
            Text = position.ToString(),
            TextColor = light ? _theme.Dark : _theme.Light,
            FontSize = Math.Max(_cell * 0.26, 9),
            FontAttributes = FontAttributes.Bold,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true,
        };

        if (UniverseMap.WorldAt(position) is not int world)
        {
            // 1-ին շարքը. աշխարհ չէ։
            square.Opacity = 0.45;
            square.Add(coordinate);
            return square;
        }

        var done = new BoxView { Color = _theme.Highlight.WithAlpha(0.42f), InputTransparent = true };
        square.Add(done);
        square.Add(coordinate);
        _worlds[world] = (done, coordinate);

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
