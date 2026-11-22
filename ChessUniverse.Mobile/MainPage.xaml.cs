using ChessUniverse.Mobile.Pages;
using ChessUniverse.Mobile.ViewModels;

namespace ChessUniverse.Mobile;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
    }

    // Ամեն անգամ էջը երևալիս ստեղծում ենք նոր ViewModel. եթե խաղացողը կարգավորումներում
    // փոխել է լեզուն, տեսակների անունները կերևան նոր լեզվով։
    protected override void OnAppearing()
    {
        base.OnAppearing();
        BindingContext = new PuzzleCategoriesViewModel();
    }

    private async void OnSettingsClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new SettingsPage());
    }

    private async void OnCategorySelectionChanged(
    object? sender,
    SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not PuzzleCategoryCard categoryCard)
            return;

        if (sender is CollectionView collectionView)
            collectionView.SelectedItem = null;

        await Navigation.PushAsync(
            new PuzzleDifficultyPage(categoryCard.Category));
    }
}
