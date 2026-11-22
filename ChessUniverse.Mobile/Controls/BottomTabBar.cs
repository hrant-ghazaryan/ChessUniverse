using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Controls;

// Ծրագրի ներքևի գոտին. երեք ներդիր, որոնցից կենտրոնականը (գլխավորը) բարձրացված կլոր կոճակ է
// զինվորի պատկերով։ Գոտին ինքը էջեր չի փոխում. միայն հայտնում է TabSelected-ով, թե որն է ընտրվել,
// իսկ էջը (MainTabsPage) որոշում է, թե ինչ ցույց տալ։
public sealed class BottomTabBar : ContentView
{
    public const int WorldsTab = 0;
    public const int HomeTab = 1;
    public const int SettingsTab = 2;

    private const double BarHeight = 64;
    private const double CenterSize = 58;
    private const double IconSize = 24;
    private const double SideItemWidth = 96;     // կողային ներդիրների լայնությունը
    private const double CenterItemWidth = 92;   // կենտրոնական ներդիրի լայնությունը

    private readonly ContentView _worldsIcon = new();
    private readonly ContentView _settingsIcon = new();
    private readonly Label _worldsLabel = TabLabel("Tab_Worlds");
    private readonly Label _homeLabel = TabLabel("Tab_Home");
    private readonly Label _settingsLabel = TabLabel("Settings_Title");
    private readonly Border _centerButton;

    private int _selected = HomeTab;

    public event EventHandler<int>? TabSelected;

    public BottomTabBar()
    {
        _centerButton = new Border
        {
            WidthRequest = CenterSize,
            HeightRequest = CenterSize,
            StrokeShape = new Ellipse(),
            StrokeThickness = 4,
            Content = PieceViews.Create(PieceType.Pawn, PieceColor.White, CenterSize * 0.9),
            HorizontalOptions = LayoutOptions.Center,
            // Կոճակը կիսով չափ դուրս է գալիս գոտուց վերև։
            TranslationY = -CenterSize / 2 + 6,
        };

        // Ներդիրները ֆիքսված լայնությամբ են և կենտրոնում, որ լայն էկրանին իրարից չհեռանան։
        var items = new Grid
        {
            HorizontalOptions = LayoutOptions.Center,
            ColumnDefinitions =
            [
                new ColumnDefinition(new GridLength(SideItemWidth)),
                new ColumnDefinition(new GridLength(CenterItemWidth)),
                new ColumnDefinition(new GridLength(SideItemWidth)),
            ],
        };

        items.Add(SideItem(_worldsIcon, _worldsLabel, WorldsTab), 0, 0);
        items.Add(CenterItem(), 1, 0);
        items.Add(SideItem(_settingsIcon, _settingsLabel, SettingsTab), 2, 0);

        // Ֆոնը ամբողջ լայնությամբ է, իսկ ներդիրները՝ դրա մեջտեղում։
        var bar = new Grid { HeightRequest = BarHeight, Children = { items } };
        bar.SetDynamicResource(BackgroundColorProperty, ThemeResources.Surface);

        Content = bar;

        // Թեման փոխելիս վերագունավորվում ենք։
        SettingsService.Instance.Changed += (_, _) => UpdateColors();
        UpdateColors();
    }

    public int Selected => _selected;

    public void Select(int tab)
    {
        _selected = tab;
        UpdateColors();
    }

    private View SideItem(ContentView icon, Label label, int tab)
    {
        var item = new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Fill,
            BackgroundColor = Colors.Transparent,   // որ ամբողջ տարածքը ընդունի հպումը
            Children = { icon, label },
        };
        icon.HorizontalOptions = LayoutOptions.Center;

        AddTap(item, tab);
        return item;
    }

    private View CenterItem()
    {
        _homeLabel.VerticalOptions = LayoutOptions.End;
        _homeLabel.Margin = new Thickness(0, 0, 0, 8);

        var item = new Grid
        {
            BackgroundColor = Colors.Transparent,
            Children = { _centerButton, _homeLabel },
        };

        AddTap(item, HomeTab);
        return item;
    }

    private void AddTap(View view, int tab)
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            Select(tab);
            TabSelected?.Invoke(this, tab);
        };
        view.GestureRecognizers.Add(tap);
    }

    // Ակտիվ ներդիրը՝ հիմնական տեքստի գույնով, մյուսները՝ երկրորդական։
    // Գույները վերցնում ենք ընթացիկ թեմայից, որովհետև պատկերակները ամեն անգամ նորից ենք ստեղծում։
    private void UpdateColors()
    {
        AppPalette palette = SettingsService.Instance.BoardTheme.Palette;

        Color ColorFor(int tab) => tab == _selected ? palette.Text : palette.TextMuted;

        _worldsIcon.Content = AppIcons.Map(ColorFor(WorldsTab), IconSize);
        _settingsIcon.Content = AppIcons.Gear(ColorFor(SettingsTab), IconSize);

        _worldsLabel.TextColor = ColorFor(WorldsTab);
        _homeLabel.TextColor = ColorFor(HomeTab);
        _settingsLabel.TextColor = ColorFor(SettingsTab);

        _centerButton.BackgroundColor = _selected == HomeTab ? palette.Accent : palette.Accent.WithAlpha(0.45f);
        _centerButton.Stroke = palette.Background;   // «օղակ» ֆոնի գույնով, որ կոճակը կարծես կտրի գոտին
    }

    private static Label TabLabel(string key)
    {
        var label = new Label
        {
            FontSize = 11,
            HorizontalTextAlignment = TextAlignment.Center,
            HorizontalOptions = LayoutOptions.Center,
        };
        label.SetBinding(Label.TextProperty,
            new Binding($"[{key}]", BindingMode.OneWay, source: LocalizationService.Instance));
        return label;
    }
}
