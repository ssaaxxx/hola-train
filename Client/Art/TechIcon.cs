using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using SkiaSharp;

namespace Hola.Train;

internal sealed class TechIcon : Control
{
    // Sprites are indexed in research catalogue order. The outer pixel on
    // every side is reserved for the shared outline.
    private static readonly string[][] Art =
    [
        // 润滑改造
        ["....wwcc", "......dl....ww", ".wwwwwcc...wcc", "wtkkrrruc.wc", "rrktttrrucl", "rrktttrruu..y",
         "rrkrtttruu.ywy", ".rrruuuuuk.yyo", "..uuuuuuu...o"],
        // 预约车票
        ["wyooooooooooyy", "wrrawaaaakaaay", "wrraaaaaaaaahy", "wrrahhhhakaaay", ".rraaaaaaaaah",
         ".rrabbbbakaah", "wrraaaaaaaaahy", "wrraahaaakaaay", "yuuooooooooooh"],
        // 货场扩建
        ["......yy", "....yyoorr", "..yyorrruruu", "yyoorruuuuuuuu", ".waaaaaaaaaab", ".wakkkaakkkab",
         ".waclcaaolcab", ".wakkkaakkkab", ".waohhhhoohob", ".waohboohbhob", ".waohhhhoohob", "yyhhhhhhhhhbbb"],
        // 快速检票
        ["..yyyyyyyyy", "..wawwwaaah", ".rwaabaaaaah", ".rwawwwaaah..m", ".rwaaaaaah..ml",
         ".rwabbbbbh.mgl", ".rwaaaaah.mgl", ".rwabahh.mgl", ".rwaahg.mgl", ".rwhhgmggl", ".rhh..ggl", "ttt....g"],
        // 随车测绘
        ["...ww......ww", ".wwaawg..wwww", "wammwggggwrrrw", "wllmcwgggrwrwr", "wmlccwgagrrwrr",
         "wggccwaaawrurw", "wmmlcwbayaaraw", "wgmaawaaagggaw", "waaabwgmmgmmww", "wawwgggmgww", "ww....gww"],
        // 轻量底架
        ["...........ww", ".........wwcw", ".......wwcccw", "......wwccllw", ".....wwccllcw", "....wwcclll",
         "...wwccllcc", "..wwccllcl", "..wcccll", "..wcllcc", ".wclll", ".cl", "cl"],
        // 坡道齿轮
        [".....yyy", ".y...yah...y", "yyooyyyhoohyo", ".oyyyyaayhho", "..yahbbbhho", "yyohb...bhhho",
         "yyohb...bhhho", "oohhb...bhhbb", "..oohbbbhbb", ".ohhoohhhbbb", "oobboohbbbbbb", ".b...ohb...b", ".....obb"],
        // 城际通勤
        [".wwwwwwwwwwww","wrtttttttttrru","wrkkkkkkkkkkru","wrcclccclcclru","wrllclllclllru","wyyaaaaaaaaayu",
         "wrkkkkkkkkkkru","wrcclccclcclru","wrllclllclllru","wtttttttttttru","urrrrrrrrrrruu",".ddkkddddkkdd","..ll....ll"],
        // 夜行列车
        [".....aaa","...aayy....w","..ayy.....wyw",".ayy.......w",".ayy","wyyy....w","wyyy...wyw",
         "wyyy....w","ayyyy.......a",".ayyyy.....ay",".ayyyyyyyyaao","..ayyyyyyyoo","....oooooo"],
        // 大宗装运
        ["...cc...cc","..clld.cccld",".ldddcldddldd","ccclddddddddll","aooooooooooooh",
         ".yhkkhkkhkkhb",".yhllhllhllhb",".yhddhddhddhb","..ooohhoooob","..kkkkkkkkkk","..dlld..dlld","...dd....dd"],
        // 生鲜保运
        ["......w","....w.w.w",".....wcw","..c...c...c","c.c...c...c.c",".wwc..c..cww",
         "...ccwcwcc","....cwwwc","...ccwcwcc",".wwc..c..cww","c.c...c...c.c","..c...c...c",".....wcw","......w"],
        // 站台分流
        ["...m......y","..mm.....yy",".mmmm.....yyy","mmmmmm..yyyyyy","..mgg....yyo","..mgg....yyo",
         "..mgg....yyo","..mmgg..yyoo","...mmggyyoo","....mmmyoo",".....wcll",".....wcll",".....clld"],
        // 分舱计划
        ["wwwwwwwwwwwwww","wmmmggkwcccccl","wmmgggkwccllll","wgggggklcllldd","wdddddkddddddd",
         "waaaahkwrttttr","wayyohkrrrttru","wyyohhkrrruuuu","hhhhhhkuuuuuuu","..dd......dd"],
        // 沿途采样
        ["wwccc","cllld...wwccc",".wlc....cllld",".wlc.....wlc",".wlc.....wlc",".wlc.....wlc",
         ".wym.....wlc",".wmg.....wym",".wmm.....wyo",".wgg.....wyo",".wgg.....wor","..g......wrb","..........u"],
        // 轻邮试验
        ["..w.......w","wwwwwwwwwwwwww","wrccwwaarraaaw","waurwwrrurrwaw","waaurrruurraaw",
         "waaaburruhaaaw","waabhhbbhhhaaw","wahhhaaaahhhaw","wyhaaaawwwyyhh","yyoooooooooooh"],
        // 高速客运
        ["......wwwwwww","..cc.wcccccccl","....wcdkkkkkld","...wcdklllkdld","..wcdkkkkkkcld",
         ".wwwwwwwccclld","wwyttttttttttr","clrruuuuuuuuuu",".lddddddddddd","...y...oooyyy"],
        // 重载牵引
        ["....wcll","....wcll","..yooooooh","..ydboydbo","..yydboydb","..yyydboyd","...hhhhhh",
         "....wcll","....wcllld",".wc....clld","cll.....cld","cllc...ccld",".cccllllld","..llddddd"],
        // 快速启停
        [".....yyy","....yay","...wayy..yy","..wayy","..ayy.....yyy",".ayyyyyy","ayyyyyyoo","oooooyoo",
         "....yyo","yy.yyo","...yo","..yo","..o"],
        // 能量回收
        ["...wccc","...clld",".wwwwwwww","wmmmgggggl","wggggyaygl","wgggwayggl","wggwyygggl",
         "wgyyyyyoog","wgoogyyggg","wgggyygggg","wgggyggggg","wgpppppppg",".gggggggg"],
        // 客货联运
        ["..wwww",".wccccd","clllllld",".ayyyyb",".yaaayb","..hyyb",".www.wwwwwwww","wccl.ayyyyyyh",
         "wcll.yyhaaayb","clld.yyyhaoyb","llld.yyoohyyb","dddd.yhooooyb",".....hhhhhhhb"],
        // 智能售票
        [".wwwwwwwwww.","wccccccccccl","wckkkkkkkkcl","wklmgmmggkcl","wklggggggkcl","wkkkkkkkkkcl",
         "wcldldldlccl","wcldldldlccl","wdkkkkkkkddl","ldkwwwwwakdd","ldkabbbaakdd","ldkayyyyakdd","dddyyyyyoddd"],
        // 观光旅行
        ["....wcccc",".yywccclll", "wwwwwwwwwwwwww","cclldddddddrrl","dddddccclddrrd","dkkkccwclldkkd",
         "dkkklwwccldkkd","dkkkllcclldkkd","dkkkklllddkkkd","lddddddddddddl","..llllllllll"],
        // 自动装卸
        ["...yy","...yoy","...yyyooooooh","yyyyyhhhhhhhh","yycyo......d","yclho......d",".lldo.....cld",
         "...yo......b","...yo.....aaa","...yo....yhhhb","...yo....yhoyb","..yooo...yhybb",".yhhhhb..hhhhh"],
        // 特种运输
        ["..wccccccccl","..wddddddddl","..wakkkkkkal","..wakyyyykal","..wakoyyokal","wwwaakookaal",
         "wglwaakkaaal","wglwaarraaal","wglwaaruaaal","wglwarrrraal","lldddddddddd",".dkdlkkkldk.",".dll....lld"],
        // 地理勘探
        [".....yyy","...yyahahh","..yawkwwwoh",".yawwwwwwwhh","yawwwwwwrrwah","yawwwwwrrrwah","yahwwwwruwwah",
         "yawwwklwwwwah","yawwlclwwwwah",".hwcccwwwwho","..hwwwkwwho","...ohhhhho",".....ooo"],
        // 变速传动
        ["....wcccc", "..wwlllllld", ".wldkkkkddld", ".cdkykkkykld", "clkkkkkkkrrld","clkkkkkkrrkld",
         "clwkkkkrrkwld","clkkkkyrkkkld","clkkkyyokkkld",".lldkkkkkddd","..ldddddddd"],
        // 星级服务
        ["......y",".....yay",".....yay","....yaayo","wwaayyyyyyyyy","ayyyyyyyyyyyo",".ayyyyyyyyyh",
         "..ayyyyyyyh","...yyoooyoh","..yyh..hyyo","..yo.rr..hh",".rruu..rrru",".ruu....rru","..u......u"],
        // 标准货柜
        ["wwwwwwwwwwwwww","rttttttttttttr","rtrtrtrtrtrtru","rtrtrtrtrtrtru","rtrtrtrtrtrtru",
         "rtrtrtrtrtrtru","rtrtrtrtrtrtru","ruuuuuuuuuuuuu","yyyyyyyyyyyyyy","..ldd....ldd"],
        // 精准调度
        [".....wcc",".....cld..rr","...yyooyyo.r","..yawwwwwyo",".ywwwwdwwwoh","aywwwwdwwwwh","aywwwwdwwwwh",
         "aywdwwdddwdo","aywwwwwwwwwh",".ywwwwdwwwh","..oywwwwwho","...ohhhhho",".....ooh"],
        // 移动实验室
        ["...wwcccc","...ccllld","....wcal","....wcal","...wwcaal","...wcaacl","..wwccwwcl","..wmmmmwcl",
         ".wwmmgmgmcl",".wmwmgmgmgl","wwmmgggmgggl","wmgggpglgggl","clgggggggggl",".clllllllld"],
        // 东方快车
        ["...yyyyyy","..yooooooo",".wrrrrrrrru","yrrrryyrrrru","rrkkryyrkkru","rrcclrrlccru","rrllkrrkllru",
         "rryrrrrrryru","yrroyyyyoory","ruyowyywoyuu","uaryyyyyyrau",".uukkkkkuuu","llbbbbbbbbbll","dddkdddkdddd"],
        // 钢铁巨龙
        [".....wccc","...wwccllld","..wcccccccld",".clkkcllkkldd",".dkyykkkyykdd","cdkrrkkkrrkddd","cdkkkkkkkkkddd",
         ".lclllldddddl",".lcdyyyyoohld",".dlylldlldddd",".ddlddlddlldd","ldddrrrrrrdddl","dlldkldklddlld",".dddkddkddddd"],
        // 移动研究院
        ["...ww....ww","..wccl..wcll","..c..lccl..l","..l..cllc..c","..wcw....cwc",".ccw..yy..wcc",
         "cll..yaay..llc",".ccw..oo..wcc","..wcw....cwc","..l..cllc..c","..c..lccl..l","..cccl..wccc","...ll....ll"],
        // 磁悬浮技术
        ["wccc....wccc","clll....clll","rrrr....rrru","rttr....rtur","rttu....rtuu","rttu....rtuu","rttu....rtuu",
         "rrtu....rtuu","urttr..rtuuu",".rttrrrruuu",".urrtttruuu","..urrrrruu","....uuuu"],
        // 世界巡游
        ["....wwccc","..wwmmggmcl",".wccmmgmmccl","wcmgccggcccll","wlgmmcgggcccl","wlgmgcccgcccl",
         "wlccgmmcccccl","cclllmgmmggcl","cllllmgggglll",".clllglgllll",".cllllllllld","..clllllddd","....llldd"],
        // 旅行社合作
        ["....wwwww","....lcdld",".aayyayyaayy","ayyyohyyohooo","ywowohyyohyyh","ywywohhhhyoyh",
         "yooyohyyohrrh","yyyyohyyohrrh","ooooohyoohhoh","hhhhhhhhhhhhh","..kk.....kk"],
        // 矿业合作
        ["..cccll","...wwclll",".....wcclld","......wwccld",".......yyclld","......yoh.lll",".....yoh...ll",
         "....yoh.....d","...yoh","..yoh",".yoh","yoh","hb"],
        // 空间优化
        ["wwwwww..wwwwww","wgggm....mgggw","wgg.......mggw","wgmg......gmgw","wm.gg....gg.mw","w...gg..gg...w",
         ".....glgl",".....lgml","w...gg..gg...w","wm.gg....gg.mw","wgmg......gmgw","wgg.......mggw","wgggm....mgggw","wwwwww..wwwwww"],
        // 极寒适应
        ["...w.......w","..www.....www","...w...w...w","......www",".....wwwwc","....wwwwccc","....wwwwccc",
         "...wwcwwwccl","..wcllwccllll","..ccllllcllld",".wcllllcllldd","ccllllldlldddd","lllllllllldddd"],
        // 模块化设计
        [".....aayy","...aayyyyoo","...yhyyyohh","...yyhhoohh","...yyhhoohh",".wwwyhhoohhmm","wwcccw..wmmmmm",
         "wccccllmmmmmgg","clcllllggmmggg","clcllllggggggg","clcllllggggggg",".lldll..ggggg","...d......g"]
    ];

