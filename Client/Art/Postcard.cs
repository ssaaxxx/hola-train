using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using SkiaSharp;

namespace Hola.Train;

/// <summary>Each station gets one 48×32 illustration shared by all map and ticket controls.</summary>
internal sealed class Postcard : Control
{
    private static readonly Bitmap?[] Prints = new Bitmap[12];
    private readonly Bitmap print;

    public Postcard(char city, int width = 96)
    {
        Width = width;
        Height = width * 2d / 3;
        IsHitTestVisible = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        print = Prints[city - 'A'] ??= MakePrint(city);
    }

    public override void Render(DrawingContext context) => context.DrawImage(print, new Rect(Bounds.Size));

    private static Bitmap MakePrint(char city)
    {
        using var image = Draw(city);
        using var bytes = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = bytes.AsStream();
        return new Bitmap(stream);
    }

    internal static SKImage Draw(char city) => PixelArt.Sprite(48, 32, false, p => new Painter(p).Paint(city));

    private sealed class Painter(PixelArt p)
    {
        private const uint Ink = 0x213443, Milk = 0xfffada, Pine = 0x175344, Gold = 0xffcf56;
        private readonly Random random = new(183);

        private void Stamp(int x, int y, params string[] rows)
        {
            for (int j = 0; j < rows.Length; j++)
            for (int i = 0; i < rows[j].Length; i++)
            {
                char c = rows[j][i];
                if (c == '.') continue;
                p.Dot(x+i, y+j, c switch
                {
                    'k' => Ink, 's' => 0x6e3d30, 'b' => 0xab6336, 'h' => 0xe29d58,
                    'a' => 0xffedac, 'w' => Milk, 'y' => Gold, 't' => 0xff9950,
                    'r' => 0xe45330, 'u' => 0x9b3130, 'c' => 0x96d9df, 'l' => 0x518399,
                    'd' => 0x36536c, 'n' => 0x344768, 'g' => 0x307b59, 'p' => Pine,
                    'm' => 0xff80a0, 'v' => 0x86528c, _ => 0xdee4ca
                });
            }
        }

        private void Shade(int top, int bottom, uint a, uint b)
        {
            for (int y = top; y <= bottom; y++)
            {
                uint Channel(int shift) => (((a >> shift) & 255) * (uint)(bottom - y) +
                    ((b >> shift) & 255) * (uint)(y - top)) / (uint)(bottom - top) << shift;
                p.Box(0, y, 48, 1, Channel(16) | Channel(8) | Channel(0));
            }
        }

        private void Cloud(int x, int y, uint color = Milk)
        {
            p.Box(x,y,14,1,color);
            p.Box(x+2,y-1,9,1,color);
            p.Box(x+4,y-2,4,1,color);
            p.Box(x+5,y-3,2,1,color);
        }

        private void Sky(int sun, uint top = 0x51bcdd, uint horizon = 0xffefbd)
        {
            Shade(0,19,top,horizon);
            p.Disc(sun,6,4,0xffdf86);
            p.Disc(sun,6,3,Milk);
            Cloud(sun > 24 ? -3 : 32, 6);
            Cloud(sun > 24 ? 28 : 1, 11);
            p.Box(14,3,5,1,Milk);
        }

        private void Peak(int x, int y, uint face, uint shadow, int snow = 0)
        {
            for (int j = 0; j <= 24-y; j++)
            {
                int w = j + j / 4;
                int r = j/4 - j%4;
                p.Box(x-w, y+j, 2*w+1, 1, shadow);
                p.Box(x-w, y+j, Math.Max(1, w+r), 1, face);
                if (j > snow || snow == 0) continue;
                p.Box(x-w,y+j,2*w+1,1,0xb0ddec);
                p.Box(x-w,y+j,w+1,1,Milk);
                if (j == snow)
                    for (int i = -w; i < w; i+=3) p.Box(x+i,y+j,2,random.Next(1,4),i < 0 ? Milk : 0xb0ddec);
            }
        }

