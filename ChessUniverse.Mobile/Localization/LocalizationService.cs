using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace ChessUniverse.Mobile.Localization;

// Ծրագրի լեզու. code-ը ISO կոդն է (օր. "hy"), NativeName-ը՝ անունը իր իսկ լեզվով։
public sealed record AppLanguage(string Code, string NativeName);

// Ծրագրի բոլոր տեքստերի աղբյուրը։ Մեկ օրինակ է (singleton) ամբողջ ծրագրի համար։
//
// Ինչպես է աշխատում.
//   - Տեքստերը .resx ֆայլերում են (Resources/Strings)։ ResourceManager-ը ըստ Culture-ի
//     ընտրում է ճիշտ ֆայլը, իսկ բացակայող բանալու դեպքում վերցնում է անգլերենից։
//   - this[key] ինդեքսատորը վերադարձնում է թարգմանությունը։ XAML-ը կապվում է դրան
//     {loc:Translate Key}-ի միջոցով (տես TranslateExtension)։
//   - SetLanguage-ը հայտարարում է PropertyChanged, և բոլոր կապված տեքստերը ինքնաբերաբար թարմանում են։
public sealed class LocalizationService : INotifyPropertyChanged
{
    public const string DefaultLanguageCode = "en";

    public static LocalizationService Instance { get; } = new();

    // Նոր լեզու ավելացնելու համար. նոր AppResources.<code>.resx ֆայլ + մեկ տող այստեղ։
    public static IReadOnlyList<AppLanguage> Languages { get; } =
    [
        new("en", "English"),
        new("hy", "Հայերեն"),
    ];

    private static readonly ResourceManager Resources = new(
        "ChessUniverse.Mobile.Resources.Strings.AppResources",
        typeof(LocalizationService).Assembly);

    public CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo(DefaultLanguageCode);

    public string LanguageCode => Culture.TwoLetterISOLanguageName;

    public event PropertyChangedEventHandler? PropertyChanged;

    private LocalizationService() { }

    public string this[string key] =>
        Resources.GetString(key, Culture) ?? key;   // եթե բանալին չկա, ցույց ենք տալիս բանալին. սխալը միանգամից երևում է

    // Տեքստ տեղապահներով, օր. "{0} · #{1}"։
    public string Format(string key, params object[] args) =>
        string.Format(Culture, this[key], args);

    public void SetLanguage(string code)
    {
        if (!IsSupported(code))
            code = DefaultLanguageCode;

        Culture = CultureInfo.GetCultureInfo(code);

        // Թվերի, ամսաթվերի ձևաչափը նույնպես համապատասխանի լեզվին։
        CultureInfo.CurrentUICulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;

        // Դատարկ անունը նշանակում է «բոլոր հատկությունները փոխվեցին», այդ թվում ինդեքսատորը։
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }

    public static bool IsSupported(string? code) =>
        Languages.Any(language => language.Code == code);

    // Առաջին գործարկման համար. եթե հեռախոսի լեզուն ունենք՝ այն, այլապես անգլերեն։
    public static string DetectDeviceLanguage()
    {
        string device = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return IsSupported(device) ? device : DefaultLanguageCode;
    }
}
