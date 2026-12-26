namespace Hola.Train;

internal static class RollingStock
{
    internal const int Height = 50;
    internal const int Gap = 4;
    internal const int Cab = 40;
    internal const int Funnel = Cab + 55;
    internal const uint Ink = 0x192d36;
    internal const uint Brass = 0xffc350;
    internal const uint Light = 0xfff4b4;

    internal static int Length(int level, ReadOnlySpan<int> cars)
    {
        int length = Width(-1, level);
        foreach (int car in cars) length += Gap + Width(car, level);
        return length;
    }

    internal static int Width(int type, int level) => type switch
    {
        -1 => level < 2 ? 120 : 96,
        1 or 5 => 64,
        7 => 66,
        _ => 80
    };

    internal static void PaintParked(PixelArt p, int type, int level, int fill = 3)
    {
        Paint(p, type, level, fill);
        if (type == -1 && level < 2)
            p.Box(Cab + 9, 43, 38, 2, Brass);
    }

    internal static void Paint(PixelArt p, int type, int level, int fill = 3)
    {
        int w = Width(type, level);
        p.Box(0, 38, w, 5, Ink);
        if (type == -1 && level < 2)
        {
            Steam(p, level == 1);
            return;
        }
        foreach (int center in new[] { 8, 18, w - 19, w - 9 }) Wheel(p, center);
        p.Box(3, 41, w - 6, 3, 0x3f4141);
        p.Box(2, 39, w - 4, 1, 0xbb6650);
        p.Box(24, 42, w - 48, 4, Ink);
        p.Box(25, 43, w - 50, 2, 0x4b5759);
        if (type == -1) Motor(p, level);
        else if (type is 1 or 5) Freight(p, type == 5, fill);
        else if (type is 6 or 7) Boxcar(p, type == 6, w, fill);
        else Coach(p, type, fill);
    }

    private static void Wheel(PixelArt p, int x)
    {
        p.Disc(x, 45, 4, Ink);
        p.Disc(x, 45, 3, 0x748383);
        p.Disc(x, 45, 2, 0x233538);
        p.Box(x, 45, 1, 1, Brass);
    }

