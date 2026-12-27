using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using SkiaSharp;

namespace Hola.Train;

internal sealed class LandmarkIcon : Control
{
    private const uint Ink = 0x212538, Red = 0xf54b34, Wine = 0x9c2937, Gold = 0xffbf37,
        Glow = 0xfff29d, White = 0xfffce3, Steel = 0x536482, Ice = 0xa8e8ed;
    private const int Size = 44;
    internal const int Friends = 4;
    private static readonly Bitmap?[] Icons = new Bitmap[Friends + 1];
    private readonly Bitmap sprite;

    public LandmarkIcon(int index, int size)
    {
        Width = Height = size;
        IsHitTestVisible = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        sprite = Icons[index] ??= Create(index);
    }

    public override void Render(DrawingContext context) => context.DrawImage(sprite, new Rect(Bounds.Size));

    private static Bitmap Create(int index)
    {
        using var pixels = Draw(index);
        using var data = pixels.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = data.AsStream();
        return new Bitmap(stream);
    }

    internal static SKBitmap Draw(int index)
    {
        var image = new SKBitmap(Size, Size);
        using var canvas = new SKCanvas(image);
        canvas.Clear(SKColors.Transparent);
        using var p = new PixelArt(canvas);
        switch (index)
        {
            case 0: Engine(p); break;
            case 1: Map(p); break;
            case 2: Garage(p); break;
            case 3: Observatory(p); break;
            case Friends: FriendCar(p); break;
        }
        // A single contour around the finished silhouette keeps small details readable.
        var pixels = image.Pixels;
        var rim = new SKColor(0xff191e30);
        for (int y = 1; y < Size - 1; y++)
        for (int x = 1; x < Size - 1; x++)
        {
            int i = y * Size + x;
            if (pixels[i].Alpha > 0) continue;
            if (pixels[i - 1].Alpha + pixels[i + 1].Alpha + pixels[i - Size].Alpha + pixels[i + Size].Alpha > 0)
                image.SetPixel(x, y, rim);
        }
        using var shadow = new SKPaint { Color = new SKColor(0x80251927), BlendMode = SKBlendMode.DstOver };
        canvas.DrawRect(2, 36, 40, 3, shadow);
        canvas.DrawRect(6, 39, 32, 2, shadow);
        canvas.DrawRect(11, 41, 22, 1, shadow);
        return image;
    }

