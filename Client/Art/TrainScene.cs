using SkiaSharp;

namespace Hola.Train;

internal sealed class TrainScene : IDisposable
{
    private readonly SKPaint _ink = new() { FilterQuality = SKFilterQuality.None, IsAntialias = false };
    private readonly Dictionary<(int Model, int Fill), SKImage> _vehicles = [];
    private readonly Dictionary<(int City, bool Station), (CityView View, SKImage Sprite)> _towns = [];
    private readonly SKPaint _mist = new() { FilterQuality = SKFilterQuality.None };
    private readonly List<SKImage> _layers = [];
    private bool _night;
    private bool _disposed;

    public static float Scale(float width, float height)
    {
        if (width <= 0 || height <= 0) return 1;
        float targetHeight = Math.Clamp(147 - (width / height - 3.4f) * 7, 133, 147);
        // Protect a complete starter train in narrow windows and keep the horizon on screen
        // in portrait layouts. Wider layouts crop a little of the sky instead of shrinking the cab.
        return Math.Clamp(width / 383, height / 196, height / targetHeight);
    }

    private static float Head(float span) => MathF.Round(Math.Min(Math.Max(310, span * .754f), span - 34));

    public static float MaxCamera(float width, float height, int level, int[] cars)
    {
        if (width <= 0 || height <= 0) return 0;
        float span = width / Scale(width, height);
        float left = Head(span) - RollingStock.Length(level, cars);
        return left >= 10 ? 0 : span * .12f - left;
    }

    public void Draw(SKCanvas canvas, float width, float height, double time, double distance,
        float motion, int city, int level, int[] cars, bool night, double stationOffset = 0,
        int destination = -1, float camera = 0, float footer = 0, SceneDetails world = default)
    {
        if (_disposed || width <= 0 || height <= 0) return;
        if (_layers.Count == 0 || _night != night) BuildLayers(night);
        height = Math.Max(1, height - footer);
        float scale = Scale(width, height);
        camera = Math.Clamp(camera, 0, MaxCamera(width, height, level, cars));
        float span = width / scale;
        int saved = canvas.Save();
        canvas.ClipRect(SKRect.Create(width, height + footer));
        float top = (height - 147 * scale) * .55f;
        if (top > 0) Rect(canvas, 0, 0, width, top + 1, night ? 0x15244eu : 0x63c8e3);
        canvas.Translate(0, top);
        canvas.Scale(scale);
        float sun = span * .81f;
        double travel = distance * 78 - camera;
        Repeat(canvas, _layers[0], span, 0, 0);
        canvas.DrawImage(_layers[7], sun - 44, -21);
        Repeat(canvas, _layers[1], span, time * 1.3 + travel * .009 + 48, 0);
        Birds(canvas, span, time, distance);
        Repeat(canvas, _layers[2], span, travel * .027, 0);
        Repeat(canvas, _layers[3], span, travel * .067, 0);
        Reflections(canvas, sun, time);
        float ship = span * .9f - (float)((travel * .13 + time * 2.2) % 570);
        while (ship > 0) ship -= 570;
        for (; ship < span; ship += 570)
            canvas.DrawImage(_layers[4], ship, 62 + (float)Math.Sin(time * 1.9));
        // Fade into the open water behind the platform so two complete
        // districts never occupy the same skyline while stopped.
        float reveal = Math.Clamp(((float)Math.Abs(stationOffset) - .35f) * 2, 0, 1);
        if (reveal > 0)
            Islands(canvas, span, travel, time, destination, world, (byte)(255 * reveal * reveal * (3 - 2 * reveal)));
        Repeat(canvas, _layers[9], span, travel + 66, 40);

        if (Math.Abs(stationOffset) < 1)
        {
            var station = Town(city, world.City(city), station: true);
            float t = (float)stationOffset;
            // Keep the station and signal coupled until both are outside the viewport.
            float slide = t * Math.Abs(t) * (span + 14 + (t < 0 ? camera : 0)) + camera;
            float start = Math.Max(-22, span * .15f - 74);
            canvas.DrawImage(station, start + slide, 0);
            Passengers(canvas, start + slide, time, motion);
            if (city is 1 or 6) Mill(canvas, start + slide + 141, 44, time, city == 6);
            float signal = Math.Min(span * .87f, span - 34) + slide;
            float departure = t < 0 ? motion : 0;
            Signal(canvas, signal, departure);
            Dispatch(canvas, signal + 19, time, departure);
        }
        Repeat(canvas, _layers[5], span, travel, Lakeside.Rails);
        float head = Head(span) + camera;
        int frontWidth = RollingStock.Width(-1, level);
        float frontX = head - frontWidth;
        float x = frontX;
        int y = Lakeside.Rails - RollingStock.Height;
        for (int i = 0; i < cars.Length && x > 0; i++)
        {
            var image = Vehicle(cars[i], level, world.Load(i));
            Rect(canvas, x - RollingStock.Gap - 1, y + 39, RollingStock.Gap + 1, 3, RollingStock.Ink);
            x -= image.Width + RollingStock.Gap;
            canvas.DrawImage(image, x, y);
        }
        canvas.DrawImage(Vehicle(-1, level), frontX, y);
        if (level < 2)
        {
            Pistons(canvas, frontX + RollingStock.Cab, y, distance * 78 / 8);
            Steam(canvas, frontX + RollingStock.Funnel, y + 1, time, motion);
        }
        if (night) canvas.DrawImage(_layers[8], frontX + frontWidth - 11, y + (level < 2 ? 10 : 19));
        Repeat(canvas, _layers[6], span, travel * 1.36 + 28, 122);
        if (footer > 0)
        {
            float bank = Math.Max(128, (height - top) / scale - 20);
            Repeat(canvas, _layers[12], span, travel * 1.53, bank);
        }
        canvas.RestoreToCount(saved);
    }

