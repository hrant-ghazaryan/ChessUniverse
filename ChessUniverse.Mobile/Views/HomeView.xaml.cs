using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;
using ChessUniverse.Library.Timed;
using ChessUniverse.Mobile.Timed;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Pages;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;

namespace ChessUniverse.Mobile.Views;

// Գլխավոր ներդիր. կենտրոնում խաղացողի զինվորն է տախտակի վրա, իսկ վերևում՝ նրա դիրքը
// («Աշխարհ 1 · A2»), որը նաև խաղացողի մակարդակն է։
//
// Սա ContentView է, ոչ թե էջ. այն ապրում է MainTabsPage-ի մեջ։ ContentView-ն չունի OnAppearing,
// դրա համար MainTabsPage-ը ինքն է կանչում ShowAsync()-ը, երբ ներդիրը երևում է։
public partial class HomeView : ContentView, ITabView
{
    private static readonly PieceType[] PromotionPieces =
        [PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight];

    private readonly ProgressService _progress = ProgressService.Instance;
    private readonly List<(PieceType Piece, Border View)> _promotionChoices = [];
    private bool _busy;

    public HomeView()
    {
        InitializeComponent();
        BuildPromotionChoices();
    }

    public async Task ShowAsync()
    {
        await _progress.LoadAsync();
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        LocalizationService loc = LocalizationService.Instance;
        PawnJourney journey = _progress.Journey;
        bool awaitingPromotion = journey.IsAwaitingPromotion;
        bool hasNextPuzzle = _progress.NextPuzzle() is not null;

        // Դիրքը երկու վանդակով. աշխարհը Տիեզերքում · զինվորը աշխարհում (օր. A2 · B4)։
        PositionLabel.Text = UniverseMap.IsWorld(journey.World)
            ? $"{UniverseMap.SquareOf(journey.World)} · {journey.SquareName}"
            : journey.SquareName;
        StepsLabel.Text = awaitingPromotion
            ? loc["Home_PromotionReady"]
            : journey.StepsToPromotion == 1
                ? loc["Home_OneStepToPromotion"]
                : loc.Format("Home_StepsToPromotion", journey.StepsToPromotion);

        PromotionPanel.IsVisible = awaitingPromotion;
        ContinueButton.IsVisible = !awaitingPromotion && hasNextPuzzle;
        NoPuzzlesLabel.IsVisible = !awaitingPromotion && !hasNextPuzzle;

        // Փոխակերպման կոճակները թեմայի բաց վանդակի գույնով են, որ սպիտակ խաղաքարը երևա։
        // Արգելվածները (օգնությունների պատճառով) թույլ են երևում և չեն սեղմվում։
        BoardTheme theme = SettingsService.Instance.BoardTheme;
        IReadOnlyList<PieceType> allowed = journey.AllowedPromotions;
        bool random = IsRandomPromotion(allowed);

        foreach (var (piece, choice) in _promotionChoices)
        {
            choice.BackgroundColor = theme.Light;
            choice.Stroke = theme.Highlight;
            choice.StrokeThickness = 0;
            choice.Scale = 1;
            choice.Opacity = allowed.Contains(piece) ? 1 : 0.25;
        }

        RandomPromotionLabel.IsVisible = awaitingPromotion && random;
        SpinButton.IsVisible = awaitingPromotion && random;
        SpinButton.IsEnabled = true;

        // «Ժամի դեմ» քարտը. քանի աշխարհ կա։ Ռեկորդները ամեն աշխարհի համար առանձին են,
        // դրանք երևում են աշխարհների էջում (TimedWorldsPage)։
        TimedRulesLabel.Text = loc.Format("Timed_WorldsCount", TimedModes.All.Count);
        TimedBestBox.IsVisible = false;
        TimedIcon.BackgroundColor = theme.Palette.Accent.WithAlpha(0.3f);
        TimedIcon.Content = AppIcons.Clock(theme.Palette.Text, 24);

        await Board.ShowAsync(journey, theme);
    }

