using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Localization;

namespace ChessUniverse.Mobile.ViewModels;

public sealed class PuzzleCategoriesViewModel
{
    // Վերնագրերը վերցվում են ստեղծման պահին ընթացիկ լեզվով։ Լեզուն փոխելուց հետո
    // MainPage-ը ստեղծում է նոր ViewModel (տես MainPage.OnAppearing)։
    public IReadOnlyList<PuzzleCategoryCard> Categories { get; } =
    [
        new(PuzzleCategory.MateInOne, PuzzleTexts.Category(PuzzleCategory.MateInOne)),
        new(PuzzleCategory.MateInTwo, PuzzleTexts.Category(PuzzleCategory.MateInTwo)),
    ];
}
public sealed class PuzzleCategoryCard
{
    public PuzzleCategory Category { get; }

    public string Title { get; }

    public PuzzleCategoryCard(
        PuzzleCategory category,
        string title)
    {
        Category = category;
        Title = title;
    }
}
