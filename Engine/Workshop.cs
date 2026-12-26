namespace Hola.Train;

public sealed partial class TrainGame
{
    public const int LandmarkCost = 50_000_000;
    public HashSet<char> Visited { get; set; } = ['C'];
    public long DeliveredPeople { get; set; }
    public long DeliveredDecitons { get; set; }
    public long DeliveredBulk { get; set; }
    public int FullLegs { get; set; }
    public int MountainLegs { get; set; }
    public bool MixedDelivery { get; set; }
    public bool HasSamples { get; set; }

    public int UpgradeCost(int id) => Levels[id] == MaxUpgradeLevel ? 0 : Prices[Levels[id] + 1] / 100 * Shares[id];

    public string UpgradeValue(int id, bool next = false)
    {
        var level = Math.Min(MaxUpgradeLevel, Levels[id] + (next ? 1 : 0));
        return id switch
        {
            0 => $"{Speeds[level]} km/h",
            1 => $"{level + StartingSlots} 节",
            2 => $"{Pull[level]} 吨",
            3 => $"×{1 + level * 2 / 7d:0.##}",
            _ => $"×{1 + level / 14d:0.##}"
        };
    }

    public string? Upgrade(int id)
    {
        var price = UpgradeCost(id);
        if (price == 0) return "已达到最高等级";
        if (!Pay(price)) return "金币不足";
        Levels[id]++;
        Note($"{Upgrades[id]}升至 {UpgradeValue(id)}");
        return null;
    }

    public const int MaxRefitLevel = 5;

    public int RefitCost(int id) => !CarriesOrders(id) || Refits[id] >= MaxRefitLevel ? 0 : Prices[2 + 3 * Refits[id]] / 20;

    private int RefittedCapacity(int id, int capacity, bool next)
    {
        int level = next ? Math.Min(MaxRefitLevel, Refits[id] + 1) : Refits[id];
        return capacity * (10 + level) / 10;
    }

    public int CarSeats(int id) => CarSeats(id, next: false);
    public int CarSeats(int id, bool next) => RefittedCapacity(id, CarTypes[id].Seats, next)
        + (id == 0 && Research.Contains(37) ? 2 : 0);

    public int CarTons(int id) => CarTons(id, next: false);
    public int CarTons(int id, bool next) => RefittedCapacity(id, CarTypes[id].Tons, next)
        + (id == 1 && Research.Contains(27) ? 3 : 0);

    public string? Refit(int id)
    {
        if (Owned[id] == 0) return "请先购买这款车厢";
        var cost = RefitCost(id);
        if (cost == 0) return "已无法继续扩容";
        if (!Pay(cost)) return "金币不足";
        Refits[id]++;
        Note($"{CarTypes[id].Name}全车扩容至 {Refits[id]} 级");
        return null;
    }

    public double CarWeight(int id) => CarTypes[id].Weight * (id <= 1 && Research.Contains(5) ? .9 : 1);

    public (int Seats, int Tons, double Weight) ConsistStats(IEnumerable<int> cars)
    {
        int seats = 0, tons = 0;
        double weight = 0;
        foreach (int id in cars)
        {
            seats += CarSeats(id);
            tons += CarTons(id);
            weight += CarWeight(id);
        }
        return (seats, tons, Math.Round(weight, 1));
    }

    public static int MaxCount(int id) => id >= 8 ? 1 : MaxSlots;

    public string? BuyCar(int id, int count = 1)
    {
        if ((uint)id >= CarTypes.Length) return "车型不存在";
        if (count <= 0) return "请至少购买一节车厢";
        var model = CarTypes[id];
        if (model.RequiredTech >= 0 && !Research.Contains(model.RequiredTech))
            return $"请先研究{Technologies[model.RequiredTech].Name}";
        if (count > MaxCount(id) - Owned[id]) return "超过该车型的持有上限";
        if (!Pay(model.Price * count)) return "金币不足";
        Owned[id] += count;
        Note($"{model.Name} ×{count} 已入库");
        return null;
    }

    internal string? ManualConsistError =>
        Manual && (!Idle || Manifest.Count != 0) ? "请在手动到站且客货送完后换编" : null;