    private static void Engine(PixelArt p)
    {
        // Charcoal roof and glass cab, seen over the top of the boiler.
        p.Box(23, 10, 16, 22, Ink);
        p.Box(24, 11, 14, 18, Wine);
        p.Box(27, 12, 11, 15, Red);
        p.Box(28, 13, 9, 9, Ink);
        p.Box(29, 14, 7, 7, 0x338ea1);
        p.Box(29, 14, 7, 3, Ice);
        p.Slash(32, 14, 4, -1, White, 2);
        p.Box(32, 14, 1, 7, Ink);
        p.Box(21, 9, 20, 3, Ink);
        p.Box(23, 7, 16, 3, Steel);
        p.Box(24, 7, 13, 1, Ice);
        p.Box(22, 10, 18, 1, Gold);
        p.Box(31, 24, 5, 2, Glow);
        p.Box(18, 12, 4, 7, Gold);
        p.Box(17, 13, 6, 3, Gold);
        p.Box(18, 12, 3, 1, Glow);
        p.Box(7, 9, 6, 11, Ink);
        p.Box(5, 7, 10, 5, Ink);
        p.Box(6, 8, 8, 2, Gold);
        p.Box(6, 8, 3, 1, Glow);
        p.Box(8, 12, 2, 5, Steel);
        p.Disc(12, 5, 2, 0x9cb7cf);
        p.Disc(15, 4, 2, White);
        p.Disc(20, 3, 1, Ice);
        p.Box(10, 16, 17, 14, Wine);
        p.Box(10, 17, 17, 8, Red);
        p.Box(10, 18, 17, 2, 0xff8c4a);
        p.Box(10, 19, 17, 1, Glow);
        p.Box(10, 26, 17, 1, Gold);
        p.Box(21, 16, 2, 12, Gold);
        p.Box(22, 17, 1, 5, Glow);
        p.Box(4, 28, 36, 5, Ink);
        p.Box(4, 28, 35, 2, 0xff802f);
        p.Box(4, 28, 34, 1, Glow);
        foreach (int x in new[] { 33, 22, 11 })
        {
            p.Disc(x, 33, 6, Ink);
            p.Disc(x, 33, 5, 0x8395a4);
            p.Disc(x, 33, 4, Wine);
            p.Box(x - 3, 32, 7, 2, Red);
            p.Box(x - 1, 30, 2, 7, Red);
            p.Disc(x, 33, 2, Ink);
        }
        p.Box(11, 33, 23, 2, Gold);
        foreach (int x in new[] { 11, 22, 33 }) p.Box(x - 1, 32, 3, 2, Glow);
        p.Disc(10, 23, 8, Ink);
        p.Disc(10, 23, 7, Gold);
        p.Disc(10, 23, 6, Ink);
        p.Disc(10, 22, 5, Steel);
        p.Disc(10, 23, 4, Ink);
        p.Disc(10, 23, 2, Red);
        p.Box(9, 22, 2, 2, Glow);
        p.Box(5, 19, 2, 1, Ice);
        p.Box(7, 13, 6, 5, Ink);
        p.Box(8, 14, 4, 3, White);
        for (int i = 0; i < 4; i++)
        {
            p.Box(5 - i, 30 + i * 2, 10 + i, 2, Wine);
            p.Box(5 - i, 30 + i * 2, 9 + i, 1, Red);
        }
        p.Box(3, 36, 12, 2, Red);
        p.Box(4, 36, 10, 1, Gold);
    }

    private static void FriendCar(PixelArt p)
    {
        // Two passengers in the windows of the same heritage carriage.
        foreach (int x in new[] { 11, 32 })
        {
            p.Disc(x, 36, 4, Ink);
            p.Disc(x, 36, 3, Steel);
            p.Disc(x, 36, 1, Ice);
        }
        p.Box(2, 32, 40, 3, Ink);
        p.Box(4, 14, 36, 19, Wine);
        p.Box(5, 15, 34, 16, Red);
        p.Box(5, 15, 33, 2, 0xff9255);
        p.Box(4, 27, 36, 2, Gold);
        p.Box(4, 27, 36, 1, Glow);
        p.Box(8, 30, 12, 1, Wine);
        p.Box(24, 30, 12, 1, Wine);
        p.Box(2, 12, 40, 3, Ink);
        p.Box(4, 10, 36, 3, 0x167471);
        p.Box(6, 9, 32, 2, 0x42c1ad);
        p.Box(7, 9, 29, 1, Ice);
        p.Box(4, 13, 36, 1, Gold);
        foreach (var x in new[] { 14, 30 })
        {
            bool left = x == 14;
            p.Box(x - 7, 16, 14, 11, Ink);
            p.Box(x - 6, 17, 12, 9, 0x54b4c2);
            p.Box(x - 6, 17, 12, 3, Ice);
            p.Disc(x, 21, 4, left ? 0x63343au : 0x803a24);
            p.Box(x - 3, 20, 7, 5, 0xffcf8c);
            p.Box(x - 3, 20, 3, 1, left ? 0x63343au : 0x803a24);
            p.Box(x - 2, 21, 1, 2, Ink);
            p.Box(x + 2, 21, 1, 2, Ink);
            p.Dot(x, 23, Wine);
            p.Box(x - 4, 25, 9, 1, left ? 0x388361u : 0x5d47ac);
            p.Box(x - 4, 18, 9, 2, left ? 0x1c665eu : 0xff9b28);
            p.Box(x - 2, 17, 5, 1, left ? 0x47bfb3u : 0xffdb63);
        }
        // A red enamel heart between the two hats.
        p.Box(17, 3, 4, 3, Red);
        p.Box(23, 3, 4, 3, Red);
        p.Box(16, 5, 12, 3, Red);
        for (int i = 1; i <= 5; ++i) p.Box(16 + i, 7 + i, 12 - 2 * i, 1, i < 4 ? Red : Wine);
        p.Box(18, 4, 2, 2, White);
    }

