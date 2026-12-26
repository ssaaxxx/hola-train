using System.Text.Json.Serialization;

namespace Hola.Train;

public sealed partial class TrainGame
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Manual { get; set; }
    [JsonIgnore] public bool AwaitingDispatch => Manual && Idle;

    private static readonly string[] LoadKinds = ["passenger", "vip", "freight", "bulk", "fresh", "mail"];
    // The largest possible unit count is a full train of refitted postal cars.
    internal const int MaxLoadQuantity = MaxSlots * 150;

    internal static bool ValidLoad(TrainLoad[]? load)
    {
        if (load == null || load.Length > (Cities.Length - 1) * LoadKinds.Length) return false;
        HashSet<(char, string)> seen = [];
        foreach (var item in load)
            if (item is not { To: >= 'A' and <= 'L', Quantity: > 0 and <= MaxLoadQuantity } ||
                !LoadKinds.Contains(item.Kind) || !seen.Add((item.To, item.Kind))) return false;
        return true;
    }

    internal static string? CarKind(int car) => car switch
    {
        LuxuryCar => "vip",
        BulkCar => "bulk",
        ChillerCar => "fresh",
        PostalCar => "mail",
        _ when CarTypes[car].Seats > 0 => "passenger",
        _ when CarTypes[car].Tons > 0 => "freight",
        _ => null
    };

    private static int Units(string kind) => kind == "mail" ? LettersPerTon : 1;
    private static bool IsPassenger(string kind) => kind is "passenger" or "vip";

    internal IEnumerable<(char To, string Kind, int Stock, int Max)> LoadOptions(TrainLoad[] load)
    {
        if (!Idle || !ValidLoad(load)) yield break;
        var capacity = new Dictionary<string, int>();
        var space = new double[Cars.Count];
        RemainingSpace(space);
        for (int i = 0; i < Cars.Count; i++)
            if (CarKind(Cars[i]) is string kind)
                capacity[kind] = capacity.GetValueOrDefault(kind) + Whole(space[i] * Units(kind));
        foreach (var (to, stock) in StationDemand(Station))
        {
            var amounts = DemandUnits(stock);
            foreach (string kind in LoadKinds)
            {
                if (!capacity.TryGetValue(kind, out int room)) continue;
                int available = kind switch
                {
                    "passenger" => amounts.People,
                    "vip" => amounts.Vip,
                    "bulk" => amounts.Bulk,
                    "fresh" => amounts.Fresh,
                    "mail" => amounts.Mail,
                    _ => Whole(stock.Tons)
                };
                // Other destinations compete for the same cars. Different car
                // types serving this destination may draw on the same stock.
                double pool = IsPassenger(kind) ? stock.People : stock.Tons;
                foreach (var choice in load)
                {
                    if (choice.To != to && choice.Kind == kind) room -= choice.Quantity;
                    if (choice.To == to && choice.Kind != kind && IsPassenger(choice.Kind) == IsPassenger(kind))
                        pool -= choice.Quantity / (double)Units(choice.Kind);
                }
                int max = Math.Min(available, Math.Min(room, Whole(pool * Units(kind))));
                yield return (to, kind, available, Math.Max(0, max));
            }
        }
    }

    internal Quote PreviewDispatch(char next, TrainLoad[] load)
    {
        var trial = Simulation();
        if (trial.Dispatch(next, load) is string error) return new Quote("", 0, 0, 0, 0, 0, error);
        int loaded = 0;
        foreach (var batch in trial.Manifest) loaded |= 1 << batch.CarIndex;
        decimal fare = trial.NextFare;
        return new Quote(string.Concat(Station, next), TrackDistance(Station, next), (int)trial.ToArrival,
            fare, trial.People, trial.Tons, null, fare, trial.Speed, LoadedCarMask: loaded);
    }

    internal string? Dispatch(char next, TrainLoad[] load)
    {
        if (!Idle) return "请等列车到站后再发车";
        if (!Unlocked(next) || TrackDistance(Station, next) == 0) return "请选择相邻的已开放车站";
        if (!ValidLoad(load)) return "请核对装车清单";

        // Stage the entire selection. The real pools and existing contracts
        // stay untouched if even the last car cannot take its assigned load.
        Dictionary<string, Supply> changed = [];
        List<Shipment> orders = [];
        Span<double> space = stackalloc double[Cars.Count];
        RemainingSpace(space);
        foreach (var choice in load.OrderBy(item => item.Kind is "passenger" or "freight").ThenBy(item => item.To))
        {
            if (choice.To == Station || !Unlocked(choice.To)) return "请选择其他已开放车站的订单";
            string key = PairKey(Station, choice.To);
            if (!changed.TryGetValue(key, out var stock)) stock = Refill(key);
            int remaining = choice.Quantity, units = Units(choice.Kind);
            for (int i = 0; i < Cars.Count && remaining > 0; i++)
            {
                int car = Cars[i];
                if (CarKind(car) != choice.Kind || space[i] < .099999) continue;
                double room = Math.Min(space[i], remaining / (double)units);
                if (!TakeLoad(ref stock, car, room, out int people, out double tons, out int bulk)) continue;
                remaining -= people + Whole(tons * units);
                space[i] -= people + tons;
                orders.Add(new Shipment(Station, choice.To, people, tons, i, bulk));
            }
            if (remaining > 0) return $"前往{CityAt(choice.To).Name}的客货或对应车厢余量不足";
            changed[key] = stock;
        }

        foreach (var (key, stock) in changed) Supplies[key] = stock;
        PlanManualLeg(next, orders);
        Depart(UnloadedPeople, UnloadedTons, orders);
        UnloadedPeople = UnloadedTons = 0;
        return null;
    }

    // The first track is fixed. If the player reconnects or hands back
    // control, the rest of the loop delivers every outstanding order.
    private void PlanManualLeg(char next, List<Shipment> orders)
    {
        var stops = Manifest.Concat(orders).Select(b => b.To).Where(to => to != next).Distinct().Append(Station);
        Begin(Station + Expand(next, string.Concat(stops), false), true, LoadMode.Auto);
        Manual = true;
    }

    internal string? StartManual()
    {
        if (Manual) return "已在手动调度";
        if (Idle) return "请选择下一站并手动发车";
        if (Stopping || PendingCars != null) return "请等待停车或换编完成";
        PlanManualLeg(Next, []);
        return null;
    }

    internal string? Automatic()
    {
        if (!Manual) return "当前未开启手动调度";
        Manual = false;
        if (Idle)
        {
            Depart(UnloadedPeople, UnloadedTons);
            UnloadedPeople = UnloadedTons = 0;
        }
        return null;
    }
}
