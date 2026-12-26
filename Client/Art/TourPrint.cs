using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using SkiaSharp;

namespace Hola.Train;

// One miniature panorama per permanent commission ID. The ticket overlays its stamp in the upper right.
internal sealed class TourPrint : Control
{
    private const int W = 282, H = 84, Rail = 70;
    private static readonly Bitmap?[] Prints = new Bitmap[TrainGame.Commissions.Length];
    private readonly Bitmap print;

    internal TourPrint(int id)
    {
        IsHitTestVisible = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        print = Prints[id] ??= Draw(id);
    }

    public override void Render(DrawingContext context) => context.DrawImage(print, new Rect(Bounds.Size));

    private static Bitmap Draw(int id)
    {
        using var pixels = new SKBitmap(W, H);
        using var canvas = new SKCanvas(pixels);
        using var p = new PixelArt(canvas, id >= 6);
        var scene = new Panorama(p, id);
        scene.Paint();

        var job = TrainGame.Commissions[id];
        int stage = id switch { 0 or 1 => 0, 2 or 3 => 1, 4 => 2, 5 => 4, 6 => 3, _ => 5 };
        int[] cars = job.Circuit ? (id == 1 ? [1, 0] : [2, 8]) : [job.Model];
        int length = RollingStock.Length(stage, cars);
        float scale = Math.Min(.86f, 172f / length);
        // Keep the locomotive just clear of the stamp, and the landmark clear of the last car.
        int start = 243 - (int)Math.Round(scale * length);
        if (stage < 2)
        {
            int x = 243 - (int)((RollingStock.Width(-1, stage) - RollingStock.Funnel) * scale);
            int y = Rail - (int)(RollingStock.Height * scale);
            for (int i = 0; i < 7; i++)
            {
                int r = 2 + i;
                p.Disc(x, y + 2, r, 0xc1d5cd);
                p.Disc(x - 1, y, r, 0xfffae3);
                x -= 3 + i;
                y -= i < 4 ? 3 : 1;
            }
        }
        canvas.Translate(start, Rail - RollingStock.Height * scale);
        canvas.Scale(scale);
        p.Box(2, 40, length - 8, 3, RollingStock.Ink);
        foreach (int car in cars)
        {
            RollingStock.PaintParked(p, car, 0);
            canvas.Translate(RollingStock.Width(car, 0) + RollingStock.Gap, 0);
        }
        RollingStock.PaintParked(p, -1, stage);
        using var data = pixels.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = data.AsStream();
        return new Bitmap(stream);
    }

    private sealed class Panorama(PixelArt p, int id)
    {
        private readonly Random rng = new(310 + id);
        private const uint Cream = 0xfffae0;

