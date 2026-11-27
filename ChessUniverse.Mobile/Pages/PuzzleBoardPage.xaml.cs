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
    private const int DonePanelDelayMs = 500;

    private const double LockedCardOpacity = 0.4;

    private static readonly Color GradeGold = Color.FromArgb("#FAC775");
    private static readonly Color GradeGoldInk = Color.FromArgb("#633806");

    private readonly BoardTheme _theme = SettingsService.Instance.BoardTheme;
    private readonly Dictionary<View, double> _cardOpacity = [];   // քարտը → վերջնական թափանցիկությունը (փակը՝ թույլ)

    // readonly չէ. թագուհուց հետո նույն էջում բեռնվում է հաջորդ խնդիրը (LoadPuzzle)։
    private PuzzleBoardViewModel _viewModel = null!;
    private PiecePosition? _selected;
    private (PiecePosition From, PiecePosition To)? _lastMove;
    private TaskCompletionSource<PieceType?>? _promotionChoice;
    private bool _busy;
    private bool _entered;   // մուտքի անիմացիան արդեն եղել է
    private readonly DateOnly? _dailyDay;
    private readonly bool _archive;

    // dailyDay != null → օրվա խնդիր. չկան զինվորի ուղին և օգնականները (դրանք ֆայլի ճանապարհի մասն են),
    // իսկ լուծելուց հետո «Հաջորդ»-ի փոխարեն բացվում է շարքի էջը։
    // archive = true → անցած օրվա խնդիր. ոչինչ չի գրանցվում, «Հաջորդ»-ը պարզապես վերադառնում է։
    public PuzzleBoardPage(ChessPuzzle puzzle, DateOnly? dailyDay = null, bool archive = false)
    {
        _dailyDay = dailyDay;
        _archive = archive;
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

        // Մուտքի անիմացիա (OnAppearing). պարունակությունը սկզբում թափանցիկ է և մի քիչ ներքև։
        PageRoot.Opacity = 0;
        PageRoot.TranslationY = 18;
    }

    // Առաջին անգամ երևալիս պարունակությունը մեղմ հայտնվում է՝ բարձրանալով իր տեղը։
    // Առանց սրա էջը «միանգամից» էր հայտնվում (հատկապես պահված խնդիրներից բացելիս)։
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_entered)
            return;

        _entered = true;
        await Task.WhenAll(
            PageRoot.FadeToAsync(1, 260, Easing.CubicOut),
            PageRoot.TranslateToAsync(0, 0, 300, Easing.CubicOut));
    }

    private async void OnBackTapped(object? sender, TappedEventArgs e) => await Navigation.PopAsync();

    // Վերնագրի ուղին. ընթացիկ ֆայլի 2…8 շարքերը.
    //   անցած շարքերը — մուգ, թույլ թվով;
    //   զինվորի շարքը — բաց վանդակ՝ զինվորի նկարով;
    //   ուր կհասնի լուծելու դեպքում — տախտակի մուգ գույնով (կրկնակի քայլի դեպքում՝ երկու վանդակ);
    //   առջևում մնացածը — մակերեսի գույնով, թույլ թվով։
    private void UpdateTrack()
    {
        const double size = 26;
        AppPalette palette = _theme.Palette;
        int pawnRank = _viewModel.PawnRank, nextRank = _viewModel.NextRank;

        Track.Children.Clear();

        for (int rank = PawnJourney.StartRank; rank <= PawnJourney.PromotionRank; rank++)
        {
            var square = new Border
            {
                WidthRequest = size,
                HeightRequest = size,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 6 },
            };

            if (rank == pawnRank)
            {
                square.BackgroundColor = _theme.Light;
                square.Content = PieceViews.Create(PieceType.Pawn, PieceColor.White, size);
            }
            else
            {
                bool passed = rank < pawnRank;
                bool next = rank > pawnRank && rank <= nextRank;

                square.BackgroundColor = passed ? _theme.Dark.WithAlpha(0.45f) : next ? _theme.Dark : palette.Surface;
                square.Content = new Label
                {
                    Text = rank.ToString(),
                    FontSize = 11,
                    FontAttributes = next ? FontAttributes.Bold : FontAttributes.None,
                    TextColor = next ? Colors.White : palette.TextMuted,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                };
            }

            Track.Add(square);
        }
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
        // Ցուցատախտակի ձախ մասը. քայլող կողմի զինվորը բաց ֆոնի վրա (սև զինվորը լավ երևա)։
        TurnCell.BackgroundColor = _theme.Light;
        TurnCell.Content = PieceViews.Create(PieceType.Pawn, playerColor, 44);

        // Խաղացողի կողմը միշտ ներքևում է. սևերի դեպքում տախտակը շրջված է։
        Board.Configure(_theme, flipped: playerColor == PieceColor.Black);
        Board.SetPieces(_viewModel.Board);
        Board.SetMarks(BaseMarks());

        // Օգնության քարտերը այստեղ չենք կառուցում. դրանք կառուցվում են աստղադիտակը սեղմելիս
        // (ShowHintMenuAsync), որ էջը ավելի արագ բացվի։
        BuildPromotionChoices();
        UpdateGradeColor();
        UpdateTrack();
        UpdateHintButton();
        UpdateSaveButton();
    }

    // Օրվա խնդիր. ուղին և աստղադիտակը չկան, «Նորից»-ը և «Պահել»-ը կիսում են տողը երկու մասի։
    private void ConfigureDaily()
    {
        Track.IsVisible = false;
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
        if (_busy || _viewModel.IsCompleted)
            return;

        if (_viewModel.IsOwnPiece(square))
        {
            Select(square);
            return;
        }

        if (_selected is { } from)
            await PlayAsync(from, square);
    }

    private void OnDragStarted(object? sender, PiecePosition square)
    {
        if (!_busy && _viewModel.IsOwnPiece(square))
            Select(square);
    }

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
        Board.SetMarks(BaseMarks() with
        {
            Selected = square,
            Targets = _viewModel.GetLegalTargets(square),
        });
        _viewModel.ShowSelectTarget();
    }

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
            if (!_viewModel.GetLegalTargets(from).Contains(to))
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

            await Board.SlideAsync(from, to);
            MoveAttempt attempt = _viewModel.Attempt(from, to, promotion);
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
            await FinishAsync();
        else if (attempt.Replies is { Count: > 0 })
            _viewModel.ShowKeepGoing();
    }

    private async Task FinishAsync()
    {
        PiecePosition? matedKing = FindKing(_viewModel.Board, ChessRules.Opposite(_viewModel.PlayerColor));
        Board.SetMarks(new BoardMarks { LastMove = _lastMove, Mate = matedKing });

        string pawnText = await _viewModel.RecordSolveAsync();

        DoneGradeLabel.Text = _viewModel.GradeText;
        DoneGradeLabel.TextColor = GradeAccent();
        DonePawnLabel.Text = pawnText;
        NextButton.IsVisible = _viewModel.IsDaily || ProgressService.Instance.NextPuzzle() is not null;
        // IsVisible = false չենք անում. տողը կհաներ իր տեղը, և դասավորությունը կփոխվեր։
        // Թափանցիկ ու «անզգա» տողը պահում է տեղը, դրա համար տախտակը մնում է նույն դիրքում։
        ActionRow.Opacity = 0;
        ActionRow.InputTransparent = true;

        await Task.Delay(DonePanelDelayMs);
        DonePanel.IsVisible = true;
        await DonePanel.TranslateTo(0, 0, 350, Easing.CubicOut);

        // Ծանուցման թույլտվությունը խնդրում ենք այստեղ (առաջին լուծված օրվա խնդրից հետո), ոչ թե
        // ծրագիրը բացելիս. այս պահին խաղացողը հասկանում է, թե ինչի համար է հիշեցումը։
        if (_viewModel.IsDaily && !_viewModel.IsArchive)
            await Daily.ReminderService.Instance.AskPermissionOnceAsync();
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
        if (!HintMenu.IsVisible)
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
        if (_viewModel.IsArchive)
        {
            await Navigation.PopAsync();
            return;
        }

        if (_viewModel.IsDaily)
        {
            await Navigation.PushAsync(new DailyStreakPage(_viewModel.NewSeal, _dailyDay));
            Navigation.RemovePage(this);
            return;
        }

        if (ProgressService.Instance.NextPuzzle() is not ChessPuzzle next)
            return;

        // Նոր էջը դնում ենք այս էջի տեղը, որ «հետ»-ը տանի գլխավոր էջ, ոչ թե նախորդ խնդիր։
        await Navigation.PushAsync(new PuzzleBoardPage(next));
        Navigation.RemovePage(this);
    }

    private async void OnHomeClicked(object? sender, EventArgs e) =>
        await Navigation.PopToRootAsync();

    // ---------------------------------------------------------------
    // Փոխակերպում
    // ---------------------------------------------------------------

    private bool IsPromotionMove(PiecePosition from, PiecePosition to) =>
        _viewModel.Board[from]?.Type == PieceType.Pawn && to.Row is 0 or 7;

    // TaskCompletionSource-ը թույլ է տալիս «սպասել» խաղացողի ընտրությանը await-ով.
    // Task-ը ավարտվում է, երբ խաղացողը հպում է խաղաքարին (կամ ֆոնին՝ չեղարկելու համար)։
    private Task<PieceType?> AskPromotionAsync()
    {
        _promotionChoice = new TaskCompletionSource<PieceType?>();
        PromotionOverlay.IsVisible = true;
        return _promotionChoice.Task;
    }

    private void CompletePromotion(PieceType? piece)
    {
        PromotionOverlay.IsVisible = false;
        _promotionChoice?.TrySetResult(piece);
        _promotionChoice = null;
    }

    private void OnPromotionCancelled(object? sender, TappedEventArgs e) => CompletePromotion(null);

    private void BuildPromotionChoices()
    {
        PieceColor color = _viewModel.PlayerColor;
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
