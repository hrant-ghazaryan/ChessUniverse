using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Pages;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;
using ChessUniverse.Mobile.Universe;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Views;

// Տիեզերքի ներդիրը. մեծ տախտակ, որի ամեն վանդակ մի աշխարհ է։
//
// Վանդակի վրա հպելիս ներքևից դուրս է գալիս վահանակ աշխարհի նկարագրությամբ.
//   անուն, նկարագրություն, ինչ խնդիրներ կլինեն, քանակը և վարկանիշը, իսկ վերջում վիճակը.
//   անցած   — 8-րդ շարքի ժապավենը (որ խաղաքարերի է փոխակերպվել զինվորը);
//   ընթացիկ — առաջընթացը և «Մտնել» կոճակը;
//   փակված  — կողպեք։
// Ամեն ինչ հաշվվում է PawnJourney-ից. այս էջը ոչինչ չի պահում։
public partial class WorldsView : ContentView, ITabView
{
    private const uint SheetMs = 260;
    private const double StripHeight = 30;
    private const double SavedBoardSize = 64;

    private static readonly Color SavedGold = Color.FromArgb("#FAC775");

    private int? _sheetWorld;
    private bool _showTypes;   // «Տեսակներ» ընտրված է (քարտեզի փոխարեն)

    // «Մտնել»-ից հետո. MainTabsPage-ը բացում է գլխավոր ներդիրը, որտեղ ընթացիկ աշխարհի տախտակն է։
    public event EventHandler? EnterWorldRequested;

    public WorldsView()
    {
        InitializeComponent();

        for (int file = 0; file < ChapterColors.Count; file++)
        {
            RatingScale.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            RatingScale.Add(new BoxView { Color = ChapterColors.Background(file) }, file, 0);
        }
    }

    // «Քարտեզ | Տեսակներ» կոճակները. ընտրվածը՝ հիմնական գույնով։
    private void UpdateModeSwitch()
    {
        AppPalette palette = SettingsService.Instance.BoardTheme.Palette;
        LocalizationService loc = LocalizationService.Instance;

        ModeSwitch.Children.Clear();
        ModeSwitch.Add(ModeButton(loc["Universe_TabMap"], !_showTypes, palette, false), 0, 0);
        ModeSwitch.Add(ModeButton(loc["Universe_TabTypes"], _showTypes, palette, true), 1, 0);

        MapContent.IsVisible = !_showTypes;
        TypesContent.IsVisible = _showTypes;
    }

