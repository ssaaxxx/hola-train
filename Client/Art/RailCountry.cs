using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;

namespace Hola.Train;

internal sealed class RailCountry : Control
{
    private const int W = 384, H = 272;
    // Two immutable backgrounds shared across itinerary edits, under 0.8 MiB in total.
    private static readonly Lazy<SKImage> Day = new(() => PixelArt.Sprite(W, H, false, Paint));
    private static readonly Lazy<SKImage> Night = new(() => PixelArt.Sprite(W, H, true, Paint));
    private readonly bool night;

    public RailCountry(bool night)
    {
        this.night = night;
        IsHitTestVisible = false;
    }

    public override void Render(DrawingContext context)
    {
        if (Bounds.Width > 0 && Bounds.Height > 0)
            context.Custom(new Landscape(new Rect(Bounds.Size), night));
    }

    private sealed class Landscape(Rect bounds, bool dark) : ICustomDrawOperation
    {
        public Rect Bounds => bounds;
        public void Dispose() { }
        public bool Equals(ICustomDrawOperation? other) => false;
        public bool HitTest(Point p) => false;
        public void Render(ImmediateDrawingContext context)
        {
            using var lease = (context.TryGetFeature(typeof(ISkiaSharpApiLeaseFeature)) as ISkiaSharpApiLeaseFeature)?.Lease();
            if (lease == null) return;
            using var paint = new SKPaint { FilterQuality = SKFilterQuality.None };
            lease.SkCanvas.DrawImage((dark ? Night : Day).Value,
                new SKRect(0, 0, (float)bounds.Width, (float)bounds.Height), paint);
        }
    }