    private static void Map(PixelArt p)
    {
        for (int y = 0; y < 26; y++)
        for (int i = 0; i < 3; i++)
        for (int j = 0; j < 12; j++)
        {
            int x = 6 + i * 12 + j - y / 6;
            int row = 10 + y + (i == 1 ? j / 3 : 3 - j / 3);
            uint color = i == 1 ? 0x74bd54u : 0xb5e56a;
            if ((j + y + i * 5) % 18 < 6) color = i == 1 ? 0x46a660u : 0x82cb58;
            if (i == 0 && y > j + 11 || i == 2 && y < j - 1) color = 0x39bad2;
            if (y is 0 or 1 or 24 or 25 || x == 6 - y / 6 || x == 41 - y / 6) color = White;
            if (i == 1 && j is 0 or 11) color = 0x629653;
            if (y == 25) color = 0xd39345;
            p.Dot(x, row, color);
        }
        p.Disc(9, 27, 3, White);
        p.Disc(9, 27, 2, Red);
        p.Dot(9, 27, Glow);
        foreach (var (x, y) in new[] { (10, 22), (13, 19), (17, 20), (18, 24), (19, 28), (23, 29), (27, 27) })
            p.Box(x, y, 3, 2, 0xd83a2e);
        p.Box(27, 24, 9, 2, 0x389879);
        for (int y = 0; y < 13; y++)
        {
            int r = (13 - y) * 2 / 3;
            p.Box(30 - r, 12 + y, 2 * r + 1, 1, Ink);
            if (r > 0) p.Box(31 - r, 12 + y, 2 * r - 1, 1, Wine);
            if (r > 1) p.Box(31 - r, 12 + y, r, 1, Red);
        }
        p.Disc(30, 10, 9, Ink);
        p.Disc(30, 10, 8, Wine);
        p.Disc(29, 9, 7, Red);
        p.Box(25, 4, 7, 1, 0xffae64);
        p.Box(24, 5, 3, 2, Glow);
        p.Disc(30, 10, 4, 0xad2d34);
        p.Disc(30, 10, 3, White);
    }

