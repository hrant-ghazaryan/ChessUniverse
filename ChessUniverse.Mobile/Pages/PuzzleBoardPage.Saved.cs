using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Pages;

// Պահված խնդրի էջը (բացվում է պահվածների ցանկից կամ Տիեզերքի քարտեզի պահվածների ժապավենից)։
// Վերևը և տախտակը նույնն են, ինչ Տիեզերքի խնդրում, իսկ ներքևում.
//
//   [ Նշում                       պահված է 4 օր առաջ ]   ← խաղացողի ազատ նշումը (NoteCard)
//   [ ▶ Դիտել լուծումը ] [ ↻ ] [ 🔖 ]                     ← աստղադիտակի տեղում՝ «Դիտել լուծումը»
//
// «Դիտել լուծումը»-ի ժամանակ տախտակը վերադառնում է սկզբնական դիրքին, և լուծման քայլերը (հակառակորդի
// պատասխաններով) խաղում են մեկ առ մեկ։ Նշման տեղում երևում են քայլերը (ընթացիկը՝ ոսկեգույն) և այլ
// մատերը, իսկ կոճակների տեղում՝ ⏮ · դադար/խաղալ · ⏭ · ✕։ ✕-ը վերադարձնում է խնդիրը սկզբին։
public partial class PuzzleBoardPage
{
    private const int ReplayStartDelayMs = 450;
    private const int ReplayStepPauseMs = 900;

    private bool _saved;
    private IReadOnlyList<ReplayStep>? _replaySteps;
    private IReadOnlyList<string> _replayAlternatives = [];
    private readonly List<(Border Chip, Label Text)> _replayChips = [];
    private int _replayIndex;          // քանի քայլ է արդեն խաղացված (0 = սկզբնական դիրք)
    private bool _replaying;
    private bool _replayStepping;      // մեկ քայլի սահքն ընթացքի մեջ է
    private CancellationTokenSource? _replayPlayback;

    private static LocalizationService Loc => LocalizationService.Instance;

    private void ConfigureSaved()
    {
        AppPalette palette = _theme.Palette;

        HintButton.IsVisible = false;
        WatchButton.IsVisible = true;
        ActionRow.ColumnDefinitions = [new(GridLength.Star), new(new GridLength(64)), new(new GridLength(64))];
        WatchIcon.Content = AppIcons.Play(palette.Text, 16);

        // Նշման քարտը՝ թղթի պես թեթև ոսկեգույն երանգով (պահվածի գույնը), ցանկացած թեմայում։
        NoteCard.BackgroundColor = Blend(palette.Surface, GradeGold, 0.14f);
        NoteIcon.Content = AppIcons.Note(palette.TextMuted, 15);

        ReplayPrevIcon.Content = AppIcons.StepBack(palette.Text, 18);
        ReplayNextIcon.Content = AppIcons.StepForward(palette.Text, 18);
        ReplayCloseIcon.Content = AppIcons.Close(palette.Text, 20);

        SavedPanel.IsVisible = true;
        RefreshNoteCard();
    }

    // Նշումը երևում է, քանի դեռ խնդիրը պահված է (էջանիշը հանելիս նշումն էլ է ջնջվում)։
    private void RefreshNoteCard()
    {
        int id = _viewModel.PuzzleId;
        bool saved = SavedPuzzlesStore.IsSaved(id);

        NoteCard.IsVisible = saved && !_replaying;
        NoteEditor.Text = saved ? SavedPuzzlesStore.Note(id) : string.Empty;

        SavedSinceLabel.Text = SavedPuzzlesStore.SavedOn(id) is { } day
            ? (DateOnly.FromDateTime(DateTime.Now).DayNumber - day.DayNumber) switch
            {
                <= 0 => Loc["Saved_Today"],
                1 => Loc["Saved_Yesterday"],
                var days => Loc.Format("Saved_DaysAgo", days),
            }
            : string.Empty;
    }

    private void CommitNote()
    {
        if (_saved && NoteCard.IsVisible)
            SavedPuzzlesStore.SetNote(_viewModel.PuzzleId, NoteEditor.Text ?? string.Empty);
    }

    private void OnNoteUnfocused(object? sender, FocusEventArgs e) => CommitNote();

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        CommitNote();
        _replayPlayback?.Cancel();
    }

    // ---------------------------------------------------------------
    // Դիտել լուծումը
    // ---------------------------------------------------------------

    private async void OnWatchTapped(object? sender, TappedEventArgs e)
    {
        if (_busy || _replaying || _viewModel.IsCompleted)
            return;

        _busy = true;   // մինչ լուծումը խաղում է, տախտակը, «Նորից»-ը և քայլերը չեն աշխատում
        NoteEditor.Unfocus();
        CommitNote();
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

        NoteCard.IsVisible = false;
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
        RefreshNoteCard();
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
