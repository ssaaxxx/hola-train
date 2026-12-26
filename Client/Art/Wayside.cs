namespace Hola.Train;

internal static class Wayside
{
    public const int Width = 222;

    internal static void Conductor(PixelArt p)
    {
        const uint navy = 0x243451;
        const uint coat = 0x31547a;
        const uint brass = RollingStock.Brass;
        p.Box(4, 13, 7, 6, navy);
        p.Box(7, 16, 1, 3, coat);
        p.Box(3, 18, 4, 2, RollingStock.Ink);
        p.Box(8, 18, 4, 2, RollingStock.Ink);
        p.Box(3, 8, 9, 7, navy);
        p.Box(4, 9, 5, 5, coat);
        p.Box(5, 9, 3, 2, 0xfff4cc);
        p.Box(6, 10, 1, 3, 0xc64034);
        p.Dot(8, 11, brass);
        p.Dot(8, 13, brass);
        p.Box(10, 12, 2, 1, brass);
        p.Box(10, 13, 2, 2, RollingStock.Light);
        p.Box(3, 2, 8, 6, 0x543632);
        p.Box(3, 4, 6, 4, 0xffb670);
        p.Box(4, 8, 5, 1, 0xed9754);
        p.Box(3, 4, 5, 2, 0xffdc8f);
        p.Box(4, 5, 1, 2, RollingStock.Ink);
        p.Box(6, 6, 2, 1, 0xed7854);
        p.Box(2, 0, 10, 3, navy);
        p.Box(3, 0, 7, 1, 0x5a7c92);
        p.Box(2, 2, 9, 1, 0xd54930);
        p.Box(0, 3, 11, 1, RollingStock.Ink);
        p.Box(4, 1, 2, 2, brass);
    }

    internal static void Boat(PixelArt p)
    {
        uint line = p.Shade(0x465452u, 0x162c4c);
        p.Box(14, 0, 1, 25, line);
        p.Box(15, 1, 7, 2, 0xe84935);
        p.Box(15, 3, 4, 1, 0xe84935);
        for (int i = 0; i < 9; i++)
        {
            p.Box(12 - i, 4 + i * 2, i + 2, 2, p.Shade(0xfffbe0u, 0xadd3e5));
            p.Box(16, 4 + i * 2, i + 1, 2, p.Shade(0xffc378u, 0x819ec3));
        }
        p.Box(6, 15, 8, 3, p.Shade(0xf07457u, 0x905869));
        p.Box(0, 23, 30, 2, line);
        p.Box(2, 25, 25, 2, line);
        p.Box(1, 23, 28, 1, 0xd4754e);
        p.Box(3, 27, 20, 1, p.Shade(0xe6f8cbu, 0x92bace));
        p.Box(10, 29, 12, 1, p.Shade(0xa2dccau, 0x638cb4));
        p.Box(6, 31, 11, 1, p.Shade(0x87c6bcu, 0x4f7195));
    }