    private static void Garage(PixelArt p)
    {
        p.Disc(21, 22, 16, 0x8e3e35);
        p.Box(4, 23, 35, 15, 0xb34b31);
        p.Box(5, 22, 30, 15, 0xe66e3b);
        for (int y = 22; y < 38; y += 4)
        {
            p.Box(5, y, 33, 1, 0x813738);
            for (int x = 6 + y % 8; x < 37; x += 8) p.Box(x, y, 1, 4, 0x873635);
        }
        p.Disc(21, 25, 13, Gold);
        p.Box(8, 25, 27, 13, Gold);
        p.Disc(21, 26, 11, Ink);
        p.Box(10, 25, 23, 13, Ink);
        p.Box(11, 23, 21, 3, Steel);
        p.Box(11, 27, 21, 2, Steel);
        p.Box(11, 23, 21, 1, Ice);
        p.Box(11, 27, 21, 1, 0x86a5ad);
        p.Box(11, 30, 21, 1, Gold);
        for (int x = 6; x < 38; x+=6)
            p.Box(x, 36, 3, 2, 0x6f3941);
        for (int i = 0; i < 5; i++)
        {
            p.Box(16 - i, 34 + i, 2, 1, 0xd4e7d5);
            p.Box(25 + i, 34 + i, 2, 1, 0xd4e7d5);
        }
        for (int i = 0; i < 20; i++)
        {
            int y = 5 + i / 2;
            foreach (int x in new[] { 21 - i, 22 + i })
            {
                p.Box(x, y, 1, 6, Ink);
                p.Box(x, y, 1, 3, 0x437678);
                p.Dot(x, y, 0x83ccc1);
            }
        }
        foreach (int x in new[] { 6, 36 })
        {
            p.Box(x - 2, 23, 5, 7, Ink);
            p.Box(x - 1, 24, 3, 5, Gold);
            p.Box(x - 1, 24, 3, 3, White);
        }
        p.Slash(24, 8, 14, -1, Ink, 8);
        p.Slash(25, 8, 14, -1, 0x79a8ba, 6);
        p.Slash(25, 8, 13, -1, White, 2);
        p.Disc(14, 21, 4, Ink);
        p.Disc(14, 21, 3, Ice);
        p.Disc(14, 21, 1, Ink);
        // Leave the opening between the two jaws transparent above the roof.
        for (int y = 0; y < 13; y++)
        {
            int radius = (int)Math.Sqrt(42 - (y - 6) * (y - 6));
            for (int x = -radius; x <= radius; x++)
            {
                bool gap = x + y is >= 2 and <= 8 && y - x <= 5;
                if (gap) continue;
                uint edge = y - x > 10 ? Ice : x + y > 11 ? 0x81a6bfu : White;
                p.Dot(27 + x, y + 2, edge);
            }
        }
    }

    private static void Observatory(PixelArt p)
    {
        p.Disc(19, 24, 14, 0x215688);
        p.Disc(17, 23, 12, 0x189fbb);
        p.Disc(15, 21, 9, 0x3cd8d9);
        p.Box(11, 14, 7, 2, Ice);
        p.Box(9, 16, 4, 2, White);
        p.Box(7, 25, 27, 13, 0x9c705f);
        p.Box(8, 25, 23, 12, 0xf5b96e);
        p.Box(8, 25, 13, 12, 0xffeba9);
        p.Box(3, 23, 32, 4, Ink);
        p.Box(4, 23, 30, 2, 0x279ba8);
        p.Box(4, 23, 25, 1, Ice);
        p.Box(4, 37, 32, 2, Steel);
        p.Box(6, 36, 28, 1, Ink);
        foreach (int x in new[] { 10, 17, 24 })
        {
            p.Box(x, 28, 5, 7, 0x573643);
            p.Box(x + 1, 29, 3, 5, Gold);
            p.Box(x + 1, 29, 3, 2, White);
        }
        for (int i = 0; i < 22; i++)
        {
            int x = 13 + i, y = 23 - i * 2 / 3, h = 4 + i / 8;
            bool ring = i < 3 || i is 10 or 11 || i >= 18;
            p.Box(x, y - h, 1, h * 2 + 1, Ink);
            p.Box(x, y - h + 1, 1, h * 2 - 2, ring ? 0xd37329u : 0x395383);
            p.Box(x, y - h + 1, 1, h, ring ? Gold : 0x74cbe3u);
            p.Box(x, y - h + 1, 1, 2, ring ? Glow : White);
        }
        p.Disc(34, 9, 7, Ink);
        p.Disc(34, 9, 6, Gold);
        p.Disc(35, 9, 5, Ink);
        p.Disc(35, 9, 4, 0x35328d);
        p.Disc(36, 8, 3, 0x138ecc);
        p.Box(35, 6, 3, 2, Ice);
        p.Dot(34, 8, White);
        p.Dot(36, 11, Ice);
        p.Disc(14, 23, 4, Ink);
        p.Disc(14, 23, 3, Gold);
        p.Disc(13, 22, 1, Glow);
        p.Box(7, 3, 2, 6, Glow);
        p.Box(5, 5, 6, 2, Gold);
        p.Box(7, 5, 2, 2, White);
    }
}