        public void Paint()
        {
            switch (id)
            {
                case 0: // Morning in the pines
                    Sky(0x57c6dc, 0xffed9e, 93);
                    Peak(149, 13, 0x8bc7bc, 0x5ba4a5);
                    Ridge(39, 0x42967f);
                    Ground(0xaac954, 0x37734e);
                    for (int x = -2; x < W; x += 11)
                        Lakeside.Pine(p, x, 62, rng.Next(20, x < 80 ? 48 : 34));
                    Landmark(0);
                    Lakeside.Pine(p, 5, 74, 68);
                    Lakeside.Pine(p, 68, 69, 44);
                    break;
                case 1: // The three-town loop returns to the clock tower
                    Sky(0x639ddd, 0xffebbe, 164);
                    Ridge(36, 0x74b6af);
                    Town(0x52868f, 0xffe091);
                    Ground(0xf4c05b, 0xb67037);
                    p.Stamp(77, 9, pen => CityArt.Landmark(pen, 1));
                    Landmark(2);
                    break;
                case 2: // Refrigerated freight at dawn
                    Sky(0xf99173, 0xffea96, 99);
                    Ridge(39, 0x879a92);
                    Water(0x60d3c9, 0x287493, 0xffefa4);
                    p.Stamp(247, 38, Wayside.Boat);
                    for (int y = 56; y < 71; y++)
                        p.Box(0, y, 67 + (y - 56) * 2, 1, y < 60 ? 0xa6c75cu : 0x39575a);
                    Landmark(3);
                    break;
                case 3: // A spring at the mountain inn
                    Sky(0xff9ca6, 0xffe6a4, 120);
                    Peak(93, 15, 0xc78c95, 0x846c89);
                    Ridge(41, 0x855477);
                    Water(0x79dac9, 0x368891, 0xb9f1d6);
                    Blossom(13, 21);
                    Blossom(65, 42);
                    Landmark(4);
                    Blossom(275, 47);
                    break;
                case 4: // Iron Valley to the roundhouse
                    Sky(0x873d68, 0xffae4b, 153);
                    Peak(64, 13, 0xbf5951, 0x773456);
                    Ridge(38, 0x673349);
                    Town(0x3f2f42, 0xffac47);
                    Ground(0xbd6948, 0x482d41);
                    p.Stamp(2, 7, pen => CityArt.Landmark(pen, 5));
                    p.Stamp(35, 20, pen => CityArt.Landmark(pen, 8));
                    break;
                case 5: // The skywalk above a sea of clouds
                    Sky(0x4988d0, 0xffe6b5, 68);
                    Peak(165, 11, 0x92b4d2, 0x557fa7);
                    Peak(99, 5, 0x84b5d1, 0x366584);
                    Ridge(45, 0x487598);
                    p.Box(0, 52, W, H - 52, 0xadcfe3);
                    for (int x = 0; x < W; x += 7) Cloud(x, rng.Next(45, 64), 0xe9faf6);
                    Landmark(7);
                    Lakeside.Pine(p, 9, 70, 45);
                    break;
                case 6: // Northern lights
                    Sky(0x111e49, 0x4a4d83, 0);
                    for (int x = 0; x < W; x++)
                    {
                        int y = 20 + (int)(7 * Math.Sin(.061 * x) + 3 * Math.Sin(.13 * x));
                        int h = rng.Next(8, 20);
                        p.Box(x, y - h, 1, h, 0x256488);
                        p.Box(x, y - h / 2, 1, h / 2, 0x29acaf);
                        p.Box(x, y - 2, 1, 3, 0x7cf6c3);
                    }
                    Peak(113, 16, 0x4273a5, 0x273966);
                    Ridge(43, 0x23345b);
                    Ground(0xb0dbe8, 0x4275a7);
                    for (int x = 0; x < W; x += 13) Lakeside.Pine(p, x, 61, rng.Next(14, 34));
                    Landmark(11);
                    break;
                default: // Eight-city celebration
                    Sky(0x352462, 0xeb7583, 0);
                    Firework(21, 15, 13, 0xffb655);
                    Firework(85, 21, 19, 0xff808f);
                    Firework(159, 13, 11, 0x6af4d0);
                    Town(0x35294f, 0xffb262);
                    Water(0x705087, 0x282347, 0xffbc7c);
                    Landmark(2);
                    break;
            }
            if (id is 2 or 3 or 5 or 7)
            {
                for (int x = 3; x < W; x += 34)
                {
                    p.Box(x, Rail, 8, 14, 0x223747);
                    p.Box(x + 1, Rail, 3, 14, 0x785460);
                    p.Slash(x - 7, Rail + 4, 8, 1, 0x283846, 3);
                    p.Slash(x + 13, Rail + 4, 8, -1, 0x283846, 3);
                }
            }
            p.Box(0, Rail, W, 6, 0x23323f);
            p.Box(0, Rail, W, 1, 0xffdd90);
            for (int x = 0; x < W; x += 10) p.Box(x, Rail + 2, 7, 2, 0xb47144);
        }

        private void Landmark(int city)
        {
            p.Box(14, 60, 51, 10, p.Shade(0x435457, 0x1e2842));
            p.Stamp(15, 16, pen => CityArt.Landmark(pen, city));
        }

