namespace Hola.Train;

internal static class Lakeside
{
    internal const int Horizon = 79;
    internal const int Rails = 112;
    internal const int Tile = 840;

    internal static void Sky(PixelArt p, bool night)
    {
        static uint Mix(uint a, uint b, float ratio)
        {
            uint Channel(int bit)
            {
                var from = (a >> bit) & 255;
                var to = (b >> bit) & 255;
                return (uint)(from * (1 - ratio) + to * ratio) << bit;
            }
            return Channel(16) | Channel(8) | Channel(0);
        }
        for (int y = 0; y < 230; y++)
        {
            uint c = y switch
            {
                < 60 => Mix(p.Shade(0x63c8e3, 0x15244e), p.Shade(0xfff1bb, 0x585689), y / 59f),
                < Horizon => p.Shade(0xffefb9, 0x756a8c),
                _ => Mix(p.Shade(0xa1e5d6, 0x406493), p.Shade(0x238c97, 0x152d50), Math.Min(1, (y - Horizon) / 72f))
            };
            p.Box(0, y, Tile, 1, c);
        }
        if (!night) return;
        var rng = new Random(544);
        for (int i = 0; i < 250; i++) p.Dot(rng.Next(Tile), rng.Next(64), i % 7 == 0 ? 0xffedbfu : 0x8397ca);
    }

    internal static void Clouds(PixelArt p)
    {
        var rng = new Random(12);
        uint baseColor = p.Shade(0xffe9b8, 0x44477b);
        uint sunlit = p.Shade(0xfffce2, 0x646391);
        for (int i = 0; i < 6; i++)
        {
            int x = 15 + i * 140 + rng.Next(10);
            int y = 21 + rng.Next(11);
            int w = 58 + rng.Next(32);
            for (int j = 0; j < w; j += 2)
            {
                double f = (double)j / w;
                int h = (int)(Math.Sin(Math.PI * f) * (9 + 5 * Math.Sin(13 * f + i) + 2 * Math.Cos(32 * f)));
                h = Math.Max(1, h / 2 * 2);
                p.Box(x + j, y - h, 2, h, sunlit);
                int shadow = Math.Max(1, h / 2 - 1);
                p.Box(x + j, y - shadow, 2, shadow, baseColor);
            }
            p.Box(x - 8, y, w + 12, 1, sunlit);
            p.Box(x + w - 12, y + 3, 24, 1, sunlit);
            p.Box(x + w + 7, y - 6, 13, 1, sunlit);
        }
    }

    internal static void Mountains(PixelArt p)
    {
        const int segment = Tile / 5;
        var rng = new Random(122);
        for (int i = 0; i < 5; i++)
        {
            int peak = 10 + rng.Next(-4, 6);
            int tip = (int)(segment * (i % 2 == 0 ? .64 : .4));
            for (int j = 0; j < segment; j += 2)
            {
                int x = i * segment + j;
                int offset = j - tip;
                double t = offset < 0 ? -offset / (double)tip : offset / (double)(segment - tip);
                int top = peak + (int)((59 - peak) * t + 2.1 * Math.Sin(j * .17 + i) + Math.Sin(j * .51)) + rng.Next(2);
                int shadow = (int)(8 * Math.Sin(.22 * j) + 2 * Math.Cos(.55 * j)) - offset;
                p.Box(x, top, 2, Horizon - top, p.Shade(0x78b6c3, 0x374577));
                if (shadow < 0) p.Box(x, top, 2, Math.Min(65 - top, 1 - shadow), p.Shade(0xaed1bd, 0x465887));
                if (shadow > 0) p.Box(x, top + 3, 2, Math.Min(61 - top, shadow / 2), p.Shade(0x73b0bc, 0x324474));
                int snow = peak + 10 + (int)(3 * Math.Sin(j * .4 + i)) + rng.Next(4) - top;
                if (snow > 0)
                {
                    p.Box(x, top, 2, snow, shadow < 1 ? p.Shade(0xfff8dd, 0xa2b9da) : p.Shade(0xc4e7de, 0x708ebb));
                    if (snow > 2) p.Box(x, top, 2, 2, p.Shade(0xfffaeb, 0xc6cde9));
                }
            }
        }
    }

