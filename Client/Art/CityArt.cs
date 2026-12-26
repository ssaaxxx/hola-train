namespace Hola.Train;

// One transparent 48 px silhouette per city, reused on the station terrace,
// on the passing islands and in the travel book. Keep the ground at y = 42.
internal sealed class CityArt(PixelArt p)
{
    private const uint Ink = 0x20293b, Gold = 0xffb637, Light = 0xfff8bd;
    private readonly uint tile = p.Shade(0xcd4933, 0x913449);
    private readonly uint edge = p.Shade(0xff8a46, 0xe46558);
    private readonly uint sky = p.Shade(0x4b99b2, 0x26628e);
    private readonly uint ice = p.Shade(0xa7e4e7, 0x80bedc);
    private readonly uint white = p.Shade(0xfff9df, 0xbacedf);
    private readonly uint wall = p.Shade(0xffdb8a, 0xc28367);
    private readonly uint shade = p.Shade(0xb37445, 0x614159);

    internal static void Landmark(PixelArt pen, int city) => new CityArt(pen).Paint(city);
    private void Paint(int city)
    {
        switch (city)
        {
            case 0: Theatre(); break;
            case 1: Bakery(); break;
            case 2: Clock(); break;
            case 3: Lighthouse(); break;
            case 4: Inn(); break;
            case 5: Furnace(); break;
            case 6: WindFarm(); break;
            case 7: Skywalk(); break;
            case 8: Roundhouse(); break;
            case 9: Pier(); break;
            case 10: CableCar(); break;
            case 11: Observatory(); break;
        }
        p.Box(3, 42, 42, 3, Ink);
        p.Box(5, 42, 38, 1, city is 3 or 6 or 9 or 10 ? ice : Gold);
        p.Box(8, 45, 32, 1, shade);
    }

    private void House(int x, int y, int width, int height)
    {
        p.Box(x, y, width, height, Ink);
        p.Box(x + 1, y + 1, width - 2, height - 1, shade);
        p.Box(x + 2, y + 1, width - 6, height - 1, wall);
        for (int i = x + 4; i < x + width - 4; i += 7)
        {
            p.Box(i, y + 3, 5, height - 5, Ink);
            p.Box(i + 1, y + 4, 3, height - 7, Gold);
            p.Box(i + 1, y + 4, 3, 2, Light);
        }
    }

    private void Roof(int y, int radius, int height, bool blue = false)
    {
        for (int i = 0; i < height; i++)
        {
            int w = radius - (height - 1 - i) * 2;
            p.Box(23 - w, y + i, w * 2 + 1, 1, Ink);
            if (i == 0 || i == height - 1) continue;
            p.Box(25 - w, y + i, w * 2 - 3, 1, blue ? sky : tile);
            p.Box(25 - w, y + i, w, 1, blue ? ice : edge);
        }
    }

    private void Star(int x, int y)
    {
        p.Box(x - 1, y - 4, 3, 9, Gold);
        p.Box(x - 4, y - 1, 9, 3, Gold);
        p.Box(x - 2, y - 2, 5, 5, Gold);
        p.Box(x - 1, y - 1, 3, 3, Light);
    }

    private void Theatre()
    {
        p.Box(6, 15, 35, 24, Ink);
        Roof(6, 21, 11);
        for (int x = 8; x <= 38; x += 30)
        {
            p.Box(x, 15, 2, 24, Gold);
            p.Box(x, 17, 1, 16, Light);
            int dir = x == 8 ? 1 : -1;
            for (int i = 0; i < 18; i++)
            {
                int width = 3 + Math.Abs(i - 10);
                p.Box(dir > 0 ? 11 : 37 - width, 17 + i, width, 1, tile);
                p.Box(dir > 0 ? 9 + width : 37 - width, 17 + i, 2, 1, edge);
            }
        }
        for (int x = 10; x < 39; x += 4) p.Disc(x, 15, 1, Light);
        Star(23, 8);
        p.Disc(23, 27, 3, wall);
        p.Box(19, 24, 9, 2, Gold);
        p.Box(20, 29, 7, 6, sky);
        p.Box(3, 36, 42, 5, Ink);
        p.Box(4, 37, 40, 2, wall);
        for (int i = 7; i < 44; i += 8) p.Box(i, 37, 3, 6, shade);
    }

    private void Bakery()
    {
        House(14, 15, 20, 21);
        Roof(7, 13, 7);
        for (int layer = 0; layer <= 1; layer++)
        for (int i = 1; i <= 15; i++)
        {
            int w = i > 5 ? 3 : 1;
            for (int dx = -1; dx <= 1; dx += 2)
            for (int dy = -1; dy <= 1; dy += 2)
            {
                int x = 24 + dx * i, y = 18 + dy * i;
                if (layer == 0) p.Box(x - w, y - 1, 2 * w + 1, 3, Ink);
                else p.Box(x - w + 1, y, 2 * w - 1, 1, i % 4 == 0 ? Gold : white);
            }
        }
        p.Disc(24, 18, 3, Ink);
        p.Disc(24, 18, 2, Gold);
        House(6, 29, 36, 14);
        Roof(24, 21, 7);
        p.Box(12, 23, 24, 8, Ink);
        p.Box(14, 24, 20, 6, shade);
        p.Box(15, 24, 18, 4, Gold);
        for (int i = 17; i < 33; i += 5) p.Slash(i, 24, 3, -1, Light, 2);
    }

