namespace ChessUniverse.Mobile.Settings;

// Թեմայի գույները դնում է ծրագրի ընդհանուր ռեսուրսների մեջ (Application.Current.Resources)։
//
// Ինչպես է աշխատում.
//   XAML-ում գույները գրված են որպես {DynamicResource AppBackground}, ոչ թե ֆիքսված արժեք։
//   DynamicResource-ը «հետևում» է բանալուն. երբ այստեղ փոխում ենք Resources["AppBackground"]-ը,
//   բոլոր բաց էջերը անմիջապես ստանում են նոր գույնը՝ առանց վերաբացվելու։
//   (StaticResource-ը, ի տարբերություն, արժեքը վերցնում է մեկ անգամ և այլևս չի թարմանում։)
public static class ThemeResources
{
    public const string Background = "AppBackground";
    public const string Surface = "AppSurface";
    public const string Text = "AppText";
    public const string TextMuted = "AppTextMuted";
    public const string Accent = "AppAccent";

    public static void Apply(BoardTheme theme)
    {
        if (Application.Current is not { } app)
            return;

        AppPalette palette = theme.Palette;
        app.Resources[Background] = palette.Background;
        app.Resources[Surface] = palette.Surface;
        app.Resources[Text] = palette.Text;
        app.Resources[TextMuted] = palette.TextMuted;
        app.Resources[Accent] = palette.Accent;

        ApplyWindowBackground(palette.Background);
    }

    // Android-ի պատուհանի (DecorView) ֆոնը։ Այն երևում է այն պահերին, երբ էջն արդեն փոխարինվել է, բայց
    // նոր էջը դեռ չի նկարվել (օր. «Սկսել»-ից հետո)։ Լռելյայն այն սպիտակ է. թեմայի ֆոնով այդ պահը
    // աննկատ է անցնում։ MainActivity-ն էլ է կանչում սա (պատուհանը կարող է ստեղծվել թեմայից հետո)։
    public static void ApplyWindowBackground(Color background)
    {
#if ANDROID
        Platform.CurrentActivity?.Window?.DecorView?.SetBackgroundColor(
            Microsoft.Maui.Platform.ColorExtensions.ToPlatform(background));
#endif
    }
}