        private void Ridge(uint far = 0x71aaa2, uint near = 0x387d6c)
        {
            for (int i = 0; i < 48; i++)
            {
                var y = 14 + (int)(2 * Math.Sin(i*.33)) + random.Next(2);
                p.Box(i,y,1,21-y,far);
                y = 17 + (int)(Math.Cos(i*.4)*2) - random.Next(3);
                p.Box(i,y,1,22-y,near);
            }
        }

        private void Tree(int x, int y, int h, bool snow = false)
        {
            p.Box(x,y-h,2,h,0x583e35);
            for (int j = 0; j < h-2; j++)
            {
                int w = 1 + j/5 + j%5 / 2, t = y-h+j;
                p.Box(x-w+1,t,w*2-1,1,j%5 == 4 ? 0x173d3bu : Pine);
                if (j%5 < 4)
                {
                    p.Box(x-w+1,t,w,1,snow ? 0x78bfd1u : 0x358a54);
                    p.Dot(x-w+1,t,snow ? Milk : 0x7db645);
                }
            }
        }

        private void Lawn()
        {
            Shade(19,31,0xcbd75d,0x488956);
            for (int i = 0; i < 48; i++)
                p.Box(random.Next(48),random.Next(20,31),random.Next(1,5),1,i%2==0 ? 0x609f4bu : 0xd2df64);
        }

        private void Flowers(int x, int n)
        {
            for (int i=x; i<x+n; i++)
            {
                int y=random.Next(27,32);
                p.Box(i,y,1,32-y,Pine);
                p.Dot(i,y,i%3 == 0 ? (i%2 == 1 ? Milk : Gold) : 0x8abe45);
            }
        }

        private void Lake(int y, uint top, uint bottom, uint glow)
        {
            Shade(y,31,top,bottom);
            for (int i = 0; i < 37; i++) p.Box(random.Next(48),random.Next(y,32),random.Next(1,5),1,glow);
        }

        private void Lodge(int x, int y)
        {
            Stamp(x,y,
                "..............ssss...",
                "..............shbs...",
                "......ssssssssssbs...",
                ".....shttttttttttss..",
                "....shayrrrrrrrrrrs..",
                "...shaawyuuuuuuuuurs.",
                "..shaaaawyttttttttrrs",
                ".shaaayaaawrrrrrrrrrs",
                "sssssssssssssssssssss",
                "..sahhhhhhhsbbbbbbbs.",
                "..sawsbbssasbsssssbs.",
                "..sayshkssasbswyysbs.",
                "..sayshbssasbsythsbs.",
                "..sahsbbssasbsssssbs.",
                "..sssssshhhsssssssss.");
        }