    private static void Steam(PixelArt p, bool express)
    {
        Wheel(p, 7);
        Wheel(p, 17);
        Wheel(p, 29);
        Wheel(p, Cab + 61);
        uint ruby = express ? 0x185c62u : 0xa82c34u;
        uint fire = express ? 0x2d9381u : 0xeb4533u;
        uint ember = express ? 0x72c48au : 0xff7850u;
        // Coal tender with a small brass wing emblem.
        p.Box(0, 24, 37, 18, Ink);
        var rng = new Random(21);
        for (int x = 4; x <= 32; x += 4)
        {
            int y = 23 - rng.Next(5);
            p.Disc(x, y, 4, Ink);
            p.Box(x - 2, y - 2, 4, 2, 0x496068);
        }
        p.Box(1, 25, 35, 14, ruby);
        p.Box(1, 25, 35, 8, fire);
        p.Box(1, 25, 35, 1, ember);
        p.Box(3, 27, 31, 10, Brass);
        p.Box(4, 28, 29, 8, ruby);
        p.Box(4, 28, 29, 5, fire);
        p.Box(13, 31, 11, 1, Light);
        p.Box(15, 32, 7, 1, Brass);
        p.Disc(18, 32, 2, Brass);
        p.Dot(18, 31, Light);
        p.Box(0, 40, 37, 1, Brass);

        const int x0 = Cab;
        // Raised copper cab, engineer and roof.
        p.Box(x0 + 2, 9, 27, 30, Ink);
        p.Box(x0 + 3, 11, 25, 25, ruby);
        p.Box(x0 + 4, 11, 23, 18, fire);
        p.Box(x0 + 4, 11, 23, 2, Brass);
        p.Box(x0, 7, 31, 4, Ink);
        p.Box(x0 + 3, 5, 25, 3, Ink);
        p.Box(x0 + 3, 7, 25, 2, 0x466367);
        p.Box(x0 + 4, 6, 23, 1, 0x87a395);
        p.Box(x0 + 5, 14, 21, 14, Ink);
        p.Box(x0 + 5, 28, 21, 1, Brass);
        foreach (int x in new[]{ x0 + 6, x0 + 17 })
        {
            p.Box(x, 15, 8, 12, Brass);
            p.Box(x, 15, 8, 6, Light);
            p.Box(x, 15, 2, 8, 0xffffdc);
        }
        p.Box(x0 + 18, 22, 6, 5, Ink);
        p.Box(x0 + 19, 18, 4, 5, 0x774337);
        p.Box(x0 + 21, 19, 3, 3, 0xeb9960);
        p.Box(x0 + 18, 17, 5, 2, Ink);
        p.Box(x0 + 18, 19, 7, 1, Ink);
        p.Dot(x0 + 21, 18, Brass);
        p.Dot(x0 + 22, 20, Ink);
        p.Box(x0 + 18, 24, 4, 1, 0x456372);
        p.Box(x0 + 5, 31, 10, 3, Ink);
        p.Box(x0 + 6, 32, 8, 1, Brass);

        // Boiler bands, domes, chimney and a lantern.
        p.Box(x0 + 28, 18, 38, 20, Ink);
        p.Box(x0 + 28, 19, 34, 17, ruby);
        p.Box(x0 + 28, 19, 34, 11, fire);
        p.Box(x0 + 28, 20, 34, 4, ember);
        p.Box(x0 + 28, 21, 34, 1, 0xffcd71);
        p.Box(x0 + 28, 27, 34, 2, ruby);
        p.Box(x0 + 28, 27, 34, 1, Brass);
        foreach (int x in new[]{ x0 + 35, x0 + 46, x0 + 57 })
        {
            p.Box(x, 19, 3, 17, 0x783e32);
            p.Box(x, 19, 2, 17, Brass);
            p.Box(x, 20, 2, 3, Light);
        }
        foreach (int x in new[]{ x0 + 30, x0 + 41 })
        {
            p.Disc(x + 4, 15, 4, Ink);
            p.Box(x, 15, 9, 4, Ink);
            p.Box(x + 2, 13, 2, 4, 0x668387);
            p.Box(x, 16, 9, 2, Brass);
        }
        p.Box(Funnel - 4, 5, 9, 14, Ink);
        p.Box(Funnel - 6, 5, 13, 4, Ink);
        p.Box(Funnel - 8, 1, 17, 6, Ink);
        p.Box(Funnel - 7, 2, 15, 3, Brass);
        p.Box(Funnel - 7, 2, 15, 1, Light);
        p.Box(Funnel - 2, 9, 2, 8, 0x60818a);
        p.Box(Funnel - 4, 15, 9, 2, Brass);
        p.Box(x0 + 64, 21, 5, 16, Ink);
        p.Box(x0 + 64, 20, 2, 14, 0x547073);
        p.Box(x0 + 67, 18, 6, 8, Ink);
        p.Box(x0 + 68, 19, 5, 6, Brass);
        p.Box(x0 + 70, 19, 3, 5, 0xfffcd1);
        p.Box(x0 + 68, 33, 4, 5, fire);
        p.Box(x0, 36, 73, 7, Ink);
        p.Box(x0, 36, 73, 2, fire);
        p.Box(x0, 36, 73, 1, Brass);
        p.Box(x0 + 68, 39, 4, 10, Ink);
        for (int i = 0; i < 5; i++)
        {
            p.Box(x0 + 68, 41 + i * 2, i * 2 + 4, 2, Ink);
            p.Box(x0 + 69, 41 + i * 2, i * 2 + 1, 1, fire);
        }
        foreach (int x in new[]{ x0 + 9, x0 + 27, x0 + 45 })
        {
            p.Disc(x, 41, 8, Ink);
            p.Disc(x, 41, 6, 0xda6037);
            p.Disc(x, 41, 4, 0x412e30);
            p.Box(x - 5, 40, 11, 3, fire);
            p.Box(x - 1, 36, 3, 11, fire);
            p.Disc(x, 41, 2, Brass);
        }
    }

