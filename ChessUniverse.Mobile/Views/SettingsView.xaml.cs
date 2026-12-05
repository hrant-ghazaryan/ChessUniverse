using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Daily;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Settings;
using ChessUniverse.Mobile.Store;

namespace ChessUniverse.Mobile.Views;

// Կարգավորումների ներդիր. լեզու, խաղալու կողմ, տախտակի թեմա և կենդանի նախադիտում։
//
// Ամեն ընտրություն անմիջապես պահվում է SettingsService-ում (Preferences),
// հետո RefreshSelection()-ը թարմացնում է, թե որ կոճակն է ընդգծված, և նախադիտումը։
//
// Էջի գույները գալիս են ընտրված թեմայից. XAML-ը օգտագործում է DynamicResource-ներ,
// իսկ կոդում ստեղծված կոճակները գունավորվում են RefreshSelection-ում՝ theme.Palette-ից։
public partial class SettingsView : ContentView, ITabView
{
    private readonly SettingsService _settings = SettingsService.Instance;
    private readonly List<Label> _themeNames = [];

    // Ամեն կոճակ պահում ենք իր արժեքի հետ, որ RefreshSelection-ը իմանա՝ որն ընդգծել։
    private readonly List<(string Code, Border View)> _languageButtons = [];
    private readonly List<(PlayerSidePreference Side, Border View)> _sideButtons = [];
    private readonly List<(BoardTheme Theme, Border View)> _themeCards = [];

    public SettingsView()
    {
        InitializeComponent();

        BuildLanguageOptions();
        BuildSideOptions();
        BuildThemeOptions();
        RefreshSelection();
    }

    // Ամեն բացելիս ամեն ինչ վերակառուցելը (վճարովի և ամսվա ոճերի քարտերը) ներդիր մտնելը կանգնեցնում էր։
    // Հիմա թարմացնում ենք միայն եթե ինչ-որ բան փոխվել է այս ներդիրից դուրս (գնում, բացված ամսվա ոճ,
    // թեմա, լեզու, …)։ Ներդիրի ներսի ընտրությունները RefreshSelection-ը կանչում են անմիջապես։
    public Task ShowAsync()
    {
        if (SelectionKey() != _selectionKey)
            RefreshSelection();

        return Task.CompletedTask;
    }

    private string? _selectionKey;   // SelectionKey()-ը վերջին RefreshSelection-ի պահին

    private string SelectionKey()
    {
        IPurchaseService store = PurchaseService.Instance;
        ReminderService reminder = ReminderService.Instance;

        var key = new System.Text.StringBuilder()
            .Append(_settings.BoardTheme.NameKey).Append('|')
            .Append(_settings.LanguageCode).Append('|')
            .Append(_settings.PlayerSide).Append('|')
            .Append(reminder.IsEnabled).Append(reminder.Time).Append('|');

        foreach (BoardTheme theme in BoardThemes.Premium)
            key.Append(store.IsOwned(theme.ProductId!) ? '1' : '0');
        key.Append('|');

        foreach (BoardTheme theme in BoardThemes.Monthly)
            key.Append((int)ThemeUnlocks.TierOf(theme));

        return key.ToString();
    }

    private void BuildLanguageOptions()
    {
        IReadOnlyList<AppLanguage> languages = LocalizationService.Languages;

        for (int i = 0; i < languages.Count; i++)
        {
            AppLanguage language = languages[i];

            // Լեզվի անունը միշտ իր իսկ լեզվով է ("Հայերեն", "English"), դրա համար չի թարգմանվում։
            var label = OptionLabel();
            label.Text = language.NativeName;

            Border button = OptionButton(label, () => _settings.LanguageCode = language.Code);

            LanguageOptions.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            LanguageOptions.Add(button, i, 0);
            _languageButtons.Add((language.Code, button));
        }
    }

    private void BuildSideOptions()
    {
        (PlayerSidePreference Side, string Glyph, string Key)[] options =
        [
            (PlayerSidePreference.White, "♔", "Side_White"),
            (PlayerSidePreference.Black, "♚", "Side_Black"),
            (PlayerSidePreference.Random, "♔♚", "Side_Random"),
        ];

        for (int i = 0; i < options.Length; i++)
        {
            var (side, glyph, key) = options[i];

            var glyphLabel = OptionLabel();
            glyphLabel.Text = glyph + "︎";
            glyphLabel.FontSize = 22;

            var textLabel = OptionLabel();
            Translate(textLabel, key);

            var content = new VerticalStackLayout { Spacing = 0, Children = { glyphLabel, textLabel } };
            Border button = OptionButton(content, () => _settings.PlayerSide = side);

            SideOptions.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            SideOptions.Add(button, i, 0);
            _sideButtons.Add((side, button));
        }
    }