        public void Paint(char city)
        {
            switch (city)
            {
                case 'A':
                    Sky(38);
                    Peak(15,6,0x83b7ae,0x53989e,2);
                    Ridge();
                    Lawn();
                    for (int i=0; i<48; i+=6) Tree(i,21,random.Next(7,14));
                    p.Box(15,24,28,3,0x457842);
                    for (int i = 0; i < 8; i++) p.Box(22-i,24+i,4+i,1,0xeac174);
                    p.Box(30,8,2,4,Milk);
                    p.Box(28,6,3,3,Milk);
                    p.Box(24,4,5,3,Milk);
                    Lodge(15,10);
                    Tree(10,25,18);
                    Tree(3,29,25);
                    Tree(44,27,19);
                    Flowers(0,14); Flowers(34,14);
                    break;
                case 'B':
                    Sky(36);
                    Ridge(0x92beb1,0x66955e);
                    Shade(19,31,0xffeb82,0xe48b35);
                    for(int i = 0; i < 14; i++)
                    for(int r = -3; r < 5; r++)
                        p.Box(25+r*(i+3),19+i,i/4+1,1,0xc67831);
                    p.Box(10,23,22,2,0xc58331);
                    Stamp(34,14,"..ssssss.",".srrrrrrs","srrrrrrrs","sssssssss",".sabbhbs.",".sahkkhs.",".sahbbhs.");
                    Mill();
                    Stamp(-1,22,"...s.....s.....s..","hhhaahhhhaahhhhaah","sssbbssssbbssssbbs","...bb....bb....bb.","...bb....bb....bb.");
                    for(int x=0;x<48;x+=4)
                        Stamp(x,random.Next(23,29),".y.","yay",".yy","hyt",".y.",".t.");
                    break;
                case 'C':
                    Sky(9);
                    for (int i = 0; i < 48; i += 6)
                    {
                        int top = random.Next(6,15);
                        p.Box(i,top,5,16,0x518796);
                        p.Box(i,top,3,16,0x84b8b8);
                        for (int j=top+1;j<19;j+=3) p.Box(i+1,j,2,1,0xd0dfb8);
                    }
                    Shade(19,31,0xc28654,0xe8bf85);
                    for(int i=0;i<5;i++) Lodge(14*i-10,12);
                    Stamp(17,1,
                        "......k......","......krrr...",".....kyk.....","....kgygk....","...kggggpk...",
                        "..kgggggppk..",".kkkkkkkkkkk.",".khhkkkkkhbk.",".khkwwwwwkbk.",".khkwwkwwkbk.",
                        ".khkwwkkwkbk.",".khkwwwwwkbk.",".khbkkkkkbbk.","khhaaaaaahhhk","ksssssssssssk",
                        ".kawwawawbsk.",".kaakakaaksk.",".khhhhhhhbsk.","kkkkkkkkkkkkk","kwhhkkkkkhhbk",
                        "kwhkddlddkhbk","kwhkllcllkhbk","kwhklllllkhbk","kwhkcckcckhbk","kwhkllkllkhbk",
                        "kkkkkkkkkkkkk");
                    Tree(3,28,16); Tree(44,28,16);
                    for(int i=0;i<4;i++) p.Box(17-i*2,27+i,14+i*4,1,i%2==0?0xffdaa2u:0xaf7852);
                    Flowers(0,9); Flowers(39,9);
                    break;
                case 'D':
                    Sky(36);
                    Peak(46,11,0x9fcdbf,0x7cb8b0);
                    Lake(17,0x89dfdb,0x1e789c,0xc5f2dc);
                    for(int i=0;i<12;i++) p.Box(0,20+i,18+i+random.Next(4),1,i<3?0x759e53u:0x344f54);
                    Stamp(7,1,"......k......",".....krk.....","....krruk....","...kkkkkkk...",
                        "...kwyyybk...","...kwytthk...","..kkkkkkkkk..","...kwwaalk...","...kwwaalk...",
                        "...krrtuuk...","..krrttuusk..","..kwwwdaalk..","..kwwwdaalk..","..kwwwwaalk..",
                        "..krrrttuuk..",".krrrrttuusk.",".kwwwkkwaalk.",".kwwkbbkwaak.",".kwwkbbkwaak.",
                        ".kwwkbbkwaak.","kkkkkkkkkkkkk");
                    p.Box(0,22,23,1,0xb6cf59);
                    for (int i=0; i<17; i++)
                        p.Box(random.Next(21),random.Next(23,32),random.Next(1,5),1,i%2==0 ? 0x607157u : 0x254551);
                    Stamp(23,7,"ll.ll","..l..");
                    Stamp(28,5,"l.l",".l.");
                    Boat(31,11,false);
                    Flowers(0,19);
                    break;
                case 'E':
                    Sky(15,0xff9e93,0xffeda5);
                    Peak(30,6,0xaaa4aa,0x89809a,3);
                    Ridge(0xb99485,0x785466);
                    Lake(20,0x67cfc1,0x3e8892,0x99e6d2);
                    Lodge(21,8);
                    p.Box(20,22,25,2,0x584455);
                    p.Box(21,24,20,1,0x459594);
                    p.Box(24,25,8,1,0x459594);
                    for(int i=0;i<8;i++)
                    {
                        int x = i*7-4;
                        p.Disc(x,31,3,0x584455);
                        p.Box(x-2,28,4,1,0xa48e82);
                    }
                    for(int i=0;i<3;i++)
                        Stamp(11+i*6,16+i%2*2,"..w",".w.",".w.","..w","..w",".w.","w..");
                    p.Box(4,12,3,18,0x704045);
                    for(int i=0;i<14;i++)
                    {
                        int x=random.Next(-3,13),y=random.Next(7,14);
                        p.Disc(x,y,4,0xc9566e);
                        p.Disc(x-1,y-2,3,0xfb92a0);
                        p.Box(x-2,y-4,3,1,0xffdecb);
                    }
                    p.Box(13,25,3,1,0xff8ba1); p.Box(33,27,2,1,0xffb1ab);
                    break;
                case 'F':
                    Sky(35,0xc56878,0xffb34b);
                    Peak(0,6,0xb85c53,0x843e48);
                    Peak(44,9,0xde7755,0x823949);
                    Ridge(0x8a4950,0x582f42);
                    for (int i=0;i<2;i++)
                    {
                        int x=9+i*8, y=5+i*4;
                        p.Box(x,y,5,18,Ink);
                        p.Box(x+1,y,2,18,0xb95839);
                        p.Box(x-1,y,7,2,0x66343a);
                        p.Box(x+1,y+4,3,2,0xf29c52);
                        for (int j=0; j<4; j++)
                            p.Disc(x+1-j*3, y-2-j, 1+j/2,0x663b4c);
                    }
                    Shade(22,31,0x984745,0x332944);
                    for(int i=0; i<3;i++)
                        Stamp(7+i*8,14,"......kkk","....kkhsk","..kkhbbsk","kkhhbbssk",
                            "ksbbbbssk","ksssssssk","ksytytysk","kstutursk","ksssssssk","ksbrtrbsk","kkkkkkkkk");
                    Stamp(31,9,"....kk....","...khsk...", "..khssk...",".kkhhhhkk.","ksssssssskk",
                        ".skrrrrks.","..skttks..","..skttks..","...kttk...","...kyyk...","...ktyk...","...kyyk...");
                    for(int i=0;i<12;i++)
                    {
                        int x=34-i/2+(int)(1.7*Math.Sin(i*.6));
                        p.Box(x,20+i,4+i,1,0xef4a20);
                        p.Box(x+1,20+i,2+i,1,0xff9828);
                        p.Box(x+1+random.Next(i/3+1),20+i,1+i/2,1,i%5==0 ? Milk : Gold);
                    }
                    for(int i=0; i<5; i++) p.Disc(i*6,31-random.Next(4),4,0x362939);
                    for(int x=1; x<27; x+=5)
                        p.Box(x,random.Next(27,31),random.Next(2,5),1,0x70404a);
                    break;
                case 'G':
                    Sky(7,0x3983c6,0x91dee2);
                    Lake(17,0x79dcd1,0x2866a4,0xd0f9d5);
                    for(int i=0;i<13;i++)
                    {
                        int x = 31-(i-4)*(i-4)/2;
                        p.Box(0,19+i,x,1,i<4?0x94bc48u:0x356460);
                        if(i==4) p.Box(0,23,x,1,0xd8c062);
                    }
                    for(int i=0; i<24; i++)
                        p.Box(random.Next(0,21),random.Next(20,26),3,1,i%2==0 ? 0x669d4au : 0xc6d647);
                    Turbine(38,13,7); Turbine(29,11,9); Turbine(15,10,13);
                    Flowers(0,15);
                    break;
                case 'H':
                    Sky(25,0x5a98c5,0xffdd9e);
                    Peak(27,4,0x70a0b2,0x487694,4);
                    Peak(13,10,0x5f9289,0x4d7e83);
                    Shade(17,31,0xc8e7cd,0x4b8f94);
                    Cloud(15,17); Cloud(28,21); Cloud(8,26);
                    for(int x=0; x<48; x++)
                    {
                        if (x is > 11 and < 37) continue;
                        int t = random.Next(12,15);
                        p.Box(x,t,1,32-t,x%6<2 ? 0x29515bu : 0x3b6a6b);
                        p.Box(x,t,1,3,0x79ae4d);
                    }
                    for(int x=8; x<41; x++)
                    {
                        int j=11-(x-24)*(x-24)/60;
                        if (x%3 == 0) p.Box(x,j,1,6,0x573748);
                        p.Box(x,j,1,1,0x623f4a);
                        p.Box(x,j+5,1,2,0x623f4a);
                        p.Box(x,j+5,1,1,0xe99754);
                    }
                    p.Box(8,6,2,10,0x573748);
                    p.Box(39,6,2,10,0x573748);
                    Tree(2,17,15); Tree(45,18,14);
                    Tree(8,32,11); Tree(39,33,13);
                    break;
                case 'I':
                    Sky(38,0x72bcb5,0xffdead);
                    Ridge();
                    Shade(18,31,0xd59454,0x71524a);
                    for(int i=0; i<3; i++)
                    {
                        int x=i*13+5;
                        for(int y=0;y<13;y++)
                        {
                            int c=x+6+(i-1)*y;
                            p.Box(c-3-y/3,19+y,7+y*2/3,1,y%2==0?0x684239u:0x412e34);
                            p.Box(c-2-y/3,19+y,1,1,0xdcbd7a);
                            p.Box(c+2+y/3,19+y,1,1,0xdcbd7a);
                        }
                        Stamp(x,8,".....kkk.....","...kkgggkk...",".kkggggpppkk.","kggggggpppggk","kkkkkkkkkkkkk",
                            "khaaahhhhhhbk","khaakkkkahhbk","khakddddkkhbk","khaklkklkkhbk","khakkkkkkkhbk","khakkkkkkkhbk","khakkkkkkkhbk");
                    }
                    Stamp(18,13,"..kkkkkkk..",".klllclllk.","krrrrrrrrrk","krwwrwrwwrk","krcclrclcrk",
                        "krcclrlccrk","krrrrrrrrrk","kuyyywyytuk","krrrtttrrrk","krawrrrwark","kuuuuuuuuuk",".kddkkkddk.",
                        ".kkkkkkkkk.");
                    Stamp(4,13,".kkk.","krrrk","kryrk","kkkkk","kgggk","kkkkk","..s..","..s..","..s..","..s..","..s..");
                    Flowers(0,4); Flowers(43,5);
                    break;
                case 'J':
                    Night();
                    p.Disc(34,7,5,0xffdf90); p.Disc(36,6,4,0x3b4376);
                    Ridge(0x555986,0x35365d);
                    Lake(18,0x7773a1,0x1d365d,0xb9a8cf);
                    for(int i=0; i<11;i++) p.Box(random.Next(30,35),18+i,random.Next(2,7),1,0xffbb7c);
                    Boat(13,10,true);
                    p.Box(25,27,24,3,0x312a4c); p.Box(25,27,23,1,0xdb8455);
                    for(int x = 27; x < 49; x+=8)
                    {
                        p.Box(x,23,2,9,0x2a2946); p.Box(x,23,2,1,0xee9b5a);
                    }
                    Stamp(38,13,"sssss","syyys","sttts","syays","sssss","..k..","..k..","..k..","..k..","..k..","..k..","..k..","..k..","..k..");
                    break;
                case 'K':
                    Sky(34,0x659ed6,0xfffce3);
                    Peak(36,8,0x6895c4,0x4d6ca2,5);
                    Peak(12,3,0x73accc,0x375486,7);
                    Peak(1,12,0x447ba1,0x315781,4);
                    Shade(22,31,0x93d1ed,0xfdf9e6);
                    Tree(8,27,13,true); Tree(42,29,18,true); Tree(2,31,20,true);
                    for(int x=0; x<48; x++) p.Dot(x,18-x/3,Ink);
                    Stamp(20,8,".......kk....","......kk.....",".....kk......",".....kk......",
                        "..kkkkkkkk..",".krrrrrrrrk.","kttttttttttk","kwcckcckccck","kcllkllklllk","krrrurrurrrk",
                        "kruuurrruurk",".kurrrrrruk.","..kkkkkkkk..");
                    break;
                case 'L':
                    Night();
                    for(int x=0;x<48;x++)
                    {
                        int j=7+(int)(Math.Sin(x*.21)*3 + Math.Sin(x*.4));
                        int n = random.Next(2,8);
                        p.Box(x,j-n,1,n,0x297588);
                        p.Box(x,j-n/2,1,n/2,0x35b6ad);
                        p.Dot(x,j,0x95f0b7);
                    }
                    Peak(10,12,0x467e9c,0x344277,4); Peak(41,14,0x2d566e,0x354273,2);
                    Shade(23,31,0x6ab6bc,0x456988);
                    Tree(5,29,15,true); Tree(10,26,10,true);
                    Stamp(16,6,"...............kkk.....","..............kwwdk....",".............kwcdkk....",".........kkkkwcdkk.....",
                        ".......kkcclkcdkk......",".....kkccldkkdkkk......","....kwccldkkkklldk.....","...kwccldkkkklldddk....","..kwccldkkkkllddddnk...",
                        "..kwclldkkkllddddnnk...",".kwcllddddlllddddnnnk..",".kcllldddlllddddnnnnk..","kkkkkkkkkkkkkkkkkkkkkkk","kcccccccccllllllllllllk",
                        ".kkkkkkkkkkkkkkkkkkkkk.",".kcccllllddddddnnnnnk..",".kcttlyyldttdndttdnnk..",".kcyylyyldyydddyydnnk..",".kcllllldddddddnnnnnk..",
                        "kkkkkkkkkkkkkkkkkkkkkk.");
                    Tree(44,30,17,true); Flowers(33,12);
                    break;
            }
        }