    private static void Motor(PixelArt p, int level)
    {
        uint primary = level switch { 2 => 0x157464, 3 => 0x256198, 4 => 0xe85440, _ => 0x2da6bc };
        uint shell = level < 4 ? 0xffd371u : 0xfff7ddu;
        p.Box(0, 15, 65, 25, Ink);
        p.Box(2, 13, 60, 4, Ink);
        p.Box(5, 11, 53, 2, 0x48545d);
        if (level == 2)
        {
            p.Box(47, 5, 6, 9, Ink);
            p.Box(29, 5, 6, 9, Ink);
        }
        else if (level < 5)
        {
            p.Box(22, 1, 16, 2, Ink);
            p.Slash(29, 3, 5, -2, Ink, 4);
            p.Slash(21, 8, 5, 2, Ink, 4);
        }
        p.Box(1, 16, 60, 22, primary);
        p.Box(1, 17, 60, 15, shell);
        for (int y = 13; y <= 39; y++)
        {
            int edge = level < 4 ? Math.Min(89, 70 + y) : Math.Min(94, 60 + (y - 13) * 2);
            p.Box(56, y, edge - 56, 1, Ink);
            if (y > 14 && y < 38)
                p.Box(56, y, edge - 58, 1, y < 31 ? shell : primary);
            if (y is >= 19 and < 27)
                p.Box(65, y, edge - 66, 1, y < 21 ? 0x54889du : Ink);
        }
        p.Box(0, 29, 80, 1, primary);
        p.Box(67, 21, 6, 5, 0x416577);
        p.Box(69, 22, 3, 2, 0xffbb73);
        p.Box(68, 21, 5, 1, Ink);
        p.Box(68, 24, 4, 2, Ink);
        p.Box(3, 35, 79, 1, Light);
        p.Box(84, 30, 6, 3, Light);
        for (int x = 5; x < 59; x += 10)
        {
            p.Box(x, 19, 8, 8, Ink);
            p.Box(x + 1, 20, 6, 6, level < 4 ? 0x5e7675u : 0x559abb);
            if (level == 2) p.Box(x, 22, 8, 2, Ink);
        }
        if (level == 5)
        {
            p.Box(0, 40, 94, 10, Ink);
            p.Box(2, 44, 89, 2, 0x5df5ff);
            p.Box(3, 47, 87, 1, 0x238ebc);
        }
    }

    private static void Freight(PixelArt p, bool coal, int fill)
    {
        var rng = new Random(83);
        p.Box(3, 28, 58, 9, Ink);
        if (coal)
        {
            int radius = fill switch { 1 => 5, 2 => 15, 3 => 25, _ => -1 };
            for (int x = 32 - radius; x <= 32 + radius; x += 5)
            {
                int y = 25 + rng.Next(3) - fill * 3 + Math.Abs(x - 32) / 4;
                p.Box(x - 5, y, 10, 28 - y, Ink);
                p.Disc(x, y, 6, Ink);
                p.Box(x - 3, y - 4, 5, 3, 0x596c70);
                p.Box(x - 1, y - 4, 3, 1, 0x8a9890);
            }
        }
        else
        {
            for (int i = 0; i < fill; i++)
            {
                int x = 2 + i % 2 * 14, y = i == 2 ? 11 : 22;
                p.Box(x, y, 15, 12, 0x562f27);
                p.Box(x + 1, y + 1, 13, 10, 0xf7b24c);
                p.Box(x + 3, y + 2, 9, 7, 0xa7522b);
                p.Slash(x + 9, y + 2, 7, -1, Brass, 2);
            }
            ReadOnlySpan<(int X, int Y)> fruit = [(28,28), (39,27), (49,28), (58,28), (23,23), (33,21), (43,19), (53,22)];
            int count = fill switch { 1 => 1, 2 => 4, 3 => 8, _ => 0 };
            foreach (var (x,y) in fruit[..count])
            {
                p.Disc(x, y, 5, 0x8e4226);
                p.Disc(x, y, 4, 0xec6120);
                p.Disc(x - 1, y - 1, 3, 0xff9f22);
                p.Box(x - 2, y - 2, 3, 2, Light);
                p.Box(x, y - 7, 5, 2, 0x207346);
                p.Box(x + 2, y - 8, 3, 1, 0x90bc46);
            }
        }
        uint wood = coal ? 0xba5534u : 0x348775u;
        uint edge = coal ? 0xfda757u : 0x82c688u;
        int top = coal ? 23 : 29;
        p.Box(0, top, 64, 39 - top, Ink);
        p.Box(1, top + 1, 62, 37 - top, wood);
        for (int y = top + 1; y < 38; y += 4) p.Box(1, y, 62, 1, edge);
        for (int x = 2; x < 63; x += 14)
        {
            p.Box(x, top, 3, 39 - top, Ink);
            p.Dot(x + 1, top + 2, edge);
        }
    }

