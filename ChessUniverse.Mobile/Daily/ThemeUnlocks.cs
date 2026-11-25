using ChessUniverse.Library.Daily;
using ChessUniverse.Mobile.Progress;
using ChessUniverse.Mobile.Settings;

namespace ChessUniverse.Mobile.Daily;

// Ո՞ր ոճերն են բաց։ Հիմնական երեքը միշտ բաց են, իսկ ամսվա ոճը բացվում է, երբ այդ ամիսը
// (որևէ տարում) հասնում է արծաթե կնիքի։ Ոչինչ չի պահվում. ամեն անգամ հաշվվում է օրվա պատմությունից,
// դրա համար պահուստից վերականգնելիս բացված ոճերն էլ ինքնաբերաբար վերադառնում են։
public static class ThemeUnlocks
{
    public static SealTier TierOf(BoardTheme theme) =>
        theme.Month is int month ? ProgressService.Instance.Daily.BestTierForMonth(month) : SealTier.Gold;

    public static bool IsUnlocked(BoardTheme theme) => theme.Month is null || TierOf(theme) >= SealTier.Silver;

    public static bool IsGold(BoardTheme theme) => theme.Month is not null && TierOf(theme) == SealTier.Gold;

    public static BoardTheme ForMonth(int month) => BoardThemes.Monthly[month - 1];
}
