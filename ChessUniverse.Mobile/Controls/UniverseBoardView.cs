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
// Վանդակները նկարվում են ՄԵԿ կտավի վրա (SquaresDrawable)։ Նախկինում ամեն վանդակ առանձին Border էր՝
// պիտակով, ✓-ով, ժապավենով և ժեստով (մոտ 300 native View), և Տիեզերքի առաջին բացումը դրանց ստեղծման
// ու դասավորության պատճառով մոտ մեկ վայրկյան կանգնում էր։ Կտավի վրայից միայն զինվորը և ընտրության
// շրջանակն են առանձին View, որովհետև դրանք անիմացիայով են շարժվում։
//
// Control-ը ինքը ոչինչ չի բացում. հպման դեպքում հայտնում է WorldTapped-ով, իսկ էջը որոշում է, թե ինչ անել։
public sealed class UniverseBoardView : ContentView
{
    private const uint StepMs = 110;
    private const int Rows = 7;              // շարքեր 8…2 (UniverseMap-ի Row 0…6)
    private const int MaxAnimatedSteps = 14;   // երկար ճանապարհի դեպքում անիմացիայով ցույց ենք տալիս միայն վերջին քայլերը

    private static readonly Color SavedGold = Color.FromArgb("#FAC775");

    private readonly SquaresDrawable _drawable = new();
    private readonly GraphicsView _squares;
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

    private BoardTheme _theme = BoardThemes.Default;
    private BoardTheme? _drawnTheme;   // թեման, որով զինվորը և ընտրության շրջանակը վերջին անգամ ստեղծվել են
    private int _current = 1;        // խաղացողի ընթացիկ աշխարհը
    private int? _shownWorld;        // աշխարհը, որում զինվորը վերջին անգամ նկարվել է (null՝ դեռ երբեք)
    private int? _selected;
    private int? _pendingStart;      // սպասող անիմացիայի սկիզբը, եթե ShowAsync-ը կանչվել է մինչև չափ ունենալը
    private double _cell;

    public event EventHandler<int>? WorldTapped;

