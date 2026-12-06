using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Study;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Views;

// «Ուսուցում» ներդիրը (դիզայնի «Համաստեղություն» տարբերակը).
//
//   Ուսուցում                              ( 10 /70 )   ← վերնագիր և առաջընթացի օղակ (կպած վերևում)
//   ՍԿՍԻՐ ԱՅՍՏԵՂԻՑ · 10 / 20
//   Սկսնակների համար ────────                          ← ընտրած բաժնի ճանապարհը (scroll)
//     ✦ ─ Տախտակ և վանդակներ
//        ✦ ─ Նավակ …          [Շարունակել]
//   [▦ Բոլորը] [♙ Սկսնակ] [♘ Սկզբնախաղ] …              ← բաժինների ընտրիչ (կպած ներքևում)
//
// Դասերը համաստեղության աստղեր են. անցածները ոսկեգույն են, ընթացիկը՝ սպիտակ լուսապսակով, մնացածը՝
// դատարկ օղակներ։ «Բոլորը»-ն ցույց է տալիս միայն բաժինների վերնագրերը՝ «Բացել» կոճակով։
// Ծրագիրը StudyCurriculum-ում է, առաջընթացը՝ StudyProgressStore-ում. այս դասը միայն նկարում է։
public sealed class StudyView : ContentView, ITabView
{
    private const string AllKey = "*";
    private const double PathColumn = 112;
    private const double RowHeight = 78;
    private const double DividerHeight = 44;
    private const double RingSize = 64;

    // Կետերի կենտրոնները ճանապարհի սյունակում՝ համաստեղության պես անկանոն։
    private static readonly float[] NodeX = [40, 78, 58, 92, 48, 26, 64];

    private readonly GraphicsView _stars = StudyDrawables.View(new StudyDrawables.Stars(), -1, -1);
    private readonly StudyDrawables.Ring _ring = new();
    private readonly GraphicsView _ringView;
    private readonly Label _title = new() { FontSize = 26, FontAttributes = FontAttributes.Bold };
    private readonly Label _subtitle = new() { FontSize = 13 };
    private readonly Label _ringCount = new() { FontSize = 15, FontAttributes = FontAttributes.Bold, HorizontalTextAlignment = TextAlignment.Center };
    private readonly Label _ringTotal = new() { FontSize = 10, HorizontalTextAlignment = TextAlignment.Center };
    private readonly ScrollView _pathScroll = new();
    private readonly HorizontalStackLayout _chips = new() { Spacing = 4, Padding = new Thickness(12, 0) };
    private readonly BoxView _selectorLine = new() { HeightRequest = 1, VerticalOptions = LayoutOptions.Start };

    private string? _selected;          // ընտրած բաժնի բանալին կամ AllKey (null՝ դեռ չի ընտրվել)
    private StudyProgress _progress = StudyProgress.Empty;
    private IReadOnlySet<string> _passedTests = new HashSet<string>();

    private static LocalizationService Loc => LocalizationService.Instance;

    public StudyView()
    {
        // 64, ոչ 56. մեծ տառաչափով «0» և «/70» թվերը 56-ի մեջ մտնում էին օղակի գծի վրա։
        _ringView = StudyDrawables.View(_ring, RingSize, RingSize);

        var ring = new Grid
        {
            WidthRequest = RingSize,
            HeightRequest = RingSize,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                _ringView,
                new VerticalStackLayout
                {
                    Spacing = 0,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    Children = { _ringCount, _ringTotal },
                },
            },
        };