        private void Sky(uint a, uint b, int sun)
        {
            for (int y = 0; y < H; y++)
            {
                int t = Math.Min(y, 46);
                uint Channel(int shift) => (((a >> shift & 255) * (uint)(46 - t) + (b >> shift & 255) * (uint)t) / 46) << shift;
                p.Box(0, y, W, 1, Channel(16) | Channel(8) | Channel(0));
            }
            if (sun == 0)
            {
                for (int i = 0; i < 88; i++) p.Dot(rng.Next(W), rng.Next(40), i % 3 == 0 ? Cream : 0xb4cbe9);
                return;
            }
            p.Disc(sun, 19, 12, 0xffd780);
            p.Disc(sun, 19, 10, Cream);
            for (int x = 0; x < W; x += 64) Cloud(x + rng.Next(31), rng.Next(8, 21), id == 4 ? 0xf99476u : Cream);
        }

        private void Cloud(int x, int y, uint color)
        {
            p.Box(x - 17, y, 37, 2, color);
            p.Box(x - 9, y - 2, 22, 2, color);
            p.Box(x - 6, y - 5, 10, 4, color);
            p.Box(x + 22, y, 7, 1, color);
        }

        private void Peak(int x, int y, uint face, uint shadow)
        {
            for (int i = 0; i < 57 - y; i++)
            {
                int r = i + i / 3;
                bool snow = id != 4 && i <= 7;
                p.Box(x - r, y + i, 2 * r + 1, 1, snow ? 0xb6dded : shadow);
                p.Box(x - r, y + i, r + i / 4 - i % 3 + 1, 1, snow ? 0xfffbed : face);
                if (i == 8 && id != 4)
                    for (int a = -8; a <= 8; a += 3) p.Box(x + a, y + i, 2, rng.Next(1, 4), a < 0 ? Cream : 0xb6dded);
            }
        }

        private void Ridge(int line, uint color)
        {
            for (int x = 0; x < W; x += 2)
            {
                int y = line + (int)(Math.Sin(x * .052 + id) * 5 + Math.Cos(x * .11) * 3) + rng.Next(3);
                p.Box(x, y, 2, H - y, color);
            }
        }

        private void Town(uint wall, uint light)
        {
            for (int x = 0; x < W; x += 11)
            {
                int y = rng.Next(26, 44);
                p.Box(x, y, 10, 61 - y, wall);
                for (int j = y + 2; j < 53; j += 5)
                    p.Box(x + (j % 2 == 0 ? 2 : 5), j, 3, 2, light);
            }
        }

        private void Ground(uint top, uint bottom)
        {
            p.Box(0, 51, W, H - 51, top);
            p.Box(0, 66, W, H - 66, bottom);
            for (int i = 0; i < 150; i++) p.Box(rng.Next(W), rng.Next(51, H), rng.Next(1, 7), 1, i % 2 == 0 ? top : bottom);
        }

        private void Water(uint top, uint bottom, uint glint)
        {
            p.Box(0, 45, W, H - 45, top);
            p.Box(0, 61, W, H - 61, bottom);
            for (int i = 0; i < 120; i++) p.Box(rng.Next(W), rng.Next(46, H), rng.Next(2, 11), 1, i % 3 == 0 ? glint : top);
        }

        private void Blossom(int x, int y)
        {
            p.Box(x - 3, y, 6, 70 - y, 0x693b51);
            for (int i = 0; i < 20; i++)
            {
                int a = x + rng.Next(-12, 13), b = y + rng.Next(-7, 7);
                p.Disc(a, b, 8, 0xb94969);
                p.Disc(a, b - 3, 7, 0xfa849c);
                p.Box(a - 4, b - 9, 7, 2, 0xffcabb);
            }
        }

        private void Firework(int x, int y, int size, uint color)
        {
            for (int i = 0; i < 16; i++)
            {
                double angle = i * Math.PI / 8;
                for (int r = 3; r < size; r++)
                    if (r < size - 4 || r == size - 1)
                        p.Dot(x + (int)Math.Round(Math.Cos(angle) * r), y + (int)Math.Round(Math.Sin(angle) * r),
                            r % 5 == 0 ? Cream : color);
            }
        }
    }
}