    public string? MountCars(int id, int count, bool buyMissing)
    {
        if (ManualConsistError is { } reason) return reason;
        if ((uint)id >= CarTypes.Length) return "车型不存在";
        if (count <= 0) return "请至少加挂一节车厢";
        var current = PendingCars ?? Cars;
        if (count > Slots - current.Count) return "挂位不足，请先升级";
        List<int> plan = [.. current, .. Enumerable.Repeat(id, count)];
        int missing = buyMissing ? Math.Max(0, plan.Count(car => car == id) - Owned[id]) : 0;
        // Validate the future consist before committing either inventory or money.
        if (CompositionError(plan, id, missing) is { } error) return error;
        if (missing > 0 && BuyCar(id, missing) is { } purchaseError) return purchaseError;
        ApplyCars(plan);
        return null;
    }

    internal static bool CarriesOrders(int id) =>
        (uint)id < CarTypes.Length && CarTypes[id] is { Seats: > 0 } or { Tons: > 0 };

    private string? CompositionError(List<int> cars, int buying = -1, int count = 0)
    {
        if (cars.Count > Slots) return "挂位不足，请先升级";
        if (!cars.Any(CarriesOrders)) return "请保留至少一节载客或载货车厢";
        foreach (var g in cars.GroupBy(id => id))
            if (g.Key < 0 || g.Key >= CarTypes.Length || g.Count() > Owned[g.Key] + (g.Key == buying ? count : 0))
                return "库存不足";
        return null;
    }

    public string? SetCars(IEnumerable<int> cars)
    {
        if (ManualConsistError is { } reason) return reason;
        var plan = cars.ToList();
        if (CompositionError(plan) is { } error) return error;
        ApplyCars(plan);
        return null;
    }

    private void ApplyCars(List<int> plan)
    {
        if (Idle)
        {
            Cars = plan;
            Note("新编组已启用");
        }
        else
        {
            PendingCars = plan.SequenceEqual(Cars) ? null : plan;
            Note(PendingCars is null ? "保留现有编组" : "送完车上客货后换编");
        }
    }

    private bool Pay(int cost)
    {
        if (MoneyTicks < cost * 280L) return false;
        MoneyTicks -= cost * 280L;
        return true;
    }

    public string? BuildLandmark(char id)
    {
        if (!Unlocked(id) || CityLevel(id) < 5) return "城市达到 5 级后可建造";
        if (Landmarks.Contains(id)) return "已落成";
        if (!Pay(LandmarkCost)) return "金币不足";
        Landmarks.Add(id);
        Note($"{CityAt(id).Landmark}落成");
        return null;
    }

    private static readonly (int A, int B)[] Pairs =
    [
        (0,1), (0,2), (0,3), (0,4), (1,2), (1,3), (1,4), (2,3), (2,4), (3,4)
    ];
    private static readonly int[][] FlagshipRequirements =
    [
        [26,15,21], [27,16,22], [29,23,18], [25,17,15], [28,24,21]
    ];

    // Each group is satisfied by one of its members. The tree uses the same
    // groups as the purchase check, including the two-of-three flagships.
    internal static int[][] Prerequisites(int id)
    {
        static int[] Fork(int branch) => [5 + 2 * branch, 6 + 2 * branch];
        if (id < 5 || id >= 35) return [];
        if (id < 15) return [[(id - 5) / 2]];
        if (id < 25)
        {
            var (a, b) = Pairs[id - 15];
            return [Fork(a), Fork(b)];
        }
        if (id < 30)
        {
            int branch = id - 25;
            var crosses = Enumerable.Range(0, Pairs.Length).Where(i =>
                Pairs[i].A == branch || Pairs[i].B == branch).Select(i => i + 15);
            return [Fork(branch), crosses.ToArray()];
        }
        return FlagshipRequirements[id - 30].Select(t => new[] { t }).ToArray();
    }

    public string? ResearchRequirement(int id)
    {
        if ((uint)id >= Technologies.Length) return "研究项目不存在";
        if (Research.Contains(id) || id < 5) return null;
        if (id < 35)
        {
            var groups = Prerequisites(id);
            if (groups.Count(g => g.Any(Research.Contains)) >= Math.Min(2, groups.Length)) return null;
            return id switch
            {
                < 15 => $"需先研究{Technologies[groups[0][0]].Name}",
                < 25 => $"{Technologies[groups[0][0]].Branch}和{Technologies[groups[1][0]].Branch}各需一项分支",
                < 30 => $"需{Technologies[id - 25].Branch}分支及相关交叉研究",
                _ => string.Join("、", groups.Select(g => Technologies[g[0]].Name)) + "任选两项"
            };
        }
        return id switch
        {
            35 when DeliveredPeople < 10000 => $"已送达 {DeliveredPeople} / 10000 位旅客",
            36 when DeliveredBulk < 1000 => $"已送达 {DeliveredBulk} / 1000 吨大宗货物",
            37 when FullLegs < 10 => $"客货载率均达 95% 连续 {FullLegs} / 10 次",
            38 when MountainLegs < 100 => $"高山三站间直达 {MountainLegs} / 100 趟",
            39 when !MixedDelivery => "同车挂载 5 种车厢完成交付",
            _ => null
        };
    }

