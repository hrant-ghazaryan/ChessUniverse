using ChessUniverse.Mobile.Controls;
using ChessUniverse.Mobile.Localization;
using ChessUniverse.Mobile.Settings;

namespace ChessUniverse.Mobile.Views;

// Դեռ պատրաստ չեղած ներդիր (Խանութ, Ուսուցում). մեծ պատկերակ, վերնագիր և «Շուտով» տեքստ։
// Երբ բաժինը պատրաստ լինի, այս դասը կփոխարինվի իրական ներդիրով (MainTabsPage-ում)։
public sealed class ComingSoonView : ContentView, ITabView
{
    private readonly Func<Color, double, View> _icon;
    private readonly string _titleKey;
    private readonly string _textKey;

    public ComingSoonView(Func<Color, double, View> icon, string titleKey, string textKey)
    {
        _icon = icon;
        _titleKey = titleKey;
        _textKey = textKey;
    }

    // Կառուցում ենք ամեն անգամ, որ թեման և լեզուն միշտ ընթացիկը լինեն։
    public Task ShowAsync()
    {
        AppPalette palette = SettingsService.Instance.BoardTheme.Palette;
        LocalizationService loc = LocalizationService.Instance;

        Content = new VerticalStackLayout
        {
            Spacing = 10,
            Padding = new Thickness(32, 0),
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new ContentView { Content = _icon(palette.TextMuted, 56), HorizontalOptions = LayoutOptions.Center },
                new Label { Text = loc[_titleKey], FontSize = 22, FontAttributes = FontAttributes.Bold, TextColor = palette.Text, HorizontalTextAlignment = TextAlignment.Center },
                new Label { Text = loc[_textKey], FontSize = 14, TextColor = palette.TextMuted, HorizontalTextAlignment = TextAlignment.Center },
            },
        };

        return Task.CompletedTask;
    }
}