    private static void Boxcar(PixelArt p, bool chilled, int width, int fill)
    {
        p.Box(0, 11, width, 28, Ink);
        p.Box(2, 9, width - 4, 5, Ink);
        p.Box(3, 10, width - 6, 2, 0x87a79d);
        p.Box(2, 14, width - 4, 24, chilled ? 0xd9f4e8u : 0x199679);
        p.Box(2, 32, width - 4, 5, chilled ? 0x4395c3u : 0x137868);
        p.Box(2, 15, width - 4, 1, chilled ? 0xfff9edu : Brass);
        p.Box(2, 35, width - 4, 1, chilled ? 0x83e1efu : Brass);
        for (int x = 6; x < width - 4; x += 5)
        {
            if (x >= 21 && x < 46) continue;
            p.Box(x, 17, 2, 15, chilled ? 0x99c5d1u : 0x185957);
        }
        // Glazed hatch: boxes of fish and mail parcels are stacked bottom up.
        p.Box(5, 17, 15, 15, Ink);
        p.Box(6, 18, 13, 13, p.Shade(0x375968, 0x243c58));
        p.Box(6, 18, 13, 1, 0x7aa4b0);
        for (int row = 0; row < fill; row++)
        {
            int y = 28 - row * 4;
            p.Box(7, y, 11, 3, chilled ? 0x6dd2d7u : 0xd57942);
            p.Box(7, y, 11, 1, chilled ? Light : Brass);
            p.Box(11, y, 2, 3, chilled ? 0xe2fffdu : 0xffe8a4);
        }
        if (chilled)
        {
            const uint ice = 0x2573a3;
            p.Box(33, 17, 2, 14, ice);
            p.Box(27, 23, 14, 2, ice);
            p.Slash(29, 19, 10, 1, ice, 2);
            p.Slash(38, 19, 10, -1, ice, 2);
        }
        else
        {
            p.Box(23, 18, 20, 13, 0xffefb4);
            p.Slash(24, 19, 7, 1, 0xc1573b, 3);
            p.Slash(39, 19, 7, -1, 0xc1573b, 3);
        }
    }

    private static void Coach(PixelArt p, int type, int fill)
    {
        bool doubleDeck = type == 2;
        int roof = doubleDeck ? 3 : 10;
        uint color = type switch { 2 => 0xe78b21, 3 => 0x6b2748, 4 => 0x2e5798, 8 => 0xbe4030, 9 => 0x248494, _ => 0xdc4231 };
        p.Box(1, roof + 2, 78, 37 - roof, Ink);
        p.Box(2, roof + 7, 76, 31 - roof, color);
        p.Box(2, roof + 7, 76, doubleDeck ? 22 : 14, type == 3 ? 0xffc76du : 0xffe7a7);
        p.Box(2, 35, 76, 2, Brass);
        p.Box(0, roof + 4, 80, 3, Ink);
        p.Box(4, roof, 72, 4, Ink);
        p.Box(2, roof + 3, 76, 2, 0x45676c);
        p.Box(6, roof + 1, 68, 2, 0x7d9b8f);
        p.Box(8, roof + 1, 64, 1, 0xb3bd93);
        p.Box(35, roof + 7, 10, 32 - roof, Ink);
        p.Box(36, roof + 7, 8, 30 - roof, color);
        p.Box(37, 18, 6, 11, Ink);
        p.Box(38, 19, 4, 9, Brass);
        p.Box(38, 19, 4, 4, Light);
        p.Box(42, 31, 2, 2, Light);
        if (type is 3 or 4 or 8 or 9)
        {
            SpecialCoach(p, type, color, fill);
            return;
        }
        ReadOnlySpan<int> windowLoad = [2, 3, 1, 3, 2, 3, 3, 2, 3, 2, 3, 2];
        for (int i = 0; i < 6; i++)
        {
            int x = 4 + i * 10 + (i >= 3 ? 14 : 0);
            for (int j = 0; j <= (doubleDeck ? 1 : 0); j++)
            {
                int y = roof + 8 + j * 11, h = doubleDeck ? 9 : 12;
                p.Box(x, y, 8, h, 0x362d33);
                p.Box(x + 1, y + 1, 6, h - 2, p.Shade(0xffbf67, 0xffaa3f));
                p.Box(x + 1, y + 1, 6, 4, p.Shade(0xfff4be, 0xffda65));
                if (fill >= windowLoad[i + j * 6])
                {
                    p.Box(x + 2, y + h - 7, 3, 4, 0x634335);
                    p.Box(x + (i % 2 == 0 ? 4 : 2), y + h - 6, 2, 2, 0xe4935d);
                    p.Box(x + 1, y + h - 4, 5, 3, i % 3 == 0 ? 0x395268u : 0x763d33);
                }
            }
        }
    }

