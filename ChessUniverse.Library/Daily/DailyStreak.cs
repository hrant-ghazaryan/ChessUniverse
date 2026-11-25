namespace ChessUniverse.Library.Daily;

// Շարքը. քանի օր անընդմեջ է խաղացողը մտել օրվա խնդրին։
//
// Կանոնները.
//   - խաղացած օրը շարքին ավելացնում է 1;
//   - այսօրը, քանի դեռ չի խաղացվել, շարքը չի կոտրում (օրը դեռ չի ավարտվել);
//   - բաց թողած օրը կոտրում է շարքը, ԲԱՑԻ եթե.
//       1) այդ շաբաթում (երկուշաբթի–կիրակի) շաբաթվա սառեցումը դեռ չի օգտագործվել, կամ
//       2) կա պահեստային սառեցում (ստացվում է ամսվա պղնձե կնիքով, առավելագույնը MaxReserves);
//     նախ ծախսվում է շաբաթվանը, հետո միայն պահեստայինը;
//   - սառեցումը ծախսվում է միայն այն դեպքում, երբ կա պահելու շարք (0-ական շարքը սառեցնել պետք չէ);
//   - պահեստայինը, որ ստացվել է d օրը, կարող է փրկել միայն d-ից ՀԵՏՈ եկած օրերը. այլապես
//     նոր կնիքը «կվերականգներ» արդեն կոտրված հին շարքը։
public sealed record DailyStreak(
    int Current,
    int Longest,
    IReadOnlySet<DateOnly> FrozenDays,     // բոլոր փրկված օրերը (շաբաթվա և պահեստային)
    bool FreezeAvailable,                  // այս շաբաթվա սառեցումը դեռ մնացել է
    int Reserves = 0,                      // հիմա ունեցած պահեստային սառեցումները
    IReadOnlySet<DateOnly>? ReserveDays = null)   // FrozenDays-ից այն օրերը, որ փրկեց պահեստայինը
{
    public const int MaxReserves = 2;

    public static DailyStreak Compute(IEnumerable<DateOnly> playedDays, DateOnly today) =>
        Compute(playedDays, today, []);

    public static DailyStreak Compute(IEnumerable<DateOnly> playedDays, DateOnly today, IEnumerable<DateOnly> reserveEarnedDays)
    {
        var played = new HashSet<DateOnly>(playedDays.Where(day => day <= today));

        // Ստացման օրը → քանի պահեստային (նույն օրը երկու ամիս չեն կարող հասնել պղնձի, բայց ապահովության համար)։
        Dictionary<DateOnly, int> earned = reserveEarnedDays
            .Where(day => day <= today)
            .GroupBy(day => day)
            .ToDictionary(group => group.Key, group => group.Count());

        var frozen = new HashSet<DateOnly>();
        var reserveUsed = new HashSet<DateOnly>();
        var usedWeeks = new HashSet<DateOnly>();

        int current = 0, longest = 0, reserves = 0;

        if (played.Count > 0)
        {
            DateOnly first = played.Min();

            // Առաջին խաղացած օրից առաջ ստացածները (իրականում չի լինում, որովհետև պահեստայինը
            // ստացվում է լուծված օրը, բայց հաշվարկը չպետք է կախված լինի դրանից)։
            reserves = Math.Min(MaxReserves, earned.Where(pair => pair.Key < first.AddDays(-1)).Sum(pair => pair.Value));

            for (DateOnly day = first; day <= today; day = day.AddDays(1))
            {
                // Նախորդ օրը ստացածը հասանելի է այսօրվանից։
                if (earned.TryGetValue(day.AddDays(-1), out int count))
                    reserves = Math.Min(MaxReserves, reserves + count);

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
                else if (current > 0 && reserves > 0)
                {
                    reserves--;
                    frozen.Add(day);
                    reserveUsed.Add(day);
                }
                else
                {
                    current = 0;
                }
            }

            // Այսօր ստացածը դեռ չի ավելացվել ցիկլում (այն հասանելի է վաղվանից), բայց խաղացողն արդեն ունի այն։
            if (earned.TryGetValue(today, out int todayCount))
                reserves = Math.Min(MaxReserves, reserves + todayCount);
        }

        return new DailyStreak(current, longest, frozen, !usedWeeks.Contains(WeekStart(today)), reserves, reserveUsed);
    }

    // Շաբաթը սկսվում է երկուշաբթի։ DayOfWeek-ում կիրակին 0 է, դրա համար (+6) % 7։
    public static DateOnly WeekStart(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
}