    internal static void Hills(PixelArt p)
    {
        var rng = new Random(5);
        for (int x = 0; x < Tile; x += 2)
        {
            double angle = Math.Tau * x / Tile;
            int far = (int)(49 + 8 * Math.Sin(4 * angle) - 6 * Math.Cos(7 * angle) + 2 * Math.Sin(21 * angle)) + rng.Next(2);
            int near = (int)(64 + 4 * Math.Cos(5 * angle) - 3 * Math.Sin(8 * angle)) + rng.Next(2);
            p.Box(x, far, 2, Horizon - far, p.Shade(0x559aa0, 0x283968));
            p.Box(x, far + 2, 2, 3 + rng.Next(5), p.Shade(0x5fa5a5, 0x2b3c69));
            p.Box(x, near, 2, Horizon - near, p.Shade(0x367e77, 0x1e345d));
            // Subdued reflection broken up by short horizontal ripples.
            p.Box(x, Horizon, 2, (Horizon - near) / 2 + rng.Next(4), p.Shade(0x6abcd1, 0x304d78));
        }
        for (int x = 0; x < Tile; x += 3)
        {
            int h = rng.Next(4, 18);
            p.Box(x, Horizon - h, 1, h, p.Shade(0x276f69, 0x162d50));
            p.Box(x - 1, Horizon - h + 4, 3, h, p.Shade(0x337866, 0x1f3157));
        }
        for (int i = 0; i < 165; i++)
            p.Box(rng.Next(Tile), Horizon + rng.Next(48), rng.Next(2, 15), 1, i % 3 == 0 ? p.Shade(0x9de2cb, 0x346690) : p.Shade(0x61bdc0, 0x355181));
        for (int i = 0; i < 11; i++)
        {
            int location = i * 75;
            for (int j = 0; j < 5; j++)
            {
                int x = location + rng.Next(48);
                int h = rng.Next(5, 11);
                int y = Horizon - h;
                int w = rng.Next(6, 11);
                p.Box(x, y, w, h, p.Shade(0x9ebc92, 0x293456));
                p.Box(x, y, w / 2, h, p.Shade(0x59968a, 0x1e2845));
                p.Box(x - 1, y, w + 2, 2, p.Shade(0xab7161, 0x312645));
                p.Box(x + 1, y - 2, w - 2, 2, p.Shade(0xc67d5d, 0x574764));
                p.Box(x + 1, y + 3, 2, 2, p.Shade(0xffd67e, 0xffbc73));
            }
        }
        p.Box(0, Horizon - 1, Tile, 1, p.Shade(0xdce498, 0x394b76));
    }

    internal static void Pine(PixelArt p, int x, int y, int height)
    {
        p.Box(x - 1, y - height / 2, 3, height / 2, p.Shade(0x584137, 0x182238));
        uint shade = p.Shade(0x175451, 0x11263e);
        uint leaf = p.Shade(0x288064, 0x16395a);
        uint sun = p.Shade(0x6aab5e, 0x24516a);
        for (int limb = 0; limb < 4; limb++)
        {
            int tip = y - height + limb * height / 7;
            int n = height / 3 + limb * height / 22;
            for (int i = 0; i < n; i += 2)
            {
                int r = 1 + i * 2 / 5;
                p.Box(x - r, tip + i, 2 * r + 1, 2, shade);
                p.Box(x - r / 3, tip + i, r * 4 / 3, 2, leaf);
                if ((i + limb) % 6 < 4) p.Box(x + r / 2, tip + i, 1 + r / 2, 2, sun);
            }
        }
    }

    internal static void Bridge(PixelArt p)
    {
        for (int x = 0; x < Tile; x += 70)
        {
            p.Box(x + 24, 8, 22, 5, p.Shade(0x27444a, 0x19263e));
            p.Box(x + 28, 13, 14, 19, p.Shade(0x24444a, 0x15253b));
            p.Box(x + 29, 13, 12, 18, p.Shade(0x6b8d7c, 0x233e5b));
            p.Box(x + 35, 13, 6, 18, p.Shade(0xc3c795, 0x37547a));
            p.Box(x + 25, 27, 20, 7, p.Shade(0x24444a, 0x15253b));
            p.Box(x + 29, 28, 15, 4, p.Shade(0x789987, 0x365375));
            p.Box(x + 38, 28, 6, 4, p.Shade(0xcad19c, 0x587394));
            p.Box(x + 24, 34, 24, 15, p.Shade(0x397e80, 0x1f3855));
            p.Box(x + 21, 34, 11, 1, p.Shade(0xa3dcc2, 0x5e86a9));
            p.Box(x + 30, 36, 21, 1, p.Shade(0x84d4c3, 0x3f71a2));
        }
        p.Box(0, 0, Tile, 10, p.Shade(0x183d40, 0x131c2e));
        p.Box(0, 0, Tile, 1, 0xb5c2a3);
        p.Box(0, 6, Tile, 2, p.Shade(0xab6742, 0x56424b));
        p.Box(0, 6, Tile, 1, p.Shade(0xd79657, 0x846154));
        for (int x = 0; x < Tile; x += 10)
        {
            p.Box(x, 2, 7, 3, p.Shade(0x87573a, 0x392d3c));
            p.Box(x, 2, 7, 1, p.Shade(0xd89f6c, 0x946454));
        }
    }