    private void Clock()
    {
        House(4, 29, 40, 14);
        Roof(23, 22, 7, true);
        House(15, 12, 18, 31);
        p.Box(22, 3, 2, 9, Ink);
        p.Box(24, 3, 8, 4, tile);
        Roof(7, 12, 7, true);
        p.Disc(23, 21, 10, Ink);
        p.Disc(23, 21, 9, Gold);
        p.Disc(23, 21, 7, Light);
        p.Box(23, 15, 1, 7, Ink);
        p.Slash(19, 17, 5, 1, Ink, 2);
        p.Disc(23, 21, 1, tile);
        p.Box(13, 31, 21, 2, Ink);
    }

    private void Lighthouse()
    {
        for (int x = 0; x < 16; x++)
        {
            int h = 1 + x / 4;
            p.Box(31 + x, 14 - h, 1, 2 * h, p.Shade(0xffd565, 0xffcd47));
            p.Box(31 + x, 14 - h / 2, 1, h, Light);
        }
        for (int y = 18; y < 43; y++)
        {
            int w = 6 + (y - 18) / 5;
            p.Box(23 - w, y, 2 * w + 1, 1, Ink);
            p.Box(24 - w, y, 2 * w - 1, 1, y / 6 % 2 == 0 ? white : tile);
            p.Box(25 - w, y, 2, 1, y / 6 % 2 == 0 ? ice : edge);
        }
        for (int y = 21; y < 42; y += 9) p.Box(22, y, 3, 4, Ink);
        p.Box(15, 7, 17, 12, Ink);
        p.Box(17, 10, 13, 7, Gold);
        p.Box(20, 10, 8, 7, Light);
        p.Box(12, 18, 23, 2, Ink);
        Roof(3, 10, 6);
        p.Box(22, 1, 3, 3, Gold);
        for (int x = 4; x < 45; x += 6) p.Disc(x, 41, 3, sky);
    }

    private void Inn()
    {
        for (int i = 0; i < 3; i++)
        {
            int y = 4 + i * 11;
            House(12 - i * 3, y + 5, 24 + i * 6, 12);
            Roof(y, 14 + i * 4, 6, true);
            for (int dir = -1; dir <= 1; dir += 2)
            {
                int x = 23 + dir * (13 + i * 4);
                p.Box(x - 1, y + 2, 3, 4, Ink);
                p.Disc(x, y + 8, 2, tile);
                p.Box(x - 1, y + 7, 3, 3, Gold);
            }
        }
        p.Box(20, 32, 8, 11, tile);
        p.Box(23, 37, 2, 6, Ink);
    }

    private void Furnace()
    {
        for (int i = 0; i < 2; i++)
        {
            int x = 7 + 12 * i, y = 4 + i * 6;
            p.Box(x, y, 8, 35, Ink);
            p.Box(x + 1, y + 1, 6, 27, tile);
            for (int j = y + 4; j < 29; j += 8) p.Box(x + 1, j, 6, 3, white);
            p.Box(x - 2, y, 12, 3, Ink);
        }
        House(4, 26, 40, 17);
        p.Disc(30, 28, 12, Ink);
        p.Box(18, 28, 25, 14, Ink);
        p.Disc(30, 28, 10, tile);
        p.Box(20, 28, 21, 14, tile);
        p.Disc(30, 30, 7, Ink);
        p.Box(23, 30, 15, 12, Ink);
        for (int i = 0; i < 4; i++)
        {
            int y = i is 1 or 3 ? 34 : 30;
            p.Box(25 + i * 3, y, 3, 42 - y, edge);
            p.Box(25 + i * 3, y + 3, 3, 39 - y, Gold);
        }
        p.Box(18, 28, 25, 2, Gold);
    }

