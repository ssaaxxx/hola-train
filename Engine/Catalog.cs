namespace Hola.Train;

public sealed partial class TrainGame
{
    // Identifiers are indices stored in the save file, independent of the order
    // in which the workshop and research screens present them.
    internal const int ReservePassengers = 1, ReserveFreight = 2, QuickBoarding = 3, Survey = 4, Sampling = 13;
    internal const int Express = 30, Industrial = 31, Laboratory = 32, Maglev = 33, Tour = 34;
    private const int LuxuryCar = 3, SleeperCar = 4, BulkCar = 5, ChillerCar = 6, PostalCar = 7, DiningCar = 8, ResearchCar = 9;
    internal const int SurveyPoints = 5, BoardingDiscount = 10;
    internal const int StartingSlots = 2, MaxUpgradeLevel = 14;
    internal const int MaxSlots = StartingSlots + MaxUpgradeLevel;
    internal const int DecitonsPerTon = 10;
    internal const int LettersPerTon = DecitonsPerTon;
    private const int DiningBonusPercent = 15;
    private const int InitialStockMinutes = 12, ExtendedStockMinutes = 15;
    public static readonly City[] Cities =
    [
        new('A', "松林镇", 0, 2, 4, "木桥剧场", "木匠和松木"),
        new('B', "麦田村", 0, 3, 3, "风车面包坊", "赶集人和小麦"),
        new('C', "果果镇", 0, 5, 2, "钟楼总站", "通勤客和邮件"),
        new('D', "海滨港", 280, 3, 5, "潮汐灯塔", "水手和鲜鱼"),
        new('E', "温泉乡", 1600, 5, 1, "山间旅馆", "游客和果篮"),
        new('F', "铁谷", 6000, 1, 5, "旧炉博物馆", "工人和铁矿"),
        new('G', "风车湾", 22000, 3, 4, "海上风场", "技师和机件"),
        new('H', "云岚岭", 65000, 4, 2, "云海栈道", "徒步客和茶叶"),
        new('I', "枢纽镇", 170000, 4, 4, "环形车库", "换乘客和包裹"),
        new('J', "月牙湾", 430000, 4, 3, "月光码头", "度假客和海盐"),
        new('K', "雪山城", 1100000, 2, 5, "雪线缆车", "登山客和石材"),
        new('L', "极光城", 2500000, 5, 3, "极光天文台", "观星客和精密仪器")
    ];
    public static readonly Edge[] Edges =
    [
        new('A','B',20), new('B','C',30), new('A','C',38), new('B','D',44), new('C','D',48),
        new('A','E',55), new('C','E',42), new('C','F',60), new('D','F',40), new('D','G',76),
        new('F','G',58), new('E','H',82), new('F','H',65), new('F','I',65), new('G','I',52),
        new('H','I',74), new('G','J',87), new('I','J',69), new('H','K',94), new('I','K',63),
        new('K','L',100), new('I','L',92), new('J','L',55)
    ];
    public static readonly Edge Shortcut = new('H', 'J', 96);
    public static readonly string[] Upgrades = ["速度", "挂位", "牵引", "装卸", "客运", "货运"];
    private static readonly int[] Prices = [0, 1900, 18000, 125000, 480000, 1000000, 2100000, 4300000,
        8500000, 17000000, 34000000, 60000000, 100000000, 170000000, 260000000];
    private static readonly int[] Shares = [16, 50, 13, 7, 7, 7];
    private static readonly int[] Speeds = [40, 46, 54, 64, 76, 90, 106, 124, 144, 166, 190, 216, 244, 272, 300];
    private static readonly int[] Pull = [100, 129, 169, 215, 266, 320, 380, 445, 520, 605, 700, 820, 980, 1200, 1500];
    public static readonly CarType[] CarTypes =
    [
        new("普通客车", 40, 0, 18, 300, -1, "适合通勤与短途旅行"),
        new("普通货车", 0, 30, 14, 300, -1, "各类货物均可承运"),
        new("双层客车", 80, 0, 36, 50000, 7, "上下客耗时增加 30%"),
        new("豪华客车", 20, 0, 20, 90000, 26, "仅接待贵宾，票价 ×2.4"),
        new("卧铺车", 30, 0, 23, 150000, 8, "满 100 公里票价 ×1.8"),
        new("重载货车", 0, 60, 28, 65000, 9, "专运松木、铁矿与石材"),
        new("冷藏车", 0, 20, 19, 100000, 10, "仅承运生鲜，运价 ×2"),
        new("邮政车", 0, 10, 12, 45000, 14, $"每吨 {LettersPerTon} 件邮件，运价 ×3.2"),
        new("餐车", 0, 0, 20, 600000, 21, $"全列客车票价 +{DiningBonusPercent}%（独立计算）"),
        new("科研车", 0, 0, 22, 800000, 29, "科技点 +25%")
    ];
    public static readonly Technology[] Technologies =
    [
        new("润滑改造", "动力", "空载时速度 +5%", 25),
        new("预约车票", "客运", $"客源储备 {InitialStockMinutes} → {ExtendedStockMinutes} 分钟", 25),
        new("货场扩建", "货运", $"货源储备 {InitialStockMinutes} → {ExtendedStockMinutes} 分钟", 25),
        new("快速检票", "调度", $"上下客用时减少 {BoardingDiscount}%", 25),
        new("随车测绘", "探索", $"初次到站 +{SurveyPoints} 科技点，已到访的站点一次补齐", 25),
        new("轻量底架", "动力", "普通客货车自重减轻 10%", 600),
        new("坡道齿轮", "动力", "载重超牵引 70% 时牵引 +8%", 600),
        new("城际通勤", "客运", "解锁双层客车", 600),
        new("夜行列车", "客运", "解锁卧铺车", 600),
        new("大宗装运", "货运", "解锁重载货车", 600),
        new("生鲜保运", "货运", "解锁冷藏车", 600),
        new("站台分流", "调度", "客货同时装卸时停站少 1 秒", 600),
        new("分舱计划", "调度", "分段装载时科技点 +8%", 600),
        new("沿途采样", "探索", "途经高山后下次交付科技点 +8%", 600),
        new("轻邮试验", "探索", "解锁邮政车", 600),
        new("高速客运", "交叉", "发车时速满 120 时票价 +6%", 26000),
        new("重载牵引", "交叉", "载货满 120 吨时牵引 +12%", 26000),
        new("快速启停", "交叉", "40 公里内的路段停站少 2 秒", 26000),
        new("能量回收", "交叉", "满 100 公里科技点 +10%", 26000),
        new("客货联运", "交叉", "同时搭载客货时运价 +4%", 26000),
        new("智能售票", "交叉", "贵宾票价 +10%", 26000),
        new("观光旅行", "交叉", "解锁餐车，往返温泉、云岚、极光票价 +5%", 26000),
        new("自动装卸", "交叉", "货物装卸用时减少 20%", 26000),
        new("特种运输", "交叉", "冷藏与邮政订单科技点 +20%", 26000),
        new("地理勘探", "交叉", "开放云岚岭与月牙湾间的捷径", 26000),
        new("变速传动", "动力", "路段满 60 公里时速度 +8%", 120000),
        new("星级服务", "客运", "解锁豪华客车，贵宾占比达 25%", 120000),
        new("标准货柜", "货运", "每节普通货车增加 3 吨容量", 120000),
        new("精准调度", "调度", "装卸总用时减少 10%", 120000),
        new("移动实验室", "探索", "解锁科研车", 120000),
        new("东方快车", "旗舰", "挂餐车时卧铺和豪华票价 +15%", 550000),
        new("钢铁巨龙", "旗舰", "货车占比满 2/3 时运费 +12%，票价 −10%", 550000),
        new("移动研究院", "旗舰", "科技点 +35%，报价 −10%", 550000),
        new("磁悬浮技术", "旗舰", "编组不超过 8 节时速度 +25%", 550000),
        new("世界巡游", "旗舰", "循环停靠 8 城时，繁荣度增长 +40%", 550000),
        new("旅行社合作", "发现", "温泉乡出发的客源 +12%", 20000),
        new("矿业合作", "发现", "铁谷出发的大宗货源 +15%", 60000),
        new("空间优化", "发现", "每节普通客车额外增加 2 席", 80000),
        new("极寒适应", "发现", "高山三站发车时停站少 1 秒", 100000),
        new("模块化设计", "发现", "混编 5 种车时速度 +5%", 160000)
    ];
}
