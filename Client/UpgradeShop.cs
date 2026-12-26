using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using SkiaSharp;

namespace Hola.Train;

// The copper instrument has a lamp for each upgrade, clockwise from the lower left.
internal sealed class UpgradeDial : Control
{
    private const int Steps = TrainGame.MaxUpgradeLevel;
    private static readonly Dictionary<(int Icon, int Level), Bitmap> Dials = [];
    private readonly Bitmap face;

    public UpgradeDial(int icon, int level)
    {
        if (!Dials.TryGetValue((icon, level), out var image))
            Dials[(icon, level)] = image = MakeDial(icon, level);
        face = image;
        IsHitTestVisible = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
    }

    public override void Render(DrawingContext context)
    {
        var side = Math.Floor(Math.Min(Bounds.Width, Bounds.Height));
        if (side < 1) return;
        context.DrawImage(face, new Rect(Math.Round((Bounds.Width - side) / 2),
            Math.Round((Bounds.Height - side) / 2), side, side));
    }

    private static Bitmap MakeDial(int icon, int level)
    {
        using var pixels = new SKBitmap(64, 64);
        using var canvas = new SKCanvas(pixels);
        canvas.Clear(SKColors.Transparent);
        using var p = new PixelArt(canvas);
        const uint ink = 0x152532;
        p.Disc(31, 32, 31, ink);
        p.Disc(31, 32, 30, 0x784137);
        p.Disc(31, 30, 30, ink);
        p.Disc(31, 30, 29, 0xf9c56c);
        p.Disc(31, 31, 28, 0xb26436);
        p.Disc(31, 31, 27, ink);
        p.Disc(31, 31, 26, 0x305260);
        p.Disc(31, 31, 19, ink);
        p.Disc(31, 31, 18, 0x739998);
        p.Disc(31, 30, 17, 0x1c3442);
        p.Disc(31, 32, 15, 0x264858);
        for (int i = 0; i < Steps; i++)
        {
            double angle = (i - (Steps - 1) / 2d) * Math.Tau / (Steps + 2);
            int x = 31 + (int)Math.Round(23 * Math.Sin(angle));
            int y = 31 - (int)Math.Round(23 * Math.Cos(angle));
            bool lit = i < level;
            bool gold = level == Steps || i == level;
            p.Disc(x, y, 3, gold ? 0xffc354u : ink);
            p.Disc(x, y, 2, !lit ? 0x132d37u : gold ? 0xef8b36u : 0x189d88u);
            p.Box(x - 1, y - 1, 3, 3, !lit ? 0x415e66u : gold ? 0xffdc59u : 0x5bffccu);
            p.Box(x - 1, y - 1, 2, 1, lit ? 0xfff9bbu : 0x789d9au);
        }
        // Brass feet and a small pressure needle below the face.
        p.Box(22, 54, 19, 7, ink);
        p.Box(23, 55, 17, 5, 0x915236);
        p.Box(23, 55, 17, 2, 0xe9a452);
        for (int i = 0; i < 4; i++)
            p.Box(31 - i, 50 + i, 2 * i + 1, 1, 0xffdf73);
        p.Box(30, 54, 3, 4, 0xffbe45);
        p.Box(25, 56, 2, 2, 0xffed9f);
        p.Box(36, 56, 2, 2, 0xffed9f);
        using var symbol = TechIcon.Draw(icon);
        canvas.DrawBitmap(symbol, SKRect.Create(16, 15, 32, 32));
        using var encoded = pixels.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = encoded.AsStream();
        return new Bitmap(stream);
    }
}
