namespace ChessUniverse.Mobile.Store;

public enum PurchaseResult
{
    Purchased,     // գնված է (կամ արդեն գնված էր)
    Canceled,      // խաղացողը փակեց վճարման պատուհանը
    Unavailable,   // գնումները հասանելի չեն (օր. դեռ միացված չեն, կամ խանութը հասանելի չէ)
    Failed,        // սխալ
}

// Ներգնումները (in-app purchases)։ Ինտերֆեյսի շնորհիվ մնացած ծրագիրը (խանութ, կարգավորումներ) չգիտի,
// թե ով է իրականում վաճառում.
//   փուլ 1 (հիմա) — LocalPurchaseService. Debug-ում «գնումը» հաջողվում է տեղում, որ ամեն ինչ փորձվի
//                    էմուլյատորում, իսկ Release-ում գնումները դեռ հասանելի չեն;
//   փուլ 2        — Google Play Billing (Plugin.InAppBilling). նույն ինտերֆեյսը, մեկ ոչ-սպառվող
//                    (non-consumable) ապրանք ամեն ոճի համար, և «Վերականգնել գնումները»։ Google Play-ը
//                    հիշում է գնումները հաշվի հետ, դրա համար դրանք պահպանվում են նաև վերատեղադրումից հետո։
public interface IPurchaseService
{
    // Գնումները փոխվեցին (գնում, վերականգնում). բաց էջերը թարմանում են։
    event EventHandler? Changed;

    bool IsOwned(string productId);

    // Գինը ցուցադրման համար («$0.99»)։ Փուլ 2-ում այն կգա խանութից՝ խաղացողի արժույթով։
    string PriceOf(string productId);

    Task<PurchaseResult> PurchaseAsync(string productId);

    // Վերականգնում է նախկին գնումները և վերադարձնում, թե քանի ապրանք է գնված։
    Task<int> RestoreAsync();
}

public static class PurchaseService
{
    public static IPurchaseService Instance { get; } = new LocalPurchaseService(Preferences.Default,
#if DEBUG
        allowLocalPurchases: true);
#else
        allowLocalPurchases: false);
#endif
}

// Փուլ 1-ի իրականացումը. գնված ապրանքների id-ները պահվում են Preferences-ում (shared_prefs. Debug
// տեղադրումները դրանք պահում և վերականգնում են, տես Build/DeviceDataBackup.targets)։
public sealed class LocalPurchaseService(IPreferences preferences, bool allowLocalPurchases) : IPurchaseService
{
    private const string OwnedKey = "owned_products";
    private const string DefaultPrice = "$0.99";

    public event EventHandler? Changed;

    public bool IsOwned(string productId) => Owned().Contains(productId);

    public string PriceOf(string productId) => DefaultPrice;

    public Task<PurchaseResult> PurchaseAsync(string productId)
    {
        if (IsOwned(productId))
            return Task.FromResult(PurchaseResult.Purchased);

        if (!allowLocalPurchases)
            return Task.FromResult(PurchaseResult.Unavailable);

        preferences.Set(OwnedKey, string.Join(',', Owned().Append(productId)));
        Changed?.Invoke(this, EventArgs.Empty);
        return Task.FromResult(PurchaseResult.Purchased);
    }

    // Տեղական գնումները արդեն այստեղ են. վերականգնելու բան չկա, միայն ասում ենք, թե քանիսն են։
    public Task<int> RestoreAsync()
    {
        Changed?.Invoke(this, EventArgs.Empty);
        return Task.FromResult(Owned().Count);
    }

    private HashSet<string> Owned() =>
        [.. preferences.Get(OwnedKey, string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries)];
}
