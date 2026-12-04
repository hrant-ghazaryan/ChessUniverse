using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Controls;

// Ծրագրի ներքևի գոտին. հինգ ներդիր, որոնցից կենտրոնականը (գլխավորը) բարձրացված կլոր կոճակ է
// զինվորի պատկերով.
//   Խանութ · Տիեզերք · [Գլխավոր] · Ուսուցում · Կարգավորումներ
// Գոտին ինքը էջեր չի փոխում. միայն հայտնում է TabSelected-ով, թե որն է ընտրվել,
// իսկ էջը (MainTabsPage) որոշում է, թե ինչ ցույց տալ։
public sealed class BottomTabBar : ContentView
{
    public const int ShopTab = 0;
    public const int WorldsTab = 1;
    public const int HomeTab = 2;
    public const int StudyTab = 3;
    public const int SettingsTab = 4;

    private const double BarHeight = 64;
    private const double CenterSize = 58;
    private const double IconSize = 24;
    private const double CenterItemWidth = 72;    // կենտրոնական ներդիրի լայնությունը (կոճակը 58 է)
    private const double MaxBarWidth = 520;       // լայն էկրանին ներդիրները իրարից չեն հեռանում

    // Որքանով է կենտրոնի կոճակը դուրս գալիս գոտուց վերև (ներդիրի պարունակության մեջ)։ Ներդիրները,
    // որոնց ներքևում կոճակներ կամ տեքստ կա, այսքան լրացուցիչ տեղ են թողնում, որ զինվորը դրանք չծածկի։
    public const double CenterOverhang = CenterSize / 2 - 6;

    // Կողային ներդիրները. պատկերակը նորից է ստեղծվում գույնը փոխելիս (UpdateColors)։
    private readonly (int Tab, ContentView Icon, Label Label, Func<Color, double, View> Create)[] _sideItems;
    private readonly Label _homeLabel = TabLabel("Tab_Home");
    private readonly Border _centerButton;

    private int _selected = HomeTab;
    private PieceStyle? _centerStyle;   // որ հավաքածուով է ստեղծված կենտրոնի զինվորը

    public event EventHandler<int>? TabSelected;

    public BottomTabBar()
    {
        _sideItems =
        [
            (ShopTab, new ContentView(), TabLabel("Tab_Shop"), (color, size) => AppIcons.Cart(color, size)),
            (WorldsTab, new ContentView(), TabLabel("Tab_Worlds"), (color, size) => AppIcons.Map(color, size)),
            (StudyTab, new ContentView(), TabLabel("Tab_Study"), (color, size) => AppIcons.Study(color, size)),
            (SettingsTab, new ContentView(), TabLabel("Tab_Settings"), (color, size) => AppIcons.Gear(color, size)),
        ];

        _centerButton = new Border
        {
            WidthRequest = CenterSize,
            HeightRequest = CenterSize,
            StrokeShape = new Ellipse(),
            StrokeThickness = 4,
            HorizontalOptions = LayoutOptions.Center,
            // Կոճակը կիսով չափ դուրս է գալիս գոտուց վերև։
            TranslationY = -CenterOverhang,
        };

        // Կողային չորս ներդիրը կիսում են մնացած լայնությունը հավասար (Star), կենտրոնականը ֆիքսված է։
        var items = new Grid
        {
            HorizontalOptions = LayoutOptions.Fill,
            MaximumWidthRequest = MaxBarWidth,
            ColumnDefinitions =
            [
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(new GridLength(CenterItemWidth)),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
            ],
        };

        items.Add(SideItem(_sideItems[0]), 0, 0);
        items.Add(SideItem(_sideItems[1]), 1, 0);
        items.Add(CenterItem(), 2, 0);
        items.Add(SideItem(_sideItems[2]), 3, 0);
        items.Add(SideItem(_sideItems[3]), 4, 0);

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

    private View SideItem((int Tab, ContentView Icon, Label Label, Func<Color, double, View> Create) side)
    {
        var item = new VerticalStackLayout
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Fill,
            BackgroundColor = Colors.Transparent,   // որ ամբողջ տարածքը ընդունի հպումը
            Children = { side.Icon, side.Label },
        };
        side.Icon.HorizontalOptions = LayoutOptions.Center;

        AddTap(item, side.Tab);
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

        foreach (var (tab, icon, label, create) in _sideItems)
        {
            icon.Content = create(ColorFor(tab), IconSize);
            label.TextColor = ColorFor(tab);
        }

        // Կենտրոնի զինվորը՝ թեմայի խաղաքարերով (օր. «Գրաֆիտ»)։ Նորից ենք ստեղծում միայն հավաքածուն փոխվելիս։
        PieceStyle style = SettingsService.Instance.BoardTheme.Pieces;
        if (_centerButton.Content is null || _centerStyle != style)
        {
            _centerStyle = style;
            _centerButton.Content = PieceViews.Create(PieceType.Pawn, PieceColor.White, CenterSize * 0.9);
        }

        _homeLabel.TextColor = ColorFor(HomeTab);
        _centerButton.BackgroundColor = _selected == HomeTab ? palette.Accent : palette.Accent.WithAlpha(0.45f);
        _centerButton.Stroke = palette.Background;   // «օղակ» ֆոնի գույնով, որ կոճակը կարծես կտրի գոտին
    }

    // Հինգ ներդիրով երկար անունները (օր. «Կարգավորումներ») չպետք է անցնեն երկու տողի։
    private static Label TabLabel(string key)
    {
        var label = new Label
        {
            FontSize = 10,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.TailTruncation,
            HorizontalTextAlignment = TextAlignment.Center,
            HorizontalOptions = LayoutOptions.Center,
        };
        label.SetBinding(Label.TextProperty,
            new Binding($"[{key}]", BindingMode.OneWay, source: LocalizationService.Instance));
        return label;
    }
}