        private void Night()
        {
            Shade(0,25,0x1b284f,0x79639c);
            for(int i=0;i<32;i++) p.Dot(random.Next(48),random.Next(16),i%3==0?Milk:0x83a1cd);
        }

        private void Boat(int x,int y,bool night)
        {
            Stamp(x,y,"......k......",".....wk......","....wwky.....","...wwwkay....",
                "...wawkaay...","..waaakaaay..",".wwaaakaaaay.",".aaaaakaattt.","......k......",
                "kkkkkkkkkkkkk",".sbbbbbbbbbs.","..sssssssss..");
            p.Box(x+3,y+12,8,1,night?0x35345fu:0x346a84);
        }

        private void Turbine(int x,int y,int size)
        {
            p.Box(x,y,2,size,0x4487a2);
            p.Box(x,y,1,size,Milk);
            int r = size*2/3;
            for(int j=1; j<=r; j++)
            {
                p.Dot(x-j/4-1,y-j,0x4896aa);
                p.Dot(x+j,y+j/3+1,0x4896aa);
                p.Dot(x-j*3/4,y+j*2/3+1,0x4896aa);
            }
            for(int j=1; j<=r; j++)
            {
                p.Box(x-j/4,y-j,j<r/2?2:1,1,Milk);
                p.Box(x+j,y+j/3,1,j<r/2?2:1,Milk);
                p.Box(x-j*3/4,y+j*2/3,1,j<r/2?2:1,Milk);
            }
            p.Disc(x,y,1,0xe2512c);
            p.Dot(x,y,Gold);
        }

        private void Mill()
        {
            Stamp(14,6,"......sss......",".....strus.....","....strrrus....","...strrrruus...","..strrrrruuus..",
                ".sssssssssssss.","...swwaahhbs...","...swaaahhbs...","...swayyhhbs...","..swwwyyyybbs..","..swwakkkhbbs..",
                "..swwakckhbbs..","..swwahhhhbbs..",".swwaaassahbbs.",".swwaaskksahbs.",".swwaaskksahbs.",".swwaasbksahbs.",
                "sssssssssssssss");
            // Blades in four rotated quadrants, with a dark trailing edge.
            for(int n=0;n<4;n++)
            for(int i=0;i<11;i++)
            for(int j=0;j<(i>3?4:2);j++)
            {
                int a=i,b=i/2+j-1;
                for(int k=0;k<n;k++) (a,b)=(-b,a);
                p.Dot(21+a,11+b,j==0||i==10||j==3?0x6f422cu:i%3==0?0xe6ae54:Milk);
            }
            p.Disc(21,11,2,0x73362f); p.Disc(21,11,1,Gold);
        }
    }
}
