using SkiaSharp;

namespace Hola.Train;

// Use one grid when generating the sprites. Only the cached images move at display resolution.
internal sealed class PixelArt(SKCanvas canvas, bool night = false) : IDisposable
{
    private readonly SKPaint _ink = new() { IsAntialias = false };
    public uint Shade(uint day, uint dark) => night ? dark : day;

    public void Box(float x, float y, float width, float height, uint rgb)
    {
        _ink.Color = new SKColor(0xff000000 | rgb);
        canvas.DrawRect(x, y, width, height, _ink);
    }

    public void Dot(int x, int y, uint rgb) => Box(x, y, 1, 1, rgb);

    public void Disc(int x, int y, int radius, uint rgb)
    {
        for (int i = -radius; i <= radius; i++)
        {
            int half = (int)Math.Sqrt(radius * (radius + 1) - i * i);
            Box(x - half, y + i, 2 * half + 1, 1, rgb);
        }
    }

    public void Slash(int x, int y, int length, int step, uint rgb, int width = 1)
    {
        for (int i = 0; i < length; i++) Box(x + i * step, y + i, width, 1, rgb);
    }

    public void Stamp(int x, int y, Action<PixelArt> draw)
    {
        int saved = canvas.Save();
        canvas.Translate(x, y);
        draw(this);
        canvas.RestoreToCount(saved);
    }

    public static SKImage Sprite(int width, int height, bool night, Action<PixelArt> draw)
    {
        using var pixels = new SKBitmap(width, height);
        using var target = new SKCanvas(pixels);
        target.Clear(SKColors.Transparent);
        using var pen = new PixelArt(target, night);
        draw(pen);
        pixels.SetImmutable();
        return SKImage.FromBitmap(pixels);
    }

    public void Dispose() => _ink.Dispose();
}