    private async void OnTimedClicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new TimedWorldsPage());

    private void BuildPromotionChoices()
    {
        foreach (PieceType piece in PromotionPieces)
        {
            var choice = new Border
            {
                WidthRequest = 60,
                HeightRequest = 60,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                Content = PieceViews.Create(piece, PieceColor.White, 60),
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await PromoteAsync(piece);
            choice.GestureRecognizers.Add(tap);

            PromotionChoices.Add(choice);
            _promotionChoices.Add((piece, choice));
        }
    }

    // 2 և ավելի օգնություն. մնացել են միայն փիղն ու ձին, և ընտրությունը պատահական է։
    private static bool IsRandomPromotion(IReadOnlyList<PieceType> allowed) =>
        allowed.Count == 2 && allowed.Contains(PieceType.Bishop) && allowed.Contains(PieceType.Knight);

    // «Ռուլետկա». ընդգծումը թռչում է փղի և ձիու միջև՝ սկզբում արագ, հետո ավելի ու ավելի դանդաղ
    // (ամեն հաջորդ դադարը երկար է), և կանգնում է պատահականորեն ընտրվածի վրա։
    private async void OnSpinClicked(object? sender, EventArgs e)
    {
        if (_busy)
            return;

        _busy = true;
        SpinButton.IsEnabled = false;
        PieceType result = Random.Shared.Next(2) == 0 ? PieceType.Bishop : PieceType.Knight;

        try
        {
            Border bishop = _promotionChoices.First(c => c.Piece == PieceType.Bishop).View;
            Border knight = _promotionChoices.First(c => c.Piece == PieceType.Knight).View;

            // Թռիչքների քանակը ընտրում ենք այնպես, որ վերջինը ընկնի արդյունքի վրա. զույգ քանակը
            // ավարտվում է փղի վրա (սկսում ենք ձիուց), կենտը՝ ձիու։
            int flips = 14 + (result == PieceType.Bishop ? 0 : 1);

            for (int i = 0; i < flips; i++)
            {
                bool onBishop = i % 2 == 1;
                Highlight(onBishop ? bishop : knight, on: true);
                Highlight(onBishop ? knight : bishop, on: false);
                await Task.Delay(50 + i * i * 2);
            }

            Border chosen = result == PieceType.Bishop ? bishop : knight;
            await chosen.ScaleToAsync(1.3, 180, Easing.CubicOut);
            await chosen.ScaleToAsync(1.15, 160, Easing.CubicIn);
            await Task.Delay(500);
        }
        finally
        {
            _busy = false;
        }

        await PromoteAsync(result);
    }

    private static void Highlight(Border choice, bool on)
    {
        choice.StrokeThickness = on ? 4 : 0;
        choice.Scale = on ? 1.15 : 1;
    }

    private async Task PromoteAsync(PieceType piece)
    {
        // Արգելված խաղաքարի վրա հպումը (և ռուլետկայի ընթացքում հպումը) անտեսվում է։
        IReadOnlyList<PieceType> allowed = _progress.Journey.AllowedPromotions;
        if (_busy || !allowed.Contains(piece))
            return;

        _busy = true;
        try
        {
            await _progress.PromoteAsync(piece);
            await RefreshAsync();
        }
        finally
        {
            _busy = false;
        }
    }

    // ContentView-ն ինքը նավիգացիայի ստեկ չունի, դրա համար էջերը բացում ենք Shell-ի միջոցով։
    private async void OnContinueClicked(object? sender, EventArgs e)
    {
        if (_progress.NextPuzzle() is ChessPuzzle next)
            await Shell.Current.Navigation.PushAsync(new PuzzleBoardPage(next));
    }

    // Հին «տեսակ → բարդություն → ցուցակ» ճանապարհը մնում է հասանելի։
    private async void OnAllPuzzlesClicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new MainPage());
}