    internal static void Verge(PixelArt p)
    {
        var rng = new Random(834);
        for (int j = 0; j < 4; j++)
        {
            int start = 18 + j * 205;
            int width = rng.Next(72, 169);
            for (int i = 0; i < width; i++)
            {
                int h = (int)((17 + Math.Sin(i * .21) * 4 + j % 2 * Math.Cos(i * .11) * 4) * Math.Sin(Math.PI * i / width));
                int x = start + i, y = 27 - h - rng.Next(1, 5);
                p.Box(x, y, 1, 60 - y, p.Shade(0x409151, 0x233b51));
                p.Box(x, y, 1, 3 + rng.Next(6), p.Shade(0x8abc47, 0x335572));
                p.Box(x, y + 1, 1, rng.Next(4), p.Shade(0xc4db58, 0x467496));
                p.Box(x, y + 12 + rng.Next(3), 1, 26, p.Shade(0x155847, 0x142637));
                if (i > 10 && i < width - 8 && rng.Next(12) == 5)
                {
                    p.Box(x - 3, y - 1, 1, 7, p.Shade(0x206c40, 0x193350));
                    p.Disc(x - 3, y - 2, 2, rng.Next(2) == 0 ? 0xfff5bcu : 0xffbb24);
                    p.Dot(x - 3, y - 2, 0xee6537);
                }
            }
        }
    }