    private Border ModeButton(string text, bool selected, AppPalette palette, bool types)
    {
        var button = new Border
        {
            BackgroundColor = selected ? palette.Accent : Colors.Transparent,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 9 },
            Padding = new Thickness(0, 8),
            Content = new Label
            {
                Text = text,
                FontSize = 14,
                FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None,
                TextColor = selected ? Colors.White : palette.TextMuted,
                HorizontalOptions = LayoutOptions.Center,
            },
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            if (_showTypes == types)
                return;

            _showTypes = types;
            await HideSheetAsync();
            if (types)
                TypesContent.Refresh();
            UpdateModeSwitch();
        };
        button.GestureRecognizers.Add(tap);
        return button;
    }

    // Ընթացիկ գլխի քարտը.
    //   [A]  Առաջին մատեր                     1/7
    //        Գլուխ 1՝ 8-ից · 600–800        աշխարհ
    //        ━━━━━━━──────────────
    // Առաջընթացը՝ գլխի 7 աշխարհից անցածները + ընթացիկ աշխարհի լուծած խնդիրների մասը։
    private void UpdateChapterCard(PawnJourney journey)
    {
        AppPalette palette = SettingsService.Instance.BoardTheme.Palette;
        LocalizationService loc = LocalizationService.Instance;

        int world = Math.Clamp(journey.World, 1, UniverseMap.WorldCount);
        WorldPlan plan = UniversePlan.ForWorld(world);
        int file = plan.Square.Col;
        int doneInChapter = (world - 1) % UniverseMap.WorldsPerFile;
        double progress = (doneInChapter + (double)UniverseMap.PuzzlesDone(journey) / UniverseMap.PuzzlesPerWorld)
                          / UniverseMap.WorldsPerFile;

        WorldPlan first = UniversePlan.ForWorld(file * UniverseMap.WorldsPerFile + 1);
        WorldPlan last = UniversePlan.ForWorld((file + 1) * UniverseMap.WorldsPerFile);

        var letter = new Border
        {
            WidthRequest = 44,
            HeightRequest = 44,
            BackgroundColor = ChapterColors.Background(file),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 11 },
            VerticalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = plan.Chapter.ToString(),
                FontSize = 20,
                FontAttributes = FontAttributes.Bold,
                TextColor = ChapterColors.Ink(file),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
            },
        };

        var info = new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = loc[$"Chapter_{plan.Chapter}"], FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = palette.Text },
                new Label { Text = loc.Format("Universe_ChapterOf", file + 1, ChapterColors.Count, first.RatingFrom, last.RatingTo), FontSize = 12, TextColor = palette.TextMuted },
                ProgressBar(progress, palette, ChapterColors.Background(Math.Min(file + 2, 4))),
            },
        };

        var count = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = $"{doneInChapter + 1}/{UniverseMap.WorldsPerFile}", FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = palette.Text, HorizontalTextAlignment = TextAlignment.End },
                new Label { Text = loc["Universe_WorldsWord"], FontSize = 11, TextColor = palette.TextMuted, HorizontalTextAlignment = TextAlignment.End },
            },
        };

        var row = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = 12 };
        row.Add(letter, 0, 0);
        row.Add(info, 1, 0);
        row.Add(count, 2, 0);

        ChapterCard.Content = new Border
        {
            BackgroundColor = palette.Surface,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(10),
            Content = row,
        };
    }

    public async Task ShowAsync()
    {
        await ProgressService.Instance.LoadAsync();
        PawnJourney journey = ProgressService.Instance.Journey;

        Board.Opacity = 1;   // «Մտնել»-ի անցման ժամանակ տախտակը թաքցված էր (տես HideBoardForEnter)

        // Եթե վահանակը բաց էր (օր. դրանից բացել ենք պահված խնդիր և հիմա «հետ» ենք եկել),
        // թողնում ենք այն բաց և միայն թարմացնում պարունակությունը (պահվածները կարող էին փոխվել)։
        // Այդպես «հետ»-ը վերադարձնում է ճիշտ այն պատկերին, որտեղից եկել ենք, ոչ թե մեկ քայլ ավելի հետ։
        if (_sheetWorld is int openWorld)
            FillSheet(openWorld);

        UpdateCards(journey);

        // Տեսակների ցանկը կախված է առաջընթացից. թարմացնում ենք, եթե այն է երևում։
        if (_showTypes)
            TypesContent.Refresh();

        await Board.ShowAsync(journey.World, SettingsService.Instance.BoardTheme);
    }

    // Նախապես ստեղծված ներդիր (MainTabsPage.PreloadTabs). լցնում ենք քարտերը, բայց տախտակին ոչինչ
    // չենք ասում, որ զինվորի քայլերը երևան հենց Տիեզերքը բացելիս։
    public void Prepare() => UpdateCards(ProgressService.Instance.Journey);

    private string? _cardsKey;   // CardsKey()-ը վերջին UpdateCards-ի պահին

    // Վերևի տողը, պահվածները, գլխի քարտը և «Քարտեզ | Տեսակներ» կոճակները նորից ենք ստեղծում միայն եթե
    // դրանք կախված որևէ բան փոխվել է. նախկինում դա արվում էր ամեն բացելիս։
    private void UpdateCards(PawnJourney journey)
    {
        string key = CardsKey(journey);
        if (key == _cardsKey)
            return;
        _cardsKey = key;

        PositionLabel.Text = UniverseMap.IsWorld(journey.World)
            ? $"{UniverseMap.SquareOf(journey.World)} · {journey.SquareName}"
            : journey.SquareName;

        UpdateSaved();
        UpdateChapterCard(journey);
        UpdateModeSwitch();
    }

    private string CardsKey(PawnJourney journey) =>
        $"{SettingsService.Instance.BoardTheme.NameKey}|{LocalizationService.Instance.LanguageCode}|{_showTypes}|" +
        $"{journey.World}|{journey.SquareName}|{UniverseMap.PuzzlesDone(journey)}|" +
        string.Join(",", SavedPuzzlesStore.All.Keys.Order());

    // Վերևի էջանիշը (թիվը) և քարտեզի ժապավենները։
    private void UpdateSaved()
    {
        int count = SavedPuzzlesStore.All.Count;
        AppPalette palette = SettingsService.Instance.BoardTheme.Palette;

        SavedIcon.Content = AppIcons.Bookmark(count > 0 ? SavedGold : palette.TextMuted, 24, filled: count > 0);
        SavedCountLabel.Text = count.ToString();
        SavedBadge.IsVisible = count > 0;
        Board.SetSavedWorlds(SavedPuzzlesStore.Worlds);
    }

    private async void OnSavedTapped(object? sender, TappedEventArgs e) =>
        await AppNavigation.PushAsync(() => new SavedPuzzlesPage());

    private async void OnWorldTapped(object? sender, int world)
    {
        // Նույն վանդակին կրկին հպելը փակում է վահանակը։
        if (_sheetWorld == world)
        {
            await HideSheetAsync();
            return;
        }

        Board.Select(world);
        await ShowSheetAsync(world);
    }

    private async Task ShowSheetAsync(int world)
    {
        bool alreadyOpen = _sheetWorld is not null;
        _sheetWorld = world;
        FillSheet(world);

        if (alreadyOpen)
            return;

        // Վահանակը նախ դնում ենք էկրանից ներքև, հետո բարձրացնում։
        Sheet.IsVisible = true;
        Sheet.TranslationY = 600;
        await Sheet.TranslateToAsync(0, 0, SheetMs, Easing.CubicOut);
    }

    private async Task HideSheetAsync()
    {
        _sheetWorld = null;
        Board.Select(null);

        if (!Sheet.IsVisible)
            return;

        await Sheet.TranslateToAsync(0, Sheet.Height + 40, SheetMs, Easing.CubicIn);
        Sheet.IsVisible = false;
    }

    // «Մտնել». վահանակը իջնում է, իսկ անցումը (վանդակները դառնում են գլխավոր էջի օղակ, զինվորը թռչում է
    // դրա կենտրոն) կատարում է MainTabsPage-ը, որովհետև այն տեսնում է երկու ներդիրն էլ։
    private async Task EnterAsync(int world)
    {
        await HideSheetAsync();
        EnterWorldRequested?.Invoke(this, EventArgs.Empty);
    }

    // Անցման սկզբնական պատկերը (տախտակի վանդակները և զինվորը) ancestor-ի կոորդինատներով։
    public EnterScene EnterGeometry(VisualElement ancestor) => Board.EnterGeometry(ancestor);

    // Անցման կտավը նկարում է տախտակի ճշգրիտ պատճենը նույն տեղում, դրա համար իսկական տախտակը թաքցնում ենք։
    public void HideBoardForEnter() => Board.Opacity = 0;

    private void FillSheet(int world)
    {
        PawnJourney journey = ProgressService.Instance.Journey;
        BoardTheme theme = SettingsService.Instance.BoardTheme;
        AppPalette palette = theme.Palette;
        LocalizationService loc = LocalizationService.Instance;
        WorldTheme worldTheme = WorldThemes.ForWorld(world);

        SheetContent.Children.Clear();

        // Վերնագիր. «Աշխարհ 17 / 56», անունը, կոորդինատը և փակելու կոճակը։
        var header = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)], ColumnSpacing = 10 };
        header.Add(new VerticalStackLayout
        {
            Children =
            {
                new Label { Text = loc.Format("Universe_WorldNumber", world, UniverseMap.WorldCount), FontSize = 12, TextColor = palette.TextMuted },
                new Label { Text = worldTheme.Name, FontSize = 18, FontAttributes = FontAttributes.Bold, TextColor = palette.Text },
            },
        }, 0, 0);

        header.Add(new Border
        {
            BackgroundColor = palette.Accent.WithAlpha(0.35f),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 8 },
            Padding = new Thickness(10, 4),
            VerticalOptions = LayoutOptions.Center,
            Content = new Label { Text = UniverseMap.SquareOf(world).ToString(), FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = palette.Text },
        }, 1, 0);

        View close = AppIcons.Close(palette.TextMuted, 20);
        var closeButton = new ContentView { Content = close, Padding = 6, VerticalOptions = LayoutOptions.Center, InputTransparent = false };
        var closeTap = new TapGestureRecognizer();
        closeTap.Tapped += async (_, _) => await HideSheetAsync();
        closeButton.GestureRecognizers.Add(closeTap);
        header.Add(closeButton, 2, 0);

        SheetContent.Add(header);
        SheetContent.Add(new Label { Text = loc[worldTheme.DescriptionKey], FontSize = 13, TextColor = palette.TextMuted });

        // Ինչ խնդիրներ կլինեն։
        SheetContent.Add(new Label { Text = loc["Universe_WhatPuzzles"], FontSize = 12, TextColor = palette.TextMuted, Margin = new Thickness(0, 4, 0, 0) });
        var kinds = new VerticalStackLayout { Spacing = 0 };
        foreach (PuzzleKind kind in worldTheme.Kinds)
            kinds.Add(KindRow(kind, palette, theme.Highlight));
        SheetContent.Add(kinds);

        var (from, to) = WorldThemes.RatingRange(world);
        var facts = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)] };
        facts.Add(new Label { Text = loc.Format("Universe_PuzzleCount", UniverseMap.PuzzlesPerWorld), FontSize = 13, TextColor = palette.Text }, 0, 0);
        facts.Add(new Label { Text = loc.Format("Universe_Rating", from, to), FontSize = 13, TextColor = palette.Text }, 1, 0);
        SheetContent.Add(facts);

        AddSavedPuzzles(world, theme);

        // Վիճակը. անցած, ընթացիկ կամ փակված։
        if (world < journey.World)
        {
            SheetContent.Add(StatusLabel(loc["Universe_Completed"], theme.Highlight));
            if (world - 1 < journey.CompletedWorlds.Count)
                SheetContent.Add(Strip(theme, journey.CompletedWorlds[world - 1]));
        }
        else if (world == journey.World)
        {
            int done = UniverseMap.PuzzlesDone(journey);
            SheetContent.Add(StatusLabel(
                loc.Format("Universe_Current", journey.SquareName, done, UniverseMap.PuzzlesPerWorld), palette.TextMuted));
            SheetContent.Add(ProgressBar((double)done / UniverseMap.PuzzlesPerWorld, palette));

            var enter = new Button
            {
                Text = loc["Universe_Enter"],
                BackgroundColor = palette.Accent,
                TextColor = Colors.White,
                CornerRadius = 10,
                FontAttributes = FontAttributes.Bold,
                Margin = new Thickness(0, 6, 0, 0),
            };
            enter.Clicked += async (_, _) => await EnterAsync(world);
            SheetContent.Add(enter);
        }
        else
        {
            var locked = new HorizontalStackLayout { Spacing = 6, Margin = new Thickness(0, 4, 0, 0) };
            locked.Add(AppIcons.Lock(palette.TextMuted, 16));
            locked.Add(new Label { Text = loc["Universe_Locked"], FontSize = 13, TextColor = palette.TextMuted, VerticalOptions = LayoutOptions.Center });
            SheetContent.Add(locked);
        }
    }

    // «Պահված խնդիրներ · 2» և այդ աշխարհի պահված խնդիրները փոքր տախտակներով (հորիզոնական ցանկ)։
    // Տախտակին հպելը բացում է խնդիրը։
    private void AddSavedPuzzles(int world, BoardTheme theme)
    {
        List<ChessPuzzle> puzzles = [.. SavedPuzzlesStore.InWorld(world)
            .Select(PuzzleCatalog.GetPuzzle)
            .OfType<ChessPuzzle>()];

        if (puzzles.Count == 0)
            return;

        AppPalette palette = theme.Palette;
        LocalizationService loc = LocalizationService.Instance;

        SheetContent.Add(new HorizontalStackLayout
        {
            Spacing = 6,
            Margin = new Thickness(0, 6, 0, 0),
            Children =
            {
                new ContentView { Content = AppIcons.Bookmark(SavedGold, 15, filled: true), VerticalOptions = LayoutOptions.Center },
                new Label { Text = loc.Format("Saved_InWorld", puzzles.Count), FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = SavedGold, VerticalOptions = LayoutOptions.Center },
            },
        });

        // Համարը պահվածների մեջ հերթական է (#1, #2, …), ոչ թե խնդրի համարը կատալոգում,
        // որ ցանկում «բացեր» չլինեն։
        var row = new HorizontalStackLayout { Spacing = 10 };
        for (int index = 0; index < puzzles.Count; index++)
        {
            ChessPuzzle puzzle = puzzles[index];
            var item = new Border
            {
                BackgroundColor = palette.Background,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 10 },
                Padding = new Thickness(6),
                Content = new VerticalStackLayout
                {
                    Spacing = 4,
                    Children =
                    {
                        MiniBoardView.Create(puzzle, theme, SavedBoardSize),
                        new Label { Text = $"#{index + 1}", FontSize = 11, TextColor = palette.Text, HorizontalTextAlignment = TextAlignment.Center },
                    },
                },
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) =>
            {
                await SavedPuzzlesPage.PressAsync(item);
                await AppNavigation.PushAsync(() => new PuzzleBoardPage(puzzle, savedQueue: SavedPuzzlesStore.InWorld(world)));
            };
            item.GestureRecognizers.Add(tap);
            row.Add(item);
        }

        SheetContent.Add(new ScrollView { Orientation = ScrollOrientation.Horizontal, Content = row });
    }

    private static View KindRow(PuzzleKind kind, AppPalette palette, Color symbolColor)
    {
        var row = new Grid
        {
            ColumnDefinitions = [new(new GridLength(34)), new(GridLength.Star)],
            Padding = new Thickness(0, 5),
        };
        row.Add(new Label { Text = kind.Symbol, FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = symbolColor, HorizontalTextAlignment = TextAlignment.Center }, 0, 0);
        row.Add(new Label { Text = LocalizationService.Instance[kind.Key], FontSize = 13, TextColor = palette.Text, VerticalOptions = LayoutOptions.Center }, 1, 0);
        return row;
    }

    private static Label StatusLabel(string text, Color color) => new()
    {
        Text = text,
        FontSize = 13,
        TextColor = color,
        Margin = new Thickness(0, 4, 0, 0),
    };

    // Անցած աշխարհի 8-րդ շարքը. փոխակերպված խաղաքարերը իրենց ֆայլերում։
    private static View Strip(BoardTheme theme, IReadOnlyList<PieceType> promotions)
    {
        var grid = new Grid { HeightRequest = StripHeight, ColumnSpacing = 0 };

        for (int file = 0; file < 8; file++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            grid.Add(new BoxView { Color = file % 2 == 0 ? theme.Light : theme.Dark }, file, 0);

            if (file < promotions.Count)
                grid.Add(PieceViews.Create(promotions[file], PieceColor.White, StripHeight), file, 0);
        }

        return new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 4 },
            Content = grid,
        };
    }

    // Առաջընթացի գիծ. երկու սյունակ՝ «արված» և «մնացած», աստղային (Star) կշիռներով։
    private static View ProgressBar(double value, AppPalette palette, Color? fill = null)
    {
        value = Math.Clamp(value, 0, 1);

        var bar = new Grid
        {
            HeightRequest = 5,
            ColumnSpacing = 0,
            ColumnDefinitions =
            [
                new ColumnDefinition(new GridLength(Math.Max(value, 0.001), GridUnitType.Star)),
                new ColumnDefinition(new GridLength(Math.Max(1 - value, 0.001), GridUnitType.Star)),
            ],
        };
        bar.Add(new BoxView { Color = fill ?? palette.Accent }, 0, 0);

        return new Border
        {
            BackgroundColor = palette.TextMuted.WithAlpha(0.25f),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 3 },
            Content = bar,
        };
    }
}
