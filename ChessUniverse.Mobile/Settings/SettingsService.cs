using ChessUniverse.Library.Enums;
using ChessUniverse.Mobile.Localization;

namespace ChessUniverse.Mobile.Settings;

// Խաղացողի կարգավորումները՝ պահված Preferences-ում (փոքր key-value պահոց հեռախոսում)։
//
// Ինչու IPreferences, ոչ թե ուղղակի Preferences.Default.
//   կոնստրուկտորը ստանում է ինտերֆեյս, դրա համար թեստում կարելի է տալ «կեղծ» պահոց։
//
// Changed իրադարձությունը (Observer ձևանմուշ). բաց էջերը լսում են այն և թարմանում։
public sealed class SettingsService
{
    private const string PlayerSideKey = "player_side";
    private const string BoardThemeKey = "board_theme";
    private const string LanguageKey = "app_language";

    public static SettingsService Instance { get; } = new(Preferences.Default);

    private readonly IPreferences _preferences;

    public event EventHandler? Changed;

    public SettingsService(IPreferences preferences)
    {
        _preferences = preferences;
    }

    public PlayerSidePreference PlayerSide
    {
        // Enum-ը պահում ենք որպես տեքստ ("White"), ոչ թե թիվ. այդպես enum-ի հերթականությունը
        // փոխելիս պահված արժեքները սխալ չեն կարդացվի։
        get => Enum.TryParse(_preferences.Get(PlayerSideKey, string.Empty), out PlayerSidePreference side)
            ? side
            : PlayerSidePreference.White;
        set
        {
            _preferences.Set(PlayerSideKey, value.ToString());
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    // Թեման պահվում է նաև հիշողության մեջ. խաղաքարերը նկարելիս (ամեն խաղաքար, ամեն կադր) ծրագիրը հարցնում
    // է թեմայի հավաքածուն (PieceViews.ActiveStyle), և ամեն անգամ Preferences կարդալը ավելորդ կլիներ։
    private BoardTheme? _boardTheme;

    public BoardTheme BoardTheme
    {
        get => _boardTheme ??= Usable(BoardThemes.Find(_preferences.Get(BoardThemeKey, BoardThemes.Default.Id)));
        set
        {
            _preferences.Set(BoardThemeKey, value.Id);
            _boardTheme = value;
            ThemeResources.Apply(value);   // ամբողջ ծրագրի գույները փոխվում են անմիջապես
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    // Վճարովի ոճը, որը այլևս գնված չէ (օր. գումարը վերադարձվել է), փոխարինվում է լռելյայնով։
    private static BoardTheme Usable(BoardTheme theme) =>
        theme.ProductId is { } product && !Store.PurchaseService.Instance.IsOwned(product) ? BoardThemes.Default : theme;

    public string LanguageCode
    {
        get => _preferences.Get(LanguageKey, string.Empty) is { Length: > 0 } code && LocalizationService.IsSupported(code)
            ? code
            : LocalizationService.DetectDeviceLanguage();
        set
        {
            _preferences.Set(LanguageKey, value);
            LocalizationService.Instance.SetLanguage(value);
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    // Ծրագրի մեկնարկին. կիրառում ենք պահված (կամ հեռախոսի) լեզուն։
    public void ApplyLanguage() =>
        LocalizationService.Instance.SetLanguage(LanguageCode);

    // Ո՞ր գույնով լուծել հաջորդ խնդիրը։ «Պատահական»-ի դեպքում կանչողը պետք է
    // կանչի սա մեկ անգամ՝ խնդիրը բացելիս, որ «Կրկին»-ի ժամանակ գույնը չփոխվի։
    public PieceColor ResolvePlayerColor() => PlayerSide switch
    {
        PlayerSidePreference.Black => PieceColor.Black,
        PlayerSidePreference.Random => Random.Shared.Next(2) == 0 ? PieceColor.White : PieceColor.Black,
        _ => PieceColor.White,
    };
}
