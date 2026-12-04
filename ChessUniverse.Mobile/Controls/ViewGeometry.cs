namespace ChessUniverse.Mobile.Controls;

public static class ViewGeometry
{
    // View-ի վերևի ձախ անկյունը տրված ծնողի կոորդինատներով։ Ամեն View-ի X/Y-ը իր ծնողի նկատմամբ է, դրա
    // համար գումարում ենք դեպի վեր՝ մինչև ancestor (TranslationX/Y-ով)։ ScrollView-ի դեպքում հանում ենք
    // նաև ոլորված չափը։
    public static Point PositionIn(VisualElement view, VisualElement ancestor)
    {
        double x = 0, y = 0;

        for (Element? element = view; element is VisualElement current && !ReferenceEquals(current, ancestor); element = current.Parent)
        {
            x += current.X + current.TranslationX;
            y += current.Y + current.TranslationY;

            if (current.Parent is ScrollView scroll)
            {
                x -= scroll.ScrollX;
                y -= scroll.ScrollY;
            }
        }

        return new Point(x, y);
    }
}