    private static readonly Bitmap?[] Icons = new Bitmap[Art.Length];
    private readonly Bitmap sprite;

    public TechIcon(int id, int size = 32)
    {
        Width = Height = size;
        IsHitTestVisible = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        sprite = Icons[id] ??= MakeIcon(id);
    }

    public override void Render(DrawingContext context) => context.DrawImage(sprite, new Rect(Bounds.Size));

    private static Bitmap MakeIcon(int id)
    {
        using var pixels = Draw(id);
        using var data = pixels.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = data.AsStream();
        return new Bitmap(stream);
    }

    internal static SKBitmap Draw(int id)
    {
        string[] rows = Art[id];
        int left = (16 - rows.Max(row => row.Length)) / 2;
        int top = (16 - rows.Length) / 2;
        var image = new SKBitmap(16, 16);
        image.Erase(SKColors.Transparent);
        var rim = new SKColor(0xff132e38);
        for (int j = 0; j < rows.Length; j++)
        for (int i = 0; i < rows[j].Length; i++)
        {
            char token = rows[j][i];
            if (token == '.') continue;
            int x = i + left, y = j + top;
            if (image.GetPixel(x-1, y).Alpha == 0) image.SetPixel(x-1, y, rim);
            if (image.GetPixel(x, y-1).Alpha == 0) image.SetPixel(x, y-1, rim);
            image.SetPixel(x+1, y, rim);
            image.SetPixel(x, y+1, rim);
            uint rgb = token switch
            {
                'w' => 0xfffee5, 'a' => 0xffed9b, 'y' => 0xffcd45, 'o' => 0xe89332,
                'h' => 0xb16735, 'b' => 0x753628, 't' => 0xff9260, 'r' => 0xef5937,
                'u' => 0xb02f35, 'c' => 0x9ce5ef, 'l' => 0x589ebc, 'd' => 0x3a5972,
                'm' => 0xa5e769, 'g' => 0x4ab875, 'p' => 0x23634f, 'k' => 0x173341,
                _ => throw new InvalidOperationException($"Invalid icon color {token}")
            };
            image.SetPixel(x,y,new SKColor(0xff000000 | rgb));
        }
        return image;
    }
}