    private void WindFarm()
    {
        for (int i = 0; i < 3; i++)
        {
            int x = i switch { 0 => 10, 1 => 37, _ => 23 };
            int y = i switch { 0 => 26, 1 => 22, _ => 15 };
            int r = i == 2 ? 13 : 9;
            p.Box(x - 1, y, 4, 42 - y, Ink);
            p.Box(x, y, 2, 42 - y, white);
            for (int j = 0; j < r; j++)
            {
                p.Box(x - 2, y - j, 4, 1, Ink);
                p.Box(x - 1, y - j, 2, 1, white);
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    p.Box(x + j * dir, y + j / 2, 1, 4, Ink);
                    p.Box(x + j * dir, y + j / 2 + 1, 1, 2, ice);
                }
            }
            p.Disc(x, y, 3, Ink);
            p.Disc(x, y, 2, edge);
            p.Dot(x, y, Light);
        }
        for (int i = 5; i < 43; i += 7)
        {
            p.Disc(i, 41, 3, sky);
            p.Box(i - 2, 39, 5, 1, white);
        }
    }

    private void Skywalk()
    {
        for (int x = 2; x < 46; x++)
        {
            int offset = x - 24;
            int y = 25 - offset * offset / 29;
            p.Box(x, y, 1, 3, Ink);
            p.Dot(x, y + 1, Gold);
            if (x % 5 == 0) p.Box(x, y + 3, 1, 29 - y, Ink);
        }
        for (int x = 6; x < 46; x += 32)
        {
            p.Box(x, 7, 5, 36, Ink);
            p.Box(x + 1, 8, 3, 34, tile);
            p.Box(x - 2, 9, 9, 3, Ink);
            p.Box(x + 1, 5, 3, 4, Gold);
        }
        p.Box(3, 31, 43, 5, Ink);
        p.Box(4, 32, 41, 2, edge);
        for (int x = 5; x < 45; x += 5)
        {
            int y = 38 + x % 4;
            p.Disc(x, y, 4, ice);
            p.Disc(x - 1, y - 1, 3, white);
        }
    }

    private void Roundhouse()
    {
        for (int i = 0; i < 3; i++)
        {
            int x = i switch { 0 => 11, 1 => 36, _ => 23 }, y = i == 2 ? 18 : 25;
            p.Disc(x, y, 10, Ink);
            p.Box(x - 10, y, 21, 42 - y, Ink);
            p.Disc(x, y, 9, tile);
            p.Box(x - 9, y, 19, 42 - y, edge);
            p.Disc(x, y + 3, 7, Gold);
            p.Box(x - 7, y + 3, 15, 39 - y, Gold);
            p.Disc(x, y + 4, 6, Ink);
            p.Box(x - 6, y + 4, 13, 38 - y, Ink);
            p.Box(x - 5, y + 4, 11, 2, sky);
            p.Disc(x, y - 4, 2, Light);
        }
        p.Box(18, 28, 11, 10, tile);
        p.Box(19, 29, 9, 3, ice);
        p.Disc(23, 35, 3, Ink);
        p.Disc(23, 35, 1, Gold);
        p.Slash(20, 38, 4, -1, ice, 2);
        p.Slash(25, 38, 4, 1, ice, 2);
    }

    private void Pier()
    {
        p.Disc(15, 12, 10, Gold);
        p.Disc(18, 10, 8, Light);
        Star(33, 10);
        p.Box(27, 14, 2, 21, Ink);
        for (int i = 0; i < 15; i++)
        {
            p.Box(29, 17 + i, 2 + i, 1, white);
            p.Box(24 - i / 2, 19 + i, i / 2 + 1, 1, edge);
        }
        p.Box(16, 34, 28, 3, Ink);
        p.Box(18, 37, 24, 4, sky);
        for (int x = 5; x < 20; x += 10)
        {
            p.Box(x, 24, 3, 19, Ink);
            p.Box(x - 2, 23, 7, 8, Ink);
            p.Box(x - 1, 24, 5, 6, Gold);
            p.Box(x, 25, 3, 4, Light);
        }
        p.Box(2, 36, 20, 4, shade);
        p.Box(2, 36, 20, 1, wall);
    }

    private void CableCar()
    {
        for (int i = 0; i < 44; i++)
            p.Box(2 + i, 17 - i / 3, 1, 2, Ink);
        p.Box(36, 5, 6, 38, Ink);
        p.Box(37, 5, 3, 35, sky);
        p.Box(33, 4, 12, 3, Ink);
        p.Box(34, 4, 10, 1, white);
        p.Box(15, 10, 9, 5, Ink);
        p.Box(18, 15, 3, 8, Ink);
        p.Box(6, 22, 26, 17, Ink);
        p.Box(9, 20, 20, 21, Ink);
        p.Box(8, 23, 22, 15, tile);
        p.Box(10, 21, 18, 2, white);
        for (int x = 9; x < 28; x += 7)
        {
            p.Box(x, 25, 6, 8, Ink);
            p.Box(x + 1, 26, 4, 6, sky);
            p.Slash(x + 3, 26, 3, -1, ice, 2);
        }
        p.Box(8, 34, 22, 2, Gold);
    }

    private void Observatory()
    {
        p.Disc(21, 25, 16, Ink);
        p.Disc(21, 25, 14, sky);
        p.Disc(18, 23, 10, ice);
        House(6, 28, 32, 15);
        p.Box(3, 26, 37, 4, Ink);
        p.Box(4, 27, 35, 1, ice);
        for (int i = 0; i < 20; i++)
        {
            int x = 18 + i, y = 19 - i * 2 / 3;
            p.Box(x, y, 1, 9, Ink);
            p.Box(x, y + 1, 1, 6, i % 7 < 2 ? Gold : sky);
            p.Box(x, y + 1, 1, 2, Light);
        }
        p.Disc(37, 10, 7, Ink);
        p.Disc(37, 10, 6, Gold);
        p.Disc(38, 10, 4, Ink);
        p.Disc(39, 9, 2, ice);
        Star(9, 7);
    }
}
