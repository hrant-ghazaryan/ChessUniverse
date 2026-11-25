namespace ChessUniverse.Library.Daily;

// Ամսվա կնիքի մակարդակը։ Հերթականությունը կարևոր է (համեմատում ենք >=-ով), դրա համար չփոխել։
public enum SealTier
{
    None,
    Bronze,   // 10 լուծված օր  → +1 պահեստային սառեցում
    Silver,   // 20 լուծված օր  → բացվում է ամսվա տախտակի ոճը
    Gold,     // ամսվա բոլոր օրերը → ոճը ստանում է ոսկե շրջանակ
}

// Մեկ ամսվա կնիքը։ «Լուծված» է այն օրը, որի արդյունքը Solved կամ Flawless է
// (միայն խաղացած, բայց չլուծած օրը շարքը պահում է, բայց կնիքի համար չի հաշվվում)։
public sealed record MonthSeal(int Year, int Month, int SolvedDays)
{
    public const int BronzeDays = 10;
    public const int SilverDays = 20;

    public int DaysInMonth => DateTime.DaysInMonth(Year, Month);

    public SealTier Tier => TierFor(SolvedDays, DaysInMonth);

    // Հաջորդ մակարդակին հասնելու համար անհրաժեշտ օրերի թիվը (կամ null, եթե արդեն ոսկի է)։
    public int? NextGoal => Tier switch
    {
        SealTier.None => BronzeDays,
        SealTier.Bronze => SilverDays,
        SealTier.Silver => DaysInMonth,
        _ => null,
    };

    public static SealTier TierFor(int solvedDays, int daysInMonth) =>
        solvedDays >= daysInMonth ? SealTier.Gold
        : solvedDays >= SilverDays ? SealTier.Silver
        : solvedDays >= BronzeDays ? SealTier.Bronze
        : SealTier.None;
}
