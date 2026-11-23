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
        BoardTheme theme = SettingsService.Instance.BoardTheme;
        foreach (View choice in PromotionChoices.Children.OfType<View>())
            choice.BackgroundColor = theme.Light;

        // «Ժամի դեմ» քարտը. կանոնները և ռեկորդը։
        TimedRulesLabel.Text = loc.Format("Timed_Rules",
            (int)TimedRun.DefaultDuration.TotalSeconds, TimedRun.DefaultMaxMistakes);
        TimedBestLabel.Text = TimedRecordStore.Best.ToString();
        TimedIcon.BackgroundColor = theme.Palette.Accent.WithAlpha(0.3f);
        TimedIcon.Content = AppIcons.Clock(theme.Palette.Text, 24);

        await Board.ShowAsync(journey, theme);
    }

    private async void OnTimedClicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PushAsync(new TimedRunPage());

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
