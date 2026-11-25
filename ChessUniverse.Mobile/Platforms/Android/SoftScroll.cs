using Android.Content;
using AndroidX.RecyclerView.Widget;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace ChessUniverse.Mobile.Platforms.Android;

// Ավելի նուրբ «շպրտում» (fling) Android-ում։
//
// Երբ մատը արագ սահեցնում ու բաց ես թողնում, Android-ը ցուցակը շարունակում է պտտել մատի արագությամբ։
// Լռելյայն այդ արագությունը մեծ է, և կարճ էջերը «թռչում» էին մինչև վերջ։ Այստեղ արագությունը
// բազմապատկում ենք VelocityFactor-ով. սահքի ճանապարհը արագությունից աճում է ավելի քան գծային,
// դրա համար 0.4-ը սահքը մոտ երեք անգամ կարճացնում է, բայց շարժումը մնում է բնական (նույն դանդաղումը)։
// (0.6-ը դեռ արագ էր թվում)
//
//   ScrollView      → MauiScrollView (NestedScrollView). սեփական ենթադաս, որ փոխում է Fling-ը;
//   CollectionView  → RecyclerView. OnFlingListener, որ նույն շպրտումը կրկնում է փոքր արագությամբ։
public static class SoftScroll
{
    public const float VelocityFactor = 0.4f;

    public static void Configure(IMauiHandlersCollection handlers)
    {
        handlers.AddHandler<ScrollView, SoftScrollViewHandler>();

        Microsoft.Maui.Controls.Handlers.Items.CollectionViewHandler.Mapper.AppendToMapping(
            "SoftFling",
            (handler, _) => handler.PlatformView.SetOnFlingListener(new SoftFlingListener(handler.PlatformView)));
    }

    private sealed class SoftScrollViewHandler : ScrollViewHandler
    {
        // Նույնն է, ինչ MAUI-ի ScrollViewHandler-ում, միայն դասը մերն է։
        protected override MauiScrollView CreatePlatformView() =>
            new SoftScrollView(new global::Android.Views.ContextThemeWrapper(
                MauiContext!.Context, Microsoft.Maui.Resource.Style.scrollViewTheme), null!,
                Microsoft.Maui.Resource.Attribute.scrollViewStyle)
            {
                ClipToOutline = true,
                FillViewport = true,
            };
    }

    private sealed class SoftScrollView(Context context, global::Android.Util.IAttributeSet attrs, int defStyleAttr)
        : MauiScrollView(context, attrs, defStyleAttr)
    {
        public override void Fling(int velocityY) => base.Fling((int)(velocityY * VelocityFactor));
    }

    // RecyclerView.Fling-ը ինքը կանչում է OnFlingListener-ը, դրա համար _replaying դրոշակով
    // թույլ ենք տալիս, որ մեր կրկնած շպրտումը անցնի սովորական ճանապարհով։
    private sealed class SoftFlingListener(RecyclerView recyclerView) : RecyclerView.OnFlingListener
    {
        private bool _replaying;

        public override bool OnFling(int velocityX, int velocityY)
        {
            if (_replaying)
                return false;

            _replaying = true;
            try
            {
                recyclerView.Fling((int)(velocityX * VelocityFactor), (int)(velocityY * VelocityFactor));
            }
            finally
            {
                _replaying = false;
            }

            return true;
        }
    }
}
