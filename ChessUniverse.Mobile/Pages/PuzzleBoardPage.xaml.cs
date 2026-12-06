using System.ComponentModel;
using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using ChessUniverse.Mobile.ViewModels;

namespace ChessUniverse.Mobile.Pages;

// Մեկ խնդրի էջ։ Այս դասը «ռեժիսոր» է.
//   - տախտակից (PuzzleBoardView) ստանում է, թե ինչ արեց խաղացողը (հպում, քաշում);
//   - ViewModel-ին հարցնում է՝ քայլը ճի՞շտ է;
//   - արդյունքից կախված ցույց է տալիս անիմացիան (սահք, կարմիր վանդակ, պատասխան, մատ)։
// _busy դրոշակը թույլ չի տալիս նոր քայլ սկսել, քանի դեռ նախորդի անիմացիան չի ավարտվել։
public partial class PuzzleBoardPage : ContentPage
{
    private const int WrongHoldMs = 280;
    private const int ReplyDelayMs = 450;
    // Լուծման պահի ժամանակները (տես FinishAsync)։
    private const uint MateFadeMs = 220;
    private const uint ActionsFadeMs = 180;
    private const int MateHoldMs = 300;
    private const uint PanelSlideMs = 340;
    private const int FrameMs = 16;
    private const int PawnStartDelayMs = 80;
    private const uint PawnHopMs = 520;          // մեկ քայլ
    private const uint PawnDoubleHopMs = 380;    // կրկնակի քայլի ամեն ցատկը (երկուսն իրար հետևից)
    private const int NextSquareDelayMs = 90;
    private const int PanelAfterPawnMs = 260;

    private const double LockedCardOpacity = 0.4;

    private static readonly Color GradeGold = Color.FromArgb("#FAC775");
    private static readonly Color GradeGoldInk = Color.FromArgb("#633806");

    private readonly BoardTheme _theme = SettingsService.Instance.BoardTheme;
    private readonly Dictionary<View, double> _cardOpacity = [];   // քարտը → վերջնական թափանցիկությունը (փակը՝ թույլ)

    // readonly չէ. թագուհուց հետո նույն էջում բեռնվում է հաջորդ խնդիրը (LoadPuzzle)։
    private PuzzleBoardViewModel _viewModel = null!;
    private PiecePosition? _selected;
    private IReadOnlyList<PiecePosition> _selectedTargets = [];
    private (PiecePosition From, PiecePosition To)? _lastMove;
    private TaskCompletionSource<PieceType?>? _promotionChoice;
    private bool _busy;
    private bool _entered;   // մուտքի անիմացիան արդեն եղել է
    private bool _doneShown; // լուծման վահանակն արդեն բարձրացել է
    private readonly DateOnly? _dailyDay;
    private readonly bool _archive;

    // dailyDay != null → օրվա խնդիր. չկան զինվորի ուղին և օգնականները (դրանք ֆայլի ճանապարհի մասն են),
    // իսկ լուծելուց հետո «Հաջորդ»-ի փոխարեն բացվում է շարքի էջը։
    // archive = true → անցած օրվա խնդիր. ոչինչ չի գրանցվում, «Հաջորդ»-ը պարզապես վերադառնում է։
    // savedQueue != null → բացվել է պահվածներից (ցանկի id-ները՝ իրենց հերթականությամբ). ներքևում
    // «Դիտել լուծումը»-ն է, իսկ «Հաջորդ»-ը բացում է ցանկի հաջորդ պահվածը (տես PuzzleBoardPage.Saved.cs)։
    public PuzzleBoardPage(ChessPuzzle puzzle, DateOnly? dailyDay = null, bool archive = false, IReadOnlyList<int>? savedQueue = null)
    {
        _dailyDay = dailyDay;
        _archive = archive;
        _saved = savedQueue is not null && dailyDay is null;
        _savedQueue = savedQueue ?? [];
        InitializeComponent();

        Board.SquareTapped += OnSquareTapped;
        Board.DragStarted += OnDragStarted;
        Board.PieceDropped += OnPieceDropped;
        Board.DragCanceled += OnDragCanceled;
        Board.CanDrag = square => !_busy && !_viewModel.IsCompleted && _viewModel.IsOwnPiece(square);
        HintIcon.Content = AppIcons.Telescope(_theme.Palette.Text, 26);
        RestartIcon.Content = AppIcons.Restart(_theme.Palette.Text, 24);
        BackButton.Content = AppIcons.Back(_theme.Palette.Text, 24);

        LoadPuzzle(puzzle);
        PrepareDonePanel();

        if (_saved)
            ConfigureSaved();

        // Մուտքի անիմացիա (OnAppearing). պարունակությունը սկզբում թափանցիկ է, իսկ անիմացիայի սկզբում՝ նաև
        // մի քիչ ներքև (EnterOffset)։
        PageRoot.Opacity = 0;
    }

    private const double EnterOffset = 18;