    private static void Paint(PixelArt p)
    {
        var rng = new Random(48037);
        uint C(uint sun, uint moon) => p.Shade(sun, moon);
        uint grass = C(0xB4D875, 0x406D5C), light = C(0xC7E283, 0x497B60), fern = C(0x9ACA72, 0x376459),
            shade = C(0x79B565, 0x325953), line = C(0x38765A, 0x183C43), leaf = C(0x559550, 0x245456),
            shore = C(0xFBE096, 0x798D78), sand = C(0xE2B96B, 0x5E7772), soil = C(0xB57D50, 0x50465A),
            wood = C(0x7A533F, 0x322E48), foam = C(0xE3FFF0, 0x77BEC5), surf = C(0x74E0D4, 0x377D97),
            sea = C(0x42C1CD, 0x275D7E), deep = C(0x368DC1, 0x223F68), river = C(0x42B4CB, 0x2A6487),
            cloud = C(0xFFF9D4, 0xB5CAE1), gold = C(0xFFCF54, 0xFFBE62), pink = C(0xF78253, 0xE77E62);

        void Oval(int x, int y, int a, int b, uint color)
        {
            for (var i = -b; i <= b; i++)
            {
                int w = (int)Math.Round(a * Math.Sqrt(1 - i*i / ((b+.25)*(b+.25))));
                p.Box(x-w,y+i,2*w+1,1,color);
            }
        }

        void Peak(int x, int y, int h, bool snow)
        {
            uint sunny = C(0xADA994, 0x5A6486), shadow = C(0x737D81, 0x36476A);
            Oval(x,y,h+3,5,shade);
            for (var i = 0; i < h; i++)
            {
                int row = y-h+i, w = 2 + i*9/10 + (i/5)%2, split = (i/4) - i*2/5;
                int ridge = x+split;
                bool cap = snow && i<h*3/8;
                p.Box(x-w-1,row,2*w+3,1, C(0x596D74, 0x273C58));
                p.Box(x-w,row,w+split,1,cap ? cloud : sunny);
                p.Box(ridge,row,w-split+1,1,cap ? C(0xC4DEF1,0x7885AE) : shadow);
                p.Box(x-w,row,Math.Min(3,i/3),1,cap ? cloud : C(0xD8C49E,0x777DA0));
                if (i>6 && i%8>1)
                {
                    p.Box(ridge-i/3,row,2,1,cap ? cloud : C(0x938D80,0x445074));
                    p.Box(ridge+i/2,row,2,1,cap ? cloud : C(0x616D76,0x2F405F));
                }
            }
            if (snow)
            {
                var sy = y-h+h*3/8;
                p.Slash(x-h/4,sy,h/6,-1,cloud,2);
                p.Slash(x,sy,h/8,1,C(0xC4DEF1,0x7885AE),2);
            }
        }

        void Tree(int x, int y, int size, bool pine, bool autumn)
        {
            uint top = autumn ? C(0xFFCF64,0xA58C63) : C(0xA7D94E,0x4C9566);
            uint mid = autumn ? C(0xF39A49,0x87615D) : C(0x6EBA52,0x357760);
            uint dark = autumn ? C(0xBB6740,0x674757) : leaf;
            Oval(x+1,y,size+1,2,shade);
            p.Box(x-1,y-size,2,size+1,wood);
            if (pine)
            {
                for (int j = 0; j < 3; j++)
                {
                    int r = size-2+j, peak = y-2*size-5+j*size/2;
                    for (int k = 0; k <= r+2; k++)
                    {
                        int w = k*r/(r+2);
                        p.Box(x-w,peak+k,2*w+1,1,line);
                        if (k>0 && k<=r+1)
                        {
                            p.Box(x-w,peak+k,w+1,1,mid);
                            p.Box(x-w,peak+k,1,1,top);
                            if (w>1) p.Box(x+1,peak+k,w-1,1,dark);
                        }
                    }
                }
            }
            else
            {
                var crown = y-size-3;
                p.Disc(x,crown,size,line);
                p.Disc(x,crown-1,size-1,dark);
                p.Disc(x-1,crown-2,size-2,mid);
                p.Disc(x+size/2,crown-2,2,mid);
                p.Disc(x-2,crown-3,2,top);
                p.Box(x+1,crown-4,2,1,top);
                if (!autumn && rng.Next(5)==0)
                {
                    p.Box(x,crown,2,2,pink);
                    p.Box(x+2,crown-3,2,2,pink);
                }
            }
        }

        void Grove(int x, int y, int w, int h, int count, bool pine = false, bool autumn = false)
        {
            Oval(x,y,w,h,fern);
            for (int i = 0; i < count; i++)
            {
                int v = (2*h*i/count) - h;
                int spread = (int)(w*Math.Sqrt(1.0 - .86*v*v/(h*h)));
                Tree(x+rng.Next(-spread,spread+1),y+v,rng.Next(4,7),pine||rng.Next(3)==0,autumn && rng.Next(3)!=0);
            }
        }

        p.Box(0,0,W,H,grass);
        for (int i=0; i<150; i++)
            Oval(rng.Next(W),rng.Next(H),rng.Next(11,38),rng.Next(4,15), i%3==0?light:fern);
        for (var i=0; i<1150; i++)
        {
            int x=rng.Next(W), y=rng.Next(H);
            p.Box(x,y,rng.Next(1,5),1,i%2==0?shade:light);
            if (i%3==0) p.Box(x+2,y-1,1,1,light);
        }

        // Wheat and kitchen gardens around the south-west village.
        void Field(int x, int y, int w, int h, bool wheat)
        {
            for (int j = -2; j <= h+2; j++)
            {
                int u=x-j/2,v=y+j;
                p.Box(u-2,v,w+4,1,shore);
                if (j<0 || j>=h) continue;
                p.Box(u,v,w,1,soil);
                if (j==0||j==h-1) continue;
                for(int a=1; a<w-2; a+=4)
                {
                    p.Box(u+a,v,3,1,wheat?C(0xEFAA47,0xAA7A44):leaf);
                    p.Box(u+a,v,2,1,wheat?C(0xFFE36E,0xCE9F57):C(0xCAD95A,0x829647));
                    if(rng.Next(6)==0)p.Dot(u+a+1,v,wheat?cloud:gold);
                }
            }
        }
        Field(16,180,28,27,true);
        Field(50,180,29,27,false);
        Field(48,212,31,33,true);
        Field(85,212,22,33,true);
        Field(73,250,30,24,false);
        Field(5,254,30,24,true);
        Grove(15,157,19,10,14);
        Grove(98,198,13,9,8,false,true);
        Grove(44,268,23,10,18);
        Grove(134,230,13,8,6,true);

        // Stagger ridges, and let warmer woods give way to pine at altitude.
        for (int x=-8; x<W; x+=23)
            Peak(x, 10+rng.Next(7), rng.Next(14,29), x>214);
        Peak(138,58,43,false);
        Peak(224,51,27,false);
        Peak(319,40,38,true);
        Peak(345,48,27,true);
        Peak(379,55,62,true);
        Peak(350,81,35,true);
        Peak(321,86,29,true);
        Peak(382,92,44,true);
        Grove(49,36,46,12,20,true);
        Grove(10,87,25,20,18,true);
        Grove(91,146,18,10,10);
        Grove(137,117,20,11,10,false,true);
        Grove(158,51,25,10,12);
        Grove(225,76,22,9,12,true);
        Grove(279,25,27,15,16);
        Grove(356,96,42,13,23,true);
        Grove(294,158,23,8,10);
        Grove(116,9,23,6,10);
        Grove(345,128,28,10,9,true);

        // A spring lake west of the falls.
        for (int j=-17;j<=17;j++)
        {
            int w=(int)(28*Math.Sqrt(1-j*j/311d)+4*Math.Cos(j*.38));
            int x=85-w+j/2,y=77+j;
            p.Box(x-3,y,w*2+6,1,shade);
            p.Box(x-2,y,w*2+4,1,shore);
            p.Box(x-1,y,2*w+2,1,surf);
            if (w>2) p.Box(x+2,y,w*2-4,1,river);
            p.Box(x+rng.Next(2*w-2),y,3,1,surf);
        }
        Grove(78,57,21,6,9);
        Grove(65,97,14,6,6);
        Grove(109,83,14,8,7);
        Oval(86,73,7,3,foam);
        Oval(86,72,6,3,leaf);
        Tree(86,72,4,false,true);
        Grove(111,159,15,9,6);
        Grove(261,109,18,11,11);
        Grove(230,188,21,8,11,false,true);
        Grove(128,265,14,5,7);
        Grove(293,206,13,7,9,false,true);

        for (int i=0;i<86;i++)
        {
            int x=rng.Next(W), y=rng.Next(96,228);
            for (int k=0;k<4;k++)
            {
                int u=x+rng.Next(-4,5),v=y+rng.Next(-2,3);
                p.Dot(u,v+1,leaf);
                p.Box(u,v,2,1,i%3==0?gold:i%3==1?cloud:pink);
            }
        }

        // Winding river. Paint both banks in the same pass so the water hugs the bends.
        int RiverX(int y) => y < 216 ? (int)(178+14*Math.Sin(y*.066)+5*Math.Sin(y*.171))
            : (int)(191 + 4*Math.Sin((y-224)*.11));
        int RiverWidth(int y) => 5+(int)(2*Math.Sin(y*.083))+Math.Max(0,y-192)/8;
        for(int y=0;y<H;y++)
        {
            int x=RiverX(y), w=RiverWidth(y);
            p.Box(x-w-4,y,w*2+9,1,shade);
            p.Box(x-w-2,y,w*2+5,1,soil);
            p.Box(x-w-1,y,w*2+3,1,sand);
            p.Box(x-w,y,w*2+1,1,surf);
            p.Box(x-w+1,y,w*2-1,1,river);
            if(y%3==0) p.Box(x+rng.Next(-w,w-2),y,3,1,surf);
        }
        void Bridge(int y)
        {
            int x=RiverX(y), w=RiverWidth(y)+5;
            p.Box(x-w,y-3,2*w,9,wood);
            for(int u=x-w+1;u<x+w;u+=3)
            {
                p.Box(u,y-2,2,6,sand);
                p.Box(u,y+4,2,1,soil);
            }
            foreach(int z in new[]{y-4,y+2})
            {
                p.Box(x-w,z,2*w,1,shore);
                p.Box(x-w,z+1,2*w,1,wood);
                for(int u=x-w;u<=x+w;u+=w)
                {
                    p.Box(u-1,z-1,2,4,wood);
                    p.Box(u-1,z-1,2,1,shore);
                }
            }
        }
        Bridge(111);
        Bridge(175);
        int falls=RiverX(59);
        Oval(falls,86,23,7,shade);
        Oval(falls,85,21,7,surf);
        Oval(falls,85,19,6,river);
        Oval(RiverX(91),91,4,4,river);
        for(int x=falls-26;x<=falls+25;x+=6)
        {
            int h=rng.Next(12,19),y=82-h;
            p.Box(x,y,6,h,wood);
            p.Box(x,y,5,h-2,soil);
            p.Box(x,y,3,h/2,sand);
            p.Box(x-1,y-2,7,4,leaf);
            p.Box(x-1,y-2,7,2,light);
        }
        for(int x=falls-8; x<=falls+7; x++)
        {
            int y=62+rng.Next(5);
            p.Box(x,y,1,85-y,x%4==0?foam:x%6==0?river:surf);
            p.Box(x,y+3,1,rng.Next(2,11),foam);
            p.Disc(x,83+rng.Next(3),rng.Next(1,4),foam);
        }
        Grove(193,84,9,4,4,true);
        Grove(143,89,8,5,6,true);

        // Sea, tiny coves, white surf lines and sailboats off the south coast.
        int Coast(int x) => (int)(247 + 4*Math.Sin(x*.091) + 2*Math.Sin(x*.185)
            + Math.Max(0,145-x)*.8 - Math.Max(0,x-305)*1.23);
        for(int x=0;x<W;x++)
        {
            int y=Coast(x), w=rng.Next(3,6);
            if (y>=H) continue;
            bool mouth=Math.Abs(x-RiverX(y))<=RiverWidth(y);
            if (!mouth)
            {
                p.Box(x,y-w,1,w,shade);
                p.Box(x,y-w+2,1,w,shore);
                p.Box(x,y+1,1,3,sand);
            }
            if (!mouth)
            {
                p.Box(x,y+2,1,H-y,foam);
                p.Box(x,y+3,1,H-y,surf);
            }
            p.Box(x,y+(mouth ? 0 : 6),1,H-y,sea);
            p.Box(x,y+13+(int)(4*Math.Cos(x*.12)),1,H-y,river);
            p.Box(x,y+26+(int)(6*Math.Sin(x*.053)),1,H-y,deep);
        }
        for(int i=0;i<380;i++)
        {
            var x=rng.Next(143,W);
            var y=rng.Next(158,H);
            if(y>Coast(x)+5) p.Box(x,y,rng.Next(2,7),1,i%6==0?foam:surf);
        }
        void Boat(int x,int y,bool red)
        {
            Oval(x,y+1,11,1,deep);
            p.Box(x-6,y-1,13,2,wood);
            p.Box(x-8,y-3,17,2,red?pink:gold);
            p.Box(x,y-17,1,14,wood);
            for(int i=0;i<10;i++)
            {
                p.Box(x-i*2/3,y-14+i,i*2/3,1,cloud);
                if(i>2)p.Box(x+1,y-14+i,(i-2)*3/4,1,red?gold:foam);
            }
            p.Box(x+1,y-17,4,2,pink);
        }
        Boat(348,239,true);
        Boat(258,266,false);
        Boat(369,212,false);
        Oval(321,266,14,4,surf);
        Oval(321,265,12,4,shore);
        Oval(321,264,10,4,fern);
        Tree(321,263,5,false,false);
        Tree(314,264,4,false,false);
    }
}