    public static void DrawVehicle(SKCanvas canvas, float width, float height, int type, int level = 0)
    {
        int w = RollingStock.Width(type, level);
        float scale = Math.Min(width / w, height / RollingStock.Height);
        int saved = canvas.Save();
        canvas.Translate((width - w * scale) / 2, (height - RollingStock.Height * scale) / 2);
        canvas.Scale(scale);
        using var p = new PixelArt(canvas);
        RollingStock.PaintParked(p, type, level);
        canvas.RestoreToCount(saved);
    }

    // Keep the closures that bake pixel art off the per-frame cache hit path.
    private SKImage BuildTown(int city, CityView view, bool station) => station
        ? PixelArt.Sprite(Wayside.Width, 156, _night, p => Lakeside.Station(p, city, view))
        : PixelArt.Sprite(Wayside.Width, 120, _night, p => Wayside.Island(p, city, view));
    private SKImage BuildVehicle(int type, int level, int fill) =>
        PixelArt.Sprite(RollingStock.Width(type, level), RollingStock.Height, _night, p => RollingStock.Paint(p, type, level, fill));

    private SKImage Town(int city, CityView view, bool station)
    {
        var key = (city, station);
        if (_towns.TryGetValue(key, out var cached) && cached.View == view) return cached.Sprite;
        var sprite = BuildTown(city, view, station);
        _towns[key] = (view, sprite);
        cached.Sprite?.Dispose();
        return sprite;
    }

    private SKImage Vehicle(int type, int level, int fill = 0)
    {
        var key = (type < 0 ? -level - 1 : type, fill);
        if (_vehicles.TryGetValue(key, out var sprite)) return sprite;
        return _vehicles[key] = BuildVehicle(type, level, fill);
    }

    private static void Repeat(SKCanvas canvas, SKImage tile, float width, double offset, float y)
    {
        float start = -(float)(offset % tile.Width);
        if (start > 0) start -= tile.Width;
        for (float x = start; x < width; x += tile.Width) canvas.DrawImage(tile, x, y);
    }

    private void BuildLayers(bool night)
    {
        ReleaseImages();
        _night = night;
        void Add(int h, Action<PixelArt> draw) => _layers.Add(PixelArt.Sprite(Lakeside.Tile, h, night, draw));
        Add(230, p => Lakeside.Sky(p, night));
        Add(42, Lakeside.Clouds);
        Add(80, Lakeside.Mountains);
        Add(142, Lakeside.Hills);
        _layers.Add(PixelArt.Sprite(31, 33, night, Wayside.Boat));
        Add(55, Lakeside.Bridge);
        Add(60, Lakeside.Verge);
        _layers.Add(Celestial(night));
        _layers.Add(Headlight());
        _layers.Add(PixelArt.Sprite(1024, 72, night, Wayside.Track));
        _layers.Add(PixelArt.Sprite(24, 21, night, Wayside.Puff));
        _layers.Add(PixelArt.Sprite(12, 20, night, Wayside.Conductor));
        Add(160, Meadow);
    }

