using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using SkiaSharp;

namespace Hola.Train;

// Share the running scene's immutable consist snapshot. Cache individual sprites,
// never whole trains: changing order or length needs no new artwork.
internal sealed class MiniTrain : Control
{
    private static readonly Dictionary<(int Type, int Stage, bool Night, int Load), Bitmap> Sprites = [];
    private static readonly IBrush Coupler = Brush.Parse("#303B40");
    private readonly int length;
    private readonly SceneDetails world;
    internal int Stage { get; }
    internal IReadOnlyList<int> Cars { get; }

    public MiniTrain(int stage, int[] cars, SceneDetails world)
    {
        Stage = stage;
        Cars = cars;
        this.world = world;
        length = RollingStock.Length(stage, cars);
        IsHitTestVisible = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.MediumQuality);
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    public Size Fit(double width, double height)
    {
        double scale = Math.Min(width / length, height / RollingStock.Height);
        // At 16 cars a proportional thumbnail can be only 6 px high. Keep enough
        // vertical detail for the windows and roofs, without extending the track.
        double h = Math.Min(height, Math.Max(14, Math.Round(RollingStock.Height * scale)));
        return new Size(Math.Round(length * scale), h);
    }

    public override void Render(DrawingContext context)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 0 || h <= 0) return;
        bool night = ActualThemeVariant == ThemeVariant.Dark;
        double scale = w / length;
        int right = length;
        // Car zero touches the locomotive on the right, just like TrainScene.
        for (int i = -1; i < Cars.Count; i++)
        {
            int type = i < 0 ? -1 : Cars[i];
            int left = right - RollingStock.Width(type, Stage);
            double x = Math.Round(left * scale), end = Math.Round(right * scale);
            if (i >= 0)
            {
                double joint = Math.Round((right + RollingStock.Gap) * scale);
                end = Math.Min(end, joint - 1);
                context.FillRectangle(Coupler, new Rect(end - 1, Math.Floor(.8 * h),
                    joint - end + 2, Math.Max(1, Math.Round(.06 * h))));
            }
            if (end > x)
                context.DrawImage(Sprite(type, type < 0 ? Stage : 0, night, i < 0 ? 0 : world.Load(i)),
                    new Rect(x, 0, end - x, h));
            right = left - RollingStock.Gap;
        }
    }

    internal static Bitmap Sprite(int type, int stage, bool night, int load)
    {
        var key = (type, stage, night, load);
        if (Sprites.TryGetValue(key, out var cached)) return cached;
        using var image = PixelArt.Sprite(RollingStock.Width(type, stage), RollingStock.Height, night,
            p => RollingStock.PaintParked(p, type, stage, load));
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = data.AsStream();
        return Sprites[key] = new Bitmap(stream);
    }
}
