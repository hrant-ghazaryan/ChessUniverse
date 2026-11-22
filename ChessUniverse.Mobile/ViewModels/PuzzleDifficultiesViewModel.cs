using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Localization;

namespace ChessUniverse.Mobile.ViewModels;

public sealed class PuzzleDifficultiesViewModel
{
    public string CategoryTitle { get; }

    public IReadOnlyList<PuzzleDifficultyCard> Difficulties { get; } =
    [
        Card(PuzzleDifficulty.Easy, "#3D8B40"),
        Card(PuzzleDifficulty.Medium, "#D9822B"),
        Card(PuzzleDifficulty.Hard, "#B93A3A"),
    ];

    public PuzzleDifficultiesViewModel(PuzzleCategory category)
    {
        CategoryTitle = PuzzleTexts.Category(category);
    }

    private static PuzzleDifficultyCard Card(PuzzleDifficulty difficulty, string color) =>
        new(difficulty, PuzzleTexts.Difficulty(difficulty), PuzzleTexts.DifficultyNote(difficulty), color);
}

public sealed class PuzzleDifficultyCard
{
    public PuzzleDifficulty Difficulty { get; }
    public string Title { get; }
    public string Description { get; }
    public string Color { get; }

    public PuzzleDifficultyCard(
        PuzzleDifficulty difficulty,
        string title,
        string description,
        string color)
    {
        Difficulty = difficulty;
        Title = title;
        Description = description;
        Color = color;
    }
}
