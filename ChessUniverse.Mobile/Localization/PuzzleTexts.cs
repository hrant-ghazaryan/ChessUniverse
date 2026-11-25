using ChessUniverse.Library;
using ChessUniverse.Library.Enums;

namespace ChessUniverse.Mobile.Localization;

// Library-ն տեքստեր չունի, միայն enum-ներ։ Այստեղ դրանք վերածվում են թարգմանված տեքստի։
public static class PuzzleTexts
{
    private static LocalizationService Loc => LocalizationService.Instance;

    public static string Category(PuzzleCategory category) => Loc[category switch
    {
        PuzzleCategory.MateInOne => "Category_MateInOne",
        PuzzleCategory.MateInTwo => "Category_MateInTwo",
        PuzzleCategory.MateInThree => "Category_MateInThree",
        PuzzleCategory.BestMove => "Category_BestMove",
        _ => "Category_Puzzles",
    }];

    public static string Difficulty(PuzzleDifficulty difficulty) => Loc[difficulty switch
    {
        PuzzleDifficulty.Medium => "Difficulty_Medium",
        PuzzleDifficulty.Hard => "Difficulty_Hard",
        _ => "Difficulty_Easy",
    }];

    public static string DifficultyNote(PuzzleDifficulty difficulty) => Loc[difficulty switch
    {
        PuzzleDifficulty.Medium => "Difficulty_MediumNote",
        PuzzleDifficulty.Hard => "Difficulty_HardNote",
        _ => "Difficulty_EasyNote",
    }];

    // Խնդրի նպատակը, օր. «Մատ տուր 2 քայլում»։
    public static string Goal(PuzzleCategory category) => category switch
    {
        PuzzleCategory.MateInOne => Loc.Format("Puzzle_GoalMateIn", 1),
        PuzzleCategory.MateInTwo => Loc.Format("Puzzle_GoalMateIn", 2),
        PuzzleCategory.MateInThree => Loc.Format("Puzzle_GoalMateIn", 3),
        PuzzleCategory.BestMove => Loc["Puzzle_GoalBestMove"],
        _ => Loc["Category_Puzzles"],
    };

    // Օր. «Մատ 1 քայլում · №3»։ Կազմվում է տեսակից և համարից, որ թարգմանվի ավտոմատ։
    public static string PuzzleTitle(ChessPuzzle puzzle) =>
        Loc.Format("Puzzle_TitleFormat", Category(puzzle.Category), puzzle.LevelNumber);

    public static string MoveStatus(PuzzleMoveStatus status) => Loc[status switch
    {
        PuzzleMoveStatus.CorrectMove => "Puzzle_Correct",
        PuzzleMoveStatus.Completed => "Puzzle_Solved",
        PuzzleMoveStatus.IncorrectMove => "Puzzle_Incorrect",
        PuzzleMoveStatus.InvalidMove => "Puzzle_Invalid",
        _ => "Puzzle_Error",
    }];
}
