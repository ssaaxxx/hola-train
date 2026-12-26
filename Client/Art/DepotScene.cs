using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;

namespace Hola.Train;

internal sealed class DepotScene(int carId) : Control
{
    private const uint Iron = 0x192431;
    private const uint Gold = 0xffbc51;
    private const int Rail = 53;

    public override void Render(DrawingContext context)
    {
        if (Bounds.Width > 0 && Bounds.Height > 0)
            context.Custom(new Preview(new Rect(Bounds.Size), carId));
    }

    private sealed class Preview(Rect bounds, int car) : ICustomDrawOperation
    {
        private SKImage? image;
        public Rect Bounds => bounds;
        public bool HitTest(Point point) => false;
        public bool Equals(ICustomDrawOperation? other) => false;
        public void Dispose() => image?.Dispose();

        public void Render(ImmediateDrawingContext context)
        {
            using var lease = (context.TryGetFeature(typeof(ISkiaSharpApiLeaseFeature)) as ISkiaSharpApiLeaseFeature)?.Lease();
            if (lease is null) return;
            image ??= CreateScene(car, bounds.Width / bounds.Height);
            lease.SkCanvas.DrawImage(image, SKRect.Create((float)bounds.Width, (float)bounds.Height));
        }
    }

    // Expand the building at either side, keeping the wheelbase and vehicle proportions intact.
    private static SKImage CreateScene(int car, double aspect)
    {
        int width = Math.Clamp((int)Math.Round(aspect * 61), 108, 1024);
        int height = Math.Clamp((int)Math.Round(width / aspect), 61, 256);
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(new SKColor(0xff253340));
        canvas.Translate(width / 2, (height - 61) / 2);
        using var p = new PixelArt(canvas);
        int half = width / 2 + 1;
        p.Box(-half, Rail, width + 2, height, 0x27242d);
        for (int x = -42; x < half; x += 28)
        {
            Bay(p, x);
            if (x >= 42) Bay(p, -x - 28);
        }
        p.Box(-half, 0, width + 2, 5, Iron);
        p.Box(-half, 1, width + 2, 2, 0x634742);
        p.Box(-half, 3, width + 2, 1, 0x976348);
        for (int side = -1; side <= 1; side += 2)
        {
            int x = side * 67;
            p.Box(x - 4, 0, 9, Rail, Iron);
            p.Box(x - 3, 0, 6, 46, 0x64433a);
            p.Box(x - 2, 0, 2, 44, 0xba7651);
            p.Box(x + 2, 0, 1, 44, 0x9b654b);
            p.Slash(x - 16 * side, 4, 14, side, Iron, 5);
            p.Slash(x - 15 * side, 4, 13, side, 0x936049, 2);
            for (int y = 17; y < 45; y += 9) p.Dot(x - 2, y, 0xffcb79);
            p.Box(x - 5, 38, 11, 15, Iron);
            for (int y = 39; y < 50; y += 5)
                p.Slash(x - 4, y, 4, 1, 0xe3993f, 6);
        }
        p.Box(-half, 49, width + 2, 4, 0x41333a);
        p.Box(-half, 49, width + 2, 1, 0x82624d);
        for (int x = -10; x < half; x += 16)
        {
            p.Box(x, 49, 2, 4, Iron);
            p.Box(-x, 49, 2, 4, Iron);
        }
        Tools(p);
        Lamp(canvas, p, -48);
        Lamp(canvas, p, 48);
        p.Box(-half, Rail, width + 2, 1, 0xedc98e);
        p.Box(-half, Rail + 1, width + 2, 2, 0x66525a);
        p.Box(-half, Rail + 3, width + 2, 1, 0x9e765c);
        for (int x = -half; x < half; x += 12)
        {
            p.Box(x, Rail + 4, 8, 3, 0x54332c);
            p.Box(x, Rail + 4, 8, 1, 0xa96339);
            p.Box(x + 3, Rail + 4, 2, 2, Iron);
        }

        int w = RollingStock.Width(car, 0);
        p.Box(-w / 2 - 2, Rail - 2, w + 4, 2, 0x261d29);
        canvas.Translate(-w / 2, Rail - RollingStock.Height);
        RollingStock.Paint(p, car, 0);
        bitmap.SetImmutable();
        return SKImage.FromBitmap(bitmap);
    }

