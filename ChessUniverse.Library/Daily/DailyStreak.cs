namespace ChessUniverse.Library.Daily;

// Շարքը. քանի օր անընդմեջ է խաղացողը մտել օրվա խնդրին։
//
// Կանոնները.
//   - խաղացված օրը շարքին ավելացնում է 1;
//   - այսօրը, քանի դեռ չի խաղացվել, շարքը չի կոտրում (օրը դեռ չի ավարտվել);
//   - բաց թողած օրը կոտրում է շարքը, ԲԱՑԻ եթե այդ շաբաթում (երկուշաբթի–կիրակի) սառեցումը
//     դեռ չի օգտագործվել. այդ դեպքում սառեցումն ինքնաշխատ «փրկում» է օրը (շարքը չի աճում, բայց չի կոտրվում);
//   - սառեցումը ծախսվում է միայն այն դեպքում, երբ կա պահելու շարք (0-ական շարքը սառեցնել պետք չէ)։
public sealed record DailyStreak(
    int Current,
    int Longest,
    IReadOnlySet<DateOnly> FrozenDays,
    bool FreezeAvailable)   // այս շաբաթվա սառեցումը դեռ մնացել է
{
    public static DailyStreak Compute(IEnumerable<DateOnly> playedDays, DateOnly today)
    {
        var played = new HashSet<DateOnly>(playedDays.Where(day => day <= today));
        var frozen = new HashSet<DateOnly>();
        var usedWeeks = new HashSet<DateOnly>();

        int current = 0, longest = 0;

        if (played.Count > 0)
        {
            for (DateOnly day = played.Min(); day <= today; day = day.AddDays(1))
            {
                if (played.Contains(day))
                {
                    current++;
                    longest = Math.Max(longest, current);
                }
                else if (day == today)
                {
                    // այսօրը դեռ կարելի է խաղալ
                }
                else if (current > 0 && usedWeeks.Add(WeekStart(day)))
                {
                    frozen.Add(day);
                }
                else
                {
                    current = 0;
                }
            }
        }

        return new DailyStreak(current, longest, frozen, !usedWeeks.Contains(WeekStart(today)));
    }

    // Շաբաթը սկսվում է երկուշաբթի։ DayOfWeek-ում կիրակին 0 է, դրա համար (+6) % 7։
    public static DateOnly WeekStart(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
}
