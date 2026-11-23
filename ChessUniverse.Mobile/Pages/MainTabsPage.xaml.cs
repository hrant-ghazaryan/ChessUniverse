using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Views;

namespace ChessUniverse.Mobile.Pages;

// Ծրագրի հիմնական էջը «Սկսել»-ից հետո. երեք ներդիր և ներքևի գոտի։
//
// Ներդիրները ContentView-ներ են (WorldsView, HomeView, SettingsView), որոնք իրականացնում են
// ITabView ինտերֆեյսը։ Այս էջը միայն որոշում է, թե որն է տեսանելի, և կանչում ShowAsync()-ը,
// որ ներդիրը թարմացնի տվյալները։ Ինտերֆեյսի շնորհիվ էջը չգիտի, թե ինչ կա ներդիրների ներսում։
public partial class MainTabsPage : ContentPage
{
    private readonly View[] _tabs;

    public MainTabsPage()
    {
        InitializeComponent();

        // Հերթականությունը համապատասխանում է BottomTabBar-ի ինդեքսներին (0, 1, 2)։
        _tabs = [WorldsTab, HomeTab, SettingsTab];
    }

    // Էջը երևում է առաջին անգամ կամ նորից (օր. խնդրից վերադառնալիս). թարմացնում ենք ընթացիկ ներդիրը,
    // որ գլխավոր էջի զինվորը քայլի նոր վանդակ։
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ShowTabAsync(TabBar.Selected);
    }

    private async void OnTabSelected(object? sender, int tab) => await ShowTabAsync(tab);

    // Տիեզերքի քարտեզում «Մտնել» → գլխավոր ներդիր, որտեղ ընթացիկ աշխարհի տախտակն է։
    private async void OnEnterWorld(object? sender, EventArgs e)
    {
        TabBar.Select(BottomTabBar.HomeTab);
        await ShowTabAsync(BottomTabBar.HomeTab);
    }

    private async Task ShowTabAsync(int tab)
    {
        for (int i = 0; i < _tabs.Length; i++)
            _tabs[i].IsVisible = i == tab;

        if (_tabs[tab] is ITabView view)
            await view.ShowAsync();
    }

    // Android-ի «հետ» կոճակը ոչ գլխավոր ներդիրում նախ վերադարձնում է գլխավոր ներդիր,
    // և միայն գլխավորից է փակում ծրագիրը։
    protected override bool OnBackButtonPressed()
    {
        if (TabBar.Selected == BottomTabBar.HomeTab)
            return base.OnBackButtonPressed();

        TabBar.Select(BottomTabBar.HomeTab);
        _ = ShowTabAsync(BottomTabBar.HomeTab);
        return true;
    }
}