    private static void Bay(PixelArt p, int x)
    {
        p.Box(x, 4, 28, 45, 0x354650);
        p.Box(x, 4, 1, 45, 0x25303b);
        p.Box(x + 1, 4, 1, 45, 0x4b5558);
        p.Box(x + 3, 8, 23, 16, Iron);
        for (int i = 0; i < 3; i++)
        {
            int left = x + 5 + i * 7;
            p.Box(left, 10, 5, 12, 0x668e94);
            p.Box(left, 10, 5, 5, 0x90b3af);
            p.Box(left, 10, 3, 2, 0xa6c6b8);
            p.Box(left, 15, 5, 1, 0x364953);
            p.Box(left, 20, 5, 2, 0x50727e);
        }
        p.Box(x + 3, 24, 23, 1, 0x715249);
        for (int y = 28; y < 49; y += 6)
        {
            p.Box(x + 2, y, 26, 1, 0x25303b);
            p.Box(x + 2, y + 1, 26, 1, 0x465253);
        }
    }

    private static void Lamp(SKCanvas canvas, PixelArt p, int x)
    {
        using var tint = new SKPaint();
        for (int i = 0; i < 41; i++)
        {
            int r = 7 + i / 2;
            tint.Color = new SKColor(255, 207, 110, (byte)(80 - i * 2));
            canvas.DrawRect(x - r, 10 + i, r * 2 + 1, 1, tint);
        }
        p.Box(x - 1, 1, 3, 8, Iron);
        p.Box(x - 3, 5, 7, 2, Iron);
        p.Box(x - 5, 7, 11, 2, Iron);
        p.Box(x - 7, 9, 15, 2, Iron);
        p.Box(x - 3, 6, 6, 1, 0xb86a3c);
        p.Box(x - 4, 7, 8, 2, 0x9e4534);
        p.Box(x - 4, 7, 3, 2, 0xee8848);
        p.Box(x - 6, 9, 13, 1, 0xdaa158);
        p.Box(x - 6, 10, 13, 1, Gold);
        p.Box(x - 4, 10, 9, 2, 0xfff3b3);
        p.Box(x - 3, 11, 7, 1, 0xffffed);
        p.Dot(x + 11, 24, 0xe3c694);
        p.Dot(x - 8, 21, 0xf6cf8d);
        p.Dot(x + 3, 17, 0xffebae);
    }

    private static void Tools(PixelArt p)
    {
        // A pair of open-ended spanners, a toolbox and a spare bogie wheel.
        p.Box(-61, 27, 16, 12, Iron);
        p.Box(-60, 28, 14, 10, 0x6c4737);
        foreach (int x in new[] { -57, -50 })
        {
            p.Box(x - 2, 29, 1, 3, 0xf7dab1);
            p.Box(x + 2, 29, 1, 3, 0xbdac92);
            p.Box(x - 1, 31, 3, 2, 0xdac9ac);
            p.Box(x, 33, 1, x == -57 ? 4 : 3, 0xe6dcb7);
        }
        p.Box(-56, 40, 8, 4, Iron);
        p.Box(-54, 41, 4, 2, 0x74574a);
        p.Box(-61, 42, 18, 10, Iron);
        p.Box(-60, 43, 16, 3, 0xe34731);
        p.Box(-60, 43, 15, 1, 0xfe9151);
        p.Box(-60, 47, 16, 4, 0xab3530);
        p.Box(-54, 45, 4, 3, Gold);
        p.Box(-53, 46, 2, 1, 0x7b3e2d);
        p.Disc(54, 43, 9, Iron);
        p.Disc(54, 43, 8, 0x97816b);
        p.Disc(54, 43, 6, 0x302936);
        p.Slash(50, 39, 9, 1, 0x755654, 2);
        p.Slash(58, 39, 9, -1, 0x755654, 2);
        p.Disc(54, 43, 3, 0xc58e52);
        p.Disc(54, 43, 1, Iron);
        p.Box(75, 37, 18, 15, 0x422d27);
        p.Box(76, 38, 16, 13, 0xad673d);
        p.Box(78, 40, 12, 9, 0x713e29);
        p.Slash(88, 40, 9, -1, 0xc48246, 2);
        p.Box(-89, 39, 13, 13, 0x192430);
        p.Box(-88, 40, 11, 11, 0x376b65);
        p.Box(-87, 40, 2, 10, 0x589080);
        p.Box(-88, 44, 11, 2, 0xe9b05b);
    }
}
