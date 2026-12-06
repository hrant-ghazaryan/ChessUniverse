using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Pages;

// Պահված խնդրի էջը (բացվում է պահվածների ցանկից կամ Տիեզերքի քարտեզի պահվածների ժապավենից)։
// Վերևը և տախտակը նույնն են, ինչ Տիեզերքի խնդրում, իսկ ներքևի տողում աստղադիտակի տեղում
// «Դիտել լուծումը»-ն է.
//
//   [ ▶ Դիտել լուծումը ] [ ↻ ] [ 🔖 ]
//
// «Դիտել լուծումը»-ի ժամանակ տախտակը վերադառնում է սկզբնական դիրքին, և լուծման քայլերը (հակառակորդի
// պատասխաններով) խաղում են մեկ առ մեկ։ Տախտակի տակ երևում են քայլերը (ընթացիկը՝ ոսկեգույն) և այլ
// մատերը, իսկ կոճակների տեղում՝ ⏮ · դադար/խաղալ · ⏭ · ✕։ ✕-ը վերադարձնում է խնդիրը սկզբին։
//
// Լուծելուց հետո «Հաջորդ»-ը բացում է նույն ցանկի հաջորդ պահված խնդիրը (ոչ թե Տիեզերքի հաջորդ խնդիրը),
// իսկ վերջինից հետո կոճակը դառնում է «Դեպի պահվածներ» և վերադարձնում է ցանկ։
public partial class PuzzleBoardPage
{
    private const int ReplayStartDelayMs = 450;
    private const int ReplayStepPauseMs = 900;

    private bool _saved;
    private IReadOnlyList<int> _savedQueue = [];   // ցանկի պահված խնդիրները (id) այն հերթականությամբ, որով երևում են
    private ChessPuzzle? _nextSaved;
    private IReadOnlyList<ReplayStep>? _replaySteps;
    private IReadOnlyList<string> _replayAlternatives = [];
    private readonly List<(Border Chip, Label Text)> _replayChips = [];
    private int _replayIndex;          // քանի քայլ է արդեն խաղացված (0 = սկզբնական դիրք)
    private bool _replaying;
    private bool _replayStepping;      // մեկ քայլի սահքն ընթացքի մեջ է
    private CancellationTokenSource? _replayPlayback;

    private static LocalizationService Loc => LocalizationService.Instance;

    // «Դիտել լուծումը»-ի View-երը։ Դրանք XAML-ում չեն, այլ ստեղծվում են միայն պահված խնդրի էջում
    // (BuildSavedViews). նախկինում ամեն խնդրի էջ ստեղծում էր նաև այս ~25 անտեսանելի View-երը, և դա
    // դանդաղեցնում էր էջի բացումը։ Անունները նույնն են, ինչ XAML-ում էին։
    private Border WatchButton = null!;
    private ContentView WatchIcon = null!;
    private Border ReplayCard = null!;
    private Label ReplayCountLabel = null!;
    private FlexLayout ReplayMoves = null!;
    private Label ReplayAltLabel = null!;
    private Grid ReplayRow = null!;
    private ContentView ReplayPrevIcon = null!;
    private ContentView ReplayToggleIcon = null!;
    private Label ReplayToggleLabel = null!;
    private ContentView ReplayNextIcon = null!;
    private ContentView ReplayCloseIcon = null!;

    private void ConfigureSaved()
    {
        AppPalette palette = _theme.Palette;
        BuildSavedViews(palette);

        HintButton.IsVisible = false;
        ActionRow.ColumnDefinitions = [new(GridLength.Star), new(new GridLength(64)), new(new GridLength(64))];
        WatchIcon.Content = AppIcons.Play(palette.Text, 16);

        ReplayPrevIcon.Content = AppIcons.StepBack(palette.Text, 18);
        ReplayNextIcon.Content = AppIcons.StepForward(palette.Text, 18);
        ReplayCloseIcon.Content = AppIcons.Close(palette.Text, 20);
    }