    private static void Meadow(PixelArt pen)
    {
        var rng = new Random(335);
        for (int x = 0; x < Lakeside.Tile; x += 2)
        {
            int y = 13 + (int)(3 * Math.Sin(x * .04) + 3 * Math.Cos(x * .12)) + rng.Next(2);
            pen.Box(x,y,2,160 - y,pen.Shade(0x194340,0x0e1c2e));
            pen.Box(x,y,2,9,pen.Shade(0x638f39,0x284460));
            pen.Box(x,y,2,rng.Next(1,4),pen.Shade(0xb2ca4e,0x3f6993));
            pen.Box(x,y+6+rng.Next(4),2,9,pen.Shade(0x337147,0x163145));
            pen.Box(x,y+12+rng.Next(3),2,rng.Next(6,11),pen.Shade(0x215747,0x14283e));
            if (rng.Next(8) == 0)
            {
                pen.Box(x-1,y-4,1,7,pen.Shade(0x426729,0x1f354e));
                pen.Box(x-3,y-2,2,1,pen.Shade(0x9acf52,0x488099));
                pen.Disc(x-1,y-5,1,rng.Next(2)==0 ? 0xffbb45u : 0xffefc5u);
            }
            for (int z = y+18;z < 100;z+=rng.Next(7,14))
            {
                pen.Box(x,z,2,2,pen.Shade(0x25504a,0x162638));
                if (x % 11 == 0) pen.Box(x-2,z-1,2,2,pen.Shade(0x387259,0x235368));
            }
        }
    }

    private static SKImage Celestial(bool night)
    {
        using var bitmap = new SKBitmap(88, 88);
        using var g = new SKCanvas(bitmap);
        using var shader = SKShader.CreateRadialGradient(new SKPoint(44,44), 44,
            [new SKColor(night ? 0xaa96ecff : 0xffffdc6c), SKColors.Transparent], SKShaderTileMode.Clamp);
        using var glow = new SKPaint { Shader = shader };
        g.Clear(SKColors.Transparent);
        g.DrawPaint(glow);
        using var p = new PixelArt(g, night);
        p.Disc(44, 44, 16, p.Shade(0xffe182, 0x96e2f9));
        p.Disc(44, 44, 14, p.Shade(0xffffd6, 0xebfcff));
        if (night)
        {
            p.Disc(48, 37, 3, 0xcdeef9);
            p.Disc(52, 44, 2, 0xd7f4ff);
            p.Disc(38, 49, 4, 0xd7f4ff);
        }
        bitmap.SetImmutable();
        return SKImage.FromBitmap(bitmap);
    }

    private static SKImage Headlight()
    {
        using var bitmap = new SKBitmap(94, 45);
        using var g = new SKCanvas(bitmap);
        using var ink = new SKPaint();
        g.Clear(SKColors.Transparent);
        for (int i = 0; i < bitmap.Width; i++)
        {
            ink.Color = new SKColor(255, 236, 142, (byte)(109 - i * 109 / bitmap.Width));
            g.DrawRect(i, 10 - i / 10, 1, 5 + i / 3, ink);
        }
        bitmap.SetImmutable();
        return SKImage.FromBitmap(bitmap);
    }

    private void Rect(SKCanvas canvas, float x, float y, float w, float h, uint rgb, byte opacity = 255)
    {
        _ink.Color = new SKColor((uint)opacity << 24 | rgb);
        canvas.DrawRect(x, y, w, h, _ink);
    }

    private void Birds(SKCanvas g, float span, double time, double distance)
    {
        float x = (float)(span * .52 - ((time * 3 + distance * 10 + span * .55) % (span + 60)) + span * .55);
        for (int i = 0; i < 4; i++)
        {
            float a = x + i * 12, y = 10 + i % 2 * 6 + (float)Math.Sin(time * 1.1 + i * 2) * 3;
            int dy = (int)Math.Round(Math.Sin(time * 4 + i));
            uint color = _night ? 0x9fafccu : 0x315c64;
            Rect(g, a, y, 2, 1, color);
            Rect(g, a - 2, y - 1, 2, 1, color);
            Rect(g, a + 2, y - 1, 2, 1, color);
            Rect(g, a - 4, y - 1 - dy, 2, 1, color);
            Rect(g, a + 4, y - 1 - dy, 2, 1, color);
        }
    }

    private void Reflections(SKCanvas canvas, float sun, double time)
    {
        for (int i = 0; i < 25; i++)
        {
            float x = sun + (i * 53 % 77 - 38) + (float)Math.Sin(time * 1.75 + i) * 4;
            int y = Lakeside.Horizon + i * 13 % 69;
            int length = 10 + (int)(7 * Math.Cos(time * 1.42 + i));
            Rect(canvas, x, y, length, 1, _night ? 0x96c3dfu : 0xfff7bc);
        }
    }

