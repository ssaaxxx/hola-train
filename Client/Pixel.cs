using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Hola.Train;

// Hand drawn 16×16 sprites. Adjacent pixels of the same colour share a rectangle.
internal sealed class Pixel : Control
{
    private readonly string icon;
    private static readonly Dictionary<char, IBrush> Palette = new()
    {
        ['k'] = Brush.Parse("#203838"),
        ['w'] = Brush.Parse("#FFF5CD"),
        ['s'] = Brush.Parse("#A5B8A7"),
        ['y'] = Brush.Parse("#FFD85A"),
        ['a'] = Brush.Parse("#F69C36"),
        ['b'] = Brush.Parse("#AB542B"),
        ['r'] = Brush.Parse("#E15A35"),
        ['p'] = Brush.Parse("#FFA667"),
        ['h'] = Brush.Parse("#694133"),
        ['c'] = Brush.Parse("#8DE5F3"),
        ['t'] = Brush.Parse("#338ABE"),
        ['u'] = Brush.Parse("#254E78"),
        ['l'] = Brush.Parse("#C5E776"),
        ['g'] = Brush.Parse("#68AF65"),
        ['d'] = Brush.Parse("#327157"),
        ['e'] = Brush.Parse("#EDD39C"),
        ['n'] = Brush.Parse("#295451")
    };
    private static readonly Dictionary<string, string[]> Tiles = new()
    {
        ["server"] = ["..kkkkkkkkkk..",".kuuuuuuuuuuk.",".kuwwwwssuclk.",".kuwwwwssuclk.",".kuuuuuuuuuuk.","..kkkkkkkkkk..",".kuuuuuuuuuuk.",".kuwwwwssucyk.",".kuwwwwssucyk.",".kuuuuuuuuuuk.","..kkkkkkkkkk..",".....kuuk.....","...kkkkkkkk..."],
        ["medal"] = ["..uuuu..uuuu", "..ucctuutccu", "...uctuutcu", "...utcttctu", "....uhhhhu", "...hyyyyyyh", "..hywwyyyyah", ".hywwyybyyyah", ".hywyabbayyah", ".hyybbbbbbyah", ".hyyyaabaayah", "..haybyyybah", "...haaaaabh", "....hhhhhh"],
        ["circuit"] = [".....uuuuu", "..uuuttcccuu", ".uuccttuuutcu", ".uctu.....ucu", ".utu....ucccccu", ".utu.....ucccu", ".utu......ucu", ".utu.......u", ".utu..bbb..uu", ".uttubyyybucu", "..utbwyyaactu", "...uubyyaauu", ".....ubbaau", ".......bb"],
        ["cloud"] = [".....uuuuu","....uwwwwwu","...uwccccccu","..uuwccccccuu","uuwccccccccwwu","uwccccuuccccccu","uwcccuwwucccccu","uwccuwwwwuccccu","uccuccwwccucccu","utccccwwccccctu",".uttttwwtttttu","..uuuuuuuuuuu"],
        ["note"] = ["..........kkk", "......kkkkggk", "..kkkkggggllk", "..kgggllkkkkk", "..klkkkk..kgk", "..kgk.....kgk", "..kgk.....kgk", "..kgk...kkkgk", "..kgk..kllggk", ".kkgk..kgggdk", "kllgk..kdddk", "kggdk...kkk", "kddk", ".kk"],
        ["speaker"] = ["......kk...u", ".....kayk...u", "....kayyk.u..u", ".kkkayyyk..u.u", "kwwkyyyyk..u..u", "keekyyyak...u.u", "keekyyyak...u.u", "khhkaaaak..u..u", ".kkkaaaak..u.u", "....kbaak.u..u", ".....kbbk...u", "......kk...u"],
        ["help"] = ["....kkkkkkk", "..kkyyyyyyykk", ".kyywwwwyyyyak", ".kyyyhhhhyyyak", "kyyyhhyyhhyyaak", "kyyyyyyyhhyyaak", "kyyyyyyhhyyyaak", "kyyyyyhhyyyyaak", "kyyyyyhhyyyyaak", ".kyyyyyyyyyaak", ".kyyyyhhyyyaak", "..kaaaahhaakk", "...kkaaaaakk", ".....kkkkk"],
        ["tail"] = ["kk", "knk", "knnk", "knnnk", "knnnnk", "knnnnnk", "knnnnnnk", "nnnnnnnnn", "nnnnnnnnn"],
        ["coin"] = ["....bbbbbb", "..bbyyyyyabb", ".bywwyyyaaab", ".bywyaaayaab", "bywyabbyyaabb", "bywyybbyyaabb", "byyyybbyyaabb", "byyyybbyyaabb", "byayabbbaabbh", ".baayyyyaabb", ".bbaaaaaabb", "..hbbbbbbh"],
        ["science"] = ["....kkkkkk", "....wcssss", ".....kwwk", ".....kwck", ".....kwck", "....kwccck", "...kwcccttk", "..kwcwtctttk", ".kwccttttuutk", ".kctwttutuutk", ".kttttututttk", "..kuuuuuuuuk", "...kkkkkkkk"],
        ["pin"] = ["....bbbb", "..bbppprbb", ".bpprrrrrrb", ".brrbwwbrrb", ".brrbwwbrrb", ".brrrbbrrrb", "..brrrrrrb", "...brrrrb", "....brrb", ".....bb", ".....hh", "..ssssssss"],
        ["console"] = ["..kkkkkkkkkkk", "..krrrrryrrrk", "..khhhhhhhhhk", "..kwccckccctk", "..kwccckccttk", "..kttttkttttk", "..krrrrrrrrrk", "..kyyrrrrryyk", "..krrhhhhrrrk", "...kdddddddk", "...sksssssk", "..kk.....kk.", ".sss.....sss"],
        ["map"] = [".........rrr", "...kk...rrwrr", "..kelkk.rrrrr", "kkelllekkrrr", "kelwglwewgrk", "kglewlcwlgwk", "kgllwccgglek", "kllccewlglek", "kccggllewggk", "ktwglgeelyyk", "kelllekklwwk", "kkekkk..kkkk", "..k"],
        ["garage"] = [".....bbbb", "....bppppb", "..bbrrrrrrbb", ".brrrrrrrrrrb", "bhhhhhhhhhhhhb", ".keeeeeeeeeek", ".kekkkkkkkkek", ".kekwcccttkek", ".kekrrrrrrkek", ".kekwrrrrwkek", ".kekhhhhhhkek", "kkkkkkkkkkkkkk"],
        ["cargo"] = ["..hhhhhhhhhh", ".hyayayayayh", "hyyyyyyyyyyah", "hbbbbbbbbbbbh", "hyahpppphhaah", "haypaphhpabah", "hyapphhpppaah", "hayphhappabah", "hyahpphappaah", "haypppphhabah", "hbbbbbbbbbbbh", ".hhhhhhhhhhh"],
        ["passenger"] = [".....uuu", "...uutttuu", "...utwwttu", "...uuuuuuu", "...hppppph", "...heppeph", "....heeeh", "..uuttwttuu", ".uttttwttttu", ".utwttwttwtu", ".uttuuuuuttu", "..uu.....uu"],
        ["wood"] = ["....hhhhh", "...hyyyyyh", "..hyyyyyyhh", "..hyyayyhbh", "..hyyyyyhbh", "...hhhhhhbh", ".hhhhh.bhhhhh", "hyyyaahhyyyaah", "hyyaayhhyyyaah", "hyyayayhyayaah", "hyyyyyhhyyyyyh", ".hhhhh..hhhhh"],
        ["clock"] = ["....eeeeee", "..eehhhhhhse", ".ewhhhhhhhse", ".ehhhhhwhhhs", "ewhhhhwhhhhhs", "ewhhhhwhhhhhs", "ewhhhhwwwhhhs", "ewhhhhhhhhhhs", ".ehhhhhhhhhs", ".eshhhhhhhhs", "..sshhhhsss", "....ssssss"],
        ["stamp"] = [".....hhhhh", "...hhyyyyyhh", "..hywwyyyyyah", "..hwybbbbbyaah", ".hywbyywyyrbah", ".hybrrywyrrbah", ".hybrwwwwwrbah", ".hybrryyyrrbah", "..habyyryybah", "..haabbbbbaah", "...hhhaaaahh", "...hrrhhhhbh", "..hprrh.hrrrh", "..hbbbh.hbbbh", "..h..h...h..h"],
        ["journal"] = ["..hhhhhhhhhh", ".hyyyyyyyyah", ".hyeeeeeeeah", ".hyhbbbbbbah", ".hyweeeeeeyh", ".hyhbbbbbeah", ".hyeeeeeeeah", ".hyeeyryeeah", ".hyyyyryyyah", ".hheeeeeeeeh", ".heeeereeeeh", "..hhhhhhhhhh"],
        ["gear"] = [".....www", "..ww.www.ww", ".wwwwwwwwwww", "..wwwwwwwww", "..www...www", "wwww.....wwww", "wwww.....wwww", "wwww.....wwww", "..www...www", "..wwwwwwwww", ".wwwwwwwwwww", "..ww.www.ww", ".....www"],
        ["mini"] = ["wwwwwwwwwwwwww", "w............w", "w............w", "w............w", "w.....yyyyyyyw", "w.....y.....yw", "w.....y.....yw", "w.....y.....yw", "w.....yyyyyyyw", "wwwwwwwwwwwwww"],
        ["lock"] = ["....wwwww", "...wsssssw", "..wws...sww", "..ws.....sw", "..ws.....sw", ".byyyyyyyyyb", ".bywwyyyyaab", ".byyyhhhyaab", ".bayyhhhyaab", ".bayyyhyyaab", ".baaaaahaaab", ".bbbbbbbbbbb"],
        ["go"] = ["..kk", "..kkkk", "..kkkkkk", "..kkkkkkkk", "..kkkkkkkkkk", "..kkkkkkkk", "..kkkkkk", "..kkkk", "..kk"],
        ["loop"] = [".........dd", "...ddddddddd", "..ddddddddddd", ".dd......ddd", ".dd......dd", ".dd........dd", "..dd.......dd", "..ddd......dd", ".ddddddddddd", "..ddddddddd", "...dd"],
        ["sun"] = ["......y", ".y....y....y", "..y.aaaaa.y", "...ayyyyya", "..aywwyyyya", "..aywyyyyya", "yyayyyyyyyayy", "..ayyyyyyya", "...ayyyyya", "..y.aaaaa.y", ".y....y....y", "......y"],
        ["mountain"] = [".......uu", "......uwwu", ".....uwwwwu", "....uwtwwttu", "...uttctttttu", "..utcccttuttu", ".uttccttuuttu", ".utccctuuuttu", "gggggggggggggg", "ddgddggddgggdd"],
        ["forest"] = [".........d", "........dld", "...d...dlggd", "..dld..ddggd", ".dlggd.dlgggd", ".ddggddllgggd", ".dlgggddggdgdd", "dllgggdlgggggd", ".dgggddgggggdd", "dlggggdddhhdd", "dddgddd..hh", "...hh...ggggg", "ggggggggdddddd"],
        ["wheat"] = ["........bb", "....bb.byyb", "...byybyyab", "...byybabb.bb", "...bbyybbbyyb", "..bb.byybyyab", ".byyb.baabb", ".bayybbbbbbyb", "..bbaybyyyab", "...bbbbabb", "...agb.bbb", "..abgggg", "..bddd"]
    };

    public Pixel(string name, double size = 24)
    {
        icon = name;
        Width = Height = size;
        VerticalAlignment = VerticalAlignment.Center;
        IsHitTestVisible = false;
    }

    public override void Render(DrawingContext context)
    {
        // Snap shared sprite edges once on the target screen, after its DPI transform.
        using var pixels = context.PushRenderOptions(new RenderOptions { EdgeMode = EdgeMode.Aliased });
        var grid = Tiles[icon];
        int cols = grid.Max(r => r.Length);
        double step = Bounds.Width / 15;
        double x0 = (Bounds.Width - step * cols) / 2, y0 = (Bounds.Height - grid.Length * step) / 2;
        for (var row = 0; row < grid.Length; row++)
        {
            var s = grid[row];
            for (int i = 0, j; i < s.Length; i = j)
            {
                for (j = i + 1; j < s.Length && s[j] == s[i]; j++) { }
                if (!Palette.TryGetValue(s[i], out var color)) continue;
                context.FillRectangle(color, new Rect(x0 + i * step, y0 + row * step, (j - i) * step, step));
            }
        }
    }
}