    // Առաջին անգամ երևալիս պարունակությունը մեղմ հայտնվում է՝ բարձրանալով իր տեղը։
    // Առանց սրա էջը «միանգամից» էր հայտնվում (հատկապես պահված խնդիրներից բացելիս)։
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_entered)
            return;

        _entered = true;
        await WhenDrawnAsync();

        // Շեղումը դնում ենք միայն հիմա, ոչ թե կոնստրուկտորում։ MAUI-ն կարգավիճակի գոտու տակի տեղը (safe area)
        // հաշվում է էջի էկրանային դիրքով՝ ներառյալ TranslationY-ը. եթե առաջին դասավորության պահին էջը շեղված
        // լիներ, այն կհաշվեր 18 dp-ով պակաս, և ամբողջ էջը կմնար այդքան վերև (մինչև հաջորդ դասավորությունը)։
        PageRoot.TranslationY = EnterOffset;
        await Task.WhenAll(
            PageRoot.FadeToAsync(1, 260, Easing.CubicOut),
            PageRoot.TranslateToAsync(0, 0, 300, Easing.CubicOut));
    }

    // OnAppearing-ը կանչվում է ՆԱԽՔԱՆ էջի native View-երի ստեղծումը, դասավորությունը և առաջին նկարը,
    // որոնք միասին մի քանի հարյուր մվ են (հատկապես Debug-ում)։ Եթե մուտքի անիմացիան սկսվեր անմիջապես, այդ
    // ժամանակը այն «կուտեր», և էջը կանգից հետո կհայտնվեր միանգամից՝ արդեն գրեթե վերջնական վիճակում։
    // Դրա համար սպասում ենք, որ էջը կցվի պատուհանին (Loaded) և նկարվի առաջին կադրը, ու միայն հետո
    // սկսում ենք. այդպես անիմացիան երևում է ամբողջությամբ և սահուն։
    private async Task WhenDrawnAsync()
    {
        if (!IsLoaded)
        {
            var loaded = new TaskCompletionSource();
            void OnLoaded(object? sender, EventArgs e)
            {
                Loaded -= OnLoaded;
                loaded.TrySetResult();
            }

            Loaded += OnLoaded;
            await loaded.Task;
        }

        await Task.Delay(2 * FrameMs);

    }

    private async void OnBackTapped(object? sender, TappedEventArgs e) => await Navigation.PopAsync();

    // Վահանակը պահում ենք ամբողջությամբ էկրանից ներքև՝ իր իսկական բարձրությամբ (մեծ տառաչափի
    // դեպքում այն կարող է XAML-ի 400-ից բարձր լինել և «ցցվել» ներքևից)։
    private void PrepareDonePanel()
    {
        DonePanel.SizeChanged += (_, _) =>
        {
            if (!_doneShown && DonePanel.Height > 0)
                DonePanel.TranslationY = DonePanel.Height + 24;
        };
    }

    // Վերնագրի ուղին. ընթացիկ ֆայլի 2…8 շարքերը.
    //   անցած շարքերը — մուգ, թույլ թվով;
    //   զինվորի շարքը — բաց վանդակ՝ զինվորի նկարով;
    //   ուր կհասնի լուծելու դեպքում — տախտակի մուգ գույնով (կրկնակի քայլի դեպքում՝ երկու վանդակ);
    //   առջևում մնացածը — մակերեսի գույնով, թույլ թվով։
    //
    // Վանդակները նկարվում են ՄԵԿ կտավի վրա (TrackDrawable)։ Նախկինում ամեն վանդակ 4 View էր (Border,
    // Grid, երկու Label), ընդհանուր՝ 28, և դրանց ստեղծումն ու նկարելը էջի բացման զգալի մասն էր։
    // Վիճակը (գույն, որ թիվն է երևում, մեծացում) պահվում է TrackCell-ում, և անիմացիաները միայն այն են
    // փոխում ու կտավը վերանկարում (Track.Invalidate)՝ առանց layout-ի։ Զինվորը առանձին View է (TrackPawn),
    // որ ցատկի ժամանակ կարողանա դուրս գալ վանդակներից։
    // Ամեն վանդակում երկու թիվ կա. սովորական (թույլ) և հաջորդ վանդակի (սպիտակ, թավ). երևում է մեկը։
    private const double TrackSquare = 26;
    private const double TrackSpacing = 5;
    private const double TrackBleed = 4;   // կտավը այսքանով մեծ է ամեն կողմից, որ «շնչող» վանդակը չկտրվի
    private readonly Dictionary<int, TrackCell> _trackCells = [];

    private sealed class TrackCell
    {
        public Color Fill { get; set; } = Colors.Transparent;
        public float Scale { get; set; } = 1;
        public float NumberOpacity { get; set; } = 1;
        public float NumberScale { get; set; } = 1;
        public float NextOpacity { get; set; }
    }

    private void UpdateTrack() => ApplyTrackState(_viewModel.PawnRank, _viewModel.NextRank);

    private void ApplyTrackState(int pawnRank, int nextRank)
    {
        EnsureTrackCells();

        for (int rank = PawnJourney.StartRank; rank <= PawnJourney.PromotionRank; rank++)
        {
            TrackCell cell = _trackCells[rank];
            bool next = rank > pawnRank && rank <= nextRank;

            cell.Fill = TrackColor(rank, pawnRank, nextRank);
            cell.Scale = 1;
            cell.NumberOpacity = rank == pawnRank || next ? 0 : 1;
            cell.NumberScale = 1;
            cell.NextOpacity = next ? 1 : 0;
        }
        Track.Invalidate();

        TrackPawn.TranslationX = TrackX(pawnRank);
        TrackPawn.TranslationY = 0;
        TrackPawn.ScaleX = TrackPawn.ScaleY = 1;
    }

    private Color TrackColor(int rank, int pawnRank, int nextRank) =>
        rank < pawnRank ? PassedColor
        : rank == pawnRank ? _theme.Light
        : rank <= nextRank ? _theme.Dark
        : _theme.Palette.Surface;

    private Color PassedColor => _theme.Dark.WithAlpha(0.45f);

    private static double TrackX(int rank) => (rank - PawnJourney.StartRank) * (TrackSquare + TrackSpacing);

    private void EnsureTrackCells()
    {
        if (_trackCells.Count > 0)
            return;

        for (int rank = PawnJourney.StartRank; rank <= PawnJourney.PromotionRank; rank++)
            _trackCells[rank] = new TrackCell();

        // Կտավի չափը ուղու չափն է + TrackBleed ամեն կողմից, իսկ բացասական Margin-ը նույնքանով հետ է
        // բերում այն, որ դասավորության մեջ ուղին զբաղեցնի ճիշտ իր չափը (զինվորի դիրքը՝ TrackX)։
        int count = PawnJourney.PromotionRank - PawnJourney.StartRank + 1;
        Track.WidthRequest = count * TrackSquare + (count - 1) * TrackSpacing + 2 * TrackBleed;
        Track.HeightRequest = TrackSquare + 2 * TrackBleed;
        Track.Margin = new Thickness(-TrackBleed);
        Track.Drawable = new TrackDrawable(_trackCells, _theme.Palette.TextMuted);

        TrackPawn.Content = PieceViews.Create(PieceType.Pawn, PieceColor.White, TrackSquare);
    }

    private sealed class TrackDrawable(Dictionary<int, TrackCell> cells, Color numberColor) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            const float size = (float)TrackSquare;

            foreach (var (rank, cell) in cells)
            {
                float x = (float)(TrackBleed + TrackX(rank)) + size / 2, y = (float)TrackBleed + size / 2;

                canvas.SaveState();
                canvas.Translate(x, y);
                canvas.Scale(cell.Scale, cell.Scale);

                canvas.FillColor = cell.Fill;
                canvas.FillRoundedRectangle(-size / 2, -size / 2, size, size, 6);

                var box = new RectF(-size / 2, -size / 2, size, size);
                canvas.FontSize = 11;

                if (cell.NumberOpacity > 0)
                {
                    canvas.SaveState();
                    canvas.Scale(cell.NumberScale, cell.NumberScale);
                    canvas.Font = Microsoft.Maui.Graphics.Font.Default;
                    canvas.FontColor = numberColor.WithAlpha(numberColor.Alpha * cell.NumberOpacity);
                    canvas.DrawString(rank.ToString(), box, HorizontalAlignment.Center, VerticalAlignment.Center);
                    canvas.RestoreState();
                }

                if (cell.NextOpacity > 0)
                {
                    canvas.Font = Microsoft.Maui.Graphics.Font.DefaultBold;
                    canvas.FontColor = Colors.White.WithAlpha(cell.NextOpacity);
                    canvas.DrawString(rank.ToString(), box, HorizontalAlignment.Center, VerticalAlignment.Center);
                }

                canvas.RestoreState();
            }
        }
    }

    // Ուղու վանդակի անիմացիա. step-ը ստանում է 0…1 (easing-ով) և փոխում վանդակի վիճակը։
    // Անունը եզակի է ամեն վանդակի և հատկության համար. նույն անունով նոր անիմացիան կանգնեցնում է հինը։
    private void AnimateTrack(string name, uint durationMs, Easing easing, Action<float> step) =>
        new Animation(t =>
        {
            step((float)t);
            Track.Invalidate();
        }).Commit(this, name, 16, durationMs, easing);

    private void AnimateTrackFill(int rank, Color to, uint durationMs)
    {
        TrackCell cell = _trackCells[rank];
        Color from = cell.Fill;
        AnimateTrack("TrackFill" + rank, durationMs, Easing.CubicOut, t => cell.Fill = new Color(
            from.Red + (to.Red - from.Red) * t,
            from.Green + (to.Green - from.Green) * t,
            from.Blue + (to.Blue - from.Blue) * t,
            from.Alpha + (to.Alpha - from.Alpha) * t));
    }

    private void FadeTrackNumber(int rank, float to, uint durationMs, Easing? easing = null)
    {
        TrackCell cell = _trackCells[rank];
        float from = cell.NumberOpacity;
        AnimateTrack("TrackNumber" + rank, durationMs, easing ?? Easing.Linear, t => cell.NumberOpacity = from + (to - from) * t);
    }

    private void FadeTrackNext(int rank, float to, uint durationMs)
    {
        TrackCell cell = _trackCells[rank];
        float from = cell.NextOpacity;
        AnimateTrack("TrackNextNumber" + rank, durationMs, Easing.Linear, t => cell.NextOpacity = from + (to - from) * t);
    }

    // Նույնը, ինչ PulseAsync-ը. 40%-ում մեծանում է մինչև peak, մնացածում վերադառնում է 1-ի։
    private void PulseTrackCell(int rank, float peak, uint durationMs)
    {
        TrackCell cell = _trackCells[rank];
        AnimateTrack("TrackPulse" + rank, durationMs, Easing.Linear, t => cell.Scale = t < 0.4f
            ? 1 + (peak - 1) * (float)Easing.CubicOut.Ease(t / 0.4)
            : peak + (1 - peak) * (float)Easing.CubicInOut.Ease((t - 0.4) / 0.6));
    }

    // Ամեն ինչ, ինչը կախված է կոնկրետ խնդրից. ViewModel, տախտակ, քարտեր։
    // Կանչվում է կոնստրուկտորից և թագուհուց հետո (նոր էջ չենք բացում, որ Android-ում էջերի
    // փոխարինման պահին սպիտակ «թարթում» չլինի)։
    private void LoadPuzzle(ChessPuzzle puzzle)
    {
        if (_viewModel is not null)
            _viewModel.PropertyChanged -= OnViewModelChanged;

        // Կողմը որոշվում է ամեն խնդրի համար։ Եթե պետք է, խնդիրը փոխակերպվում է
        // մյուս կողմի համար (գույները փոխվում են, շարքերը շրջվում)։
        PieceColor playerColor = SettingsService.Instance.ResolvePlayerColor();
        _viewModel = new PuzzleBoardViewModel(PuzzleTransform.ForSide(puzzle, playerColor), _dailyDay, _archive);
        _viewModel.PropertyChanged += OnViewModelChanged;
        BindingContext = _viewModel;

        if (_viewModel.IsDaily)
            ConfigureDaily();

        _selected = null;
        _lastMove = _viewModel.PreviousMove;
        // Ցուցատախտակի ձախ մասը. քայլող կողմի զինվորը թեմայի ֆոնի վրա (սովորաբար բաց վանդակի գույնը,
        // որ սև զինվորը լավ երևա. փայտե թեմայում՝ խլացված կանաչ, տես BoardTheme.TurnCell)։
        TurnCell.BackgroundColor = _theme.TurnBackground;
        TurnCell.Content = PieceViews.Create(PieceType.Pawn, playerColor, 44);

        // Խաղացողի կողմը միշտ ներքևում է. սևերի դեպքում տախտակը շրջված է։
        Board.Configure(_theme, flipped: playerColor == PieceColor.Black);
        Board.SetPieces(_viewModel.Board);
        Board.SetMarks(BaseMarks());

        // Օգնության և փոխակերպման քարտերը այստեղ չենք կառուցում. դրանք կառուցվում են առաջին անգամ
        // պետք գալիս (ShowHintMenuAsync, AskPromotionAsync), որ էջը ավելի արագ բացվի։
        UpdateGradeColor();
        ResetGoalFlip();
        UpdateTrack();
        UpdateHintButton();
        UpdateSaveButton();
    }

    // Օրվա խնդիր. ուղին և աստղադիտակը չկան, «Նորից»-ը և «Պահել»-ը կիսում են տողը երկու մասի։
    private void ConfigureDaily()
    {
        TrackHost.IsVisible = false;
        HintButton.IsVisible = false;
        ActionRow.ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)];
        Grid.SetColumn(RestartButton, 0);
        Grid.SetColumn(SaveButton, 1);
        NextButton.Text = LocalizationService.Instance[_viewModel.IsArchive ? "Archive_Back" : "Daily_SeeStreak"];
    }

    // Էջանիշ. պահված չէ → եզրագիծ (տեքստի գույնով), պահված է → լցված ոսկեգույն և թեթև ոսկեգույն ֆոն։
    private void UpdateSaveButton()
    {
        AppPalette palette = _theme.Palette;
        bool saved = SavedPuzzlesStore.IsSaved(_viewModel.PuzzleId);

        SaveIcon.Content = AppIcons.Bookmark(saved ? GradeGold : palette.Text, 24, filled: saved);
        SaveButton.BackgroundColor = saved ? Blend(palette.Surface, GradeGold, 0.15f) : palette.Surface;
    }

    private async void OnSaveTapped(object? sender, TappedEventArgs e)
    {
        SavedPuzzlesStore.Toggle(_viewModel.PuzzleId, ProgressService.Instance.Journey.World);
        UpdateSaveButton();

        await SaveIcon.ScaleToAsync(1.25, 90, Easing.CubicOut);
        await SaveIcon.ScaleToAsync(1, 140, Easing.CubicIn);
    }

    // Երկու գույնի խառնուրդ (amount = 0 → a, 1 → b)։ Կիսաթափանցիկ ֆոնի փոխարեն՝ անթափանց գույն,
    // որ Android-ում ճիշտ երևա։
    private static Color Blend(Color a, Color b, float amount) => new(
        a.Red + (b.Red - a.Red) * amount,
        a.Green + (b.Green - a.Green) * amount,
        a.Blue + (b.Blue - a.Blue) * amount);

    // Եթե այս ֆայլում օգնական չի մնացել, աստղադիտակը թույլ է երևում (բայց սեղմվում է,
    // որ քարտերի վրա երևա, թե ինչու)։
    private void UpdateHintButton() => HintButton.Opacity = _viewModel.HasAnyHint ? 1 : 0.45;

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PuzzleBoardViewModel.GradeText))
            UpdateGradeColor();
        else if (e.PropertyName is nameof(PuzzleBoardViewModel.PawnRank) or nameof(PuzzleBoardViewModel.NextRank))
            UpdateTrack();
    }

    // Ցուցատախտակի աջ մասը. «!!»՝ մուգ ոսկեգույն տառ ոսկե ֆոնի վրա, «!»՝ ավելի բաց ֆոնի վրա,
    // «✓» (օգնությամբ)՝ զուսպ, առանց ոսկու։
    private void UpdateGradeColor()
    {
        (Color background, Color text) = _viewModel.Grade switch
        {
            SolveGrade.Brilliant => (GradeGold, GradeGoldInk),
            SolveGrade.Good => (GradeGold.WithAlpha(0.55f), GradeGoldInk),
            _ => (_theme.Palette.Surface, _theme.Palette.TextMuted),
        };

        GradeCell.BackgroundColor = background;
        GradeLabel.TextColor = text;
    }

    // Լուծման վահանակի գնահատականը մուգ ֆոնի վրա է, դրա համար այնտեղ ոսկին տառի գույն է։
    private Color GradeAccent()
    {
        AppPalette palette = _theme.Palette;
        bool lightTheme = palette.Background.GetLuminosity() > 0.5f;

        return _viewModel.IsAssisted ? palette.TextMuted : lightTheme ? palette.Accent : GradeGold;
    }

    // ---------------------------------------------------------------
    // Խաղացողի գործողությունները տախտակի վրա
    // ---------------------------------------------------------------

    private async void OnSquareTapped(object? sender, PiecePosition square)
    {
        // Լուծելուց հետո տախտակին հպելը բացում է վահանակը (առանց սպասելու ուղու զինվորի ցատկին)։
        if (_viewModel.IsCompleted)
        {
            RequestDonePanel();
            return;
        }

        if (_busy)
            return;

        if (_viewModel.IsOwnPiece(square))
        {
            // Արդեն ընտրված խաղաքարին կրկին հպելը փակում է կետերը։ Բացառություն՝ եթե այս նույն հպումը
            // մի փոքր սահեց և հենց նոր ընտրեց խաղաքարը քաշման սկզբով (OnDragStarted)։
            if (square.Equals(_selected) && !DragJustSelected(square))
                Deselect();
            else
                Select(square);
            return;
        }

        if (_selected is { } from)
            await PlayAsync(from, square);
    }

    private PiecePosition? _dragSelected;
    private long _dragSelectedAt;

    private void OnDragStarted(object? sender, PiecePosition square)
    {
        if (_busy || !_viewModel.IsOwnPiece(square))
            return;

        if (!square.Equals(_selected))
        {
            _dragSelected = square;
            _dragSelectedAt = Environment.TickCount64;
        }

        Select(square);
    }

    // Հպումը, որը մի քիչ սահում է, կարող է նախ սկսել քաշումը (ընտրում է խաղաքարը), հետո նաև հպում
    // համարվել։ Այդ դեպքում հպումը չպետք է նույն պահին փակի հենց նոր բացված կետերը։
    private bool DragJustSelected(PiecePosition square) =>
        square.Equals(_dragSelected) && Environment.TickCount64 - _dragSelectedAt < TapAfterDragMs;

    private const long TapAfterDragMs = 500;

    // Խաղաքարը վերցրեց, բայց հետ դրեց նույն վանդակում. ընտրությունը և կետերը հանվում են։
    private void OnDragCanceled(object? sender, PiecePosition square)
    {
        // PiecePosition-ը class է առանց == օպերատորի, դրա համար համեմատում ենք Equals-ով (արժեքով)։
        if (!_busy && square.Equals(_selected))
            Deselect();
    }

    private async void OnPieceDropped(object? sender, (PiecePosition From, PiecePosition To) drop)
    {
        if (_busy || !_viewModel.IsOwnPiece(drop.From))
        {
            await Board.SlideBackAsync(drop.From);
            return;
        }

        await PlayAsync(drop.From, drop.To);
    }

    private void Select(PiecePosition square)
    {
        _selected = square;
        _selectedTargets = _viewModel.GetLegalTargets(square);
        Board.SetMarks(BaseMarks() with
        {
            Selected = square,
            Targets = _selectedTargets,
        });
        _viewModel.ShowSelectTarget();
    }

    // Ընտրության ժամանակ արդեն հաշված հնարավոր քայլերը (կետերի համար)։ Քայլ անելիս դրանք նորից
    // չենք հաշվում, որ սահելու անիմացիան սկսվի անմիջապես, առանց UI թելում քայլերի գեներացիայի։
    private IReadOnlyList<PiecePosition> TargetsOf(PiecePosition from) =>
        from.Equals(_selected) ? _selectedTargets : _viewModel.GetLegalTargets(from);

    private void Deselect()
    {
        _selected = null;
        Board.SetMarks(BaseMarks());
    }

    // Նշումներ, որոնք միշտ պետք է երևան. վերջին քայլը և գործող օգնությունները։
    private BoardMarks BaseMarks() => new()
    {
        LastMove = _lastMove,
        Zone = _viewModel.HintZone,
        HintPiece = _viewModel.HintPiece,
        HintArrow = _viewModel.HintArrow,
    };

    // ---------------------------------------------------------------
    // Քայլը և դրա անիմացիան
    // ---------------------------------------------------------------

    private async Task PlayAsync(PiecePosition from, PiecePosition to)
    {
        _busy = true;
        try
        {
            if (!TargetsOf(from).Contains(to))
            {
                await Board.SlideBackAsync(from);
                Deselect();
                _viewModel.ShowInvalid();
                return;
            }

            PieceType? promotion = null;
            if (IsPromotionMove(from, to))
            {
                promotion = await AskPromotionAsync();
                if (promotion is null)
                {
                    await Board.SlideBackAsync(from);
                    Deselect();
                    return;
                }
            }

            // Սահելը և քայլի ստուգումը միաժամանակ. ստուգումը ֆոնային թելում է (AttemptAsync)։
            Task slide = Board.SlideAsync(from, to);
            Task<MoveAttempt> check = _viewModel.AttemptAsync(from, to, promotion);
            await slide;
            MoveAttempt attempt = await check;
            await _viewModel.MarkDailyPlayedAsync();   // սովորական խնդրում ոչինչ չի անում

            switch (attempt.Status)
            {
                case PuzzleMoveStatus.IncorrectMove:
                    await ShowWrongMoveAsync(from, to, attempt.Restarted);
                    break;

                case PuzzleMoveStatus.CorrectMove or PuzzleMoveStatus.Completed:
                    await ShowCorrectMoveAsync(from, to, attempt);
                    break;

                default:
                    await Board.SlideBackAsync(from);
                    Deselect();
                    break;
            }
        }
        finally
        {
            _busy = false;
        }
    }

    // Սխալ. վանդակը կարմրում է, խաղաքարը մի պահ մնում է այնտեղ, հետո վերադառնում։
    private async Task ShowWrongMoveAsync(PiecePosition from, PiecePosition to, bool restarted)
    {
        _selected = null;
        Board.SetMarks(BaseMarks() with { Wrong = to });
        await Task.Delay(WrongHoldMs);
        await Board.SlideBackAsync(from);

        if (restarted)
        {
            _lastMove = _viewModel.PreviousMove;   // սկզբնական դիրքում՝ հակառակորդի վերջին քայլը
            Board.SetPieces(_viewModel.Board);
        }

        Board.SetMarks(BaseMarks());
    }

    private async Task ShowCorrectMoveAsync(PiecePosition from, PiecePosition to, MoveAttempt attempt)
    {
        _selected = null;
        _lastMove = (from, to);
        Board.SetPieces(attempt.BoardAfterPlayer!);

        // Մատի քայլից հետո նշումները անմիջապես փոխարինում է FinishAsync-ը (մատի վանդակով). այստեղ
        // նույնը երկու անգամ նկարելը ավելորդ աշխատանք էր հենց ամենազգայուն պահին։
        bool finalMove = attempt.Status == PuzzleMoveStatus.Completed && attempt.Replies is not { Count: > 0 };
        if (!finalMove)
            Board.SetMarks(BaseMarks());

        // Հակառակորդի պատասխանը՝ կարճ դադարից հետո, որ հասկանալի լինի, թե ինչ կատարվեց։
        foreach (var (move, boardAfter) in attempt.Replies ?? [])
        {
            await Task.Delay(ReplyDelayMs);
            await Board.SlideAsync(move.Start!, move.Target!);
            _lastMove = (move.Start!, move.Target!);
            Board.SetPieces(boardAfter);
            Board.SetMarks(BaseMarks());
        }

        if (attempt.Status == PuzzleMoveStatus.Completed)
            await FinishAsync(attempt.IsMate);
        else if (attempt.Replies is { Count: > 0 })
            _viewModel.ShowKeepGoing();
    }

    // Լուծման պահը։ Ամեն ինչ ընթանում է անընդհատ շարժումով, առանց «մեռած» դադարի.
    //   1. թագավորի կարմիր վանդակը մեղմ վառվում է (միայն իսկական մատի դեպքում), կոճակների տողը մարում է,
    //      ցուցատախտակի թիվը թերթվում և դառնում է «#», իսկ լուծումը պահվում է (ֆոնային թելում);
    //   2. գնահատականի վրայով փայլ է անցնում, իսկ վերևի ուղու վրա զինվորը ցատկում է իր նոր վանդակ.
    //      թողած վանդակը ստանում է իր թիվը, իսկ հաջորդ հասանելիք վանդակը՝ իր մուգ գույնը;
    //   3. վահանակը բարձրանում է ներքևից (այն նախապես դասավորված է, տես PrepareDonePanel)։
    // Բոլոր անիմացիաները միայն transform-ներ, թափանցիկություն և գույն են. layout չեն պահանջում։
    private async Task FinishAsync(bool isMate)
    {
        PiecePosition? matedKing = isMate
            ? FindKing(_viewModel.Board, ChessRules.Opposite(_viewModel.PlayerColor))
            : null;

        // Զինվորը շարժվում է միայն ուղու սովորական խնդրում (ոչ օրվա խնդիր, ոչ վարժություն)։ Սա պետք է
        // որոշել ՄԻՆՉԵՎ լուծումը պահելը. դրանից հետո խնդիրն արդեն «լուծված» է, և IsPractice-ը true կդառնա։
        bool pawnMayMove = !_viewModel.IsDaily && !_viewModel.IsPractice && TrackHost.IsVisible;
        PawnJourney before = ProgressService.Instance.Journey;
        int fromFile = before.File, fromRank = _viewModel.PawnRank;

        // IsVisible = false չենք անում. տողը կհաներ իր տեղը, և դասավորությունը կփոխվեր։
        // Թափանցիկ ու «անզգա» տողը պահում է տեղը, դրա համար տախտակը մնում է նույն դիրքում։
        ActionRow.InputTransparent = true;

        // Էջի ցանկացած դատարկ տեղում (վերնագիր, ցուցատախտակ, լուսանցքներ) հպումը նույնպես բացում է
        // վահանակը։ Ավելացնում ենք միայն հիմա, որ խաղի ընթացքում այն չխանգարի տախտակի ժեստերին։
        var pageTap = new TapGestureRecognizer();
        pageTap.Tapped += OnPageTapped;
        PageRoot.GestureRecognizers.Add(pageTap);

        Task<string> record = _viewModel.RecordSolveAsync();
        await Task.WhenAll(
            Board.ShowMateAsync(new BoardMarks { LastMove = _lastMove, Mate = matedKing }, MateFadeMs),
            ActionRow.FadeToAsync(0, ActionsFadeMs, Easing.CubicOut),
            FlipGoalAsync(),
            record);

        _ = ShineGradeAsync();

        string pawnText = await record;
        ChessPuzzle? next = ProgressService.Instance.NextPuzzle();
        PawnJourney after = ProgressService.Instance.Journey;

        DoneGradeLabel.Text = _viewModel.GradeText;
        DoneGradeLabel.TextColor = GradeAccent();
        DonePawnLabel.Text = pawnText;
        if (_saved)
            PrepareNextSaved();
        else
            NextButton.IsVisible = _viewModel.IsDaily || next is not null;

        // Տեքստերի փոփոխությունը վահանակի դասավորությունն է թարմացնում. թողնում ենք, որ դա կատարվի
        // հաջորդ կադրում, նախքան շարժումը կսկսվի, այլապես անիմացիայի առաջին կադրը կուշանար։
        await Task.Delay(FrameMs);

        // Այսուհետ էկրանին հպելը բացում է վահանակը անմիջապես (ShowDonePanelAsync), իսկ զինվորը շարունակում
        // է իր ցատկը վահանակի տակից երևացող ուղու վրա։ Եթե հպումն եղել է ավելի շուտ, վահանակը բացվում է հիմա։
        _donePanelReady = true;
        if (_donePanelRequested)
            _ = ShowDonePanelAsync();

        if (pawnMayMove && after.File == fromFile && after.Rank > fromRank)
        {
            await Task.Delay(PawnStartDelayMs);
            await AnimatePawnStepAsync(fromRank, after.Rank, NextRankAfter(after, next));
        }
        else
        {
            await Task.Delay(MateHoldMs);   // մատը պետք է մի պահ երևա, նախքան վահանակը կծածկի ուշադրությունը
        }

        // Չհպելու դեպքում վահանակը բարձրանում է ինքնուրույն, զինվորի ցատկից հետո (ինչպես նախկինում)։
        await ShowDonePanelAsync();
    }

    private bool _donePanelReady;      // վահանակի տեքստերը լցված են, այն կարելի է բացել
    private bool _donePanelRequested;  // խաղացողը հպել է էկրանին, նախքան վահանակը պատրաստ էր
    private bool _pawnStopped;         // «Հաջորդ»/«Գլխավոր». ուղու զինվորի անիմացիան այլևս պետք չէ

    // Լուծելուց հետո էկրանին (տախտակին, վերնագրին, դատարկ տեղում) հպելը բացում է վահանակը՝ առանց
    // սպասելու, որ զինվորը ավարտի իր ցատկը։
    private void RequestDonePanel()
    {
        if (!_viewModel.IsCompleted || _doneShown)
            return;

        if (_donePanelReady)
            _ = ShowDonePanelAsync();
        else
            _donePanelRequested = true;
    }

    private void OnPageTapped(object? sender, TappedEventArgs e) => RequestDonePanel();

    // Վահանակը բարձրանում է միայն մեկ անգամ (հպումից կամ ինքնուրույն՝ որն առաջինը լինի)։
    private async Task ShowDonePanelAsync()
    {
        if (_doneShown)
            return;

        _doneShown = true;
        DonePanel.InputTransparent = false;
        await DonePanel.TranslateToAsync(0, 0, PanelSlideMs, Easing.CubicOut);

        // Ծանուցման թույլտվությունը խնդրում ենք այստեղ (առաջին լուծված օրվա խնդրից հետո), ոչ թե
        // ծրագիրը բացելիս. այս պահին խաղացողը հասկանում է, թե ինչի համար է հիշեցումը։
        if (_viewModel.IsDaily && !_viewModel.IsArchive)
            await Daily.ReminderService.Instance.AskPermissionOnceAsync();
    }

    // «Հաջորդ» կամ «Գլխավոր». ուղու զինվորի ցատկը (եթե դեռ ընթացքում է) կանգնում է. նոր էջում ուղին
    // արդեն ցույց է տալիս զինվորի վերջնական տեղը։
    private void StopPawnAnimation()
    {
        _pawnStopped = true;
        this.AbortAnimation("PawnHop");
    }

    // Հաջորդ խնդրի «ուր կհասնի զինվորը» (ինչպես այն կերևա հաջորդ էջի ուղու վրա)՝ լավագույն գնահատականով։
    private static int NextRankAfter(PawnJourney journey, ChessPuzzle? next)
    {
        if (next is null)
            return journey.Rank;

        PawnJourney preview = ProgressService.Instance.PreviewSolve(next.Id, SolveGrade.Brilliant);
        return preview.File == journey.File ? preview.Rank : journey.Rank;
    }

    // ---------------------------------------------------------------
    // Լուծման անիմացիաներ. ցուցատախտակ և զինվորի քայլը ուղու վրա
    // ---------------------------------------------------------------

    private void ResetGoalFlip()
    {
        GoalNumberLabel.Opacity = 1;
        GoalNumberLabel.RotationX = 0;
        GoalHashLabel.Opacity = 0;
        GoalHashLabel.RotationX = -90;
        GoalTextLabel.Opacity = 1;
        GoalDoneLabel.Opacity = 0;
        GoalSuffixLabel.Opacity = 1;
        GoalLabelCell.TranslationX = GoalNumberCell.TranslationX = 0;

        // «#»-ը կարմիր է. բաց թեմայում՝ մուգ կարմիր, մուգ թեմայում՝ բաց, որ լավ ընթեռնելի լինի։
        bool lightTheme = _theme.Palette.Background.GetLuminosity() > 0.5f;
        GoalHashLabel.TextColor = Color.FromArgb(lightTheme ? "#A32D2D" : "#F09595");
    }

    // «Մատ 1 քայլում» → «Մատ #»։ Թիվը թերթվում է (պտտվում է X առանցքով մինչև «կողքով» կանգնելը), և նրա
    // տեղում բացվում է «#»-ը՝ մի փոքր անցնելով 0°-ից և վերադառնալով, ինչպես թերթվող ցուցատախտակում։
    // Միաժամանակ «քայլում»-ը մարում է, «Mate in»-ը փոխարինվում է «Mate»-ով, և խումբը տեղաշարժվում է,
    // որ մնա կենտրոնում։ Տեղաշարժը հաշվում ենք արդեն դասավորված տարրերի լայնություններից։
    private async Task FlipGoalAsync()
    {
        if (!_viewModel.IsMateGoal)
            return;

        // Աջից ազատվող տեղը (քայլում + բացատ) և ձախից ազատվողը («Mate in» → «Mate»)։ Խումբը շարժում ենք
        // դրանց տարբերության կեսով, որ տեսանելի մասը մնա նույն կենտրոնում։
        double rightGap = GoalSuffixLabel.IsVisible ? GoalSuffixLabel.Width + 6 : 0;
        double leftGap = Math.Max(0, GoalTextLabel.Width - GoalDoneLabel.Width);
        double shift = (rightGap - leftGap) / 2;

        // «Mate in»-ը նախ մարում է, և միայն դրանից հետո է հայտնվում «Mate»-ը. միաժամանակ երկուսը
        // իրար վրա կերևային («MaMate»), որովհետև աջ եզրով են հավասարեցված։
        _ = GoalSuffixLabel.FadeToAsync(0, 150, Easing.CubicIn);
        _ = GoalTextLabel.FadeToAsync(0, 110, Easing.CubicIn);
        _ = ShowDoneLabelAsync();
        await GoalNumberLabel.RotateXToAsync(90, 150, Easing.CubicIn);

        GoalNumberLabel.Opacity = 0;
        GoalHashLabel.Opacity = 1;
        _ = GoalLabelCell.TranslateToAsync(shift, 0, 260, Easing.CubicOut);
        _ = GoalNumberCell.TranslateToAsync(shift, 0, 260, Easing.CubicOut);
        await GoalHashLabel.RotateXToAsync(8, 195, Easing.CubicOut);
        await GoalHashLabel.RotateXToAsync(0, 65, Easing.CubicIn);

        async Task ShowDoneLabelAsync()
        {
            await Task.Delay(110);
            await GoalDoneLabel.FadeToAsync(1, 180, Easing.CubicOut);
        }
    }

    // Գնահատականի վրայով անցնող փայլ և թեթև «շնչում»։
    private async Task ShineGradeAsync()
    {
        GradeShine.TranslationX = -24;
        GradeShine.Opacity = 1;
        _ = PulseAsync(GradeCell, 1.07, 460);
        await GradeShine.TranslateToAsync(56, 0, 460, Easing.CubicInOut);
        GradeShine.Opacity = 0;
    }

    private static async Task PulseAsync(VisualElement view, double peak, uint durationMs)
    {
        await view.ScaleToAsync(peak, (uint)(durationMs * 0.4), Easing.CubicOut);
        await view.ScaleToAsync(1, (uint)(durationMs * 0.6), Easing.CubicInOut);
    }

    // Զինվորը ցատկում է fromRank-ից toRank (կրկնակի քայլի դեպքում՝ երկու իրար հաջորդող ցատկ), հետո
    // հաջորդ հասանելիք վանդակ(ներ)ը «շնչելով» ստանում են իրենց մուգ գույնը։
    private async Task AnimatePawnStepAsync(int fromRank, int toRank, int nextRank)
    {
        bool single = toRank - fromRank == 1;
        for (int rank = fromRank; rank < toRank && !_pawnStopped; rank++)
            await HopAsync(rank, rank + 1, single ? PawnHopMs : PawnDoubleHopMs);

        await Task.Delay(NextSquareDelayMs);
        if (_pawnStopped)
            return;

        for (int rank = toRank + 1; rank <= nextRank && rank <= PawnJourney.PromotionRank; rank++)
        {
            AnimateTrackFill(rank, _theme.Dark, 380);
            FadeTrackNumber(rank, 0, 160);
            FadeTrackNext(rank, 1, 220);
            PulseTrackCell(rank, 1.16f, 380);
        }

        // Վահանակը արդեն բաց է (հպումով), ուրեմն այլևս սպասելու բան չկա։
        if (!_doneShown)
            await Task.Delay(PanelAfterPawnMs);
    }

    // Մեկ ցատկ մեկ վանդակով. զինվորը նախ թեթև «վեր է կենում», աղեղով թռչում է, վայրէջքին մի պահ
    // «սեղմվում» է (ScaleY < 1), հետո վերադառնում իր ձևին։ Ցատկի 14%-ին թողած վանդակը սկսում է ստանալ
    // անցած վանդակի գույնը և իր թիվը, իսկ 86%-ին (վայրէջք) նոր վանդակը դառնում է զինվորի վանդակ։
    private async Task HopAsync(int fromRank, int toRank, uint durationMs)
    {
        double x0 = TrackX(fromRank), x1 = TrackX(toRank);

        var hop = new Animation
        {
            { 0, 1, new Animation(v => TrackPawn.TranslationX = v, x0, x1, Easing.CubicInOut) },
            { 0, 0.14, new Animation(v => TrackPawn.TranslationY = v, 0, -3, Easing.CubicOut) },
            { 0.14, 0.5, new Animation(v => TrackPawn.TranslationY = v, -3, -17, Easing.CubicOut) },
            { 0.5, 0.86, new Animation(v => TrackPawn.TranslationY = v, -17, 0, Easing.CubicIn) },
            { 0, 0.14, new Animation(v => TrackPawn.ScaleX = v, 1, 1.08) },
            { 0.14, 0.86, new Animation(v => TrackPawn.ScaleX = v, 1.08, 1.06) },
            { 0.86, 1, new Animation(v => TrackPawn.ScaleX = v, 1.06, 1) },
            { 0, 0.14, new Animation(v => TrackPawn.ScaleY = v, 1, 1.04) },
            { 0.14, 0.5, new Animation(v => TrackPawn.ScaleY = v, 1.04, 1.06) },
            { 0.5, 0.86, new Animation(v => TrackPawn.ScaleY = v, 1.06, 0.9, Easing.CubicIn) },
            { 0.86, 1, new Animation(v => TrackPawn.ScaleY = v, 0.9, 1, Easing.CubicOut) },
        };

        var done = new TaskCompletionSource();
        hop.Commit(this, "PawnHop", 16, durationMs, finished: (_, _) => done.TrySetResult());

        // Թողած վանդակը. անցած վանդակի գույն և իր թիվը (մեղմ մեծանալով երևում է)։
        await Task.Delay((int)(durationMs * 0.14));
        if (_pawnStopped)
            return;

        TrackCell from = _trackCells[fromRank];
        AnimateTrackFill(fromRank, PassedColor, 300);
        this.AbortAnimation("TrackNextNumber" + fromRank);
        from.NextOpacity = 0;
        from.NumberScale = 0.5f;
        AnimateTrack("TrackNumber" + fromRank, 280, Easing.CubicOut, t =>
        {
            from.NumberOpacity = t;
            from.NumberScale = 0.5f + 0.5f * t;
        });

        // Վայրէջք. նոր վանդակը դառնում է զինվորի վանդակ (բաց գույն, թիվը թաքնվում է)։
        await Task.Delay((int)(durationMs * 0.72));
        if (_pawnStopped)
            return;

        AnimateTrackFill(toRank, _theme.Light, 200);
        FadeTrackNext(toRank, 0, 120);
        FadeTrackNumber(toRank, 0, 120);

        await done.Task;
        TrackPawn.TranslationX = x1;
        TrackPawn.TranslationY = 0;
        TrackPawn.ScaleX = TrackPawn.ScaleY = 1;
    }


    // ---------------------------------------------------------------
    // Կոճակներ
    // ---------------------------------------------------------------

    // ---------------------------------------------------------------
    // Օգնություն. աստղադիտակ → 4 խաղաքար-քարտ → ընտրածի անիմացիան տախտակի վրա
    // ---------------------------------------------------------------

    private async void OnHintClicked(object? sender, TappedEventArgs e)
    {
        if (_busy || _viewModel.IsCompleted)
            return;

        await ShowHintMenuAsync();
    }

    private async void OnHintMenuBackgroundTapped(object? sender, TappedEventArgs e) => await HideHintMenuAsync();

    // Օգնության «հովհարը» և փոխակերպման ընտրությունը էջի վրայի շերտեր են, որոնք շատ խնդիրներում երբեք
    // չեն բացվում։ Նախկինում դրանք XAML-ում էին, և ամեն էջի բացման ժամանակ ստեղծվում էին նաև անտեսանելի.
    // հիմա ստեղծվում են միայն առաջին անգամ պետք գալիս։ Հատկությունները նույն անուններն ունեն, ինչ XAML-ում։
    private Grid? _hintMenu;
    private Grid? _hintCards;
    private Label? _hintPromotionLabel;
    private Label? _hintHelperLabel;

    private Grid HintMenu => EnsureHintMenu();
    private Grid HintCards { get { EnsureHintMenu(); return _hintCards!; } }
    private Label HintPromotionLabel { get { EnsureHintMenu(); return _hintPromotionLabel!; } }
    private Label HintHelperLabel { get { EnsureHintMenu(); return _hintHelperLabel!; } }

    //   Ընտրիր օգնականը
    //   ♕ ♖ → ♕          ← ինչ փոխակերպումներ կան հիմա և ինչ կմնա
    //   [♘] [♗] [♖] [♕]   ← քարտերը (BuildHintCards)
    // Ֆոնին հպելը փակում է հովհարը։
    private Grid EnsureHintMenu()
    {
        if (_hintMenu is not null)
            return _hintMenu;

        _hintPromotionLabel = new Label { FontSize = 13, TextColor = Color.FromArgb("#DDDDDD"), HorizontalTextAlignment = TextAlignment.Center };
        _hintHelperLabel = new Label { FontSize = 13, TextColor = Color.FromArgb("#FAC775"), HorizontalTextAlignment = TextAlignment.Center, IsVisible = false };
        _hintCards = new Grid { ColumnSpacing = 8, Margin = new Thickness(0, 8, 0, 0) };

        _hintMenu = new Grid
        {
            BackgroundColor = Color.FromArgb("#99000000"),
            IsVisible = false,
            Children =
            {
                new VerticalStackLayout
                {
                    VerticalOptions = LayoutOptions.End,
                    Spacing = 10,
                    Padding = new Thickness(24, 0, 24, 96),
                    MaximumWidthRequest = 480,
                    Children =
                    {
                        new Label { Text = Loc["Hint_Choose"], FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, HorizontalTextAlignment = TextAlignment.Center },
                        _hintPromotionLabel,
                        _hintHelperLabel,
                        _hintCards,
                    },
                },
            },
        };

        AddOverlay(_hintMenu, OnHintMenuBackgroundTapped);
        return _hintMenu;
    }

    // Շերտը ծածկում է ամբողջ էջը (երկու տողը)՝ մնացած ամեն ինչի վրայից։
    private void AddOverlay(Grid overlay, EventHandler<TappedEventArgs> backgroundTapped)
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += backgroundTapped;
        overlay.GestureRecognizers.Add(tap);

        Grid.SetRowSpan(overlay, 2);
        PageRoot.Add(overlay);
    }

    private void BuildHintCards()
    {
        (HintKind Kind, PieceType Piece, string NameKey, string TextKey)[] cards =
        [
            (HintKind.Knight, PieceType.Knight, "Piece_Knight", "Hint_KnightText"),
            (HintKind.Bishop, PieceType.Bishop, "Piece_Bishop", "Hint_BishopText"),
            (HintKind.Rook, PieceType.Rook, "Piece_Rook", "Hint_RookText"),
            (HintKind.Queen, PieceType.Queen, "Piece_Queen", "Hint_QueenText"),
        ];

        LocalizationService loc = LocalizationService.Instance;
        AppPalette palette = _theme.Palette;

        // Նոր խնդրի համար քարտերը կառուցվում են նորից (հասանելիությունը կարող է փոխվել)։
        HintCards.Children.Clear();
        HintCards.ColumnDefinitions.Clear();
        _cardOpacity.Clear();
        HintHelperLabel.IsVisible = false;

        for (int i = 0; i < cards.Length; i++)
        {
            var (kind, piece, nameKey, textKey) = cards[i];
            bool available = _viewModel.IsHintAvailable(kind);
            bool used = _viewModel.IsHintUsed(kind);

            // Անհասանելի քարտը. նկարագրության փոխարեն՝
            //   «✓ Օգտագործված», եթե այս ֆայլում արդեն օգտագործել ես;
            //   «🔒 Փակ է», եթե այս օգնականը չունես (նախորդ փոխակերպումը ուրիշ խաղաքար էր)։
            View description = available
                ? new Label { Text = loc[textKey], FontSize = 11, TextColor = palette.TextMuted, HorizontalTextAlignment = TextAlignment.Center, HeightRequest = 30 }
                : new HorizontalStackLayout
                {
                    Spacing = 4,
                    HeightRequest = 30,
                    HorizontalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new ContentView
                        {
                            Content = used ? AppIcons.Check(palette.TextMuted, 13) : AppIcons.Lock(palette.TextMuted, 13),
                            VerticalOptions = LayoutOptions.Center,
                        },
                        new Label { Text = loc[used ? "Hint_Used" : "Hint_Locked"], FontSize = 11, TextColor = palette.TextMuted, VerticalOptions = LayoutOptions.Center },
                    },
                };

            var card = new Border
            {
                BackgroundColor = palette.Surface,
                Stroke = available ? _theme.Highlight : palette.TextMuted,
                StrokeThickness = 1.5,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
                Padding = new Thickness(4, 10),
                Content = new VerticalStackLayout
                {
                    Spacing = 4,
                    Children =
                    {
                        new Border
                        {
                            WidthRequest = 52,
                            HeightRequest = 52,
                            BackgroundColor = _theme.Light,
                            StrokeThickness = 0,
                            StrokeShape = new Microsoft.Maui.Controls.Shapes.Ellipse(),
                            HorizontalOptions = LayoutOptions.Center,
                            Content = PieceViews.Create(piece, PieceColor.White, 52),
                        },
                        new Label { Text = loc[nameKey], FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = palette.Text, HorizontalTextAlignment = TextAlignment.Center },
                        description,
                    },
                },
            };

            // Փակ քարտին հպելը միայն «ցնցում» է այն՝ ցույց տալով, որ այս օգնականը չունես։
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) =>
            {
                if (available)
                    await ChooseHintAsync(kind);
                else
                    await ShakeAsync(card);
            };
            card.GestureRecognizers.Add(tap);
            _cardOpacity[card] = available ? 1 : LockedCardOpacity;

            HintCards.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            HintCards.Add(card, i, 0);
        }

        // Եթե օգնականը մեկն է, քարտերի վերևում գրում ենք, թե որն է և որտեղից։
        if (_viewModel.OnlyHintPiece is { } only)
        {
            HintHelperLabel.Text = loc.Format("Hint_OnlyPiece", loc[$"Piece_{only}"]);
            HintHelperLabel.IsVisible = true;
        }
    }

    // Ձախ-աջ արագ տատանում (ինչպես «ոչ» գլխով)։
    private static async Task ShakeAsync(View view)
    {
        foreach (double x in new[] { -8.0, 8, -6, 6, -3, 0 })
            await view.TranslateToAsync(x, view.TranslationY, 40);
    }

    // Հովհար. քարտերը դուրս են թռչում ներքևից՝ մեկը մյուսի հետևից (stagger), թեքված ինչպես
    // ձեռքի խաղաթղթերը. եզրայինները մի փոքր ցածր են և ավելի թեք, մեջտեղինները՝ ուղիղ։
    private async Task ShowHintMenuAsync()
    {
        BuildHintCards();   // ամեն անգամ նորից. օգտագործված օգնականը պետք է երևա որպես «Օգտագործված»

        UpdateHintPromotionLabel();

        HintMenu.Opacity = 0;
        HintMenu.IsVisible = true;

        var cards = HintCards.Children.OfType<View>().ToList();
        double middle = (cards.Count - 1) / 2.0;

        foreach (View card in cards)
        {
            card.TranslationY = 160;
            card.Scale = 0.4;
            card.Opacity = 0;
        }

        _ = HintMenu.FadeToAsync(1, 150);

        var animations = new List<Task>();
        for (int i = 0; i < cards.Count; i++)
        {
            View card = cards[i];
            double offset = i - middle;        // -1.5, -0.5, 0.5, 1.5
            card.Rotation = offset * 18;

            animations.Add(FanOutAsync(card, delayMs: i * 60,
                rotation: offset * 4, lift: Math.Abs(offset) * 8, opacity: _cardOpacity[card]));
        }

        await Task.WhenAll(animations);
    }

    private static async Task FanOutAsync(View card, int delayMs, double rotation, double lift, double opacity)
    {
        await Task.Delay(delayMs);
        await Task.WhenAll(
            card.TranslateToAsync(0, lift, 340, Easing.SpringOut),
            card.ScaleToAsync(1, 300, Easing.CubicOut),
            card.RotateToAsync(rotation, 340, Easing.CubicOut),
            card.FadeToAsync(opacity, 160));
    }

    private async Task HideHintMenuAsync()
    {
        if (_hintMenu is not { IsVisible: true })
            return;

        var cards = HintCards.Children.OfType<View>().ToList();
        await Task.WhenAll(cards.Select(card => card.TranslateToAsync(0, 160, 180, Easing.CubicIn))
            .Append(HintMenu.FadeToAsync(0, 180)));

        HintMenu.IsVisible = false;
    }

    // Քարտերի վերևում. ինչ փոխակերպումներ կան հիմա և ինչ կմնա այս օգնությունից հետո։
    private void UpdateHintPromotionLabel()
    {
        LocalizationService loc = LocalizationService.Instance;

        if (_viewModel.IsPractice)
        {
            HintPromotionLabel.Text = loc["Hint_Practice"];
            return;
        }

        string now = Glyphs(_viewModel.PromotionsWith(0));
        string after = Glyphs(_viewModel.PromotionsWith(1));
        HintPromotionLabel.Text = now == after
            ? loc.Format("Hint_PromotionSame", now)
            : loc.Format("Hint_PromotionChange", now, after);
    }

    private static string Glyphs(IEnumerable<PieceType> pieces) =>
        string.Join(" ", pieces.Select(piece => piece switch
        {
            PieceType.Queen => "♕",
            PieceType.Rook => "♖",
            PieceType.Bishop => "♗",
            _ => "♘",
        } + "︎"));

    private async Task ChooseHintAsync(HintKind kind)
    {
        if (_busy || !_viewModel.IsHintAvailable(kind))
            return;

        await HideHintMenuAsync();

        if (kind == HintKind.Queen)
        {
            await SkipWithQueenAsync();
            return;
        }

        if (!await _viewModel.UseHintAsync(kind))
            return;   // այս օգնությունն արդեն գործում է

        UpdateHintButton();

        _busy = true;
        try
        {
            _selected = null;
            // Անիմացիայի ընթացքում նոր օգնության նշումը դեռ չի երևում. այն հայտնվում է խաղաքարի «թռիչքից» հետո։
            Board.SetMarks(new BoardMarks { LastMove = _lastMove });
            await PlayHintAnimationAsync(kind);
            Board.SetMarks(BaseMarks());
        }
        finally
        {
            _busy = false;
        }
    }

    // Ամեն խաղաքար տախտակի վրա շարժվում է իր ձևով.
    //   ձի    — ցատկում է ձիու քայլերով անկյունից մինչև գոտու կենտրոն;
    //   փիղ   — սահում է անկյունագծով տախտակի եզրից մինչև այն խաղաքարը, որով պետք է քայլել;
    //   նավակ — սահում է ուղիղ գծով մինչև այդ խաղաքարը, հետո երևում է լուծման սլաքը։
    private Task PlayHintAnimationAsync(HintKind kind)
    {
        PieceColor color = _viewModel.PlayerColor;

        switch (kind)
        {
            case HintKind.Knight when _viewModel.HintZone is { Count: > 0 } zone:
                PiecePosition center = zone[zone.Count / 2];
                return Board.FlyAsync(PieceType.Knight, color, KnightPath(FarthestCorner(center), center), 260, hop: true);

            case HintKind.Bishop when _viewModel.ExpectedMove?.Start is { } piece:
                return Board.FlyAsync(PieceType.Bishop, color, [EdgeAlong(piece, diagonal: true), piece], 520, hop: false);

            case HintKind.Rook when _viewModel.ExpectedMove?.Start is { } from:
                return Board.FlyAsync(PieceType.Rook, color, [EdgeAlong(from, diagonal: false), from], 520, hop: false);

            default:
                return Task.CompletedTask;
        }
    }

    // Թագուհի. թագուհին իջնում է տախտակի կենտրոն, և դիրքը «ցնդում» է ալիքով (DissolveAsync),
    // իսկ զինվորը քայլում է։ Հետո նույն տախտակի վրա բեռնվում է հաջորդ խնդիրը, որի խաղաքարերը
    // «ծնվում» են կենտրոնից (RevealAsync)։
    private async Task SkipWithQueenAsync()
    {
        _busy = true;
        try
        {
            _selected = null;
            await Task.WhenAll(
                Board.DissolveAsync(PieceType.Queen, _viewModel.PlayerColor),
                _viewModel.SkipAsync());   // ներքևի տողում երևում է, թե ուր քայլեց զինվորը

            await Task.Delay(450);   // մի պահ դատարկ տախտակ և «զինվորը քայլեց …» տեքստը

            if (ProgressService.Instance.NextPuzzle() is ChessPuzzle next)
            {
                Board.PiecesHidden = true;
                LoadPuzzle(next);
                await Board.RevealAsync();
            }
            else
            {
                await Navigation.PopToRootAsync();
            }
        }
        finally
        {
            _busy = false;
        }
    }

    // Տախտակի այն անկյունը, որը ամենահեռու է տրված վանդակից (ձիու ցատկերը ավելի երկար են ու տեսանելի)։
    private static PiecePosition FarthestCorner(PiecePosition square)
    {
        PiecePosition[] corners = [new(0, 0), new(0, 7), new(7, 0), new(7, 7)];
        return corners.MaxBy(corner => Math.Abs(corner.Row - square.Row) + Math.Abs(corner.Col - square.Col))!;
    }

    // Ձիու ամենակարճ ճանապարհը from-ից to (BFS. լայնությամբ որոնում)։
    // Ամեն վանդակից փորձում ենք ձիու 8 քայլը, իսկ «previous» բառարանը հիշում է, թե որտեղից ենք եկել,
    // որ վերջում ճանապարհը վերականգնենք հետ գնալով։
    private static List<PiecePosition> KnightPath(PiecePosition from, PiecePosition to)
    {
        (int, int)[] jumps = [(1, 2), (2, 1), (-1, 2), (-2, 1), (1, -2), (2, -1), (-1, -2), (-2, -1)];
        var previous = new Dictionary<(int, int), (int, int)?> { [(from.Row, from.Col)] = null };
        var queue = new Queue<(int Row, int Col)>([(from.Row, from.Col)]);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current == (to.Row, to.Col))
                break;

            foreach (var (dr, dc) in jumps)
            {
                var next = (current.Row + dr, current.Col + dc);
                if (next.Item1 is < 0 or > 7 || next.Item2 is < 0 or > 7 || previous.ContainsKey(next))
                    continue;

                previous[next] = current;
                queue.Enqueue(next);
            }
        }

        var path = new List<PiecePosition>();
        for ((int, int)? step = (to.Row, to.Col); step is { } s; step = previous.GetValueOrDefault(s))
            path.Add(new PiecePosition(s.Item1, s.Item2));

        path.Reverse();
        return path;
    }

    // Տախտակի եզրի վանդակը, որից խաղաքարը «գալիս է» դեպի square. ընտրում ենք ամենաերկար
    // ուղղությունը (անկյունագծային փղի համար, ուղիղ նավակի համար), որ սահքը տեսանելի լինի։
    private static PiecePosition EdgeAlong(PiecePosition square, bool diagonal)
    {
        (int, int)[] directions = diagonal
            ? [(1, 1), (1, -1), (-1, 1), (-1, -1)]
            : [(1, 0), (-1, 0), (0, 1), (0, -1)];

        PiecePosition best = square;
        int bestLength = 0;

        foreach (var (dr, dc) in directions)
        {
            int row = square.Row, col = square.Col, length = 0;
            while (row + dr is >= 0 and <= 7 && col + dc is >= 0 and <= 7)
            {
                row += dr;
                col += dc;
                length++;
            }

            if (length > bestLength)
            {
                bestLength = length;
                best = new PiecePosition(row, col);
            }
        }

        return best;
    }

    private void OnRestartClicked(object? sender, TappedEventArgs e)
    {
        if (_busy || _viewModel.IsCompleted)
            return;

        _viewModel.Restart();
        _selected = null;
        _lastMove = _viewModel.PreviousMove;   // սկզբնական դիրքում՝ հակառակորդի վերջին քայլը
        Board.SetPieces(_viewModel.Board);
        Board.SetMarks(BaseMarks());
    }

    private async void OnNextClicked(object? sender, EventArgs e)
    {
        StopPawnAnimation();

        if (_viewModel.IsArchive)
        {
            await Navigation.PopAsync();
            return;
        }

        if (_viewModel.IsDaily)
        {
            if (await AppNavigation.PushAsync(() => new DailyStreakPage(_viewModel.NewSeal, _dailyDay)))
                Navigation.RemovePage(this);
            return;
        }

        if (_saved)
        {
            await OpenNextSavedAsync();
            return;
        }

        if (ProgressService.Instance.NextPuzzle() is not ChessPuzzle next)
            return;

        // Նոր էջը դնում ենք այս էջի տեղը, որ «հետ»-ը տանի գլխավոր էջ, ոչ թե նախորդ խնդիր։
        if (await AppNavigation.PushAsync(() => new PuzzleBoardPage(next)))
            Navigation.RemovePage(this);
    }

    private async void OnHomeClicked(object? sender, EventArgs e)
    {
        StopPawnAnimation();
        await Navigation.PopToRootAsync();
    }

    // ---------------------------------------------------------------
    // Փոխակերպում
    // ---------------------------------------------------------------

    private bool IsPromotionMove(PiecePosition from, PiecePosition to) =>
        _viewModel.Board[from]?.Type == PieceType.Pawn && to.Row is 0 or 7;

    // TaskCompletionSource-ը թույլ է տալիս «սպասել» խաղացողի ընտրությանը await-ով.
    // Task-ը ավարտվում է, երբ խաղացողը հպում է խաղաքարին (կամ ֆոնին՝ չեղարկելու համար)։
    private Task<PieceType?> AskPromotionAsync()
    {
        // Ընտրության քարտերը ստեղծվում են միայն առաջին անգամ պետք գալիս (փոխակերպումը հազվադեպ է),
        // ոչ թե ամեն խնդրի բացման ժամանակ. դրանք կախված են միայն խաղացողի գույնից։
        if (_promotionChoicesColor != _viewModel.PlayerColor)
            BuildPromotionChoices();

        _promotionChoice = new TaskCompletionSource<PieceType?>();
        PromotionOverlay.IsVisible = true;
        return _promotionChoice.Task;
    }

    private void CompletePromotion(PieceType? piece)
    {
        if (_promotionOverlay is not null)
            _promotionOverlay.IsVisible = false;

        _promotionChoice?.TrySetResult(piece);
        _promotionChoice = null;
    }

    private void OnPromotionCancelled(object? sender, TappedEventArgs e) => CompletePromotion(null);

    // Փոխակերպման ընտրության շերտը. ստեղծվում է առաջին փոխակերպման ժամանակ (տես EnsureHintMenu)։
    private Grid? _promotionOverlay;
    private HorizontalStackLayout? _promotionChoices;

    private Grid PromotionOverlay => EnsurePromotionOverlay();
    private HorizontalStackLayout PromotionChoices { get { EnsurePromotionOverlay(); return _promotionChoices!; } }

    private Grid EnsurePromotionOverlay()
    {
        if (_promotionOverlay is not null)
            return _promotionOverlay;

        _promotionChoices = new HorizontalStackLayout { Spacing = 10 };
        _promotionOverlay = new Grid
        {
            BackgroundColor = Color.FromArgb("#B3000000"),
            IsVisible = false,
            Children =
            {
                new VerticalStackLayout
                {
                    Spacing = 14,
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new Label { Text = Loc["Puzzle_ChoosePromotion"], FontSize = 16, TextColor = Colors.White, HorizontalTextAlignment = TextAlignment.Center },
                        _promotionChoices,
                    },
                },
            },
        };

        AddOverlay(_promotionOverlay, OnPromotionCancelled);
        return _promotionOverlay;
    }

    private PieceColor? _promotionChoicesColor;

    private void BuildPromotionChoices()
    {
        PieceColor color = _viewModel.PlayerColor;
        _promotionChoicesColor = color;
        PromotionChoices.Clear();

        foreach (PieceType piece in new[] { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight })
        {
            var choice = new Border
            {
                WidthRequest = 60,
                HeightRequest = 60,
                BackgroundColor = _theme.Light,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                Content = PieceViews.Create(piece, color, 60),
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => CompletePromotion(piece);
            choice.GestureRecognizers.Add(tap);

            PromotionChoices.Add(choice);
        }
    }

    private static PiecePosition? FindKing(ChessBoard board, PieceColor color)
    {
        for (int row = 0; row < 8; row++)
            for (int col = 0; col < 8; col++)
                if (board[row, col] is { Type: PieceType.King } king && king.Color == color)
                    return new PiecePosition(row, col);

        return null;
    }
}