    public string? Learn(int id)
    {
        if (ResearchRequirement(id) is { } error) return error;
        if (Research.Contains(id)) return "已经学会";
        var tech = Technologies[id];
        if (ScienceTicks < tech.Cost * 2000L) return "科技点不足";
        ScienceTicks -= tech.Cost * 2000L;
        var before = OfflineHours;
        if (id is ReservePassengers or ReserveFreight) OpenReserves();
        Research.Add(id);
        Note($"完成研究    {tech.Name}");
        if (id == Survey)
        {
            int bonus = Visited.Count * SurveyPoints;
            ScienceTicks += bonus * 2000L;
            Note($"随车测绘    补记 {Visited.Count} 站  +{bonus} 科技点");
        }
        if (OfflineHours > before) Note($"离线上限提升至 {OfflineHours} 小时");
        return null;
    }

    public string? ToggleFlagship(int id)
    {
        if (id is < Express or > Tour || !Research.Contains(id)) return "请先研究这项旗舰方案";
        Flagship = Flagship == id ? -1 : id;
        Note(Flagship == -1 ? "已停用旗舰方案" : $"启用旗舰    {Technologies[id].Name}");
        return null;
    }

    private static bool SupportsMaglev(int cars) => cars <= 8;

    // Check the active consist and route at departure. The same conditions
    // drive the lab explanation, without changing any existing order.
    internal string? FlagshipCondition(int id) => id switch
    {
        Express when !Research.Contains(21) => "先研究观光旅行，解锁餐车",
        Express when !Cars.Contains(DiningCar) => "需挂载餐车",
        Express when !Cars.Contains(LuxuryCar) && !Cars.Contains(SleeperCar) => "需挂载卧铺车或豪华客车",
        Industrial when Cars.Count(car => CarTypes[car].Tons > 0) * 3 < Cars.Count * 2 => "货车需占全部车厢的三分之二",
        Maglev when !SupportsMaglev(Cars.Count) => "需将编组缩至 8 节以内",
        Tour when !AutomaticLoop || RouteCityCount() < 8 => "需安排至少 8 个不同城市的循环线",
        _ => null
    };

    internal int? BoardingSecondsSaved()
    {
        if (!AutomaticLoop) return null;
        // The current leg is already priced and timed. Compare the next full
        // loop under identical starting conditions, including stock refills.
        double Loop(bool boarding)
        {
            var trial = Simulation();
            trial.Research = [.. Research];
            if (boarding) trial.Research.Add(QuickBoarding);
            else trial.Research.Remove(QuickBoarding);
            for (int i = 0; i < Route.Length; i++) trial.Advance(trial.ToArrival);
            return trial.Seconds;
        }
        return (int)Math.Round(Loop(false) - Loop(true));
    }

    private const int LogLimit = 24;
    private (string? Text, DeliveryReceipt Receipt)[]? pendingLog;
    private int logPosition;

    private void Note(string? message, DeliveryReceipt receipt = default)
    {
        if (pendingLog != null)
        {
            pendingLog[logPosition++ % LogLimit] = (message, receipt);
            return;
        }
        Log.Insert(0, message ?? FormatArrival(receipt));
        if (Log.Count > LogLimit) Log.RemoveAt(Log.Count - 1);
    }

    private static string FormatArrival(DeliveryReceipt receipt)
    {
        var name = CityAt(receipt.Station).Name;
        if (receipt.MoneyTicks == 0 && receipt.SurveyTicks == 0) return $"已到达{name}";
        var extra = receipt.Breakdown;
        if (extra.Length > 0) extra = $"（{extra}）";
        return $"{name}  +{receipt.Coins:0.##} 金币  +{receipt.Points:0.####} 科技点{extra}";
    }
}
