using ChessUniverse.Library;
using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Progress;

namespace ChessUniverse.Mobile.Views;

// Մեկնարկային տեսարանը։ Այս դասը «ռեժիսոր» է. ինքը ոչինչ չի նկարում, միայն հերթով կանչում է
// տեսարանի մասերը (տախտակ → անուն → հեծյալներ → կոճակ)։
//
//   0 վ        տախտակները սկսում են
//   3 վ        անվան վանդակները շրջվում են
//   ~6 վ       հեծյալները գալիս են (անվան մարումը շարունակվում է զուգահեռ)
//   ~8 վ       ողջույն, հետո «Սկսել» կոճակը հեծյալների միջև
//
// Էկրանին հպելը ցանկացած պահի անմիջապես բերում է վերջնական վիճակ։
//
// Նախկինում սա առանձին էջ էր (SplashPage), և «Սկսել»-ը պատուհանի էջը փոխարինում էր AppShell-ով։
// Նոր էջի կառուցումը (Shell, ներդիրներ, native View-եր) այդ պահին էր կատարվում, և էկրանը մի քանի
// վայրկյան դատարկ (սպիտակ) էր մնում։ Հիմա սա շերտ է գլխավոր էջի վրա. գլխավոր էջը կառուցվում է
// ծրագրի մեկնարկին՝ այս շերտի տակ, իսկ «Սկսել»-ը միայն մարեցնում է շերտը (StartRequested)։
public partial class SplashView : ContentView
{
    private const int TitleDelayMs = 3000;
    private const int RidersAfterFlipsMs = 300;   // վերջին տառը շրջվելուց որքան հետո գան հեծյալները

    private readonly CancellationTokenSource _introCts = new();
    private Task _loadTask = Task.CompletedTask;
    private bool _started;
    private bool _buttonShown;

    // «Սկսել»-ը սեղմվեց. գլխավոր էջը մարեցնում է այս շերտը։
    public event EventHandler? StartRequested;

    public SplashView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    // async void թույլատրելի է միայն իրադարձությունների մշակիչներում (event handler)։
    private async void OnLoaded(object? sender, EventArgs e)
    {
        // Loaded-ը կարող է կանչվել մի քանի անգամ. անիմացիան սկսում ենք միայն մեկ անգամ։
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

    // Շերտը հեռանում է. անիմացիաները կանգնեցնում ենք, որ անտեսանելի շերտը պրոցեսորը չզբաղեցնի։
    public void Stop()
    {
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
                StartButton.ScaleToAsync(1, 450, Easing.SpringOut),
                StartButton.FadeToAsync(1, 200));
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
        StartButton.IsEnabled = false;   // կրկնակի սեղմում չլինի
        Stop();
        StartRequested?.Invoke(this, EventArgs.Empty);
    }
}