    private static void SpecialCoach(PixelArt p, int type, uint color, int fill)
    {
        switch (type)
        {
            case 3: // Raised clerestory and gilded trim.
                p.Box(12, 5, 56, 6, Ink);
                p.Box(15, 4, 50, 2, Ink);
                p.Box(14, 6, 52, 2, Brass);
                for (int i = 16; i < 65; i += 6) p.Box(i, 9, 4, 2, Light);
                p.Box(2, 14, 76, 1, Brass);
                break;
            case 4: // Moon insignia between the sleeping compartments.
                p.Box(2, 17, 76, 14, 0x678fc5);
                p.Box(33, 17, 14, 18, color);
                p.Disc(39, 24, 5, Light);
                p.Disc(41, 22, 4, color);
                p.Box(43, 30, 2, 2, Brass);
                break;
            case 8: // Kitchen flues.
                for (int x = 54; x < 70; x += 10)
                {
                    p.Box(x, 5, 5, 6, Ink);
                    p.Box(x - 2, 4, 9, 3, Ink);
                    p.Box(x + 1, 7, 2, 3, 0x8eada9);
                }
                break;
            case 9: // Dish and warning beacon.
                p.Box(16, 6, 8, 5, Ink);
                p.Slash(24, 1, 9, -1, Ink, 5);
                p.Slash(23, 1, 8, -1, 0xc8f7ea, 3);
                p.Slash(16, 2, 4, 1, Ink, 2);
                p.Disc(15, 2, 1, 0xff6949);
                p.Box(60, 7, 9, 4, Ink);
                p.Box(62, 4, 5, 4, 0xff6143);
                p.Box(63, 4, 2, 2, Light);
                break;
        }

        for (int x = 4; x <= 48; x += 44)
        {
            if (type == 8)
            {
                p.Box(x - 1, 14, 30, 7, Ink);
                for (int i = 0; i < 7; i++)
                {
                    uint stripe = i % 2 == 0 ? 0xee5036u : Light;
                    p.Box(x + 4 * i, 15, 4, 4, stripe);
                    p.Box(x + 4 * i + 1, 19, 2, 1, stripe);
                }
            }
            for (int w = x; w < x + 28; w += 15)
            {
                bool occupied = fill >= (w switch { 4 => 1, 63 => 2, _ => 3 });
                int top = type == 8 ? 21 : 18;
                p.Box(w, top, 13, 30 - top, Ink);
                switch (type)
                {
                    case 3:
                        p.Box(w + 1, 19, 11, 10, p.Shade(0xffc573, 0xffad44));
                        p.Box(w + 1, 19, 11, 3, Light);
                        p.Slash(w + 3, 19, 4, -1, color, 2);
                        p.Slash(w + 8, 19, 4, 1, color, 2);
                        p.Box(w + 1, 19, 2, 10, color);
                        p.Box(w + 10, 19, 2, 10, color);
                        if (occupied)
                        {
                            p.Disc(w + 6, 25, 2, 0x603237);
                            p.Box(w + 4, 27, 5, 2, Ink);
                            p.Box(w + 7, 25, 2, 2, 0xe4935d);
                        }
                        p.Box(w + 5, 32, 3, 2, Brass);
                        break;
                    case 4:
                        p.Box(w + 1, 19, 11, 10, 0x273765);
                        p.Box(w + 1, 23, 11, 1, 0x678fc5);
                        for (int y = 21; y <= 26; y += 5)
                        {
                            p.Box(w + 1, y, 9, 2, 0x79b4cb);
                            if (occupied)
                            {
                                p.Box(w + 2, y - 1, 3, 2, 0xffb46e);
                                p.Box(w + 5, y - 1, 6, 3, y == 21 ? 0xbc6959u : 0x27a682);
                                p.Box(w + 5, y - 1, 2, 3, Light);
                            }
                        }
                        break;
                    case 8:
                        p.Box(w + 1, 22, 11, 7, 0x833032);
                        p.Box(w + 3, 27, 7, 2, Light);
                        p.Box(w + 6, 24, 1, 3, Brass);
                        p.Box(w + 4, 23, 5, 2, Brass);
                        break;
                    case 9:
                        p.Box(w + 1, 19, 11, 10, 0x195977);
                        if (w == x)
                        {
                            p.Box(w + 5, 20, 3, 6, Light);
                            p.Box(w + 3, 24, 7, 4, Light);
                            p.Box(w + 4, 25, 5, 3, 0x4fe8ca);
                        }
                        else
                        {
                            p.Box(w + 2, 20, 9, 7, Ink);
                            p.Box(w + 3, 21, 7, 5, 0x4fe8ca);
                            p.Box(w + 4, 22, 4, 1, Light);
                            p.Box(w + 5, 27, 3, 2, Ink);
                        }
                        break;
                }
            }
        }
    }
}