    private void Passengers(SKCanvas g, float start, double time, float motion)
    {
        for (int i = 0; i < 3; i++)
        {
            float x = start + (i == 0 ? 44 : 43 + i * 34) + (float)Math.Sin(time * .76 + i * 1.5) * (i == 1 ? 6 : 2);
            int y = 86 + (i % 2);
            Rect(g, x, y, 5, 5, 0x5a3930);
            Rect(g, x + 2, y + 2, 3, 3, 0xffb778);
            Rect(g, x, y + 5, 5, 5, i == 1 ? 0x297480u : 0xb34234);
            Rect(g, x, y + 10, 2, 2, RollingStock.Ink);
            Rect(g, x + 3, y + 10, 2, 2, RollingStock.Ink);
            if (motion > 0 && i == 0)
                Rect(g, x + 5, y + 4 + (float)Math.Sin(time * 7), 2, 3, 0xffbd82);
            else
                Rect(g, x + 5, y + 8, 3, 4, 0x704431);
        }
    }

    private void Islands(SKCanvas g, float span, double travel, double time, int destination,
        SceneDetails world, byte opacity)
    {
        const int interval = 390;
        _mist.Color = SKColors.White.WithAlpha(opacity);
        double road = travel * .38 + 196;
        long first = (long)Math.Floor(road / interval);
        for (long i = first; i * interval - road < span; i++)
        {
            float x = (float)(i * interval - road);
            if (x < -Wayside.Width) continue;
            int kind = (i & 1) == 0 || destination < 0 ? world.Origin : destination;
            var island = Town(kind, world.City(kind), station: false);
            g.DrawImage(island, x, 0, _mist);
            if (kind is 1 or 6) Mill(g, x + 141, 44, time, kind == 6, opacity);
        }
    }

    private void Mill(SKCanvas g, float x, float y, double time, bool turbine, byte opacity = 255)
    {
        int count = turbine ? 3 : 4;
        for (int i = 0; i < count; i++)
        {
            float angle = (float)(time * (turbine ? 1 : .6) + Math.Tau * i / count);
            float dx = MathF.Cos(angle), dy = MathF.Sin(angle);
            if (!turbine)
                for (int d = 8; d < 23; d++)
                    Rect(g, x + dx * d - 2, y + dy * d - 2, 5, 5, 0x844535, opacity);
            for (int d = 2; d < 23; d++)
            {
                int width = d > 8 && !turbine ? 3 : 2;
                Rect(g, x + dx * d - 1, y + dy * d - 1, width, width, _night ? 0x9cb9d1u : 0xffefc3, opacity);
            }
        }
        Rect(g, x - 2, y - 2, 5, 5, RollingStock.Ink, opacity);
        Rect(g, x - 1, y - 1, 3, 3, RollingStock.Brass, opacity);
    }

    private void Signal(SKCanvas g, float x, float motion)
    {
        Rect(g, x, 64, 4, 48, RollingStock.Ink);
        Rect(g, x + 1, 75, 2, 36, 0xffedbd);
        for (int i = 0; i < 3; i++) Rect(g, x + 1, 81 + i * 10, 2, 5, 0xe84e37);
        Rect(g, x - 4, 60, 12, 20, RollingStock.Ink);
        Rect(g, x - 2, 58, 8, 3, RollingStock.Ink);
        Rect(g, x - 1, 62, 6, 6, motion < .01 ? 0xf55132u : 0x6e4141);
        Rect(g, x - 1, 71, 6, 6, motion < .01 ? 0x244c41u : 0x3be392);
        Rect(g, x, motion < .01 ? 63 : 72, 2, 2, 0xfff3ba);
        Rect(g, x - 2, 108, 8, 4, RollingStock.Ink);
    }

