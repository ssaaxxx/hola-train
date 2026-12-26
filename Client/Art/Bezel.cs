using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace Hola.Train;

// Five-colour pixel bevels: keyline, lower edge, upper edge, face and glint.
public sealed class Bezel : Decorator
{
    public static readonly StyledProperty<string> FaceProperty = AvaloniaProperty.Register<Bezel,string>(nameof(Face),"paper");
    public string Face { get=>GetValue(FaceProperty);set=>SetValue(FaceProperty,value); }
    static Bezel() => AffectsRender<Bezel>(FaceProperty);

    private static IBrush[] Paint(string values) => values.Split(' ').Select(s=>Brush.Parse("#"+s)).ToArray();
    private static readonly IBrush[] Wood=Paint("361F20 502C24 AE6B36 74402B CA8242"),
        Plate=Paint("371F20 522F26 AA6036 82462C C87940"),
        Brown=Paint("301F21 6D3423 FFC16A 422C27 AC6034"),
        Navy=Paint("30232A 162D30 5D9282 295451 86B09A"),
        Night=Paint("132024 1F3435 527267 304744 7B9783"),
        Paper=Paint("482A21 CB8A4D FFF1BA F9DF9F FFF4CB"),
        Candle=Paint("784328 DDAC64 FFF3C6 FFEABA FFF7DB"),
        Copper=Paint("562D22 B66021 FFFFBE FFB73F FFE276"),
        Apple=Paint("343423 205033 9ED880 418652 A4D882"),
        Ticket=Paint("433128 BD7D3C FFE9AC FFF0C1 FFFFF5"),
        Pine=Paint("202D25 2E633C B6EA83 376846 FFEAC1"),
        Marked=Paint("2A4930 558449 E5F4B7 C8E69A FFFECF"),
        Blueprint=Paint("102328 152E33 507176 30494F 73998F"),
        Grain=Paint("693926 915234");

    public Bezel() => ActualThemeVariantChanged+=(_,_)=>InvalidateVisual();

    public override void Render(DrawingContext c)
    {
        int w=(int)Math.Round(Bounds.Width),h=(int)Math.Round(Bounds.Height);
        if (w<8 || h<8) return;
        using var pixels = c.PushRenderOptions(new RenderOptions { EdgeMode = EdgeMode.Aliased });
        bool dark=ActualThemeVariant==ThemeVariant.Dark;
        var p=Face switch
        {
            "plank"=>Wood, "rim"=>Plate, "well"=>Brown, "sign"=>Navy, "coin"=>Copper,
            "blueprint"=>Blueprint,"stamp"=>Apple, "marked"=>dark?Pine:Marked,
            "pass"=>dark?Night:Ticket,"button"=>dark?Night:Candle,"ticket"=>dark?Night:Ticket,_=>dark?Night:Paper
        };
        bool rail=Face=="plank";
        bool large=Face is "pass" or "paper" or "ticket" or "sign";
        int lip=rail?0:h>=40?4:3;
        int cut=rail?0:large?6:4;
        RectF(0,0,w,h,p[0],cut);
        RectF(2,2,w-4,h-4,p[1],Math.Max(0,cut-2));
        RectF(2,2,w-4,h-2-lip,p[2],Math.Max(0,cut-2));
        RectF(4,4,w-8,h-4-lip,p[3],Math.Max(0,cut-4));
        if(rail||Face=="rim")
        {
            for (int y=8;y<h-6;y+=13)
            {
                for(int x=9+y*23%37;x<w-12;x+=79+(x+y)%29)
                {
                    int width=Math.Min(w-x-6,14+(x*13+y*2)%35);
                    Line(x,y,width,2,Grain[0]);
                    Line(x-2,y+2,width/2,1,Grain[1]);
                }
            }
        }
        if(large||Face=="rim")
        {
            int edge=large?8:7;
            foreach (int x in new[]{edge,w-edge-4})
            foreach (int y in new[]{edge,h-edge-6})
            {
                Line(x,y,4,5,p[1]);
                Line(x,y,3,3,Face=="rim"?Copper[3]:p[2]);
                Line(x,y,2,2,p[4]);
            }
        }
        if(Face=="pass")
        {
            Line(12,3,w-24,2,p[4]);
            for(int x=17;x<w-19;x+=10)Line(x,h-7,6,2,p[1]);
        }
        if(Face is "stamp" or "coin")
        {
            Line(6,4,w-12,2,p[4]);
            Line(4,6,2,h-13,p[2]);
        }
        void Line(int x,int y,int width,int height,IBrush b)
        {
            if(width>0&&height>0)c.FillRectangle(b,new Rect(x,y,width,height));
        }
        void RectF(int x,int y,int width,int height,IBrush b,int d)
        {
            if(d==0||height<=d*2||width<=d*2) { Line(x,y,width,height,b);return; }
            Line(x,y+d,width,height-2*d,b);
            for(int j=0;j<d;j+=2)
            {
                int n=d-j;
                Line(x+n,y+j,width-2*n,2,b);
                Line(x+n,y+height-j-2,width-2*n,2,b);
            }
        }
    }
}
