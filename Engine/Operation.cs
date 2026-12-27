using System.Runtime.InteropServices;
using System.Text.Json.Serialization;

namespace Hola.Train;

public readonly record struct DeliveryReceipt(char Station, long MoneyTicks, long OrderTicks, long SampleTicks, long SurveyTicks)
{
    private const decimal TicksPerCoin = 280m;
    public decimal Coins => MoneyTicks / TicksPerCoin;
    public decimal OrderPoints => OrderTicks / 2000m;
    public decimal SamplePoints => SampleTicks / 2000m;
    public decimal SurveyPoints => SurveyTicks / 2000m;
    public decimal Points => (OrderTicks + SampleTicks + SurveyTicks) / 2000m;

    internal static (int Count, decimal Coins) AtStation(IReadOnlyList<DeliveryReceipt> arrivals, char station)
    {
        int count = 0;
        long ticks = 0;
        foreach (var arrival in arrivals)
        {
            if (arrival.Station != station) continue;
            count++;
            ticks += arrival.MoneyTicks;
        }
        return (count, ticks / TicksPerCoin);
    }

    public string Breakdown
    {
        get
        {
            if (SampleTicks == 0 && SurveyTicks == 0) return "";
            var details = $"订单 {OrderPoints:0.####}";
            if (SampleTicks > 0) details += $"  采样 {SamplePoints:0.####}";
            if (SurveyTicks > 0) details += $"  首访 {SurveyPoints:0.####}";
            return details;
        }
    }
}

public sealed partial class TrainGame
{
    public bool Stopping { get; set; }
    [JsonIgnore] public DeliveryReceipt LastDelivery { get; private set; }
    [JsonIgnore] public double ToArrival => Idle || Moving ? Remaining : Remaining + TravelSeconds;
    [JsonIgnore] private double TravelSeconds => Math.Ceiling(180 * TrackDistance(Station, Next) / Speed);

    public void Advance(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (seconds < 3600 || Idle)
        {
            AdvanceCore(seconds);
            return;
        }

        // Long runs can visit thousands of stations. Keep interleaved events
        // in order but only format the receipts still visible on return.
        var entries = pendingLog = new (string? Text, DeliveryReceipt Receipt)[LogLimit];
        try { AdvanceCore(seconds); }
        finally
        {
            pendingLog = null;
            for (int i = Math.Max(0, logPosition - LogLimit); i < logPosition; i++)
            {
                var entry = entries[i % LogLimit];
                Note(entry.Text, entry.Receipt);
            }
            logPosition = 0;
        }
    }

    private void AdvanceCore(double seconds)
    {
        while (seconds > 0 && !Idle)
        {
            if (seconds + 1e-8 < Remaining)
            {
                Remaining -= seconds;
                Seconds += seconds;
                return;
            }

            seconds -= Remaining;
            // Only whole seconds occur at operational boundaries. Avoid allowing
            // fractions from display refresh intervals to leak into demand.
            Seconds = Math.Round(Seconds + Remaining);
            if (Moving) Arrive();
            else
            {
                Moving = true;
                Duration = Remaining = TravelSeconds;
            }
        }
    }

    private void Depart(double enteringPeople, double enteringTons, List<Shipment>? selected = null)
    {
        Next = Route[RouteIndex + 1];
        int first = Manifest.Count;
        if (selected != null) Manifest.AddRange(selected);
        else if (!Stopping && PendingCars is null) Load();
        int people = 0;
        double tons = 0;
        var orders = CollectionsMarshal.AsSpan(Manifest);
        for (int i = 0; i < orders.Length; i++)
        {
            ref readonly var batch = ref orders[i];
            people += batch.People;
            tons += batch.Tons;
            if (i < first) continue;
            enteringPeople += Handling(batch);
            enteringTons += batch.Tons;
        }
        int distance = TrackDistance(Station, Next);
        Speed = DepartureSpeed(Cars, people, tons, distance);
        if (first < Manifest.Count) PriceNewOrders(first, people > 0 && tons > 0);
        int dwell = 8;
        if (Research.Contains(11) && enteringPeople > 0 && enteringTons > 0) dwell--;
        if (Research.Contains(17) && distance <= 40) dwell -= 2;
        if (Research.Contains(38) && Mountain(Station)) dwell--;
        double work = 8 + enteringPeople * .15 * (Research.Contains(QuickBoarding) ? 1 - BoardingDiscount / 100d : 1)
            + enteringTons * .25 * (Research.Contains(22) ? .8 : 1);
        if (Research.Contains(28)) work *= .9;
        Remaining = Duration = Math.Max(5, Math.Ceiling(dwell + work / (1 + Levels[3] * 2 / 7d)));
        if (FullLegs < 10)
        {
            var (seats, capacity) = LoadCapacity();
            bool full = seats > 0 && capacity > 0 && people >= seats * .95 && tons >= capacity * .95;
            FullLegs = full ? FullLegs + 1 : 0;
        }
    }

    private double Handling(in Shipment batch) => batch.People * (Cars[batch.CarIndex] == 2 ? 1.3 : 1);