    internal static void Station(PixelArt p, int city, CityView view)
    {
        var wall = p.Shade(0xffdfa5, 0x996557);
        var trim = p.Shade(0x73432b, 0x36283a);
        var roof = p.Shade(city switch { 0 or 5 or 8 => 0x347064, 3 or 9 or 10 => 0x3e6da2, _ => 0xbd4832 }, 0x62303f);
        var edge = p.Shade(city switch { 0 or 5 or 8 => 0x71b46e, 3 or 9 or 10 => 0x739ad4, _ => 0xe87039 }, 0xb7594e);
        Pine(p, 25, 100, 90);
        Pine(p, 11, 100, 62);
        LocalScenery(p, city);
        Wayside.District(p, city, view);
        int platform = view.Level >= 2 ? 220 : 160;
        for (int x = 0; x < platform; x += 4)
        {
            int h = Math.Min(44, Math.Min(x, platform - x) * 2);
            p.Box(x, 103, 4, h, p.Shade(0x32604e, 0x112840));
            p.Box(x, 103 + h, 4, 6, p.Shade(0x548976, 0x1a3857));
        }
        for (int j = 0; j < 6; j++)
            p.Box(124 + j * 3, 128 + (j % 3) * 4, 9, 3, p.Shade(0x739569, 0x34526a));
        p.Box(0, 98, platform, 9, p.Shade(0x654a3b, 0x342435));
        p.Box(0, 98, platform, 2, p.Shade(0xffdc91, 0xc38257));
        for (int x = 0; x < platform; x += 10) p.Box(x, 101, 8, 3, p.Shade(0xb07b4c, 0x6a4245));
        p.Box(34, 64, 82, 34, trim);
        p.Box(36, 70, 78, 26, wall);
        p.Box(96, 40, 8, 12, trim);
        p.Box(94, 38, 12, 4, trim);
        p.Box(97, 42, 5, 9, p.Shade(0xc1754c, 0xb55845));
        for (int y = 0; y < 19; y++)
        {
            int x = 39 - (y / 3) * 2;
            p.Box(x, 49 + y, 150 - x * 2, 1, trim);
            if (y > 0) p.Box(x + 2, 49 + y, 146 - x * 2, 1, y % 4 == 1 ? edge : roof);
        }
        p.Box(28, 66, 94, 4, 0x244643);
        p.Box(29, 66, 92, 1, 0xffc86e);
        for (int x = 0; x < 2; x++)
        {
            int left = 42 + x * 55;
            p.Box(left, 76, 12, 14, trim);
            for (int w = 0; w < 2; w++)
            {
                p.Box(left + 1 + w * 5, 77, 4, 5, 0xfff6bb);
                p.Box(left + 1 + w * 5, 83, 4, 6, 0xffba53);
            }
            p.Box(left - 1, 90, 14, 2, trim);
            p.Box(left - 6, 69, 2, 29, 0x234340);
        }
        p.Box(56, 60, 39, 38, trim);
        p.Box(58, 59, 35, 37, wall);
        for (int i = 0; i < 23; i++)
        {
            p.Box(73 - i, 36 + i, 5 + i * 2, 1, trim);
            if (i >= 3) p.Box(76 - i, 36 + i, i * 2 - 1, 1, wall);
        }
        p.Box(55, 59, 40, 2, trim);
        p.Disc(75, 51, 8, 0x233839);
        p.Disc(75, 51, 6, 0xfff4be);
        p.Box(75, 46, 1, 6, 0x202e34);
        p.Slash(72, 48, 4, 1, 0x202e34);
        p.Box(64, 73, 23, 25, 0x22393a);
        for (int i = 0; i < 2; i++)
        {
            int x = 66 + i * 10;
            p.Box(x, 75, 9, 21, 0x347465);
            p.Box(x + 1, 76, 7, 10, 0xffdc6b);
            p.Box(x + 1, 76, 7, 4, 0xfff8cb);
            p.Box(x + 1, 89, 7, 6, 0x1f5750);
        }
        p.Box(57, 67, 36, 3, trim);
        p.Box(58, 67, 34, 1, 0xe69952);
        p.Box(69, 59, 13, 11, 0x244643);
        p.Box(70, 60, 11, 9, 0xffd37a);
        p.Box(71, 61, 9, 7, 0x244643);
        // Station monograms use the same letters as the route planner.
        ReadOnlySpan<int> letters = [0b010_101_111_101_101, 0b110_101_110_101_110, 0b111_100_100_100_111,
            0b110_101_101_101_110, 0b111_100_110_100_111, 0b111_100_110_100_100, 0b111_100_101_101_111,
            0b101_101_111_101_101, 0b111_010_010_010_111, 0b001_001_001_101_111, 0b101_101_110_101_101, 0b100_100_100_100_111];
        for (int bit = 0; bit < 15; bit++)
            if ((letters[Math.Clamp(city, 0, 11)] & (1 << (14 - bit))) != 0)
                p.Dot(74 + bit % 3, 62 + bit / 3, 0xfff8cb);
        foreach (int x in new[] { 23, 127 })
        {
            p.Box(x - 1, 64, 3, 34, 0x1d393c);
            p.Box(x - 4, 62, 9, 12, 0x1d393c);
            p.Box(x - 2, 59, 5, 4, 0x1d393c);
            p.Box(x - 3, 64, 7, 8, 0xffbd4f);
            p.Box(x - 2, 64, 5, 6, 0xfffbcb);
        }
        p.Box(28, 88, 10, 10, trim);
        p.Box(29, 89, 8, 8, 0xc17e44);
        p.Box(36, 91, 9, 7, trim);
        p.Box(37, 92, 7, 5, 0xe4a759);
    }