        var header = new Grid
        {
            ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = 12,
            Padding = new Thickness(20, 24, 20, 12),
        };
        header.Add(new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { _title, _subtitle } }, 0, 0);
        header.Add(ring, 1, 0);

        // Ներքևի լրացուցիչ տեղը՝ ներքևի գոտու կենտրոնի զինվորի համար, որը դուրս է գալիս գոտուց վերև։
        var selector = new Grid
        {
            Padding = new Thickness(0, 10, 0, 8 + BottomTabBar.CenterOverhang),
            Children =
            {
                _selectorLine,
                new ScrollView
                {
                    Orientation = ScrollOrientation.Horizontal,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
                    Content = _chips,
                },
            },
        };

        var root = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)] };
        root.Add(_stars, 0, 0);
        Grid.SetRowSpan(_stars, 3);
        root.Add(header, 0, 0);
        root.Add(_pathScroll, 0, 1);
        root.Add(selector, 0, 2);
        Content = root;
    }

    // Ամեն ցուցադրման ժամանակ ստուգում ենք՝ փոխվե՞լ է թեման, լեզուն կամ առաջընթացը։ Եթե ոչ, ոչինչ չենք
    // անում. նախկինում ամբողջ ճանապարհը վերակառուցվում էր ամեն բացելիս (մոտ կես վայրկյան կանգ), և
    // ցանկը թռչում էր վերև։ Հիմա ներդիրը բացվում է ճիշտ այնպես, ինչպես թողել էինք։
    public Task ShowAsync()
    {
        _progress = StudyProgressStore.Load();
        _passedTests = StudyProgressStore.PassedTests();
        _selected ??= _progress.DefaultSection.Key;

        if (RenderKey() != _renderedKey)
            Render();

        return Task.CompletedTask;
    }

    public void Prepare() => ShowAsync();

    private string? _renderedKey;    // RenderKey()-ը վերջին Render-ի պահին
    private string? _scrolledFor;    // բաժինը, որի համար ցանկը վերջին անգամ բերվել է սկիզբ

    // Այն ամենը, ինչից կախված է նկարը. թեման համեմատում ենք անունով (ամեն թեմա մեկ օբյեկտ է)։
    private string RenderKey() =>
        $"{SettingsService.Instance.BoardTheme.NameKey}|{LocalizationService.Instance.LanguageCode}|{_selected}|" +
        string.Join(",", _progress.Done.Order(StringComparer.Ordinal)) + "|" +
        string.Join(",", _passedTests.Order(StringComparer.Ordinal));

    private void Render()
    {
        _renderedKey = RenderKey();

        BoardTheme theme = SettingsService.Instance.BoardTheme;
        AppPalette palette = theme.Palette;
        bool dark = palette.Background.GetLuminosity() < 0.5f;

        ((StudyDrawables.Stars)_stars.Drawable).Color = palette.Text;
        _stars.IsVisible = dark;
        _stars.Invalidate();

        _title.Text = Loc["Tab_Study"];
        _title.TextColor = palette.Text;
        _subtitle.Text = Loc.Format("Study_Subtitle", StudyCurriculum.Sections.Count);
        _subtitle.TextColor = palette.TextMuted;

        _ring.Progress = _progress.Fraction;
        _ring.Track = Track(palette);
        _ring.Arc = theme.Highlight;
        _ringView.Invalidate();
        _ringCount.Text = _progress.DoneCount.ToString();
        _ringCount.TextColor = palette.Text;
        _ringTotal.Text = "/" + StudyCurriculum.LessonCount;
        _ringTotal.TextColor = palette.TextMuted;

        _selectorLine.Color = Track(palette);
        RenderPath(theme);
        RenderChips(theme);
    }

    // ---------------------------------------------------------------
    // Ճանապարհ
    // ---------------------------------------------------------------

    private void RenderPath(BoardTheme theme)
    {
        var stack = new VerticalStackLayout { Spacing = 14, Padding = new Thickness(20, 4, 20, 16) };

        if (_selected == AllKey)
        {
            foreach (StudySection section in StudyCurriculum.Sections)
                stack.Add(SectionCard(section, theme));
        }
        else
        {
            StudySection section = StudyCurriculum.FindSection(_selected!) ?? _progress.DefaultSection;
            stack.Add(Banner(section, theme));
            stack.Add(PathView(section, theme));
        }

        _pathScroll.Content = stack;

        // Սկիզբ ենք բերում միայն նոր բաժին ընտրելիս։ Դասը ավարտելուց հետո (առաջընթացը փոխվել է)
        // ցանկը մնում է նույն տեղում, որտեղ խաղացողը թողել էր։
        if (_scrolledFor != _selected)
        {
            _scrolledFor = _selected;
            _pathScroll.ScrollToAsync(0, 0, animated: false);
        }
    }

    private string Eyebrow(StudySection section)
    {
        var (done, total) = _progress.CountIn(section);
        int number = StudyCurriculum.Sections.ToList().IndexOf(section) + 1;
        string label = number == 1 ? Loc["Study_StartHere"] : Loc.Format("Study_SectionN", number);
        string text = $"{label} · {done} / {total}";
        return _progress.IsComplete(section) ? $"{text} · {Loc["Study_Completed"]}" : text;
    }

    private View Banner(StudySection section, BoardTheme theme)
    {
        AppPalette palette = theme.Palette;
        var (done, total) = _progress.CountIn(section);

        return new VerticalStackLayout
        {
            Spacing = 2,
            Padding = new Thickness(2, 6, 2, 8),
            Children =
            {
                new Label { Text = Eyebrow(section).ToUpperInvariant(), FontSize = 11, FontAttributes = FontAttributes.Bold, CharacterSpacing = 1.2, TextColor = theme.Highlight },
                new Label { Text = Loc[$"Study_Section_{section.Key}"], FontSize = 22, FontAttributes = FontAttributes.Bold, TextColor = palette.Text },
                Bar((double)done / total, Track(palette), theme.Highlight, new Thickness(0, 8, 0, 0)),
            },
        };
    }

    // «Բոլորը» ռեժիմում. բաժնի քարտ՝ առաջընթացով և «Բացել» կոճակով։
    private View SectionCard(StudySection section, BoardTheme theme)
    {
        AppPalette palette = theme.Palette;
        var (done, total) = _progress.CountIn(section);
        bool active = _progress.IsActive(section);

        var grid = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = 12 };
        grid.Add(new VerticalStackLayout
        {
            Spacing = 2,
            Children =
            {
                new Label { Text = Eyebrow(section).ToUpperInvariant(), FontSize = 11, FontAttributes = FontAttributes.Bold, CharacterSpacing = 1.2, TextColor = theme.Highlight },
                new Label { Text = Loc[$"Study_Section_{section.Key}"], FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = palette.Text },
                Bar((double)done / total, Track(palette), theme.Highlight, new Thickness(0, 6, 0, 0)),
            },
        }, 0, 0);

        var open = new Border
        {
            BackgroundColor = active ? palette.Accent : Track(palette),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Padding = new Thickness(14, 9),
            VerticalOptions = LayoutOptions.Center,
            Content = new Label { Text = Loc["Study_Open"], FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = active ? Colors.White : palette.Text },
        };
        grid.Add(open, 1, 0);

        var card = new Border
        {
            BackgroundColor = palette.Surface.WithAlpha(0.85f),
            Stroke = active ? palette.Accent : Track(palette),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Padding = new Thickness(16, 14),
            Content = grid,
        };

        AddTap(card, () => Select(section.Key));
        return card;
    }

    private View PathView(StudySection section, BoardTheme theme)
    {
        AppPalette palette = theme.Palette;
        var items = new List<(string? Divider, StudyLesson? Lesson, bool Final)>();
        foreach (StudyGroup group in section.Groups)
        {
            if (group.Key is not null)
                items.Add((group.Key, null, false));
            foreach (StudyLesson lesson in group.Lessons)
                items.Add((null, lesson, false));
        }

        if (section.Final != StudyFinalKind.None)
            items.Add((null, null, true));

        int nodeCount = items.Count(item => item.Divider is null);
        float XOf(int k) => NodeX[Math.Clamp(k, 0, nodeCount - 1) % NodeX.Length];

        var stack = new VerticalStackLayout { Spacing = 0 };
        bool previousDone = false;
        int k = 0;

        foreach (var (divider, lesson, final) in items)
        {
            if (divider is not null)
            {
                float lineX = (XOf(k - 1) + XOf(k)) / 2;
                stack.Add(DividerRow(Loc[$"Study_Group_{divider}"], k == 0 ? null : lineX, LineColor(previousDone, theme), theme));
                continue;
            }

            float x = XOf(k);
            var segment = new StudyDrawables.PathSegment
            {
                X = x,
                TopX = k == 0 ? null : (XOf(k - 1) + x) / 2,
                BottomX = k == nodeCount - 1 ? null : (x + XOf(k + 1)) / 2,
                Color = LineColor(lesson is not null && _progress.IsDone(lesson), theme),
            };

            stack.Add(lesson is not null
                ? LessonRow(lesson, section, segment, theme)
                : FinalRow(section, segment, theme));

            previousDone = lesson is not null && _progress.IsDone(lesson);
            k++;
        }

        return stack;
    }

    private static Color LineColor(bool done, BoardTheme theme) => done ? theme.Highlight : theme.Dark;

    private static View DividerRow(string label, float? lineX, Color lineColor, BoardTheme theme)
    {
        // Երկար անունը երկու տող է դառնում, և տողը բարձրանում է. ուղիղ գիծը նկարվում է տողի իրական բարձրությամբ։
        var row = new Grid { ColumnDefinitions = [new(PathColumn), new(GridLength.Auto), new(GridLength.Star)], MinimumHeightRequest = DividerHeight };
        row.Add(StudyDrawables.View(new StudyDrawables.PathSegment { Straight = true, TopX = lineX, Color = lineColor }, PathColumn, -1), 0, 0);
        // Auto սյունակը տեքստը չափում է առանց սահմանի, և երկար անունը դուրս էր գալիս էկրանից. սահմանում
        // ենք առավելագույն լայնությունը (էկրանի լայնություն − ճանապարհի սյունակ − լուսանցքներ)։
        DisplayInfo display = DeviceDisplay.MainDisplayInfo;
        double screenWidth = display.Density > 0 ? display.Width / display.Density : 360;
        row.Add(new Label
        {
            Text = label,
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            CharacterSpacing = 0.4,
            TextColor = theme.Highlight,
            VerticalOptions = LayoutOptions.Center,
            MaxLines = 2,
            LineBreakMode = LineBreakMode.WordWrap,
            Margin = new Thickness(12, 6, 10, 6),
            MaximumWidthRequest = Math.Max(screenWidth - PathColumn - 40 - 22 - 24, 80),
        }, 1, 0);
        row.Add(new BoxView { HeightRequest = 1, Color = Track(theme.Palette), VerticalOptions = LayoutOptions.Center }, 2, 0);
        return row;
    }

    private View LessonRow(StudyLesson lesson, StudySection section, StudyDrawables.PathSegment segment, BoardTheme theme)
    {
        AppPalette palette = theme.Palette;
        StudyLessonState state = _progress.StateOf(lesson);
        bool now = state == StudyLessonState.Current, done = state == StudyLessonState.Done;

        string sub = lesson.HasPractice
            ? Loc.Format("Study_Practice", lesson.PracticeWorld!)
            : Loc[$"Study_Lesson_{lesson.Key}_Sub"];

        View? badge = now ? Pill(Loc["Study_Continue"], Colors.White, palette.Background.GetLuminosity() < 0.5f ? theme.Dark : palette.Accent, filled: true) : null;
        View node = state switch
        {
            StudyLessonState.Done => Node(26, theme.Highlight, null, AppIcons.Check(palette.Background, 13), glow: theme.Highlight),
            StudyLessonState.Current => Node(44, Colors.White, null, PieceViews.Create(section.Icon ?? PieceType.Pawn, PieceColor.Black, 30), glow: palette.Accent),
            _ => Node(22, palette.Background, theme.Dark, null, glow: null),
        };

        Color titleColor = done ? theme.Highlight : now ? palette.Text : palette.TextMuted;
        View row = Row(segment, node, now, Loc[$"Study_Lesson_{lesson.Key}"], sub, titleColor, badge, theme);
        AddTap(row, () => OpenLessonAsync(lesson));
        return row;
    }

    private View FinalRow(StudySection section, StudyDrawables.PathSegment segment, BoardTheme theme)
    {
        bool test = section.Final == StudyFinalKind.Test;
        bool passed = test && _passedTests.Contains(section.Key);
        string title = Loc[test ? "Study_FinalTest" : "Study_FinalWorld"];
        string sub = test ? Loc["Study_FinalTestSub"] : Loc.Format("Study_FinalWorldSub", section.FinalWorld!);

        View star = StudyDrawables.View(new StudyDrawables.Star { Color = passed ? theme.Palette.Background : theme.Highlight }, 17, 17);
        View node = passed
            ? Node(36, theme.Highlight, null, star, glow: theme.Highlight)
            : Node(36, theme.Palette.Background, theme.Highlight, star, glow: theme.Highlight);
        View badge = passed
            ? Pill(Loc["Study_TestPassed"], theme.Palette.Background, theme.Highlight, filled: true)
            : Pill(test ? Loc["Study_TestBadge"] : section.FinalWorld!, theme.Highlight, theme.Highlight, filled: false);
        View row = Row(segment, node, false, title, sub, passed ? theme.Highlight : theme.Palette.TextMuted, badge, theme);
        AddTap(row, () => test ? OpenTestAsync(section) : OpenWorldAsync(section.FinalWorld!));
        return row;
    }

    private static View Row(StudyDrawables.PathSegment segment, View node, bool highlighted, string title, string sub, Color titleColor, View? badge, BoardTheme theme)
    {
        AppPalette palette = theme.Palette;

        // Տողի բարձրությունը ֆիքսված չէ (նվազագույնը RowHeight). նեղ էկրանին կամ մեծ տառաչափով տեքստը
        // երկու տող է դառնում, և տողը բարձրանում է՝ առանց կտրվելու։ Գիծը (PathSegment) նկարվում է տողի
        // իրական բարձրությամբ, իսկ կետը միշտ մեջտեղում է, դրա համար ճանապարհը չի կտրվում։
        var pathCell = new Grid { WidthRequest = PathColumn };
        pathCell.Add(StudyDrawables.View(segment, PathColumn, -1));
        node.HorizontalOptions = LayoutOptions.Start;
        node.VerticalOptions = LayoutOptions.Center;
        node.Margin = new Thickness(segment.X - node.WidthRequest / 2, 0, 0, 0);
        pathCell.Add(node);

        // «Շարունակել»-ը վերնագրի տակ է, ոչ թե կողքին. կողքին այն նեղ էկրանին վերնագրից խլում էր
        // գրեթե ամբողջ լայնությունը («Տա / խտ…»)։
        var text = new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = title, FontSize = 14.5, FontAttributes = FontAttributes.Bold, TextColor = titleColor, LineBreakMode = LineBreakMode.WordWrap },
                new Label { Text = sub, FontSize = 11.5, TextColor = palette.TextMuted, LineBreakMode = LineBreakMode.WordWrap, MaxLines = 2 },
            },
        };

        if (badge is not null)
        {
            badge.HorizontalOptions = LayoutOptions.Start;
            badge.Margin = new Thickness(0, 6, 0, 0);
            text.Add(badge);
        }

        var card = new Border
        {
            BackgroundColor = highlighted ? palette.Surface.WithAlpha(0.8f) : Colors.Transparent,
            Stroke = highlighted ? palette.Accent.WithAlpha(0.55f) : Colors.Transparent,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Padding = new Thickness(12, 8),
            Margin = new Thickness(0, 6),
            MinimumHeightRequest = 56,
            VerticalOptions = LayoutOptions.Center,
            Content = text,
        };

        var row = new Grid { ColumnDefinitions = [new(PathColumn), new(GridLength.Star)], MinimumHeightRequest = RowHeight };
        row.Add(pathCell, 0, 0);
        row.Add(card, 1, 0);
        return row;
    }

    // Կլոր կետ. stroke-ը՝ դատարկ օղակների համար, glow-ն՝ փայլ (անցած, ընթացիկ, եզրափակիչ)։
    private static View Node(double size, Color fill, Color? stroke, View? content, Color? glow)
    {
        var disc = new Border
        {
            WidthRequest = size,
            HeightRequest = size,
            BackgroundColor = fill,
            Stroke = stroke ?? Colors.Transparent,
            StrokeThickness = stroke is null ? 0 : 2,
            StrokeShape = new Ellipse(),
            Content = content is null ? null : new ContentView
            {
                Content = content,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
            },
        };

        if (glow is not null)
        {
            disc.Shadow = new Shadow { Brush = new SolidColorBrush(glow), Radius = (float)(size * 0.45), Opacity = 0.85f, Offset = new Point(0, 0) };
        }

        return disc;
    }

    private static View Pill(string text, Color textColor, Color color, bool filled) => new Border
    {
        BackgroundColor = filled ? color : Colors.Transparent,
        Stroke = filled ? Colors.Transparent : color,
        StrokeThickness = filled ? 0 : 1,
        StrokeShape = new RoundRectangle { CornerRadius = 12 },
        Padding = filled ? new Thickness(12, 8) : new Thickness(9, 3),
        VerticalOptions = LayoutOptions.Center,
        Content = new Label { Text = text, FontSize = filled ? 12 : 11, FontAttributes = FontAttributes.Bold, TextColor = textColor },
    };

    private static View Bar(double fraction, Color track, Color fill, Thickness margin)
    {
        var bar = new Grid { HeightRequest = 4, Margin = margin, ColumnDefinitions = [new(new GridLength(Math.Max(fraction, 0.0001), GridUnitType.Star)), new(new GridLength(Math.Max(1 - fraction, 0.0001), GridUnitType.Star))] };
        var trackView = new Border { BackgroundColor = track, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 2 } };
        bar.Add(trackView, 0, 0);
        Grid.SetColumnSpan(trackView, 2);
        if (fraction > 0)
            bar.Add(new Border { BackgroundColor = fill, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 2 } }, 0, 0);
        return bar;
    }

    private static Color Track(AppPalette palette) => palette.TextMuted.WithAlpha(0.22f);

    private static async Task OpenTestAsync(StudySection section) =>
        await AppNavigation.PushAsync(() => new Pages.StudyLessonPage(section));

    // Բաժնի եզրափակիչ աշխարհը. բացում ենք նրա խնդիրները, իսկ եթե աշխարհը դեռ փակ է, ասում ենք դա։
    private static async Task OpenWorldAsync(string square)
    {
        int world = StudyCurriculum.WorldOf(square);
        if (Pages.WorldPuzzlesPage.IsOpen(world))
        {
            await AppNavigation.PushAsync(() => new Pages.WorldPuzzlesPage(world));
            return;
        }

        await Shell.Current.DisplayAlertAsync(Loc.Format("Study_PracticeLocked", square), Loc["Study_WorldLockedInfo"], Loc["Common_Ok"]);
    }

    private static async Task OpenLessonAsync(StudyLesson lesson)
    {
        if (StudyLessons.Has(lesson.Key))
        {
            await AppNavigation.PushAsync(() => new Pages.StudyLessonPage(lesson));
            return;
        }

        // Այս դասի բովանդակությունը դեռ չկա. ասում ենք, որ շուտով կլինի, և եթե թեման Տիեզերքում
        // աշխարհ ունի, հուշում ենք, որտեղ կարելի է վարժվել։
        string message = Loc["Study_LessonSoon"];
        if (lesson.HasPractice)
            message += "\n\n" + Loc.Format("Study_PracticeHint", lesson.PracticeWorld!);

        await Shell.Current.DisplayAlertAsync(Loc[$"Study_Lesson_{lesson.Key}"], message, Loc["Common_Ok"]);
    }

    // ---------------------------------------------------------------
    // Բաժինների ընտրիչ
    // ---------------------------------------------------------------

    private void RenderChips(BoardTheme theme)
    {
        _chips.Children.Clear();
        _chips.Add(Chip(AllKey, Loc["Study_All"], null, theme));
        foreach (StudySection section in StudyCurriculum.Sections)
            _chips.Add(Chip(section.Key, Loc[$"Study_SectionShort_{section.Key}"], section, theme));
    }

    private View Chip(string key, string label, StudySection? section, BoardTheme theme)
    {
        AppPalette palette = theme.Palette;
        bool on = key == _selected;

        View icon = section switch
        {
            null => AppIcons.Study(on ? theme.Dark : palette.Text, 20),
            { Icon: null } => StudyDrawables.View(new StudyDrawables.Star { Color = on ? theme.Dark : theme.Highlight }, 20, 20),
            { Icon: { } type } => PieceViews.Create(type, on ? PieceColor.Black : PieceColor.White, 30),
        };

        var disc = new Border
        {
            WidthRequest = 46,
            HeightRequest = 46,
            BackgroundColor = on ? palette.Text : palette.Surface,
            Stroke = on ? palette.Accent.WithAlpha(0.6f) : Track(palette),
            StrokeThickness = on ? 3 : 1,
            StrokeShape = new Ellipse(),
            HorizontalOptions = LayoutOptions.Center,
            Content = new ContentView { Content = icon, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
        };

        if (on)
            disc.Shadow = new Shadow { Brush = new SolidColorBrush(palette.Accent), Radius = 14, Opacity = 0.8f, Offset = new Point(0, 0) };

        var discCell = new Grid { WidthRequest = 50, HeightRequest = 48, HorizontalOptions = LayoutOptions.Center, Children = { disc } };

        // Անկյունի կետը. ոսկեգույն՝ բաժինը անցած է, ընդգծման գույնով՝ այստեղ ես հիմա։
        Color? dot = section is null ? null
            : _progress.IsComplete(section) ? theme.Highlight
            : _progress.IsActive(section) ? palette.Accent
            : null;
        if (dot is not null)
        {
            discCell.Add(new Border
            {
                WidthRequest = 11,
                HeightRequest = 11,
                BackgroundColor = dot,
                Stroke = palette.Background,
                StrokeThickness = 2,
                StrokeShape = new Ellipse(),
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Start,
            });
        }

        // Լայնությունը ֆիքսված չէ. երկար անունը (օր. «Սկզբնախաղ», մեծ տառաչափով) լայնացնում է քարտը,
        // այլ ոչ թե մտնում հարևանի տակ։
        var chip = new VerticalStackLayout
        {
            MinimumWidthRequest = 72,
            Padding = new Thickness(4, 0),
            Spacing = 5,
            Children =
            {
                discCell,
                new Label
                {
                    Text = label,
                    FontSize = 10.5,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = on ? palette.Text : palette.TextMuted,
                    HorizontalTextAlignment = TextAlignment.Center,
                    LineBreakMode = LineBreakMode.NoWrap,
                },
            },
        };

        SemanticProperties.SetDescription(chip, label);
        AddTap(chip, () => Select(key));
        return chip;
    }

    private Task Select(string key)
    {
        if (_selected == key)
            return Task.CompletedTask;

        _selected = key;
        Render();
        return Task.CompletedTask;
    }

    private static void AddTap(View view, Func<Task> action)
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await action();
        view.GestureRecognizers.Add(tap);
    }
}
