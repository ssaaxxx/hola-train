using System.Text.Json.Serialization;

namespace Hola.Train;

public record City(char Id, string Name, int UnlockKm, int Passengers, int Freight, string Landmark, string Specialty);
public record Edge(char A, char B, int Km);
public record CarType(string Name, int Seats, int Tons, int Weight, int Price, int RequiredTech, string Effect);
public record Technology(string Name, string Branch, string Effect, int Cost);
public readonly record struct Shipment(char From, char To, int People, double Tons, int CarIndex, int Bulk = 0, bool Tour = false)
{
    // The game already books in fixed units. Keep the original decimal
    // fields at the save/UI boundary rather than converting on every leg.
    private const int FareScale = 280, ScienceScale = 2000;
    internal long FareTicks { get; init; }
    internal long ScienceTicks { get; init; }
    public decimal Fare { get => FareTicks / (decimal)FareScale; init => FareTicks = ReadTicks(value, FareScale); }
    public decimal Science { get => ScienceTicks / (decimal)ScienceScale; init => ScienceTicks = ReadTicks(value, ScienceScale); }

    // Sum the booked units before converting, as on delivery. A single fare
    // need not have a terminating decimal representation.
    internal static decimal TotalFare(IEnumerable<Shipment> orders) => orders.Sum(b => b.FareTicks) / (decimal)FareScale;
    internal static decimal TotalScience(IEnumerable<Shipment> orders) => orders.Sum(b => b.ScienceTicks) / (decimal)ScienceScale;

    private static long ReadTicks(decimal value, int scale) =>
        value < 0 || value > long.MaxValue / scale ? -1 : (long)Math.Round(value * scale);
}
public record Quote(string Path, int Km, int Seconds, decimal Fare, int People, double Tons,
                    string? Error = null, decimal FirstFare = 0, double Speed = 0, decimal Hourly = 0,
                    int JoinAt = 0, int LoadedCarMask = 0)
{
    public bool Finishing => JoinAt > 0;
}
public enum LoadMode { Auto, Short, Long, Split }

/// <summary>规划和预览从 PlanStart 起算，传入不含起点的目的地序列。命令返回 null 表示成功。</summary>
public sealed partial class TrainGame
{
    [JsonRequired] public long MoneyTicks { get; set; }
    [JsonRequired] public long ScienceTicks { get; set; }
    [JsonIgnore] public decimal Coins => MoneyTicks / 280m;
    [JsonIgnore] public decimal Points => ScienceTicks / 2000m;
    [JsonRequired] public long Km { get; set; }
    public double Seconds { get; set; }
    [JsonRequired] public char Station { get; set; } = 'C';
    [JsonRequired] public char Next { get; set; } = 'C';
    public bool Moving { get; set; }
    public double Remaining { get; set; }
    public double Duration { get; set; }
    public double Speed { get; set; }
    public double UnloadedPeople { get; set; }
    public double UnloadedTons { get; set; }
    [JsonIgnore] public bool Idle => Station == Next;
    [JsonIgnore] public char PlanStart => Next;
    [JsonIgnore] public double Progress => Duration > 0 ? 1 - Remaining / Duration : 0;
    [JsonIgnore] public int EngineStage => Levels[0] switch { >= 14 => 5, >= 11 => 4, >= 8 => 3, >= 5 => 2, >= 2 => 1, _ => 0 };
    [JsonRequired] public string Route { get; set; } = "C";
    public int RouteIndex { get; set; }
    public bool Repeat { get; set; }
    public LoadMode Mode { get; set; }
    public string? PendingRoute { get; set; }
    public bool PendingRepeat { get; set; }
    public LoadMode PendingMode { get; set; }
    public List<string> Log { get; set; } = [];
    [JsonRequired] public List<Shipment> Manifest { get; set; } = [];
    [JsonIgnore] public decimal NextFare => Shipment.TotalFare(Manifest.Where(x => x.To == Next));
    [JsonIgnore] public int People => Manifest.Sum(x => x.People);
    [JsonIgnore] public double Tons => Manifest.Sum(x => x.Tons);
    [JsonIgnore] public int Seats => LoadCapacity().Seats;
    [JsonIgnore] public double Capacity => LoadCapacity().Capacity;
    private (int Seats, int Capacity) LoadCapacity()
    {
        int seats = 0, capacity = 0;
        foreach (int car in Cars)
        {
            seats += CarSeats(car);
            capacity += CarTons(car);
        }
        return (seats, capacity);
    }
    [JsonIgnore] public int Slots => StartingSlots + Levels[1];
    [JsonRequired] public List<int> Cars { get; set; } = [0, 1];
    public List<int>? PendingCars { get; set; }
    [JsonRequired] public int[] Owned { get; set; } = [1, 1, 0, 0, 0, 0, 0, 0, 0, 0];
    public int[] Refits { get; set; } = new int[10];
    [JsonRequired] public int[] Levels { get; set; } = new int[6];
    [JsonRequired] public HashSet<int> Research { get; set; } = [];
    public int Flagship { get; set; } = -1;
    public double[] Prosperity { get; set; } = new double[12];
    public HashSet<char> Landmarks { get; set; } = [];
    private static readonly (int Count, int Hours)[] OfflineTiers =
        [(0,12), (2,18), (5,24), (12,36), (20,48), (30,72)];
    [JsonIgnore] public int OfflineHours => OfflineTiers.Last(t => t.Count <= Research.Count).Hours;
    [JsonIgnore] public (int Count, int Hours) NextOfflineTier => OfflineTiers.FirstOrDefault(t => t.Count > Research.Count);

    public static City CityAt(char id) => Cities[id - 'A'];
    public bool Unlocked(char id) => id is >= 'A' and <= 'L' && Km >= CityAt(id).UnlockKm;
    internal static readonly int[] CityThresholds = [2_000, 50_000, 500_000, 5_000_000];
    public int CityLevel(char id)
    {
        int level = 1;
        while (level <= CityThresholds.Length && Prosperity[id - 'A'] >= CityThresholds[level - 1]) level++;
        return level;
    }
}