    // An empty run on the longest open leg includes every attainable distance
    // bonus. The garage preview need not mutate the live route or manifest.
    internal double TopSpeed(IReadOnlyList<int> cars) => DepartureSpeed(cars, 0, 0, OpenNetwork.LongestTrack);

    private double DepartureSpeed(IReadOnlyList<int> cars, int people, double tons, int distance)
    {
        double weight = people * .08 + tons;
        for (int i = 0; i < cars.Count; i++)
            weight += CarWeight(cars[i]);
        double pull = Pull[Levels[2]];
        int extra = weight > .7 * pull && Research.Contains(6) ? 8 : 0;
        if (Research.Contains(16) && tons >= 120) extra += 12;
        pull *= 1 + extra / 100d;
        int bonus = people == 0 && tons == 0 && Research.Contains(0) ? 5 : 0;
        if (Flagship == Maglev && SupportsMaglev(cars.Count)) bonus += 25;
        if (Research.Contains(25) && distance >= 60) bonus += 8;
        if (Research.Contains(39) && HasFiveModels(cars)) bonus += 5;
        double excess = Math.Max(0, weight / pull - .7);
        return Speeds[Levels[0]] * (1 + bonus / 100d) / (1 + excess * excess);
    }

    private static bool HasFiveModels(IReadOnlyList<int> cars)
    {
        uint models = 0;
        for (int i = 0; i < cars.Count; i++) models |= 1u << cars[i];
        return System.Numerics.BitOperations.PopCount(models) >= 5;
    }

    private static bool Mountain(char id) => id is 'H' or 'K' or 'L';

    private void Arrive()
    {
        RecordLeg();
        long previousKm = Km;
        Km += TrackDistance(Station, Next);
        if (Mountain(Station) && Mountain(Next)) MountainLegs++;
        if ((Mountain(Station) || Mountain(Next)) && Research.Contains(Sampling)) HasSamples = true;
        Station = Next;
        Moving = false;
        RouteIndex++;
        long survey = Visited.Add(Station) && Research.Contains(Survey) ? SurveyPoints * 2000L : 0;

        double handling = 0, tons = 0;
        long income = 0, orders = 0, samples = 0;
        int level = CityLevel(Station);
        var jobs = DeliveryJobs();
        var loads = CollectionsMarshal.AsSpan(Manifest);
        for (int i = loads.Length - 1; i >= 0; i--)
        {
            ref readonly var batch = ref loads[i];
            if (batch.To != Station) continue;
            income += batch.FareTicks;
            long points = batch.ScienceTicks;
            orders += points;
            if (HasSamples)
            {
                long units = OrderTenths(batch, FareDistance(batch.From, Station));
                long boosted = RoundTicks(Math.Min(points * 1000 + units * 8, units * 160), 1000);
                samples += boosted - points;
            }
            Prosperity[Station - 'A'] += (batch.People + batch.Tons * 2) * (batch.Tour ? 1.4 : 1);
            handling += Handling(batch);
            tons += batch.Tons;
            DeliveredPeople += batch.People;
            // Count all cargo at its destination, including mail in 0.1 t units.
            DeliveredDecitons += Whole(batch.Tons * DecitonsPerTon);
            DeliveredBulk += batch.Bulk;
            if (jobs != 0) RecordDelivery(batch, jobs);
        }
        // Compact only once. Split loading can leave hundreds of orders on
        // board and removing them individually moves the same rows repeatedly.
        if (income > 0)
        {
            int kept = 0;
            for (int i = 0; i < loads.Length; i++)
            {
                if (loads[i].To == Station) continue;
                if (kept != i) loads[kept] = loads[i];
                kept++;
            }
            Manifest.RemoveRange(kept, loads.Length - kept);
        }
        LastDelivery = new(Station, income, orders, samples, survey);
        MoneyTicks += income;
        ScienceTicks += orders + samples + survey;
        if (income > 0)
        {
            HasSamples = false;
            if (!MixedDelivery && HasFiveModels(Cars)) MixedDelivery = true;
        }
        Note(null, LastDelivery);
        if (level != CityLevel(Station)) Note($"{CityAt(Station).Name}升至 {CityLevel(Station)} 级");
        foreach (var city in Cities)
            if (city.UnlockKm > previousKm && city.UnlockKm <= Km)
            {
                OpenReserves(city.Id);
                Note($"新站开放    {city.Name}");
            }

        if (PendingCars != null && Manifest.Count == 0)
        {
            Cars = PendingCars;
            PendingCars = null;
            Note("编组已更新");
        }

        if (Manual || RouteIndex == Route.Length - 1 && !Repeat && PendingRoute is not { Length: > 1 })
        {
            if (!Manual) Begin(Station.ToString(), false, Mode);
            // The next departure includes today's unloading exactly once.
            UnloadedPeople = handling;
            UnloadedTons = tons;
            Speed = Duration = Remaining = 0;
            return;
        }

        if (RouteIndex == Route.Length - 1)
        {
            if (Repeat) RouteIndex = 0;
            else Begin(PendingRoute!, PendingRepeat, PendingMode);
        }
        Depart(handling, tons);
    }
}
