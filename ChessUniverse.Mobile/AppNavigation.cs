namespace ChessUniverse.Mobile;

// Էջերի բացման միակ «մուտքի դուռը»։ Բոլոր էջերը բացվում են այստեղից, որ ամեն բացում ունենա նույն վարքը.
// կրկնակի (արագ) հպումը երկու էջ չի բացում. քանի դեռ մի էջ բացվում է, նոր բացումները անտեսվում են։
// Func<Page>-ը delegate է. էջը ստեղծվում է հենց այստեղ՝ պաշտպանության ներսում, ոչ թե կանչողի մոտ,
// դրա համար երկրորդ հպումը նույնիսկ էջի կոնստրուկտորը չի կանչում։
public static class AppNavigation
{
    private static bool _pushing;

    // Վերադարձնում է false, եթե էջը չբացվեց (օր. մեկ այլ էջ արդեն բացվում էր)։ Կանչողը, որ բացելուց հետո
    // հանում է ընթացիկ էջը (RemovePage), պետք է դա անի միայն true-ի դեպքում։
    public static async Task<bool> PushAsync(Func<Page> create)
    {
        if (_pushing || Shell.Current is not { } shell)
            return false;

        _pushing = true;
        try
        {
            await shell.Navigation.PushAsync(create());
            return true;
        }
        finally
        {
            _pushing = false;
        }
    }
}
