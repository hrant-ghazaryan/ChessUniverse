namespace ChessUniverse.Mobile.Views;

// Ներքևի գոտու ներդիրը։ MainTabsPage-ը կանչում է ShowAsync(), երբ ներդիրը դառնում է տեսանելի
// (կամ երբ էջը նորից երևում է, օր. խնդրից վերադառնալիս), որ ներդիրը թարմացնի իր տվյալները։
public interface ITabView
{
    Task ShowAsync();
}
