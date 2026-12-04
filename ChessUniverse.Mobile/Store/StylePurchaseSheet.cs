using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Settings;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Store;

// Վճարովի ոճի գնման պատուհանը («D»)։ Ներքևից բարձրացող թերթ՝ ամբողջությամբ ոճի ԻՐ գույներով (ոչ թե
// ընթացիկ թեմայի), որ խաղացողը տեսնի, թե ինչ է գնում.
//   վերնագիր, սահեցվող օրինակ-դիրքեր այդ ոճի տախտակով և խաղաքարերով,
//   երեք տող «ինչ է ներառված», և մեկ կոճակ՝ «Գնել · $0.99»։
// Փորձնական ռեժիմ չկա (ապրանքի որոշում)։ Գնելուց հետո ոճը միանգամից կիրառվում է ամբողջ ծրագրում։
public sealed class StylePurchaseSheet : ContentPage
{
    private const uint SlideMs = 260;

    // Օրինակ-դիրքեր (FEN-ի տախտակի մասը). բացում, միջնախաղ, «վերջին շարքի» մատի գաղափար։
    private static readonly string[] Samples =
    [
        "r1bqkbnr/pppp1ppp/2n5/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R",
        "r2q1rk1/pp2bppp/2n1pn2/3p4/3P4/2NBPN2/PP3PPP/R2Q1RK1",
        "6k1/5ppp/8/8/8/8/5PPP/3R2K1",
    ];

    private readonly BoardTheme _theme;
    private readonly Border _sheet;
    private readonly Button _buy;
    private bool _busy;

    private StylePurchaseSheet(BoardTheme theme)
    {
        _theme = theme;
        AppPalette palette = theme.Palette;
        LocalizationService loc = LocalizationService.Instance;
        IPurchaseService store = PurchaseService.Instance;

        BackgroundColor = Colors.Black.WithAlpha(0.6f);
        Shell.SetPresentationMode(this, PresentationMode.ModalNotAnimated);

        var boards = new CarouselView
        {
            ItemsSource = Samples.Select(fen => new SampleBoardDrawable(theme, fen)).ToList(),
            HeightRequest = 260,
            PeekAreaInsets = new Thickness(36, 0),
            Loop = false,
            ItemTemplate = new DataTemplate(() =>
            {
                var board = new GraphicsView { WidthRequest = 248, HeightRequest = 248, HorizontalOptions = LayoutOptions.Center };
                board.SetBinding(GraphicsView.DrawableProperty, ".");
                return new Border
                {
                    StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 8 },
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    Content = board,
                };
            }),
        };
        var dots = new IndicatorView
        {
            IndicatorColor = palette.TextMuted.WithAlpha(0.4f),
            SelectedIndicatorColor = palette.Text,
            IndicatorSize = 7,
            HorizontalOptions = LayoutOptions.Center,
        };
        boards.IndicatorView = dots;

        _buy = new Button
        {
            Text = loc.Format("Purchase_Buy", store.PriceOf(theme.ProductId!)),
            FontSize = 17,
            FontAttributes = FontAttributes.Bold,
            HeightRequest = 52,
            CornerRadius = 14,
            BackgroundColor = palette.Text,
            TextColor = palette.Background,
            Margin = new Thickness(0, 8, 0, 0),
        };
        _buy.Clicked += OnBuyClicked;

        var content = new VerticalStackLayout
        {
            Spacing = 12,
            Children =
            {
                new BoxView   // «բռնակ». ցույց է տալիս, որ սա թերթ է
                {
                    WidthRequest = 36, HeightRequest = 4, CornerRadius = 2,
                    Color = palette.TextMuted.WithAlpha(0.5f), HorizontalOptions = LayoutOptions.Center,
                },
                new VerticalStackLayout
                {
                    Spacing = 2,
                    Children =
                    {
                        new Label { Text = loc[theme.NameKey], FontSize = 24, FontAttributes = FontAttributes.Bold, TextColor = palette.Text },
                        new Label { Text = loc["Purchase_Kind"], FontSize = 13, TextColor = palette.TextMuted },
                    },
                },
                boards,
                dots,
                Includes(loc["Purchase_IncludesPieces"], theme),
                Includes(loc["Purchase_IncludesBoard"], theme),
                Includes(loc["Purchase_IncludesInterface"], theme),
                _buy,
            },
        };