    private void BuildThemeOptions()
    {
        IReadOnlyList<BoardTheme> themes = BoardThemes.Basic;

        for (int i = 0; i < themes.Count; i++)
        {
            BoardTheme theme = themes[i];

            var name = new Label
            {
                FontSize = 12,
                HorizontalTextAlignment = TextAlignment.Center,
            };
            Translate(name, theme.NameKey);
            _themeNames.Add(name);

            var card = new Border
            {
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                StrokeThickness = 2,
                Padding = new Thickness(6, 10),
                Content = new VerticalStackLayout
                {
                    Spacing = 6,
                    Children = { MiniBoard(theme), name },
                },
            };
            AddTap(card, () => _settings.BoardTheme = theme);

            ThemeOptions.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            ThemeOptions.Add(card, i, 0);
            _themeCards.Add((theme, card));
        }

        // Վճարովի ոճերը նույն շարքում են (քարտերը ստեղծվում են RefreshPremiumThemes-ում)։
        foreach (BoardTheme _ in BoardThemes.Premium)
            ThemeOptions.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
    }

    // Վճարովի ոճերը։ Գնվածը ընտրվում է սովորական ձևով, չգնվածը մգացած է՝ կողպեքով և գնով, և հպումը
    // բացում է գնման թերթը։ Քարտերը վերակառուցվում են ամեն թարմացման ժամանակ, որովհետև գնումը կարող էր
    // կատարվել Խանութում, մինչ այս ներդիրը բաց չէր։
    private readonly List<View> _premiumCards = [];

    private void RefreshPremiumThemes(AppPalette palette, BoardTheme currentTheme)
    {
        foreach (View old in _premiumCards)
            ThemeOptions.Remove(old);
        _premiumCards.Clear();

        IPurchaseService store = PurchaseService.Instance;
        int column = BoardThemes.Basic.Count;

        foreach (BoardTheme theme in BoardThemes.Premium)
        {
            bool owned = store.IsOwned(theme.ProductId!);

            var board = MiniBoard(theme);
            board.Opacity = owned ? 1 : 0.35;

            var name = new Label
            {
                Text = LocalizationService.Instance[theme.NameKey],
                FontSize = 12,
                HorizontalTextAlignment = TextAlignment.Center,
                TextColor = owned ? palette.Text : palette.TextMuted,
            };

            var content = new VerticalStackLayout { Spacing = 6, Children = { board, name } };
            if (!owned)
            {
                content.Add(new HorizontalStackLayout
                {
                    Spacing = 3,
                    HorizontalOptions = LayoutOptions.Center,
                    Children =
                    {
                        AppIcons.Lock(palette.TextMuted, 11),
                        new Label { Text = store.PriceOf(theme.ProductId!), FontSize = 10, TextColor = palette.TextMuted },
                    },
                });
            }

            var card = new Border
            {
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                StrokeThickness = 2,
                Stroke = theme == currentTheme ? palette.Accent : Colors.Transparent,
                BackgroundColor = palette.Surface,
                Padding = new Thickness(6, 10),
                Content = content,
            };

            if (owned)
                AddTap(card, () => _settings.BoardTheme = theme);
            else
                AddPurchaseTap(card, theme);

            ThemeOptions.Add(card, column++, 0);
            _premiumCards.Add(card);
        }
    }

