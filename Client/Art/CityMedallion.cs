using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using SkiaSharp;

namespace Hola.Train;

internal sealed class CityMedallion : Control
{
    private static readonly Bitmap?[,] Images = new Bitmap[TrainGame.Cities.Length, 2];
    private readonly int city;

    public CityMedallion(char id, double size = 72)
    {
        city = id - 'A';
        Width = Height = size;
        IsHitTestVisible = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        bool night = ActualThemeVariant == ThemeVariant.Dark;
        var image = Images[city, night ? 1 : 0] ??= Create(night);
        context.DrawImage(image, new Rect(Bounds.Size));
    }

    private Bitmap Create(bool night)
    {
        using var image = PixelArt.Sprite(48, 48, night, p => CityArt.Landmark(p, city));
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = data.AsStream();
        return new Bitmap(stream);
    }
}
