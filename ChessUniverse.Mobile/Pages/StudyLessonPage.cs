using ChessUniverse.Library;
using ChessUniverse.Library.Study;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Pages;

// Ուսուցման դասի էջը.
//
//                      Ձի                         ← դասի անունը
//   ←          [✓][✓][3][4][5][6]                  ← քայլերը (նույն ոճով, ինչ խնդրի էջի ուղին)
//   [ Ձին քայլում է «Գ» տառով …        3 / 8 ]     ← քայլի տեքստը և արձագանքը
//   [ տախտակ ]
//   [  2  ] [  4  ] [  8  ]                        ← միայն հարցի դեպքում
//   [ Շարունակել ]  կամ  «Կատարիր առաջադրանքը»
//
// Քայլերի տեսակները և դասերի տվյալները StudyLessons-ում են (Library)։ Էջը միայն ցույց է տալիս քայլը և
// արձագանքում է խաղացողին. սխալի համար տուգանք չկա (վանդակը մի պահ կարմրում է, և քարտում հուշում է
// երևում)։ Վերջին քայլից հետո դասը նշվում է որպես անցած, և երևում է ավարտի քարտը։
public sealed class StudyLessonPage : ContentPage
{
    private const double TrackSquare = 26;
    private const int WrongFlashMs = 450;
    private const int ReplyDelayMs = 450;

    private readonly StudyLesson _lesson;
    private readonly StudyLessonContent _content;
    private readonly BoardTheme _theme = SettingsService.Instance.BoardTheme;
    private readonly string _language = LocalizationService.Instance.LanguageCode;

    private readonly Grid _root;
    private readonly HorizontalStackLayout _track = new() { Spacing = 5, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    private readonly Border _card;
    private readonly Label _text = new() { FontSize = 15, LineBreakMode = LineBreakMode.WordWrap };
    private readonly Label _feedback = new() { FontSize = 13, LineBreakMode = LineBreakMode.WordWrap };
    private readonly PuzzleBoardView _board = new();
    private readonly Grid _options = new() { ColumnSpacing = 10, IsVisible = false };
    private readonly Button _continue;
    private readonly Label _taskHint;
    private readonly VerticalStackLayout _done = new() { Spacing = 16, IsVisible = false };

    private int _index;
    private bool _solved;
    private bool _busy;
    private int _flash;   // «սխալ» նշման տարբերակը. նոր սխալը չեղարկում է նախորդի մարելը
    private readonly List<PiecePosition> _found = [];
    private LessonMoveSession? _session;
    private PiecePosition? _selected;
    private PiecePosition? _wrong;
    private PiecePosition? _mate;
    private (PiecePosition From, PiecePosition To)? _lastMove;

    private static LocalizationService Loc => LocalizationService.Instance;

    public StudyLessonPage(StudyLesson lesson)
    {
        _lesson = lesson;
        _content = StudyLessons.Find(lesson.Key) ?? throw new ArgumentException($"Lesson '{lesson.Key}' has no content.", nameof(lesson));

        Shell.SetNavBarIsVisible(this, false);
        SetDynamicResource(BackgroundColorProperty, ThemeResources.Background);

        AppPalette palette = _theme.Palette;
        _text.TextColor = palette.Text;

        // Վերնագիր. դասի անունը, տակը՝ հետ սլաքը և քայլերը նույն գծի վրա (ինչպես խնդրի էջում)։
        var back = new ContentView { Content = AppIcons.Back(palette.Text, 24), WidthRequest = 40, HeightRequest = 40, VerticalOptions = LayoutOptions.Center };
        var backTap = new TapGestureRecognizer();
        backTap.Tapped += async (_, _) => await Navigation.PopAsync();
        back.GestureRecognizers.Add(backTap);

        var header = new Grid
        {
            ColumnDefinitions = [new(new GridLength(44)), new(GridLength.Star), new(new GridLength(44))],
            RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)],
            RowSpacing = 6,
            Padding = new Thickness(8, 22, 8, 0),
        };
        header.Add(new Label
        {
            Text = Loc[$"Study_Lesson_{lesson.Key}"],
            FontSize = 15,
            FontAttributes = FontAttributes.Bold,
            TextColor = palette.Text,
            HorizontalTextAlignment = TextAlignment.Center,
        }, 1, 0);
        header.Add(back, 0, 1);
        header.Add(_track, 1, 1);