        _sheet = new Border
        {
            BackgroundColor = palette.Background,
            Stroke = Color.FromArgb("#2E3137"),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(22, 22, 0, 0) },
            Padding = new Thickness(22, 10, 22, 28),
            VerticalOptions = LayoutOptions.End,
            MaximumWidthRequest = 520,
            Content = content,
        };

        // Թերթից դուրս հպումը փակում է այն։
        var dim = new BoxView { Color = Colors.Transparent };
        var close = new TapGestureRecognizer();
        close.Tapped += async (_, _) => await CloseAsync();
        dim.GestureRecognizers.Add(close);

        Content = new Grid { Children = { dim, _sheet } };
    }

    // Բացում է թերթը։ Վերադարձնում է true, եթե ոճը գնվեց (և արդեն կիրառված է)։
    public static async Task<bool> OpenAsync(BoardTheme theme)
    {
        var sheet = new StylePurchaseSheet(theme);
        var closed = new TaskCompletionSource<bool>();
        sheet._closed = closed;

        await Shell.Current.Navigation.PushModalAsync(sheet, animated: false);
        return await closed.Task;
    }

    private TaskCompletionSource<bool>? _closed;
    private bool _purchased;

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Թերթը բարձրանում է ներքևից (միայն տեղաշարժ. layout չկա)։
        _sheet.TranslationY = 700;
        await _sheet.TranslateToAsync(0, 0, SlideMs, Easing.CubicOut);
    }

    protected override bool OnBackButtonPressed()
    {
        _ = CloseAsync();
        return true;
    }

    private async void OnBuyClicked(object? sender, EventArgs e)
    {
        if (_busy)
            return;

        _busy = true;
        LocalizationService loc = LocalizationService.Instance;
        try
        {
            PurchaseResult result = await PurchaseService.Instance.PurchaseAsync(_theme.ProductId!);
            switch (result)
            {
                case PurchaseResult.Purchased:
                    _purchased = true;
                    SettingsService.Instance.BoardTheme = _theme;   // ամբողջ ծրագիրը անցնում է այս ոճին
                    await CloseAsync();
                    break;
                case PurchaseResult.Unavailable:
                    await DisplayAlertAsync(loc[_theme.NameKey], loc["Purchase_Unavailable"], loc["Common_Ok"]);
                    break;
                case PurchaseResult.Failed:
                    await DisplayAlertAsync(loc[_theme.NameKey], loc["Purchase_Failed"], loc["Common_Ok"]);
                    break;
            }
        }
        finally
        {
            _busy = false;
        }
    }

    private bool _closing;

    private async Task CloseAsync()
    {
        if (_closing)
            return;

        _closing = true;
        await _sheet.TranslateToAsync(0, _sheet.Height + 40, SlideMs, Easing.CubicIn);
        await Navigation.PopModalAsync(animated: false);
        _closed?.TrySetResult(_purchased);
    }

    // «Ինչ է ներառված» տող. ոճի ընդգծման գույնով նշիչ և տեքստ։
    private static View Includes(string text, BoardTheme theme) => new HorizontalStackLayout
    {
        Spacing = 10,
        Children =
        {
            AppIcons.Check(theme.Highlight, 16),
            new Label { Text = text, FontSize = 15, TextColor = theme.Palette.Text, VerticalOptions = LayoutOptions.Center },
        },
    };

    // Օրինակ-դիրքի տախտակը՝ ոճի գույներով և ԻՐ խաղաքարերով (ոչ թե ընթացիկ թեմայի)։
    private sealed class SampleBoardDrawable(BoardTheme theme, string fen) : IDrawable
    {
        private readonly (int Row, int Col, PieceType Type, PieceColor Color)[] _pieces = Parse(fen);

        public void Draw(ICanvas canvas, RectF rect)
        {
            float cell = Math.Min(rect.Width, rect.Height) / 8;
            for (int row = 0; row < 8; row++)
            {
                for (int col = 0; col < 8; col++)
                {
                    canvas.FillColor = (row + col) % 2 == 0 ? theme.Light : theme.Dark;
                    canvas.FillRectangle(rect.X + col * cell, rect.Y + row * cell, cell, cell);
                }
            }

            foreach (var (row, col, type, color) in _pieces)
                PieceViews.Draw(canvas, type, color, new RectF(rect.X + col * cell, rect.Y + row * cell, cell, cell), theme.Pieces);
        }

        // FEN-ի տախտակի մասը. տառը՝ խաղաքար (մեծատառ՝ սպիտակ), թիվը՝ այդքան դատարկ վանդակ, «/»՝ նոր շարք։
        private static (int, int, PieceType, PieceColor)[] Parse(string fen)
        {
            var pieces = new List<(int, int, PieceType, PieceColor)>();
            int row = 0, col = 0;

            foreach (char c in fen)
            {
                if (c == '/') { row++; col = 0; continue; }
                if (char.IsDigit(c)) { col += c - '0'; continue; }

                PieceType type = char.ToLowerInvariant(c) switch
                {
                    'k' => PieceType.King,
                    'q' => PieceType.Queen,
                    'r' => PieceType.Rook,
                    'b' => PieceType.Bishop,
                    'n' => PieceType.Knight,
                    _ => PieceType.Pawn,
                };
                pieces.Add((row, col++, type, char.IsUpper(c) ? PieceColor.White : PieceColor.Black));
            }

            return [.. pieces];
        }
    }
}
