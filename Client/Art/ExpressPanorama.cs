using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using SkiaSharp;

namespace Hola.Train;

// One print per theme. The rolling stock above it uses the same sprites as the main route.
internal sealed class ExpressPanorama : Control
{
    internal const int Span = 590, Rail = 99, Depth = 119;
    private static readonly Bitmap?[] Prints = new Bitmap[2];

    internal ExpressPanorama()
    {
        IsHitTestVisible = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        var night = ActualThemeVariant == ThemeVariant.Dark;
        var print = Prints[night ? 1 : 0] ??= Paint(night);
        context.DrawImage(print, new Rect(Bounds.Size));
    }

    private static Bitmap Paint(bool night)
    {
        using var image = PixelArt.Sprite(Span, Depth, night, p =>
        {
            Lakeside.Sky(p, night);
            p.Disc(492, 24, 15, p.Shade(0xffce78, 0x6479ae));
            p.Disc(492, 24, 12, p.Shade(0xfff8bd, 0xfff1bc));
            p.Stamp(-88, -6, Lakeside.Clouds);
            p.Stamp(-17, 0, Lakeside.Mountains);
            Lakeside.Hills(p);
            for (int i = 0; i < 4; i++)
            {
                Lakeside.Pine(p, 5 + i * 15, Rail, 58 - 10 * i);
                Lakeside.Pine(p, Span - 4 - i * 13, Rail, 68 - 13 * i);
            }
            p.Stamp(0, Rail, Lakeside.Bridge);
        });
        using var bytes = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = bytes.AsStream();
        return new Bitmap(stream);
    }
}