        _card = new Border
        {
            BackgroundColor = palette.Surface,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(14, 12),
            MinimumHeightRequest = 92,
            Content = new VerticalStackLayout { Spacing = 6, Children = { _text, _feedback } },
        };

        _board.Configure(_theme, flipped: false);
        _board.SquareTapped += async (_, square) => await OnSquareTappedAsync(square);
        _board.DragStarted += (_, square) => Select(square);
        _board.PieceDropped += async (_, move) => await TryMoveAsync(move.From, move.To, dragged: true);
        _board.CanDrag = square => !_busy && _session?.IsOwnPiece(square) == true;

        _continue = new Button
        {
            Text = Loc["Lesson_Continue"],
            HeightRequest = 48,
            CornerRadius = 12,
            BackgroundColor = palette.Accent,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
        };
        _continue.Clicked += async (_, _) => await NextStepAsync();

        _taskHint = new Label
        {
            Text = Loc["Lesson_DoTask"],
            FontSize = 13,
            TextColor = palette.TextMuted,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            HeightRequest = 48,
        };

        var content = new VerticalStackLayout
        {
            Padding = new Thickness(16, 20, 16, 24),
            Spacing = 14,
            Children =
            {
                _card,
                _board,
                _options,
                new Grid { Children = { _continue, _taskHint } },
                _done,
            },
        };