    // Short silhouettes keep the local skyline distinct even when the train is fully assembled.
    internal static void LocalScenery(PixelArt p, int city)
    {
        const int center = 141;
        uint iron = p.Shade(0x284f53, 0x16243c);
        uint ivory = p.Shade(0xffedbd, 0x8195b3);
        uint red = p.Shade(0xc54431, 0x993242);
        switch (city)
        {
            case 1 or 6: // Village mill and offshore turbine
                if (city == 1)
                {
                    p.Disc(center, 43, 11, red);
                    for (int y = 44; y < 98; y += 4)
                    {
                        int w = 9 + (y - 44) / 8;
                        p.Box(center - w, y, 2 * w, 4, iron);
                        p.Box(center - w + 1, y, 2 * w - 2, 4, ivory);
                    }
                    p.Box(center - 2, 58, 4, 9, iron);
                    p.Box(center - 12, 43, 24, 2, iron);
                }
                else
                {
                    p.Box(center - 2, 44, 5, 55, iron);
                    p.Box(center, 44, 2, 55, ivory);
                }
                break;
            case 3: // Harbor crane beside the lighthouse terrace
                p.Box(137, 42, 8, 56, iron);
                p.Box(139, 43, 3, 55, ivory);
                p.Slash(130, 33, 10, 1, iron, 4);
                p.Slash(129, 31, 10, 1, red, 3);
                for (int x = 119; x < 162; x++)
                {
                    int y = 47 - (x - 119) / 2;
                    p.Box(x, y, 1, 6, iron);
                    p.Box(x, y + 1, 1, 3, x % 6 < 3 ? red : ivory);
                }
                p.Box(133, 43, 17, 12, iron);
                p.Box(135, 44, 13, 6, 0xffde77);
                p.Box(141, 44, 1, 6, iron);
                p.Box(158, 31, 1, 21, iron);
                p.Box(153, 51, 11, 8, iron);
                p.Box(154, 52, 9, 6, red);
                p.Slash(155, 52, 6, 1, ivory, 2);
                break;
            case 9: // Coast
                for (int i = 0; i < 5; i++)
                {
                    p.Box(center - 7 - i, 45 + i * 11, 15 + i * 2, 11, iron);
                    p.Box(center - 6 - i, 45 + i * 11, 13 + i * 2, 11, i % 2 == 0 ? red : ivory);
                    p.Box(center - 2, 48 + i * 11, 4, 5, iron);
                }
                p.Box(center - 10, 42, 21, 4, iron);
                p.Box(center - 6, 30, 13, 12, iron);
                p.Box(center - 5, 31, 11, 10, 0xf5b440);
                p.Box(center - 3, 32, 7, 8, 0xfff6b1);
                p.Box(center - 1, 21, 3, 5, iron);
                for (int i = 0; i < 4; i++)
                    p.Box(center - 2 - i * 2, 23 + i * 2, 5 + 4 * i, 2, red);
                break;
            case 4: // Hot springs
                var rng = new Random(25);
                p.Box(center - 6, 52, 7, 46, 0x613a37);
                for (int j = 0; j < 36; j++)
                {
                    int x = center - 4 + rng.Next(-18, 20), y = rng.Next(40, 59);
                    p.Disc(x, y, 10, p.Shade(0xd76f78, 0x673451));
                    p.Disc(x, y - 4, 9, p.Shade(0xf5969a, 0xa4516d));
                    p.Disc(x + 4, y - 7, 4, p.Shade(0xffd3bd, 0xd0828d));
                }
                break;
            case 5 or 8: // Iron foundry / water tower
                for (int i = 0; i < 2; i++)
                {
                    int x = 125 + i * 19;
                    int y = 27 + i * 11;
                    p.Box(x, y, 11, 98 - y, iron);
                    p.Box(x + 5, y, 5, 98 - y, red);
                    p.Box(x - 2, y, 15, 4, iron);
                    p.Box(x + 1, y + 7, 9, 4, ivory);
                }
                if (city == 8)
                {
                    p.Disc(center, 42, 17, iron);
                    p.Box(122, 34, 38, 25, iron);
                    for (int i = 0; i < 7; i++) p.Box(124 + 5 * i, 35, 4, 21, red);
                    p.Box(124, 39, 34, 2, ivory);
                    p.Box(124, 52, 34, 2, ivory);
                }
                break;
            case 7: // Cloud ridge
                p.Box(center - 1, 19, 2, 80, iron);
                for (int j = 0; j < 4; j++)
                {
                    int y = 26 + j * 14;
                    p.Box(center - 6 - j, y + 4, 13 + j * 2, 13, red);
                    p.Box(center - 3 - j, y + 8, 7 + j * 2, 7, 0xffbe58);
                    for (int i = 0; i < 4; i++)
                    {
                        int w = i * 3 + j * 2 + 3;
                        p.Box(center - w, y + i * 2, w * 2 + 1, 2, iron);
                    }
                }
                break;
            case 11: // Aurora over the northern forest
                for (int x = 104; x < 173; x++)
                {
                    int y = 22 + (int)(5 * Math.Sin(x * .13) + 3 * Math.Sin(x * .24));
                    int h = Math.Min(x - 104, Math.Min(173 - x, 5 + x % 7));
                    p.Box(x, y - h, 1, h + 1, p.Shade(0x96f7d4, 0x3e7996));
                    p.Box(x, y - h / 2, 1, h / 2 + 1, p.Shade(0x6adac7, 0x48c4ae));
                    p.Dot(x, y, p.Shade(0xeaffcf, 0x9fffce));
                }
                Pine(p, 132, 98, 59);
                Pine(p, 146, 98, 69);
                Pine(p, 159, 98, 52);
                break;
            default:
                Pine(p, 122, 100, city == 0 ? 80 : 67);
                Pine(p, 149, 101, city == 0 ? 64 : 44);
                if (city == 10)
                    for (int j = 0; j < 4; j++)
                    {
                        p.Box(120, 34 + j * 10, 5, 3, ivory);
                        p.Box(145, 59 + j * 6, 8, 2, ivory);
                    }
                break;
        }
    }
}