    private void AddPurchaseTap(View view, BoardTheme theme)
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            if (await StylePurchaseSheet.OpenAsync(theme))
                RefreshSelection();   // գնված ոճը արդեն կիրառված է
        };
        view.GestureRecognizers.Add(tap);
    }

    // Ամսվա ոճերը։ Քարտերը վերակառուցվում են ամեն անգամ (RefreshMonthThemes), որովհետև բաց/փակ
    // վիճակը կախված է առաջընթացից, որը կարող է փոխվել, մինչ ներդիրը բաց չէ։
    private void RefreshMonthThemes(AppPalette palette, BoardTheme currentTheme)
    {
        MonthThemeOptions.Children.Clear();

        for (int i = 0; i < BoardThemes.Monthly.Count; i++)
        {
            BoardTheme theme = BoardThemes.Monthly[i];
            bool unlocked = ThemeUnlocks.IsUnlocked(theme);
            bool gold = ThemeUnlocks.IsGold(theme);

            var board = MiniBoard(theme);
            board.Opacity = unlocked ? 1 : 0.35;

            View preview = gold
                ? new Border
                {
                    Stroke = DailyStyle.Gold,
                    StrokeThickness = 2,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 4 },
                    Padding = 2,
                    HorizontalOptions = LayoutOptions.Center,
                    Content = board,
                }
                : board;

            var name = new Label
            {
                Text = LocalizationService.Instance[theme.NameKey],
                FontSize = 11,
                LineBreakMode = LineBreakMode.TailTruncation,
                HorizontalTextAlignment = TextAlignment.Center,
                TextColor = unlocked ? palette.Text : palette.TextMuted,
            };

            var month = new Label
            {
                Text = DailyStyle.MonthShort(theme.Month!.Value),
                FontSize = 10,
                HorizontalTextAlignment = TextAlignment.Center,
                TextColor = palette.TextMuted,
            };

            var footer = unlocked
                ? (View)month
                : new HorizontalStackLayout
                {
                    Spacing = 3,
                    HorizontalOptions = LayoutOptions.Center,
                    Children = { AppIcons.Lock(palette.TextMuted, 11), month },
                };

            var card = new Border
            {
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                StrokeThickness = 2,
                Stroke = theme == currentTheme ? palette.Accent : Colors.Transparent,
                BackgroundColor = palette.Surface,
                Padding = new Thickness(4, 8),
                Content = new VerticalStackLayout { Spacing = 4, Children = { preview, name, footer } },
            };

            if (unlocked)
                AddTap(card, () => _settings.BoardTheme = theme);
            else
                AddLockedTap(card, theme);

            MonthThemeOptions.Add(card, i % 4, i / 4);
        }
    }

    private void AddLockedTap(View view, BoardTheme theme)
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            LocalizationService loc = LocalizationService.Instance;
            await Shell.Current.DisplayAlertAsync(
                loc[theme.NameKey],
                loc.Format("Settings_MonthLocked", MonthSealDays, DailyStyle.MonthName(theme.Month!.Value)),
                loc["Common_Ok"]);
        };
        view.GestureRecognizers.Add(tap);
    }

    private static int MonthSealDays => Library.Daily.MonthSeal.SilverDays;

    // ---------------------------------------------------------------
    // Հիշեցում
    // ---------------------------------------------------------------

    private bool _reminderLoading;

    private void RefreshReminder()
    {
        _reminderLoading = true;
        ReminderService reminder = ReminderService.Instance;
        ReminderSwitch.IsToggled = reminder.IsEnabled;
        ReminderTime.Time = reminder.Time;
        ReminderTimeRow.IsVisible = reminder.IsEnabled;
        _reminderLoading = false;
    }

    private async void OnReminderToggled(object? sender, ToggledEventArgs e)
    {
        if (_reminderLoading)
            return;

        ReminderService.Instance.IsEnabled = e.Value;
        ReminderTimeRow.IsVisible = e.Value;

        // Միացնելիս թույլտվությունը խնդրում ենք անմիջապես (եթե դեռ չի տրվել)։
        if (e.Value)
            await ReminderService.Instance.RequestPermissionAsync();
    }

    private void OnReminderTimeChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (_reminderLoading || e.PropertyName != nameof(TimePicker.Time) || ReminderTime.Time is not TimeSpan time)
            return;

        ReminderService.Instance.Time = time;
    }

    private void RefreshSelection()
    {
        _selectionKey = SelectionKey();

        BoardTheme currentTheme = _settings.BoardTheme;
        AppPalette palette = currentTheme.Palette;

        foreach (var (code, view) in _languageButtons)
            SetSelected(view, code == _settings.LanguageCode, palette);

        foreach (var (side, view) in _sideButtons)
            SetSelected(view, side == _settings.PlayerSide, palette);

        foreach (var (theme, view) in _themeCards)
        {
            view.BackgroundColor = palette.Surface;
            view.Stroke = theme == currentTheme ? palette.Accent : Colors.Transparent;
        }

        foreach (Label name in _themeNames)
            name.TextColor = palette.Text;

        RefreshPremiumThemes(palette, currentTheme);
        RefreshMonthThemes(palette, currentTheme);
        RefreshReminder();

        Translate(SideNote, _settings.PlayerSide switch
        {
            PlayerSidePreference.Black => "Side_BlackNote",
            PlayerSidePreference.Random => "Side_RandomNote",
            _ => "Side_WhiteNote",
        });

        // «Պատահական»-ի դեպքում նախադիտումը ցույց է տալիս սպիտակի տարբերակը։
        Preview.Show(currentTheme,
            _settings.PlayerSide == PlayerSidePreference.Black ? PieceColor.Black : PieceColor.White);
    }

    // ---------------------------------------------------------------
    // Պահուստ և ուղեցույց
    // ---------------------------------------------------------------

    // Ստեղծում է ֆայլը և բացում համակարգի «Կիսվել» պատուհանը. խաղացողը ընտրում է, թե որտեղ պահի
    // (Google Drive, Files, նամակ, …)։
    private async void OnBackupClicked(object? sender, EventArgs e)
    {
        LocalizationService loc = LocalizationService.Instance;
        string path = await BackupService.CreateFileAsync();

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = loc["Backup_Save"],
            File = new ShareFile(path, "application/json"),
        });
    }

    // Ընտրում է ֆայլը, ստուգում այն և հարցնում հաստատում, որովհետև ընթացիկ առաջընթացը կփոխարինվի։
    private async void OnRestoreClicked(object? sender, EventArgs e)
    {
        LocalizationService loc = LocalizationService.Instance;
        Page page = Shell.Current;

        FileResult? file = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = loc["Backup_Restore"] });
        if (file is null)
            return;

        await using Stream stream = await file.OpenReadAsync();
        BackupService.BackupFile? backup = await BackupService.ReadAsync(stream);

        if (backup is null)
        {
            await page.DisplayAlertAsync(loc["Backup_Restore"], loc["Backup_Invalid"], loc["Common_Ok"]);
            return;
        }

        PawnJourney fromBackup = PawnJourney.Replay(backup.Events);
        PawnJourney current = ProgressService.Instance.Journey;
        string message = loc.Format("Backup_Confirm",
            Position(current), Position(fromBackup), backup.CreatedUtc.ToLocalTime().ToString("d"));

        if (!await page.DisplayAlertAsync(loc["Backup_Restore"], message, loc["Backup_RestoreYes"], loc["Common_Cancel"]))
            return;

        await BackupService.RestoreAsync(backup);
        RefreshSelection();
        await page.DisplayAlertAsync(loc["Backup_Restore"], loc.Format("Backup_Done", Position(fromBackup)), loc["Common_Ok"]);
    }

    private static string Position(PawnJourney journey) =>
        UniverseMap.IsWorld(journey.World)
            ? $"{UniverseMap.SquareOf(journey.World)} · {journey.SquareName}"
            : journey.SquareName;

    private async void OnGuideClicked(object? sender, EventArgs e) =>
        await AppNavigation.PushAsync(() => new Pages.OnboardingPage(fromSettings: true));

    private static void SetSelected(Border button, bool selected, AppPalette palette)
    {
        button.BackgroundColor = selected ? palette.Accent : Colors.Transparent;

        foreach (Label label in button.GetVisualTreeDescendants().OfType<Label>())
            label.TextColor = selected ? Colors.White : palette.Text;
    }

    private Border OptionButton(View content, Action onSelected)
    {
        var button = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 9 },
            Padding = new Thickness(4, 8),
            Content = content,
        };

        AddTap(button, onSelected);
        return button;
    }

    private void AddTap(View view, Action onSelected)
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            onSelected();
            RefreshSelection();
        };
        view.GestureRecognizers.Add(tap);
    }

    private static Label OptionLabel() => new()
    {
        FontSize = 13,
        HorizontalTextAlignment = TextAlignment.Center,
    };

    // Կոդից ստեղծված Label-ը կապում ենք թարգմանությանը. նույնն է, ինչ XAML-ում {loc:Translate Key}-ը։
    private static void Translate(Label label, string key) =>
        label.SetBinding(Label.TextProperty,
            new Binding($"[{key}]", BindingMode.OneWay, source: LocalizationService.Instance));

    // Թեմայի փոքր 4×4 տախտակը՝ մեկ կտավի վրա։ Նախկինում այն 16 առանձին BoxView էր, իսկ 15 թեմայի համար՝
    // 240 native View, որոնց ստեղծումը Կարգավորումների առաջին բացումը մոտ մեկ վայրկյանով կանգնեցնում էր
    // (ամսվա 12 քարտը նաև վերակառուցվում է ամեն բացելիս)։ Կտավով ամեն տախտակ մեկ View է։
    private static GraphicsView MiniBoard(BoardTheme theme) => new()
    {
        WidthRequest = 48,
        HeightRequest = 48,
        HorizontalOptions = LayoutOptions.Center,
        BackgroundColor = Colors.Transparent,
        InputTransparent = true,   // հպումը պետք է հասնի քարտին
        Drawable = new SwatchDrawable(theme),
    };

    private sealed class SwatchDrawable(BoardTheme theme) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            float cell = rect.Width / 4;
            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    canvas.FillColor = (row + col) % 2 == 0 ? theme.Light : theme.Dark;
                    canvas.FillRectangle(rect.X + col * cell, rect.Y + row * cell, cell, cell);
                }
            }
        }
    }
}
