using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Settings;
using ChessUniverse.Mobile.Store;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Views;

// Խանութի ներդիրը (ներքևի գոտու ամենաձախը)։ Վերին մակարդակի ներդիր է, դրա համար «հետ» սլաք չունի։
//   «Խանութ»
//   Պրեմիում ոճեր
//   [ ոճի պաստառ ]   ← ամեն վճարովի ոճի համար մեկը
//   Վերականգնել գնումները
//
// Պաստառը («S2») ոճի ԻՐ գույներով է (ոչ թե ընթացիկ թեմայի). անունը վերևում ձախ, գնի պիտակը ներքևում ձախ,
// աջում մեծ սև թագուհի և արքա, որոնց ներքևի մասը կտրում է քարտի եզրը։ Գնված ոճի պիտակը գնի փոխարեն
// ասում է «Կիրառել» կամ «Ակտիվ»։
public sealed class ShopView : ContentView, ITabView
{
    private static readonly Color BannerBorder = Color.FromArgb("#2E3137");

    private readonly List<(BoardTheme Theme, Label Chip)> _banners = [];

    public ShopView()
    {
        var page = new VerticalStackLayout
        {
            Padding = new Thickness(20, 24, 20, 32),
            Spacing = 8,
            MaximumWidthRequest = 480,
        };

        page.Add(Text("Shop_Title", 22, ThemeResources.Text, bold: true));

        Label section = Text("Shop_PremiumStyles", 14, ThemeResources.TextMuted);
        section.Margin = new Thickness(0, 18, 0, 4);
        page.Add(section);

        foreach (BoardTheme theme in BoardThemes.Premium)
            page.Add(Banner(theme));

        Label restore = Text("Shop_Restore", 14, ThemeResources.TextMuted);
        restore.TextDecorations = TextDecorations.Underline;
        restore.HorizontalOptions = LayoutOptions.Center;
        restore.Padding = new Thickness(12, 10);
        restore.Margin = new Thickness(0, 16, 0, 0);
        var restoreTap = new TapGestureRecognizer();
        restoreTap.Tapped += async (_, _) => await RestoreAsync();
        restore.GestureRecognizers.Add(restoreTap);
        page.Add(restore);

        Content = new ScrollView { Content = page };

        // Գնում, վերականգնում կամ թեմայի փոփոխություն (նաև Կարգավորումներից) → պիտակները թարմանում են։
        PurchaseService.Instance.Changed += (_, _) => Refresh();
        SettingsService.Instance.Changed += (_, _) => Refresh();
        Refresh();
    }

    public Task ShowAsync()
    {
        Refresh();
        return Task.CompletedTask;
    }

    private View Banner(BoardTheme theme)
    {
        AppPalette palette = theme.Palette;

        var name = new Label
        {
            FontSize = 18,
            FontAttributes = FontAttributes.Bold,
            TextColor = palette.Text,
            Margin = new Thickness(16, 14, 0, 0),
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Start,
        };
        name.SetBinding(Label.TextProperty, new Binding($"[{theme.NameKey}]", BindingMode.OneWay, source: LocalizationService.Instance));

        var chipText = new Label { FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = palette.Background };
        var chip = new Border
        {
            BackgroundColor = palette.Text,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Padding = new Thickness(12, 5),
            Margin = new Thickness(16, 0, 0, 14),
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.End,
            Content = chipText,
        };

        // Թագուհին և արքան ավելի բարձր կտավում են, քան քարտը. քարտը կտրում է նրանց ներքևի մասը։
        var pieces = new GraphicsView
        {
            WidthRequest = 160,
            HeightRequest = 130,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            InputTransparent = true,
            BackgroundColor = Colors.Transparent,
            Drawable = new BannerPiecesDrawable(theme.Pieces),
        };

        var card = new Border
        {
            BackgroundColor = palette.Background,
            Stroke = BannerBorder,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            HeightRequest = 100,
            Padding = 0,
            Content = new Grid { Children = { pieces, name, chip } },
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await OnBannerTappedAsync(theme);
        card.GestureRecognizers.Add(tap);

        _banners.Add((theme, chipText));
        return card;
    }

    // Չգնված → գնման թերթ; գնված, բայց ընտրված չէ → կիրառում ենք; արդեն ակտիվ է → ոչինչ։
    private static async Task OnBannerTappedAsync(BoardTheme theme)
    {
        if (!PurchaseService.Instance.IsOwned(theme.ProductId!))
        {
            await StylePurchaseSheet.OpenAsync(theme);
            return;
        }

        if (SettingsService.Instance.BoardTheme != theme)
            SettingsService.Instance.BoardTheme = theme;
    }

    private void Refresh()
    {
        LocalizationService loc = LocalizationService.Instance;
        IPurchaseService store = PurchaseService.Instance;
        BoardTheme current = SettingsService.Instance.BoardTheme;

        foreach (var (theme, chip) in _banners)
        {
            chip.Text = !store.IsOwned(theme.ProductId!) ? store.PriceOf(theme.ProductId!)
                : theme == current ? loc["Shop_Active"]
                : loc["Shop_Apply"];
        }
    }

    private static async Task RestoreAsync()
    {
        LocalizationService loc = LocalizationService.Instance;
        int restored = await PurchaseService.Instance.RestoreAsync();

        await Shell.Current.DisplayAlertAsync(
            loc["Shop_Restore"],
            restored > 0 ? loc.Format("Shop_Restored", restored) : loc["Shop_NothingToRestore"],
            loc["Common_Ok"]);
    }

    private static Label Text(string key, double size, string colorResource, bool bold = false)
    {
        var label = new Label { FontSize = size, FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None };
        label.SetDynamicResource(Label.TextColorProperty, colorResource);
        label.SetBinding(Label.TextProperty, new Binding($"[{key}]", BindingMode.OneWay, source: LocalizationService.Instance));
        return label;
    }

    // Պաստառի սև թագուհին (հետևում) և արքան (առջևում, մի փոքր աջ և բարձր)՝ ոճի խաղաքարերով։
    private sealed class BannerPiecesDrawable(PieceStyle style) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            PieceViews.Draw(canvas, PieceType.Queen, PieceColor.Black, new RectF(rect.Right - 156, rect.Y + 26, 108, 108), style);
            PieceViews.Draw(canvas, PieceType.King, PieceColor.Black, new RectF(rect.Right - 112, rect.Y + 14, 114, 114), style);
        }
    }
}