    private void Dispatch(SKCanvas g, float x, double time, float departure)
    {
        // The guard stands on the far side of the track so the train passes in front.
        Rect(g, x - 23, 109, 38, 3, RollingStock.Ink);
        Rect(g, x - 23, 109, 38, 1, _night ? 0xae7a56u : 0xffce76);
        g.DrawImage(_layers[11], x - 3, 89);
        float lift = Math.Min(1, departure * 6);
        float sway = (float)Math.Sin(time * 8);
        float hand = 101 - lift * (5 + 2 * sway);
        for (int i = 0; i < 5; i++)
            Rect(g, x - i, 98 + (hand - 98) * i / 4, 2, 3, 0x243451);
        Rect(g, x - 4, hand - 8, 1, 12, 0x614137);
        Rect(g, x - 5, hand, 3, 3, 0xfff5cc);
        for (int i = 1; i <= 9; i++)
        {
            float edge = hand - 8 + (float)Math.Sin(time * 4 + i * .54) * (.65f + lift * .6f);
            Rect(g, x - 4 - i, edge, 1, 6, departure > 0 ? 0x008259u : 0x9e2432);
            Rect(g, x - 4 - i, edge, 1, 5, departure > 0 ? 0x28da80u : 0xf2482f);
            Rect(g, x - 4 - i, edge, 1, 1, departure > 0 ? 0xa7ef88u : 0xffb556);
        }
    }

    private void Pistons(SKCanvas g, float x, int y, double phase)
    {
        // Rail travel equals radius × angle. The connecting rod shares the same crank offset.
        float offset = (float)Math.Cos(phase) * 3.8f;
        float rise = (float)Math.Sin(phase) * 3.8f;
        float top = y + 41 + rise;
        for (int i = 0; i < 3; i++)
        {
            float hub = x + 9 + i * 18;
            Rect(g, hub - 3, y + 37, 7, 9, 0x532c30);
            Rect(g, hub - 4, y + 38, 9, 7, 0x532c30);
            Rect(g, hub + offset - 1, top - 1, 3, 3, 0xdc482d);
            Rect(g, hub - offset - 1, y + 40 - rise, 3, 3, 0xfb6834);
            Rect(g, hub + rise - 1, y + 40 - offset, 3, 3, 0xd74d2a);
            Rect(g, hub - rise - 1, y + 40 + offset, 3, 3, 0xd74d2a);
            Rect(g, hub - 1, y + 40, 3, 3, 0xedab5b);
        }
        Rect(g, x + 57, y + 37, 11, 5, RollingStock.Ink);
        Rect(g, x + 58, y + 38, 9, 2, 0xa45632);
        Rect(g, x + 58, y + 38, 9, 1, RollingStock.Brass);
        for (int i = 0; i < 9; i++)
        {
            float k = i / 9f;
            Rect(g, x + 45 + offset * (1 - k) + 13 * k, top - 1 - (rise + 2) * k, 3, 2, 0xdaa05b);
        }
        Rect(g, x + 8 + offset, top, 39, 2, 0x573629);
        Rect(g, x + 8 + offset, top - 1, 39, 2, RollingStock.Brass);
        for (int i = 0; i < 3; i++)
            Rect(g, x + 8 + offset + i * 18, top - 1, 3, 3, RollingStock.Light);
    }

    private void Steam(SKCanvas g, float x, int y, double time, float motion)
    {
        // Emission is sampled analytically: no simulation clock or particles survive a frame.
        for (int i = 0; i < 23; i++)
        {
            float t = (float)((time * .44 + i / 23d) % 1);
            float spread = t * (.65f + .35f * t);
            float u = x - spread * (30 + motion * 97) + (float)Math.Sin(time * 2 + i * 2.1) * t * 4;
            float v = y - t * (1.74f - .74f * t) * (52 - motion * 15) - 1 - (float)Math.Sin(i * 2 + time) * t * 5;
            float r = 4 + (6 + i % 5) * MathF.Sqrt(t) + motion * 1.5f;
            float fade = Math.Min(1, t * 22) * (1 - t * t) * (1 - t * t);
            _mist.Color = SKColors.White.WithAlpha((byte)(245 * fade));
            g.DrawImage(_layers[10], SKRect.Create(u - r, v - r, r * 2, r * 1.8f), _mist);
            if (i % 5 == 0)
                g.DrawImage(_layers[10], SKRect.Create(u + r * t * 2, v - r * (1 + t), r * t, r * t), _mist);
        }
        Rect(g, x - 3, y - 4, 7, 4, _night ? 0xd5e3eeu : 0xfff8dc);
    }

    private void ReleaseImages()
    {
        foreach (var layer in _layers) layer.Dispose();
        foreach (var town in _towns.Values) town.Sprite.Dispose();
        foreach (var image in _vehicles.Values) image.Dispose();
        _layers.Clear();
        _vehicles.Clear();
        _towns.Clear();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        ReleaseImages();
        _ink.Dispose();
        _mist.Dispose();
    }
}