    public static void Island(PixelArt p, int city, CityView view)
    {
        bool grain = city is 1 or 6;
        bool cliffs = city is 5 or 7 or 10;
        uint grass = p.Shade(grain ? 0xd79042u : cliffs ? 0x6f9381u : 0x478d5cu, 0x193e5e);
        uint edge = p.Shade(grain ? 0xffc745u : cliffs ? 0xaec2a2u : 0x7eb455u, 0x346187);
        uint glint = p.Shade(grain ? 0xffed8du : city == 10 ? 0xe2f6eau : 0xafce63u, 0x4c76a0);
        var rng = new Random(831 + city);
        for (int j = 0; j < 9; j++)
        {
            int x = 24 + j * 10;
            int height = city is 0 or 7 or 10 ? rng.Next(36, 78) : rng.Next(21, 40);
            if (grain) height -= 6;
            Lakeside.Pine(p, x, 93, height);
        }
        Lakeside.LocalScenery(p, city);
        if (city != 3 && city != 9) Lakeside.Pine(p, 173, 94, rng.Next(35, 58));
        District(p, city, view);
        if (city is 1 or 2 or 3 or 4 or 6 or 9 or 11)
        {
            Cottage(p, 72, 80, true);
            Cottage(p, 93, 78, false);
        }
        for (int x = 0; x < Width; x += 2)
        {
            double f = x / (double)Width;
            int h = (int)((cliffs ? 30 : 19) * Math.Sin(Math.PI * f)
                + 3 * Math.Sin(f * 21) + 2 * Math.Sin(f * 14)) + 2;
            h = Math.Max(3, h + rng.Next(2));
            int y = 99 - h;
            p.Box(x, y, 2, h, grass);
            p.Box(x, y, 2, 1 + h / 3, edge);
            p.Box(x, y, 2, rng.Next(1, 4), glint);
            if (grain && h > 10)
            {
                p.Box(x, y - rng.Next(3), 1, 5, p.Shade(0xffd35c, 0x648094));
                p.Box(x, y + 9, 2, rng.Next(1, 4), edge);
            }
            if (cliffs && h > 14)
            {
                p.Box(x, y + h / 2, 2, h / 3, p.Shade(0x466e68u, 0x23445e));
                if (x % 8 < 6) p.Box(x, y + h / 2, 2, 5, grass);
            }
            p.Box(x, 99, 2, h / 2 + rng.Next(5), p.Shade(0x418d84u, 0x163859));
        }
        p.Box(0, 97, Width, 2, p.Shade(0x265f5au, 0x162d44));
        p.Box(0, 99, Width, 1, p.Shade(0xa5d791u, 0x4a6a88));
        for (int i = 0; i < 13; i++)
            p.Box(rng.Next(8, Width - 20), rng.Next(101, 114), rng.Next(5, 15), 1, p.Shade(0x77beacu, 0x2e5079));
    }

    // Build these details into both cached views, with the skyline high
    // enough to read over a double-decker when all couplers are occupied.
    internal static void District(PixelArt p, int city, CityView view)
    {
        if (view.Level < 2) return;
        uint stone = p.Shade(0x566f65, 0x203851);
        uint rim = p.Shade(0x9eae78, 0x446486);
        uint grass = p.Shade(city == 10 ? 0xe8fff7u : 0x81b460, 0x5885ab);
        for (int i = 0; i < 7; i++)
        {
            int x = 151 + i * 10;
            int top = 69 + Math.Abs(i - 3) * 5;
            p.Box(x, top, 10, 99 - top, stone);
            p.Box(x, top, 10, 6, grass);
            p.Box(x, top + 6, 6, 8, rim);
        }
        if (view.Level < 4)
        {
            Cottage(p, 178, 70, city % 2 == 0);
            Cottage(p, 199, 73, city % 2 != 0);
        }
        if (view.Level < 3) return;

        // The station quarter climbs the hill as new streets fill in.
        for (int i = 0; i < 3; i++)
        {
            int x = 40 + i * 24;
            int top = 45 - (city + i) % 3 * 8 - (city is 2 or 8 ? 8 : 0);
            p.Box(x - 8, top, 17, 96 - top, stone);
            p.Box(x - 7, top, 14, 94 - top, i == 1 ? p.Shade(0xc58567, 0x643b53) : rim);
            for (int y = top + 10; y < 77; y += 8)
                for (int j = -5; j <= 4; j += 4)
                    p.Box(x + j, y, 2, 4, p.Shade(0x485959, 0xffc958));
            Cottage(p, x, top + 5, (i + city) % 3 == 1);
        }
        if (view.Level < 4) return;

        const uint ink = RollingStock.Ink;
        for (int i = 0; i < 3; i++)
        {
            int x = 166 + i * 16;
            p.Box(x, 60, 14, 18, stone);
            p.Disc(x + 6, 70, 6, ink);
            p.Box(x + 1, 70, 11, 8, ink);
            p.Disc(x + 6, 71, 4, rim);
            p.Box(x + 3, 71, 7, 7, rim);
            p.Box(x, 60, 2, 19, grass);
        }
        p.Box(164, 58, 51, 5, ink);
        p.Box(165, 59, 49, 2, rim);
        if (!view.Built)
        {
            for (int x = 171; x <= 191; x += 20)
            {
                p.Box(x, 46, 17, 12, ink);
                p.Box(x + 2, 49, 13, 8, p.Shade(0x86503a, 0x7e4742));
                p.Box(x + 2, 55, 13, 2, 0xffc456);
                for (int i = 0; i < 6; i++)
                {
                    uint awning = i % 2 == 0 ? 0xffe58eu : x == 171 ? 0xe35134u : 0x3d9c89;
                    p.Box(x + i * 3, 45, 3, 4, awning);
                    p.Disc(x + 1 + i * 3, 49, 1, awning);
                }
            }
        }
        if (view.Level < 5) return;

        if (view.Built)
            p.Stamp(165, 14, pen => CityArt.Landmark(pen, city));

        // Lanterns and strings of flags mark the level-five plaza.
        for (int x = 165; x <= 213; x += 48)
        {
            p.Box(x, 28, 2, 31, ink);
            p.Box(x - 2, 25, 6, 8, ink);
            p.Box(x - 1, 26, 4, 6, 0xffb643);
            p.Box(x, 26, 2, 4, 0xfffac2);
        }
        for (int i = 0; i < 48; i++)
        {
            int y = (view.Built ? 56 : 30) + (24 - Math.Abs(24 - i)) / 3;
            p.Dot(166 + i, y, ink);
            if (i % 6 != 2) continue;
            uint color = (i / 6 % 3) switch { 0 => 0xf15035u, 1 => 0x62dec6u, _ => 0xffdb58u };
            p.Box(165 + i, y + 1, 4, 2, color);
            p.Box(166 + i, y + 3, 2, 2, color);
        }
    }

