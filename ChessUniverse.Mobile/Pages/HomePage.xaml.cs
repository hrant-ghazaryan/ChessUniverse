using ChessUniverse.Library;
using ChessUniverse.Library.Enums;
using ChessUniverse.Library.Progress;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;

namespace ChessUniverse.Mobile.Pages;

// Գլխավոր էջ. կենտրոնում խաղացողի զինվորն է տախտակի վրա, իսկ վերևում՝ նրա դիրքը
// («Աշխարհ 1 · A2»), որը նաև խաղացողի մակարդակն է։
//
// Էջը ինքը ոչինչ չի հաշվում. ամեն ինչ գալիս է ProgressService.Journey-ից։
// Ամեն անգամ էջը երևալիս (օր. խնդիր լուծելուց հետո վերադառնալիս) Refresh-ը թարմացնում է
// տեքստերը, իսկ տախտակը անիմացիայով տեղափոխում է զինվորին նոր վանդակ։
public partial class HomePage : ContentPage
{
    private static readonly PieceType[] PromotionPieces =
        [PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight];

    private readonly ProgressService _progress = ProgressService.Instance;
    private bool _busy;

    public HomePage()
    {
        InitializeComponent();
        BuildPromotionChoices();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _progress.LoadAsync();
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        LocalizationService loc = LocalizationService.Instance;
        PawnJourney journey = _progress.Journey;
        bool awaitingPromotion = journey.IsAwaitingPromotion;
        bool hasNextPuzzle = _progress.NextPuzzle() is not null;

        PositionLabel.Text = loc.Format("Home_PositionFormat", journey.World, journey.SquareName);
        StepsLabel.Text = awaitingPromotion
            ? loc["Home_PromotionReady"]
            : journey.StepsToPromotion == 1
                ? loc["Home_OneStepToPromotion"]
                : loc.Format("Home_StepsToPromotion", journey.StepsToPromotion);

        PromotionPanel.IsVisible = awaitingPromotion;
        ContinueButton.IsVisible = !awaitingPromotion && hasNextPuzzle;
        NoPuzzlesLabel.IsVisible = !awaitingPromotion && !hasNextPuzzle;

        // Փոխակերպման կոճակները թեմայի բաց վանդակի գույնով են, որ սպիտակ խաղաքարը երևա։
        BoardTheme theme = SettingsService.Instance.BoardTheme;
        foreach (View choice in PromotionChoices.Children.OfType<View>())
            choice.BackgroundColor = theme.Light;

        await Board.ShowAsync(journey, theme);
    }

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
        }
    }

    private async Task PromoteAsync(PieceType piece)
    {
        if (_busy)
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

    private async void OnContinueClicked(object? sender, EventArgs e)
    {
        if (_progress.NextPuzzle() is ChessPuzzle next)
            await Navigation.PushAsync(new PuzzleBoardPage(next));
    }

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new SettingsPage());

    // Հին «տեսակ → բարդություն → ցուցակ» ճանապարհը մնում է հասանելի։
    private async void OnAllPuzzlesClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new MainPage());
}