        _root = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Star)] };
        _root.Add(header, 0, 0);
        _root.Add(content, 0, 1);
        Content = _root;

        BuildTrack();
        LoadStep();

        // Մուտքի անիմացիա (OnAppearing), ինչպես խնդրի էջում։
        _root.Opacity = 0;
        _root.TranslationY = 18;
    }

    private LessonStep Step => _content.Steps[_index];

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_root.Opacity > 0)
            return;

        await Task.WhenAll(
            _root.FadeToAsync(1, 260, Easing.CubicOut),
            _root.TranslateToAsync(0, 0, 300, Easing.CubicOut));
    }

    // ---------------------------------------------------------------
    // Քայլերը
    // ---------------------------------------------------------------

    private void LoadStep()
    {
        LessonStep step = Step;

        _solved = step.Kind == LessonStepKind.Show;
        _found.Clear();
        _selected = null;
        _wrong = null;
        _mate = null;
        _session = step.Kind == LessonStepKind.Move ? new LessonMoveSession(step) : null;

        FenPosition position = step.StartPosition();
        _lastMove = position.PreviousMove is { Start: { } from, Target: { } to } ? (from, to) : null;
        _board.SetPieces(_session?.Board ?? position.Board);
        RefreshMarks();

        _text.Text = step.Text.For(_language);
        ShowFeedback(step.Kind == LessonStepKind.Tap ? Counter() : null, error: false);
        BuildOptions();
        UpdateBottom();
        UpdateTrack();
    }

    private async Task NextStepAsync()
    {
        if (_busy)
            return;

        if (_index + 1 >= _content.Steps.Count)
        {
            ShowDone();
            return;
        }

        _busy = true;
        try
        {
            _index++;

            // Նոր դիրքը գալիս է կողքից (ինչպես «Ժամի դեմ» ռեժիմում), տեքստը փոխվում է միանգամից։
            await _board.SwapPositionAsync(1, LoadStep);
        }
        finally
        {
            _busy = false;
        }
    }

    private void Solve(string? message = null)
    {
        _solved = true;
        ShowFeedback(message ?? Step.Success?.For(_language) ?? Loc["Lesson_Correct"], error: false);
        RefreshMarks();
        UpdateBottom();
    }

    private void UpdateBottom()
    {
        _continue.IsVisible = _solved;
        _taskHint.IsVisible = !_solved;
    }

    // ---------------------------------------------------------------
    // Տախտակ
    // ---------------------------------------------------------------

    private async Task OnSquareTappedAsync(PiecePosition square)
    {
        if (_busy || _solved)
            return;

        switch (Step.Kind)
        {
            case LessonStepKind.Tap:
                OnTapSquare(square);
                break;

            case LessonStepKind.Move:
                await OnMoveTapAsync(square);
                break;
        }
    }

    // «Նշիր վանդակները». ճիշտ վանդակը մնում է կանաչ կետով, սխալը մի պահ կարմրում է։
    private void OnTapSquare(PiecePosition square)
    {
        if (!Step.Goal.Contains(square))
        {
            FlashWrong(square);
            ShowFeedback($"{Loc["Lesson_TapWrong"]} · {Counter()}", error: true);
            return;
        }

        if (!_found.Contains(square))
            _found.Add(square);

        if (_found.Count == Step.Goal.Count)
        {
            Solve();
            return;
        }

        ShowFeedback(Counter(), error: false);
        RefreshMarks();
    }

    private string Counter() => $"{_found.Count} / {Step.Goal.Count}";

    private async Task OnMoveTapAsync(PiecePosition square)
    {
        if (_session is null)
            return;

        if (_selected is null)
        {
            if (_session.IsOwnPiece(square))
                Select(square);
            return;
        }

        if (square.Equals(_selected))
        {
            Deselect();
            return;
        }

        if (_session.IsOwnPiece(square))
        {
            Select(square);
            return;
        }

        await TryMoveAsync(_selected, square, dragged: false);
    }

    private void Select(PiecePosition square)
    {
        if (_session?.IsOwnPiece(square) != true)
            return;

        _selected = square;
        RefreshMarks();
    }

    private void Deselect()
    {
        _selected = null;
        RefreshMarks();
    }

    private async Task TryMoveAsync(PiecePosition from, PiecePosition to, bool dragged)
    {
        if (_session is null || _busy || _solved)
            return;

        LessonMoveResult result = _session.TryMove(from, to);

        if (result.Status is LessonMoveStatus.Illegal or LessonMoveStatus.Wrong)
        {
            if (dragged)
                await _board.SlideBackAsync(from);

            _selected = null;
            FlashWrong(to);
            ShowFeedback(Loc[result.Status == LessonMoveStatus.Illegal ? "Lesson_Illegal" : "Lesson_WrongMove"], error: true);
            return;
        }

        _busy = true;
        try
        {
            if (!dragged)
                await _board.SlideAsync(from, to);

            _selected = null;
            _lastMove = (from, to);
            _board.SetPieces(result.BoardAfter!);

            if (result.Status == LessonMoveStatus.Completed)
            {
                _mate = MatedKing(result.BoardAfter!);
                Solve();
                return;
            }

            // Ճիշտ է, և հակառակորդը պատասխանում է։
            ShowFeedback(Loc["Lesson_Correct"], error: false);
            RefreshMarks();
            await Task.Delay(ReplyDelayMs);

            MoveInfo reply = result.Reply!;
            await _board.SlideAsync(reply.Start!, reply.Target!);
            _board.SetPieces(_session.PlayReply());
            _lastMove = (reply.Start!, reply.Target!);
            ShowFeedback(null, error: false);
            RefreshMarks();
        }
        finally
        {
            _busy = false;
        }
    }

    // Եթե քայլը մատ էր, հակառակորդի արքայի վանդակը կարմիր է (ինչպես խնդիրներում)։
    private PiecePosition? MatedKing(ChessBoard board)
    {
        var opponent = ChessRules.Opposite(_session!.PlayerColor);
        return ChessRules.IsCheckmate(board, opponent, _session.PreviousMove) ? ChessBoard.GetKingPosition(board, opponent) : null;
    }

    private async void FlashWrong(PiecePosition square)
    {
        int flash = ++_flash;
        _wrong = square;
        RefreshMarks();

        await Task.Delay(WrongFlashMs);
        if (flash != _flash)
            return;

        _wrong = null;
        RefreshMarks();
    }

    // Նշումները՝ քայլի տեսակից և վիճակից։ Հարցի նշումները (կետեր, սլաքներ) երևում են միայն ճիշտ
    // պատասխանից հետո, որ պատասխանը չհուշեն։
    private void RefreshMarks()
    {
        LessonStep step = Step;
        bool reveal = step.Kind != LessonStepKind.Quiz || _solved;

        IReadOnlyList<PiecePosition> targets = step.Kind switch
        {
            LessonStepKind.Show => step.Dots,
            LessonStepKind.Quiz when _solved => step.Dots,
            LessonStepKind.Move when _selected is { } selected && _session is not null => _session.TargetsOf(selected),
            _ => [],
        };

        _board.SetMarks(new BoardMarks
        {
            LastMove = _lastMove,
            Selected = _selected,
            Targets = targets,
            Highlights = reveal ? step.Highlights : [],
            Arrows = reveal ? step.Arrows : [],
            Found = [.. _found],
            Wrong = _wrong,
            Mate = _mate,
        });
    }

    // ---------------------------------------------------------------
    // Հարց
    // ---------------------------------------------------------------

    private void BuildOptions()
    {
        _options.Children.Clear();
        _options.ColumnDefinitions.Clear();

        LessonStep step = Step;
        _options.IsVisible = step.Kind == LessonStepKind.Quiz;
        if (!_options.IsVisible)
            return;

        AppPalette palette = _theme.Palette;
        for (int i = 0; i < step.Options.Count; i++)
        {
            int option = i;
            var border = new Border
            {
                HeightRequest = 48,
                BackgroundColor = palette.Surface,
                Stroke = Colors.Transparent,
                StrokeThickness = 2,
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Padding = new Thickness(6, 0),
                Content = new Label
                {
                    Text = step.Options[i].For(_language),
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = palette.Text,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center,
                    MaxLines = 2,
                    LineBreakMode = LineBreakMode.WordWrap,
                },
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await OnOptionTappedAsync(option, border);
            border.GestureRecognizers.Add(tap);

            _options.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            _options.Add(border, i, 0);
        }
    }

    private async Task OnOptionTappedAsync(int option, Border border)
    {
        if (_solved || _busy)
            return;

        bool correct = option == Step.Answer;
        border.Stroke = correct ? CorrectInk : WrongInk;

        if (correct)
        {
            Solve();
            return;
        }

        ShowFeedback(Loc["Lesson_WrongAnswer"], error: true);
        await border.TranslateToAsync(-5, 0, 50);
        await border.TranslateToAsync(5, 0, 70);
        await border.TranslateToAsync(0, 0, 50);
    }

    // ---------------------------------------------------------------
    // Արձագանք, քայլերի գոտի, ավարտ
    // ---------------------------------------------------------------

    private bool IsDark => _theme.Palette.Background.GetLuminosity() < 0.5f;

    private Color CorrectInk => Color.FromArgb(IsDark ? "#5DCAA5" : "#2E8B62");

    private Color WrongInk => Color.FromArgb(IsDark ? "#F09595" : "#C0392B");

    // Արձագանքի տողը միշտ իր տեղն ունի (դատարկի դեպքում՝ անխզելի բացատ), որ նրա հայտնվելիս քարտը
    // չբարձրանա, և տախտակը քայլի ընթացքում տեղից չշարժվի։
    private void ShowFeedback(string? message, bool error)
    {
        _feedback.Text = string.IsNullOrEmpty(message) ? " " : message;
        _feedback.TextColor = error ? WrongInk : _solved ? CorrectInk : _theme.Palette.TextMuted;
        _feedback.FontAttributes = _solved ? FontAttributes.Bold : FontAttributes.None;
    }

    private void BuildTrack()
    {
        for (int i = 0; i < _content.Steps.Count; i++)
        {
            _track.Add(new Border
            {
                WidthRequest = TrackSquare,
                HeightRequest = TrackSquare,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 6 },
                Content = new Label
                {
                    FontSize = 11,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                },
            });
        }
    }

    // Անցած քայլերը՝ տախտակի մուգ գույնով և ✓-ով, ընթացիկը՝ բաց վանդակի գույնով, մնացածը՝ մակերեսի։
    private void UpdateTrack(bool allDone = false)
    {
        AppPalette palette = _theme.Palette;

        for (int i = 0; i < _track.Count; i++)
        {
            var cell = (Border)_track[i];
            var label = (Label)cell.Content!;
            bool done = allDone || i < _index, current = !allDone && i == _index;

            cell.BackgroundColor = done ? _theme.Dark : current ? _theme.Light : palette.Surface;
            label.Text = done ? "✓" : (i + 1).ToString();
            label.TextColor = done ? Colors.White : current ? Color.FromArgb("#2E2419") : palette.TextMuted;
            label.FontAttributes = current ? FontAttributes.Bold : FontAttributes.None;
        }
    }

    // Դասն անցած է. նշում ենք առաջընթացում և ցույց ենք տալիս ավարտի քարտը։
    private void ShowDone()
    {
        StudyProgressStore.MarkDone(_lesson.Key);
        UpdateTrack(allDone: true);

        _card.IsVisible = false;
        _board.IsVisible = false;
        _options.IsVisible = false;
        _continue.IsVisible = false;
        _taskHint.IsVisible = false;

        AppPalette palette = _theme.Palette;
        _done.Children.Clear();

        var check = new Border
        {
            WidthRequest = 44,
            HeightRequest = 44,
            BackgroundColor = _theme.Dark,
            StrokeThickness = 0,
            StrokeShape = new Ellipse(),
            VerticalOptions = LayoutOptions.Center,
            Content = new ContentView
            {
                Content = AppIcons.Check(Colors.White, 20),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
            },
        };

        var summary = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 14 };
        summary.Add(check, 0, 0);
        summary.Add(new VerticalStackLayout
        {
            Spacing = 3,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = Loc["Lesson_Done"], FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = palette.Text },
                new Label { Text = _content.Summary.For(_language), FontSize = 14, TextColor = palette.TextMuted, LineBreakMode = LineBreakMode.WordWrap },
            },
        }, 1, 0);

        _done.Add(new Border
        {
            BackgroundColor = palette.Surface,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(16, 16),
            Margin = new Thickness(0, 24, 0, 0),
            Content = summary,
        });

        if (_lesson.HasPractice)
        {
            _done.Add(new Label
            {
                Text = Loc.Format("Study_PracticeHint", _lesson.PracticeWorld!),
                FontSize = 13,
                TextColor = palette.TextMuted,
                Margin = new Thickness(4, 0),
            });
        }

        var buttons = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)], ColumnSpacing = 10 };
        var toList = new Button
        {
            Text = Loc["Lesson_ToList"],
            HeightRequest = 48,
            CornerRadius = 12,
            BackgroundColor = Colors.Transparent,
            BorderColor = palette.Accent,
            BorderWidth = 1,
            TextColor = palette.Text,
        };
        toList.Clicked += async (_, _) => await Navigation.PopAsync();
        buttons.Add(toList, 0, 0);

        if (StudyLessons.NextAfter(_lesson.Key) is { } next)
        {
            var nextButton = new Button
            {
                Text = Loc["Lesson_Next"],
                HeightRequest = 48,
                CornerRadius = 12,
                BackgroundColor = palette.Accent,
                TextColor = Colors.White,
                FontAttributes = FontAttributes.Bold,
            };
            nextButton.Clicked += async (_, _) =>
            {
                // Նոր դասը դնում ենք այս էջի տեղը, որ «հետ»-ը տանի դասերի ցանկ։
                if (await AppNavigation.PushAsync(() => new StudyLessonPage(next)))
                    Navigation.RemovePage(this);
            };
            buttons.Add(nextButton, 1, 0);

            _done.Add(new Label
            {
                Text = Loc.Format("Lesson_NextName", Loc[$"Study_Lesson_{next.Key}"]),
                FontSize = 13,
                TextColor = palette.TextMuted,
                HorizontalTextAlignment = TextAlignment.End,
                Margin = new Thickness(4, 0),
            });
        }
        else
        {
            Grid.SetColumnSpan(toList, 2);
        }

        _done.Add(buttons);
        _done.IsVisible = true;
    }
}
