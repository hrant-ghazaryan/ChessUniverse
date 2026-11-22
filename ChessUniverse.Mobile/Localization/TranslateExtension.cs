namespace ChessUniverse.Mobile.Localization;

// XAML-ի markup extension. <Label Text="{loc:Translate Settings_Title}" />
//
// Այն ստեղծում է Binding դեպի LocalizationService.Instance["Settings_Title"]։
// Քանի որ սա Binding է, ոչ թե միանգամյա արժեք, լեզուն փոխելիս տեքստը ինքն է թարմանում։
[ContentProperty(nameof(Key))]
public sealed class TranslateExtension : IMarkupExtension<BindingBase>
{
    public string Key { get; set; } = string.Empty;

    public BindingBase ProvideValue(IServiceProvider serviceProvider) =>
        new Binding($"[{Key}]", BindingMode.OneWay, source: LocalizationService.Instance);

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) =>
        ProvideValue(serviceProvider);
}