    //   ReplayCard — տախտակի տակ. «Լուծումը  2 / 5», քայլերը (FlexLayout) և այլ մատերը;
    //   WatchButton — ActionRow-ի առաջին սյունում (աստղադիտակի տեղում). [▶ Դիտել լուծումը];
    //   ReplayRow  — ActionRow-ի տեղում (նույն բարձրությունը, որ տախտակը չշարժվի). ⏮ · ▶/⏸ · ⏭ · ✕։
    private void BuildSavedViews(AppPalette palette)
    {
        var title = new Label { Text = Loc["Replay_Title"], FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = palette.Text, VerticalOptions = LayoutOptions.Center };
        ReplayCountLabel = new Label { FontSize = 12, TextColor = palette.TextMuted, VerticalOptions = LayoutOptions.Center };
        var header = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)] };
        header.Add(title, 0, 0);
        header.Add(ReplayCountLabel, 1, 0);

        ReplayMoves = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        ReplayAltLabel = new Label { FontSize = 12, TextColor = palette.TextMuted, IsVisible = false };

        ReplayCard = new Border
        {
            IsVisible = false,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(12, 10),
            BackgroundColor = palette.Surface,
            Content = new VerticalStackLayout { Spacing = 8, Children = { header, ReplayMoves, ReplayAltLabel } },
        };
        Body.Insert(Body.IndexOf(Board) + 1, ReplayCard);

        WatchIcon = new ContentView { VerticalOptions = LayoutOptions.Center };
        WatchButton = SavedButton(new HorizontalStackLayout
        {
            Spacing = 8,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                WatchIcon,
                new Label { Text = Loc["Replay_Watch"], FontSize = 14, TextColor = palette.Text, VerticalOptions = LayoutOptions.Center },
            },
        }, OnWatchTapped, palette);
        ActionRow.Add(WatchButton, 0, 0);

        ReplayPrevIcon = CenteredIcon();
        ReplayNextIcon = CenteredIcon();
        ReplayCloseIcon = CenteredIcon();
        ReplayToggleIcon = new ContentView { VerticalOptions = LayoutOptions.Center };
        ReplayToggleLabel = new Label { FontSize = 14, TextColor = palette.Text, VerticalOptions = LayoutOptions.Center };

        ReplayRow = new Grid
        {
            ColumnDefinitions = [new(new GridLength(56)), new(GridLength.Star), new(new GridLength(56)), new(new GridLength(56))],
            ColumnSpacing = 10,
            IsVisible = false,
        };
        ReplayRow.Add(SavedButton(ReplayPrevIcon, OnReplayPrevTapped, palette), 0, 0);
        ReplayRow.Add(SavedButton(new HorizontalStackLayout
        {
            Spacing = 8,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children = { ReplayToggleIcon, ReplayToggleLabel },
        }, OnReplayToggleTapped, palette), 1, 0);
        ReplayRow.Add(SavedButton(ReplayNextIcon, OnReplayNextTapped, palette), 2, 0);
        ReplayRow.Add(SavedButton(ReplayCloseIcon, OnReplayCloseTapped, palette), 3, 0);
        ActionHost.Add(ReplayRow);
    }

    // Նույն կոճակը, ինչ ActionRow-ում (48 բարձրություն, կլորացված, մակերեսի գույնով)։
    private static Border SavedButton(View content, EventHandler<TappedEventArgs> tapped, AppPalette palette)
    {
        var button = new Border
        {
            HeightRequest = 48,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            BackgroundColor = palette.Surface,
            Content = content,
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += tapped;
        button.GestureRecognizers.Add(tap);
        return button;
    }

    private static ContentView CenteredIcon() => new()
    {
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center,
    };

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _replayPlayback?.Cancel();
    }

    // ---------------------------------------------------------------
    // «Հաջորդ» պահված խնդիրը
    // ---------------------------------------------------------------

    // Լուծելուց հետո (FinishAsync). վահանակի աջ կոճակը կամ «Հաջորդ» է, կամ «Դեպի պահվածներ»։
    private void PrepareNextSaved()
    {
        _nextSaved = FindNextSaved();
        NextButton.IsVisible = true;
        NextButton.Text = Loc[_nextSaved is null ? "Saved_BackToList" : "Puzzle_Next"];
    }

    // Ցանկում այս խնդրից հետո առաջինը, որը դեռ պահված է (այս ընթացքում կարող էին հանել էջանիշը)
    // և կա կատալոգում։ null՝ եթե սա վերջինն էր։
    private ChessPuzzle? FindNextSaved()
    {
        IReadOnlyDictionary<int, int> saved = SavedPuzzlesStore.All;
        int current = _viewModel.PuzzleId;

        int at = -1;
        for (int i = 0; i < _savedQueue.Count && at < 0; i++)
        {
            if (_savedQueue[i] == current)
                at = i;
        }

        return _savedQueue
            .Skip(at + 1)
            .Where(id => id != current && saved.ContainsKey(id))
            .Select(PuzzleCatalog.GetPuzzle)
            .FirstOrDefault(puzzle => puzzle is not null);
    }

    private async Task OpenNextSavedAsync()
    {
        if (_nextSaved is not ChessPuzzle next)
        {
            await Navigation.PopAsync();   // վերջինն էր. վերադառնում ենք ցանկ (կամ Տիեզերքի քարտեզ)
            return;
        }

        // Նոր էջը դնում ենք այս էջի տեղը, որ «հետ»-ը տանի ցանկ, ոչ թե նախորդ պահված խնդիր։
        if (await AppNavigation.PushAsync(() => new PuzzleBoardPage(next, savedQueue: _savedQueue)))
            Navigation.RemovePage(this);
    }

    // ---------------------------------------------------------------
    // Դիտել լուծումը
    // ---------------------------------------------------------------

    private async void OnWatchTapped(object? sender, TappedEventArgs e)
    {
        if (_busy || _replaying || _viewModel.IsCompleted)
            return;

        _busy = true;   // մինչ լուծումը խաղում է, տախտակը, «Նորից»-ը և քայլերը չեն աշխատում
        _viewModel.MarkSolutionWatched();

        ChessPuzzle puzzle = _viewModel.Puzzle;
        if (_replaySteps is null)
        {
            // Այլ մատերի որոնումը (բոլոր քայլերի ստուգում) ֆոնային թելում է։
            (_replaySteps, _replayAlternatives) = await Task.Run(() =>
                (SolutionReplay.Build(puzzle), SolutionReplay.AlternativeMates(puzzle)));
            BuildReplayChips();
        }

        _replaying = true;
        _selected = null;
        ShowReplayPosition(0);

        ReplayCard.IsVisible = true;
        ActionRow.IsVisible = false;
        ReplayRow.IsVisible = true;

        await PlayReplayAsync(fromStart: false);
    }

    private void BuildReplayChips()
    {
        ReplayMoves.Children.Clear();
        _replayChips.Clear();

        for (int i = 0; i < _replaySteps!.Count; i++)
        {
            ReplayStep step = _replaySteps[i];

            // Խաղացողի քայլերը համարակալված են («1. ♖xe8+»), հակառակորդի պատասխանը՝ առանց համարի։
            string text = step.ByPlayer ? $"{i / 2 + 1}. {step.San}" : step.San;
            var label = new Label { Text = text, FontSize = 14, VerticalOptions = LayoutOptions.Center };
            var chip = new Border
            {
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 8 },
                Padding = new Thickness(8, 4),
                Margin = new Thickness(0, 0, 6, 6),
                Content = label,
            };

            _replayChips.Add((chip, label));
            ReplayMoves.Add(chip);
        }

        ReplayAltLabel.IsVisible = _replayAlternatives.Count > 0;
        ReplayAltLabel.Text = _replayAlternatives.Count > 0
            ? Loc.Format("Replay_AlsoMate", string.Join(", ", _replayAlternatives))
            : string.Empty;
    }

    // Տախտակը՝ index քայլից հետո (0 = սկզբնական դիրքը)՝ առանց անիմացիայի (⏮ և նորից սկսելու համար)։
    private void ShowReplayPosition(int index)
    {
        _replayIndex = index;

        if (index == 0)
        {
            _lastMove = _viewModel.PreviousMove;
            Board.SetPieces(_viewModel.Puzzle.InitialBoard);
            Board.SetMarks(new BoardMarks { LastMove = _lastMove });
        }
        else
        {
            ReplayStep step = _replaySteps![index - 1];
            _lastMove = (step.Move.Start!, step.Move.Target!);
            Board.SetPieces(step.BoardAfter);
            Board.SetMarks(ReplayMarks(step));
        }

        UpdateReplayCard();
    }

    private async Task StepReplayForwardAsync()
    {
        if (_replayStepping || _replaySteps is null || _replayIndex >= _replaySteps.Count)
            return;

        _replayStepping = true;
        try
        {
            ReplayStep step = _replaySteps[_replayIndex];
            await Board.SlideAsync(step.Move.Start!, step.Move.Target!);

            // Էջը կարող էր փակվել սահքի ընթացքում (✕)։
            if (!_replaying)
                return;

            _replayIndex++;
            _lastMove = (step.Move.Start!, step.Move.Target!);
            Board.SetPieces(step.BoardAfter);
            Board.SetMarks(ReplayMarks(step));
            UpdateReplayCard();
        }
        finally
        {
            _replayStepping = false;
        }
    }

    // Մատի քայլից հետո թագավորի վանդակը կարմիր է, ինչպես լուծելիս։
    private BoardMarks ReplayMarks(ReplayStep step)
    {
        PieceColor mover = step.ByPlayer ? _viewModel.PlayerColor : ChessRules.Opposite(_viewModel.PlayerColor);
        PiecePosition? mated = step.San.EndsWith('#') ? FindKing(step.BoardAfter, ChessRules.Opposite(mover)) : null;
        return new BoardMarks { LastMove = _lastMove, Mate = mated };
    }

    private async Task PlayReplayAsync(bool fromStart)
    {
        if (_replaySteps is null)
            return;

        _replayPlayback?.Cancel();
        var playback = new CancellationTokenSource();
        _replayPlayback = playback;
        UpdateReplayToggle(playing: true);

        try
        {
            if (fromStart)
                ShowReplayPosition(0);

            if (_replayIndex == 0)
                await Task.Delay(ReplayStartDelayMs, playback.Token);

            while (_replaying && _replayIndex < _replaySteps.Count)
            {
                playback.Token.ThrowIfCancellationRequested();
                await StepReplayForwardAsync();

                if (_replayIndex < _replaySteps.Count)
                    await Task.Delay(ReplayStepPauseMs, playback.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // դադար, ⏮/⏭ կամ ✕
        }
        finally
        {
            if (_replayPlayback == playback)
            {
                _replayPlayback = null;
                UpdateReplayToggle(playing: false);
            }
        }
    }

    private void PauseReplay()
    {
        _replayPlayback?.Cancel();
        _replayPlayback = null;
        UpdateReplayToggle(playing: false);
    }

    private async void OnReplayToggleTapped(object? sender, TappedEventArgs e)
    {
        if (!_replaying)
            return;

        if (_replayPlayback is not null)
        {
            PauseReplay();
            return;
        }

        // Վերջում «Նորից»-ը սկսում է սկզբից, իսկ դադարից հետո՝ շարունակում։
        await PlayReplayAsync(fromStart: _replayIndex >= _replaySteps!.Count);
    }

    private void OnReplayPrevTapped(object? sender, TappedEventArgs e)
    {
        if (!_replaying || _replayStepping)
            return;

        PauseReplay();
        if (_replayIndex > 0)
            ShowReplayPosition(_replayIndex - 1);
    }

    private async void OnReplayNextTapped(object? sender, TappedEventArgs e)
    {
        if (!_replaying)
            return;

        PauseReplay();
        await StepReplayForwardAsync();
    }

    // ✕. խնդիրը վերադառնում է սկզբնական դիրքին, և կարելի է լուծել ինքնուրույն։
    private void OnReplayCloseTapped(object? sender, TappedEventArgs e)
    {
        if (!_replaying)
            return;

        PauseReplay();
        _replaying = false;

        _viewModel.Restart();
        _selected = null;
        _lastMove = _viewModel.PreviousMove;
        Board.SetPieces(_viewModel.Board);
        Board.SetMarks(BaseMarks());

        ReplayCard.IsVisible = false;
        ReplayRow.IsVisible = false;
        ActionRow.IsVisible = true;
        _busy = false;
    }

    private void UpdateReplayCard()
    {
        if (_replaySteps is null)
            return;

        AppPalette palette = _theme.Palette;
        ReplayCountLabel.Text = $"{_replayIndex} / {_replaySteps.Count}";

        for (int i = 0; i < _replayChips.Count; i++)
        {
            bool current = i == _replayIndex - 1;
            bool played = i < _replayIndex;

            _replayChips[i].Chip.BackgroundColor = current ? GradeGold : palette.Background;
            _replayChips[i].Text.TextColor = current ? GradeGoldInk : played ? palette.Text : palette.TextMuted;
            _replayChips[i].Text.FontAttributes = current ? FontAttributes.Bold : FontAttributes.None;
        }

        UpdateReplayToggle(playing: _replayPlayback is not null);
    }

    private void UpdateReplayToggle(bool playing)
    {
        AppPalette palette = _theme.Palette;
        bool atEnd = _replaySteps is not null && _replayIndex >= _replaySteps.Count;

        ReplayToggleIcon.Content = playing
            ? AppIcons.Pause(palette.Text, 16)
            : atEnd ? AppIcons.Restart(palette.Text, 18) : AppIcons.Play(palette.Text, 16);
        ReplayToggleLabel.Text = Loc[playing ? "Replay_Pause" : atEnd ? "Replay_Again" : "Replay_Play"];
    }
}
