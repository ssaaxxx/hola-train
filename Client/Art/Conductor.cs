using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using SkiaSharp;

namespace Hola.Train;

internal sealed class Conductor : Control
{
    private static readonly Lazy<Bitmap> Portrait = new(CreatePortrait);

    public Conductor(int size)
    {
        Width = Height = size;
        IsHitTestVisible = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
    }

    public override void Render(DrawingContext context) =>
        context.DrawImage(Portrait.Value, new Rect(Bounds.Size));

    private static Bitmap CreatePortrait()
    {
        using var pixels = Draw();
        using var data = pixels.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = data.AsStream();
        return new Bitmap(stream);
    }

    internal static SKBitmap Draw()
    {
        ReadOnlySpan<string> rows =
        [
            ".............kkkkkkkkkk.................",
            "...........kkkmmffffmmkkkk..............",
            "........kkmmffffkkkkmmmmllkk............",
            "....kkkkkmffmmmkyyyykmmmlllkkkkk........",
            "...kcyykmffmmmkywwaygkmmmllllkyk........",
            "...kcykmfmkkyykyayyygkyykklddkok........",
            "...kqokmmmkayyyyaayygyyygkddkkok........",
            "...kqopklllkggygyayygyggkdddkpok........",
            "...kqopRkkdddkkgyyyggkkdddkkRpok........",
            "...kqopRkygggggkkkkkkgggggykRpok........",
            "...kqopRkyaaaayyyyyyyyyyyygkRpsk........",
            "...kqorRklddddddddddddddddlkrosk........",
            "...kqssskkllljjjjjjjjjjjllkksssk........",
            "....koskkjjjjjkkkkkkkkjjjjjksok.........",
            ".....kssookkkjjjjjjjjjjkkkooosk.........",
            ".....ksssoosokkkkkkkkkkososssok.........",
            ".....kttoqqoooootssstoooooqqttk.........",
            ".....koooooooooqoostsooqooooook.........",
            ".....kottokkkooooooooookkkottok.........",
            ".....koookwwkkooooooookwwkkoook..kkkk...",
            ".....kttokwwkkooooooookwwkkootk.kkaaak..",
            "kkk..kpookkkkkooobbcookkkkkopokkkkaakkk.",
            "...kkkpppkhhbkccckkkcckhhbkpkaaykwPpkaak",
            ".....kqqockkkwwwwkkwwwwkkkcckwppwpPpwppk",
            "..kkkkscccwwwwwkwwkwwkwwwwcckcPPwPPpwPPk",
            "kkk..ktbcccwwwwwkkTkkwwwwccbkcwwwwwcwwck",
            "......kkbcccwwwwwkPkwwwwcccbkkwcwPPwcwck",
            "........kkbbcccccwwwwwwccckkkkwcPppPcwck",
            "........kkkkbbbbbbbbbbbbkkkkkkwPppppPwck",
            ".......kayygkkkkkkkkkkkkgyyakkwwPppPwcck",
            "......kyyygkjjmwwrrwwmjjkgyggkbwwwwccbk.",
            "......kfyggkkjjmwrTrwmjjkkgggkgbbbbbgk..",
            "......kfmllddkjmkrrkmjkddllddkyyyyyyyk..",
            ".....kkklldddkddkrrkddkdddlldklgggggdk..",
            "....kccckkdgygddkrRkddgygdkllkmlllldk...",
            "...kawwwckdaggddkRRkddaggdkldkjllldk....",
            "...kwwcwwkkdddddkkRkkdddddkkdkjdddk.....",
            "...kcwbwckkkkkkkkkkkkkkkkkkkkkkkkk......",
            "....kbkbk...............................",
            ".....kkk................................",
        ];

        var image = new SKBitmap(40, 40);
        for (int y = 0; y < 40; y++)
        for (int x = 0; x < 40; x++)
        {
            uint color = rows[y][x] switch
            {
                '.' => 0x00000000, 'k' => 0xff211c2b,
                'j' => 0xff23304b, 'd' => 0xff2a4264, 'l' => 0xff385f85,
                'm' => 0xff5484b3, 'f' => 0xff8bbfe1, 'h' => 0xff945337,
                'g' => 0xffdf8326, 'y' => 0xffffca39, 'a' => 0xffffed88,
                'r' => 0xfff75446, 'R' => 0xffdb3e32, 'T' => 0xff951d31,
                'p' => 0xffffa094, 'P' => 0xfff76c78, 'b' => 0xffca7648,
                't' => 0xffb34a27, 's' => 0xffe67224, 'o' => 0xffffa33d,
                'q' => 0xffffcf66, 'c' => 0xffffd99a, 'w' => 0xfffffae0,
                _ => throw new InvalidOperationException()
            };
            image.SetPixel(x, y, new SKColor(color));
        }
        return image;
    }
}
