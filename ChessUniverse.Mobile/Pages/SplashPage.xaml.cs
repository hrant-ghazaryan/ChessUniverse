using ChessUniverse.Library;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Progress;

namespace ChessUniverse.Mobile.Pages;

// Ծրագրի առաջին էջը։ Այս դասը «ռեժիսոր» է. ինքը ոչինչ չի նկարում, միայն հերթով կանչում է
// տեսարանի մասերը (տախտակ → անուն → հեծյալներ → կոճակ)։
//
//   0 վ        տախտակները սկսում են
//   3 վ        անվան վանդակները շրջվում են
//   ~6 վ       հեծյալները գալիս են (անվան մարումը շարունակվում է զուգահեռ)
//   ~8 վ       ողջույն, հետո «Սկսել» կոճակը հեծյալների միջև
//
// Էկրանին հպելը ցանկացած պահի անմիջապես բերում է վերջնական վիճակ։
public partial class SplashPage : ContentPage
{
    private const int TitleDelayMs = 3000;
    private const int RidersAfterFlipsMs = 300;   // վերջին տառը շրջվելուց որքան հետո գան հեծյալները

    private readonly CancellationTokenSource _introCts = new();
    private Task _loadTask = Task.CompletedTask;
    private bool _started;
    private bool _buttonShown;

    public SplashPage()
    {
        InitializeComponent();
    }

    // async void թույլատրելի է միայն իրադարձությունների մշակիչներում (event handler), ինչպիսին է OnAppearing-ը։
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // OnAppearing-ը կարող է կանչվել մի քանի անգամ. անիմացիան սկսում ենք միայն մեկ անգամ։
        if (_started)
            return;

        _started = true;

        Montage.Start();
        _loadTask = LoadAppDataAsync();   // բեռնումը զուգահեռ է աշխատում անիմացիայի հետ

        try
        {
            await PlayIntroAsync(_introCts.Token);
        }
        catch (OperationCanceledException)
        {
            return;   // խաղացողը հպեց էկրանին. OnScreenTapped-ն արդեն ամեն ինչ դրեց վերջնական վիճակի
        }

        await _loadTask;
        await ShowStartButtonAsync(animate: true);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _introCts.Cancel();
        Montage.Stop();
        Riders.StopIdle();
    }

    private async Task PlayIntroAsync(CancellationToken token)
    {
        await Task.Delay(TitleDelayMs, token);

        // Անունը սկսում ենք, բայց չենք սպասում ավարտին (await չկա այստեղ).
        // հեծյալները գալիս են շրջման փուլից հետո, իսկ վանդակների մարումը շարունակվում է նրանց հետ միասին։
        Task title = AppTitle.PlayAsync(token);

        await Task.Delay(TileTitleView.FlipPhaseDuration + TimeSpan.FromMilliseconds(RidersAfterFlipsMs), token);
        await Riders.PlayAsync(token);

        await title;
    }

    private async void OnScreenTapped(object? sender, TappedEventArgs e)
    {
        if (_buttonShown)
            return;

        _introCts.Cancel();

        AppTitle.ShowFinal();
        Riders.ShowFinal();

        await _loadTask;
        await ShowStartButtonAsync(animate: false);
    }

    private async Task ShowStartButtonAsync(bool animate)
    {
        // Երկու ճանապարհից (սովորական ավարտ և հպում) այստեղ կարող ենք հասնել մեկ անգամ։
        if (_buttonShown)
            return;

        _buttonShown = true;
        StartButton.IsEnabled = true;

        if (animate)
        {
            // SpringOut-ը տալիս է թեթև «ցատկ». կոճակը մի պահ մեծանում է 1-ից ավելի, հետո կանգնում։
            await Task.WhenAll(
                StartButton.ScaleTo(1, 450, Easing.SpringOut),
                StartButton.FadeTo(1, 200));
        }
        else
        {
            StartButton.Scale = 1;
            StartButton.Opacity = 1;
        }

        Riders.StartIdle();
    }

    // Բեռնում ենք խաղացողի առաջընթացը (progress.json) անիմացիայի հետ զուգահեռ.
    // երբ «Սկսել»-ը սեղմվի, գլխավոր էջը արդեն կունենա պատրաստ տվյալներ։
    private static async Task LoadAppDataAsync()
    {
        _ = PuzzleCatalog.Worlds;
        await ProgressService.Instance.LoadAsync();

        // Հիշեցումը պլանավորվում է ամեն մեկնարկին (օրը կարող էր փոխվել, ծրագիրը փակ լինելիս)։
        _ = Daily.ReminderService.Instance.StartAsync();
    }

    private void OnStartClicked(object? sender, EventArgs e)
    {
        Montage.Stop();
        Riders.StopIdle();

        // Փոխարինում ենք պատուհանի ամբողջ էջը՝ դեպի հիմնական նավիգացիա (AppShell)։
        // Այդպես «հետ» կոճակով այլևս չենք վերադառնա մեկնարկային էջ։
        // Առաջին անգամ նախ ցույց ենք տալիս ուղեցույցը (այն ավարտելիս ինքը կբացի AppShell-ը)։
        Window.Page = OnboardingPage.IsDone ? new AppShell() : new OnboardingPage();
    }
}