    private static void Cottage(PixelArt p, int x, int y, bool barn)
    {
        var shade = p.Shade(0x663e36u, 0x162639);
        var red = p.Shade(0xb7473au, 0x76364a);
        p.Box(x - 8, y - 13, 17, 18, shade);
        p.Box(x - 7, y - 12, 15, 17, barn ? red : p.Shade(0xffdd97u, 0x765364));
        p.Box(x - 6, y - 21, 3, 7, shade);
        p.Box(x - 10, y - 14, 21, 3, shade);
        for (int i = 0; i < 4; i++)
        {
            int w = 4 + 2 * i;
            p.Box(x - w, y - 20 + 2 * i, w * 2 + 1, 2, barn ? p.Shade(0x215353u, 0x243152) : red);
        }
        for (int i = 0; i < 2; i++)
        {
            p.Box(x - 5 + 6 * i, y - 9, 4, 5, shade);
            p.Box(x - 4 + 6 * i, y - 8, 2, 3, 0xffcf7c);
        }
    }

    public static void Track(PixelArt p)
    {
        uint post = p.Shade(0x504339u, 0x14223a);
        uint edge = p.Shade(0x8b6741u, 0x28435b);
        uint glass = p.Shade(0xc1e6bbu, 0x71b3c5);
        p.Box(16, 7, 5, 65, post);
        p.Box(19, 8, 1, 60, edge);
        p.Box(14, 63, 9, 9, post);
        p.Box(15, 65, 7, 2, 0xc57641);
        for (int j = 0; j < 2; j++)
        {
            int y = 8 + 12 * j;
            p.Box(2, y, 33, 3, post);
            p.Box(2, y, 33, 1, edge);
            for (int i = 0; i < 4; i++)
            {
                int x = 3 + i * 9;
                p.Box(x, y - 6, 4, 6, post);
                p.Box(x + 1, y - 5, 2, 3, glass);
            }
        }
        p.Slash(6, 22, 10, 1, post, 2);
        p.Slash(29, 22, 10, -1, post, 2);
        p.Box(218, 57, 4, 15, post);
        p.Box(211, 50, 18, 11, post);
        p.Box(212, 51, 16, 9, 0xffefc5);
        for (int i = 0; i < 2; i++)
        {
            p.Slash(215 + i * 5, 52, 4, 1, 0xc14337u, 3);
            p.Slash(218 + i * 5, 55, 4, -1, 0xc14337u, 3);
        }
    }

    public static void Puff(PixelArt p)
    {
        uint shade = p.Shade(0xdce7d2u, 0x99afce);
        uint vapor = p.Shade(0xfff9dfu, 0xc5dbeb);
        p.Disc(7, 11, 6, shade);
        p.Disc(13, 12, 7, shade);
        p.Disc(17, 12, 5, shade);
        p.Disc(7, 10, 6, vapor);
        p.Disc(12, 8, 6, vapor);
        p.Disc(17, 10, 5, vapor);
        p.Disc(10, 6, 3, p.Shade(0xfffdf0u, 0xdce9ea));
    }
}
