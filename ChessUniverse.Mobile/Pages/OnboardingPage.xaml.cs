using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Settings;
using ChessUniverse.Mobile.Universe;
using Microsoft.Maui.Controls.Shapes;

namespace ChessUniverse.Mobile.Pages;

// Ուղեցույց նոր խաղացողի համար. 4 էջ՝ Տիեզերք, զինվոր, օգնականներ, ժամի դեմ։
//
// Առաջին մեկնարկից հետո բացվում է ինքնաբերաբար («Սկսել»-ից, մեկնարկային շերտի վրա), իսկ ավարտելիս հիշում ենք
// (Preferences "onboarding_done"), որ այն այլևս չբացվի։ Կարգավորումներից («Ինչպես խաղալ»)
// այն բացվում է որպես սովորական էջ, և ավարտելիս պարզապես վերադառնում ենք։
public partial class OnboardingPage : ContentPage
{
    public const string DoneKey = "onboarding_done";

    private const uint SlideMs = 220;

    private readonly bool _fromSettings;
    private readonly BoardTheme _theme = SettingsService.Instance.BoardTheme;
    private readonly List<Border> _dots = [];
    private int _index;
    private bool _animating;

    private sealed record GuideSlide(int ChapterColor, Func<Color, View> Icon, string TitleKey, string TextKey);

    private static readonly GuideSlide[] Slides =
    [
        new(1, color => AppIcons.Map(color, 52), "Guide_1_Title", "Guide_1_Text"),
        new(3, _ => PieceViews.Create(PieceType.Pawn, PieceColor.White, 84), "Guide_2_Title", "Guide_2_Text"),
        new(5, color => AppIcons.Telescope(color, 52), "Guide_3_Title", "Guide_3_Text"),
        new(6, color => AppIcons.Stopwatch(color, 52), "Guide_4_Title", "Guide_4_Text"),
    ];

    public static bool IsDone => Preferences.Default.Get(DoneKey, string.Empty).Length > 0;

    public OnboardingPage(bool fromSettings = false)
    {
        InitializeComponent();
        _fromSettings = fromSettings;

        for (int i = 0; i < Slides.Length; i++)
        {
            var dot = new Border { HeightRequest = 8, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 4 } };
            _dots.Add(dot);
            Dots.Add(dot);
        }

        ShowSlide(0);
    }

    private void ShowSlide(int index)
    {
        _index = index;
        GuideSlide slide = Slides[index];
        LocalizationService loc = LocalizationService.Instance;

        IconTile.BackgroundColor = ChapterColors.Background(slide.ChapterColor);
        IconHost.Content = slide.Icon(ChapterColors.Ink(slide.ChapterColor));
        SlideTitle.Text = loc[slide.TitleKey];
        SlideText.Text = loc[slide.TextKey];

        for (int i = 0; i < _dots.Count; i++)
        {
            _dots[i].WidthRequest = i == index ? 22 : 8;
            _dots[i].BackgroundColor = i == index ? _theme.Palette.Accent : _theme.Palette.TextMuted.WithAlpha(0.4f);
        }

        bool last = index == Slides.Length - 1;
        NextButton.Text = loc[last ? "Guide_Start" : "Guide_Next"];
        SkipButton.Opacity = last ? 0 : 1;
        SkipButton.InputTransparent = last;
    }

    // Էջը սահում է դուրս (դեպի ձախ կամ աջ) և նորը գալիս է հակառակ կողմից։
    private async Task GoToAsync(int index)
    {
        if (_animating || index < 0 || index >= Slides.Length || index == _index)
            return;

        _animating = true;
        double direction = index > _index ? -1 : 1;

        await Task.WhenAll(Slide.TranslateToAsync(40 * direction, 0, SlideMs, Easing.CubicIn), Slide.FadeToAsync(0, SlideMs));
        ShowSlide(index);
        Slide.TranslationX = -40 * direction;
        await Task.WhenAll(Slide.TranslateToAsync(0, 0, SlideMs, Easing.CubicOut), Slide.FadeToAsync(1, SlideMs));

        _animating = false;
    }

    private async void OnNextClicked(object? sender, EventArgs e)
    {
        if (_index == Slides.Length - 1)
            await FinishAsync();
        else
            await GoToAsync(_index + 1);
    }

    private async void OnSkipClicked(object? sender, EventArgs e) => await FinishAsync();

    private async void OnSwipedLeft(object? sender, SwipedEventArgs e) => await GoToAsync(_index + 1);

    private async void OnSwipedRight(object? sender, SwipedEventArgs e) => await GoToAsync(_index - 1);

    private async Task FinishAsync()
    {
        Preferences.Default.Set(DoneKey, "1");

        // Կարգավորումներից բացված ուղեցույցը սովորական էջ է, իսկ առաջին մեկնարկինը՝ մոդալ էջ գլխավոր էջի
        // վրա (տես MainTabsPage.OnSplashStartRequested). փակելիս երևում է արդեն պատրաստ գլխավոր էջը։
        if (_fromSettings)
            await Navigation.PopAsync();
        else
            await Navigation.PopModalAsync();
    }
}