    public UniverseBoardView()
    {
        _squares = new GraphicsView { BackgroundColor = Colors.Transparent, Drawable = _drawable };

        var tap = new TapGestureRecognizer();
        tap.Tapped += OnSquaresTapped;
        _squares.GestureRecognizers.Add(tap);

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
            // Նախորդ աշխարհը դառնում է անցած (✓), իսկ նորի կոորդինատը թաքնվում է, երբ զինվորը հասնում է։
            SetReached(doneBefore: world, arrived: null);
            await MovePawnAsync(world, StepMs);
            SetReached(doneBefore: world, arrived: world);
        }
    }

    public void SetSavedWorlds(IReadOnlySet<int> worlds)
    {
        _drawable.Saved = worlds;
        _squares.Invalidate();
    }

    public void Select(int? world)
    {
        _selected = world;
        UpdateSelection();
    }

    // «Մտնել»-ի անցման սկզբնական պատկերը (ConstellationTransition). բոլոր վանդակները իրենց գույնով և
    // զինվորի քառակուսին՝ ancestor-ի կոորդինատներով։ Վանդակները նույն չափի են, ինչ կտավում (1 px բաց),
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
        else if (_shownWorld is not null && Math.Abs(width / 8 - _cell) > 0.1)
        {
            // Միայն եթե տախտակը արդեն ցույց է տրվել։ Նախապես ստեղծված ներդիրը (MainTabsPage.PreloadTabs)
            // դասավորվում է մինչև ShowAsync-ը, և այստեղ նկարելը կնշանակեր, որ զինվորը «եղել է» 1-ին
            // աշխարհում, և բացելիս նա կքայլեր ամբողջ ճանապարհը՝ սկզբից։
            Redraw(reached: _current);
        }
    }

    // Կտավը միայն նորից է նկարվում (Invalidate). զինվորը և ընտրության շրջանակը նորից ենք ստեղծում
    // ՄԻԱՅՆ երբ փոխվել է թեման կամ չափը։
    private void Redraw(int reached)
    {
        if (Width <= 0)
            return;

        double cell = Width / 8;
        bool rebuild = _pawn.Content is null || !ReferenceEquals(_drawnTheme, _theme) || Math.Abs(cell - _cell) > 0.1;
        _cell = cell;

        if (rebuild)
        {
            _drawnTheme = _theme;
            _pawn.WidthRequest = _cell;
            _pawn.HeightRequest = _cell;
            _pawn.Content = PieceViews.Create(PieceType.Pawn, PieceColor.White, _cell * 1.15);
            _selection.Stroke = _theme.Highlight;
            _selection.WidthRequest = _cell;
            _selection.HeightRequest = _cell;
            _selection.HorizontalOptions = LayoutOptions.Start;
            _selection.VerticalOptions = LayoutOptions.Start;
        }

        _drawable.Cell = (float)_cell;
        SetReached(doneBefore: reached, arrived: reached);

        PiecePosition pawnSquare = UniverseMap.SquareOf(reached);
        _pawn.TranslationX = pawnSquare.Col * _cell;
        _pawn.TranslationY = pawnSquare.Row * _cell;
        UpdateSelection();
        _shownWorld = _current;
    }

    // Վանդակների տեսքը կախված է նրանից, թե զինվորը որտեղ է. doneBefore-ից փոքր աշխարհները անցած են,
    // իսկ arrived-ում կանգնած է զինվորը (կոորդինատը թաքցված է)։
    private void SetReached(int doneBefore, int? arrived)
    {
        _drawable.DoneBefore = doneBefore;
        _drawable.Arrived = arrived;
        _squares.Invalidate();
    }

    private void OnSquaresTapped(object? sender, TappedEventArgs e)
    {
        if (_cell <= 0 || e.GetPosition(_squares) is not Point point)
            return;

        int col = (int)(point.X / _cell), row = (int)(point.Y / _cell);
        if (col is < 0 or > 7 || row < 0 || row >= Rows)
            return;

        if (UniverseMap.WorldAt(new PiecePosition(row, col)) is int world)
            WorldTapped?.Invoke(this, world);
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

    // Վանդակի գույնը գլխինն է (ֆայլ A…H), ոչ թե շախմատային. բացից մուգ՝ վարկանիշի աճով։
    // Վանդակների միջև 1 px բաց կա, իսկ զինվորի և ընտրության դիրքը col · cell, row · cell է։
    private sealed class SquaresDrawable : IDrawable
    {
        public float Cell { get; set; }
        public int DoneBefore { get; set; } = 1;
        public int? Arrived { get; set; } = 1;
        public IReadOnlySet<int> Saved { get; set; } = new HashSet<int>();

        public void Draw(ICanvas canvas, RectF rect)
        {
            if (Cell <= 0)
                return;

            canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;

            for (int row = 0; row < Rows; row++)
            {
                for (int col = 0; col < 8; col++)
                {
                    var position = new PiecePosition(row, col);
                    if (UniverseMap.WorldAt(position) is int world)
                        DrawSquare(canvas, position, world);
                }
            }
        }

        private void DrawSquare(ICanvas canvas, PiecePosition position, int world)
        {
            var square = new RectF(position.Col * Cell + 1, position.Row * Cell + 1, Cell - 2, Cell - 2);
            Color ink = ChapterColors.Ink(position.Col);
            bool final = position.Row == 0;
            bool done = world < DoneBefore;

            canvas.FillColor = ChapterColors.Background(position.Col);
            canvas.FillRoundedRectangle(square, 4);

            // Կոորդինատը (8-րդ շարքում՝ ★). թույլ՝ փակված աշխարհում, թաքցված՝ զինվորի տակ։
            float opacity = world == Arrived ? 0 : done ? 1 : 0.35f;
            if (opacity > 0)
            {
                canvas.FontSize = Math.Max(Cell * (final ? 0.3f : 0.24f), 9);
                canvas.FontColor = ink.WithAlpha(ink.Alpha * opacity);
                canvas.DrawString(final ? "★" : position.ToString(), square, HorizontalAlignment.Center, VerticalAlignment.Center);
            }

            // Անցած աշխարհ. փոքր ✓ ձախ վերևի անկյունում։
            if (done)
            {
                float size = Math.Max(Cell * 0.26f, 9);
                var center = new PointF(square.X + Cell * 0.06f + size / 2, square.Y + Cell * 0.04f + size / 2);
                AppIcons.DrawCheck(canvas, ink, center, size);
            }

            // Պահված խնդիր այս աշխարհում. ոսկեգույն ժապավեն աջ վերևի անկյունում։
            if (Saved.Contains(world))
            {
                float width = Math.Max(Cell * 0.2f, 7);
                AppIcons.DrawRibbon(canvas, SavedGold, new PointF(square.Right - Cell * 0.08f - width, square.Y), width);
            }
        }
    }
}
