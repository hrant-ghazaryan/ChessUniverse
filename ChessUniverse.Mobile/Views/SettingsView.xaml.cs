using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Settings;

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

    public Task ShowAsync()
    {
        RefreshSelection();
        return Task.CompletedTask;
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
        IReadOnlyList<BoardTheme> themes = BoardThemes.All;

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
    }

    private void RefreshSelection()
    {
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
        await Shell.Current.Navigation.PushAsync(new Pages.OnboardingPage(fromSettings: true));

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

    private static Grid MiniBoard(BoardTheme theme)
    {
        var grid = new Grid
        {
            WidthRequest = 48,
            HeightRequest = 48,
            HorizontalOptions = LayoutOptions.Center,
            RowSpacing = 0,
            ColumnSpacing = 0,
        };

        for (int i = 0; i < 4; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        for (int row = 0; row < 4; row++)
            for (int col = 0; col < 4; col++)
                grid.Add(new BoxView { Color = (row + col) % 2 == 0 ? theme.Light : theme.Dark }, col, row);

        return grid;
    }
}
