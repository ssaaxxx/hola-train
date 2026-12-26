using System.Runtime.InteropServices;

namespace Hola.Train;

internal sealed record Commission(string Name, string Path, int Model, int Units, LoadMode Mode = LoadMode.Auto,
    bool Circuit = false)
{
    internal char Origin => Path[0];
    internal string Stops => Path[1..];
}

public sealed partial class TrainGame
{
    // Positions are permanent stamp IDs in the save. A commission is credited on
    // delivery or completion of a loop, never on selecting its suggested route.
    internal static readonly Commission[] Commissions =
    [
        new("松林早班车", "CA", 0, 40),
        new("三城环线", "CAB", -1, 3, Circuit: true),
        new("清晨的麦香", "BD", ChillerCar, 10),
        new("山间来信", "CE", PostalCar, 8),
        new("铁谷专列", "FI", BulkCar, 50),
        new("云海假日", "EH", LuxuryCar, 16),
        new("追光夜车", "HL", SleeperCar, 24, LoadMode.Long),
        new("八城漫游", "CABDGFHE", -1, 8, Circuit: true)
    ];
    internal static int AllStamps => (1 << Commissions.Length) - 1;
    public int Stamps { get; set; }
    internal bool Stamped(int index) => (Stamps & (1 << index)) != 0;
    internal static string StampNames(int mask) => string.Join("、",
        Commissions.Where((_, index) => (mask & (1 << index)) != 0).Select(job => job.Name));

    private void Stamp(int index)
    {
        Stamps |= 1 << index;
        Note($"旅行册集章    {Commissions[index].Name}");
    }

    // The destination is shared by all orders unloaded at a stop.
    private uint DeliveryJobs()
    {
        if (Stamps == AllStamps) return 0;
        uint jobs = 0;
        for (int i = 0; i < Commissions.Length; i++)
        {
            var job = Commissions[i];
            if (!job.Circuit && !Stamped(i) && job.Path[^1] == Station) jobs |= 1u << i;
        }
        return jobs;
    }

    private void RecordDelivery(in Shipment batch, uint jobs)
    {
        for (; jobs != 0; jobs &= jobs - 1)
        {
            int i = System.Numerics.BitOperations.TrailingZeroCount(jobs);
            var job = Commissions[i];
            if (Stamped(i) || job.Origin != batch.From || job.Model != Cars[batch.CarIndex]) continue;
            // The second pass of split loading can fill the same car with a
            // second batch for this destination. These arrive together.
            double units = batch.People + batch.Tons;
            if (units < job.Units)
            {
                units = 0;
                foreach (ref readonly var part in CollectionsMarshal.AsSpan(Manifest))
                    if (part.CarIndex == batch.CarIndex && part.From == batch.From && part.To == batch.To)
                        units += part.People + part.Tons;
            }
            if (units + 1e-8 >= job.Units) Stamp(i);
        }
    }

    private TripMeter? meter;

    internal TripMeter AdvanceOffline(double seconds)
    {
        meter = new TripMeter();
        try
        {
            Advance(seconds);
            if (meter.Calls != 0)
            {
                foreach (var city in Cities)
                {
                    if (!Unlocked(city.Id) || (meter.Calls & (1 << (city.Id - 'A'))) != 0 || Landmarks.Contains(city.Id))
                        continue;
                    int level = CityLevel(city.Id);
                    int goal = CityThresholds[Math.Min(level, CityThresholds.Length) - 1];
                    int left = (int)Math.Ceiling(Math.Max(0, goal - Prosperity[city.Id - 'A']));
                    if (meter.Suggestion == null || left < meter.Needed)
                        (meter.Suggestion, meter.Needed, meter.Level) = (city.Id, left, level);
                }
            }
            return meter;
        }
        finally { meter = null; }
    }

    private int RouteCityCount()
    {
        uint mask = 0;
        foreach (char stop in Route) mask |= 1u << (stop - 'A');
        return System.Numerics.BitOperations.PopCount(mask);
    }

    private void RecordLeg()
    {
        if (meter != null)
        {
            int passengers = 0;
            double tons = 0;
            var (seats, capacity) = LoadCapacity();
            foreach (ref readonly var batch in CollectionsMarshal.AsSpan(Manifest))
            {
                passengers += batch.People;
                tons += batch.Tons;
            }
            meter.Add(Station, Next, TrackDistance(Station, Next), passengers, seats, tons, capacity);
        }
        if (!AutomaticLoop || RouteIndex + 2 != Route.Length || Stamps == AllStamps) return;
        int cities = 0;
        for (int i = 0; i < Commissions.Length; i++)
        {
            var job = Commissions[i];
            if (!job.Circuit || Stamped(i) || Route.Length <= job.Units) continue;
            if (cities == 0) cities = RouteCityCount();
            if (cities >= job.Units) Stamp(i);
        }
    }
}

// Count only completed legs. A consist swap must not retroactively change the
// denominator, and a through passenger occupies a seat on every leg.
internal sealed class TripMeter
{
    public double PassengerKm { get; set; }
    public double SeatKm { get; set; }
    public double TonKm { get; set; }
    public double CapacityKm { get; set; }
    public long EmptyKm { get; set; }
    internal int Calls { get; private set; }
    public char? Suggestion { get; set; }
    public int Needed { get; set; }
    public int Level { get; set; }
    public char From { get; set; }
    public char To { get; set; }
    public double Lowest { get; set; } = 1;

    internal void Add(char from, char to, int km, int people, int seats, double tons, double capacity)
    {
        PassengerKm += people * km;
        Calls |= 1 << (to - 'A');
        SeatKm += seats * km;
        TonKm += tons * km;
        CapacityKm += capacity * km;
        if (people == 0 && tons == 0) EmptyKm += km;
        double load = seats == 0 ? (capacity > 0 ? tons / capacity : 0) :
            capacity == 0 ? (double)people / seats : (people / (double)seats + tons / capacity) / 2;
        if (load < Lowest) (From, To, Lowest) = (from, to, load);
    }
}
