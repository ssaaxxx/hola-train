using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Hola.Train;

public struct Supply
{
    public double At { get; set; }
    public double People { get; set; }
    public double Vip { get; set; }
    public double Tons { get; set; }
    public double Bulk { get; set; }
    public double Fresh { get; set; }
    public double Mail { get; set; }
}

public sealed partial class TrainGame
{
    public Dictionary<string, Supply> Supplies { get; set; } = [];

    // Pair keys are also the persisted dictionary keys. Reuse them across
    // previews and long offline runs rather than allocating per stop and pass.
    private static class PairKeys
    {
        internal static readonly string[,] Table = new string[Cities.Length, Cities.Length];
        static PairKeys()
        {
            foreach (var a in Cities)
            foreach (var b in Cities)
                Table[a.Id - 'A', b.Id - 'A'] = string.Concat(a.Id, b.Id);
        }
    }

    private static string PairKey(char from, char to) => PairKeys.Table[from - 'A', to - 'A'];

    // A new pair has twelve minutes in stock. Once either ceiling can grow
    // higher we need a timestamp even for pairs that have never sold a ticket.
    // Settle the old ceiling before research so upgrades never backfill time.
    private void OpenReserves(char? newCity = null)
    {
        if (newCity != null && !Research.Contains(ReservePassengers) && !Research.Contains(ReserveFreight)) return;
        foreach (var a in Cities)
        foreach (var b in Cities)
        {
            if (a.Id == b.Id || !Unlocked(a.Id) || !Unlocked(b.Id)) continue;
            if (newCity != null && a.Id != newCity && b.Id != newCity) continue;
            var key = PairKey(a.Id, b.Id);
            Supplies[key] = Refill(key, opening: newCity != null);
        }
    }

    // One pool per directed station pair. Specialized vehicles pick first. A
    // regular car using the same orders must remove their special eligibility.
    private Supply Refill(string key, bool opening = false)
    {
        var a = CityAt(key[0]);
        var b = CityAt(key[1]);
        double factor = 1 + .2 * (Math.Min(CityLevel(a.Id), CityLevel(b.Id)) - 1);
        double passengers = 4.5 * (a.Passengers + b.Passengers) * factor;
        if (a.Id == 'E' && Research.Contains(35)) passengers *= 1.12;
        double freight = 2.6 * (a.Freight + b.Freight) * factor;
        bool mine = a.Id == 'F' && Research.Contains(36);
        double bulk = (a.Id is 'A' or 'F' or 'K' ? .65 : 0) * (mine ? 1.15 : 1);
        double fresh = a.Id is 'B' or 'D' or 'E' ? .45 : 0;
        double freightFactor = 1 + (mine ? .65 * .15 : 0);
        int paxMinutes = Research.Contains(ReservePassengers) ? ExtendedStockMinutes : InitialStockMinutes;
        int cargoMinutes = Research.Contains(ReserveFreight) ? ExtendedStockMinutes : InitialStockMinutes;
        double vip = Research.Contains(26) ? .25 : .2;
        // A sparse save may lack an untouched pair even after research.
        // Use elapsed operating time for those pairs, never for a new city.
        double minutes = Supplies.TryGetValue(key, out var s) ? (Seconds - s.At) / 60
            : InitialStockMinutes + (opening ? 0 : Seconds / 60);
        s.At = Seconds;
        s.People = Math.Min(passengers * paxMinutes, s.People + passengers * minutes);
        s.Vip = Math.Min(passengers * paxMinutes * vip, s.Vip + passengers * minutes * vip);
        s.Tons = Math.Min(freight * freightFactor * cargoMinutes, s.Tons + freight * freightFactor * minutes);
        s.Bulk = Math.Min(freight * bulk * cargoMinutes, s.Bulk + freight * bulk * minutes);
        s.Fresh = Math.Min(freight * fresh * cargoMinutes, s.Fresh + freight * fresh * minutes);
        s.Mail = Math.Min(freight * .12 * cargoMinutes, s.Mail + freight * .12 * minutes);
        return s;
    }

    private static int Whole(double value) => (int)Math.Floor(value + 1e-8);

    internal IEnumerable<(char To, Supply Stock)> StationDemand(char from)
    {
        if (!Unlocked(from)) yield break;
        int start = from - 'A';
        var map = OpenNetwork;
        // A real first leg excludes the origin itself and any unreachable pair.
        var stops = Cities.Select(c => c.Id)
            .Where(to => Unlocked(to) && map.Track[start, map.NextHop[start, to - 'A']] > 0)
            .OrderByDescending(to => map.Track[start, to - 'A'] > 0)
            .ThenBy(to => map.Distance[start, to - 'A'])
            .ThenBy(to => to);
        foreach (char to in stops) yield return (to, Refill(PairKey(from, to)));
    }

    // VIPs and specialist freight are subsets of the two totals. Keep tenths
    // in the freight total even though only postal cars can load partial tons.
    internal static (int People, int Vip, int Decitons, int Bulk, int Fresh, int Mail) DemandUnits(Supply stock) =>
        (Whole(stock.People), Whole(stock.Vip), Whole(stock.Tons * DecitonsPerTon),
         Whole(stock.Bulk), Whole(stock.Fresh), Whole(stock.Mail * LettersPerTon));

    private int Destinations(Span<char> stops)
    {
        int n = 0;
        int count = Repeat ? Route.Length - 1 : Route.Length - 1 - RouteIndex;
        int via = 0;
        var from = Station;
        var map = OpenNetwork;
        for (int offset = 1; offset <= count; offset++)
        {
            int index = RouteIndex + offset;
            if (index >= Route.Length) index -= Route.Length - 1;
            char to = Route[index];
            via += map.Track[from - 'A', to - 'A'];
            from = to;
            if (to == Station || stops[..n].Contains(to)) continue;
            if (Mode == LoadMode.Auto && via * 2 > 3 * FareDistance(Station, to)) continue;
            stops[n++] = to;
        }
        if (Mode is LoadMode.Short or LoadMode.Long)
            stops[..n].Sort((a, b) =>
            {
                int delta = FareDistance(Station, a) - FareDistance(Station, b);
                return delta == 0 ? a - b : Mode == LoadMode.Long ? -delta : delta;
            });
        return n;
    }

    private void RemainingSpace(Span<double> space)
    {
        for (int i = 0; i < Cars.Count; i++) space[i] = CarSeats(Cars[i]) + CarTons(Cars[i]);
        foreach (ref readonly var b in CollectionsMarshal.AsSpan(Manifest)) space[b.CarIndex] -= b.People + b.Tons;
    }

    // The automatic split strategy can visit millions of car/stop pairs
    // in one offline settlement. Keep the shared per-car operation inline.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool TakeLoad(ref Supply stock, int car, double room, out int people, out double tons, out int bulk)
    {
        people = bulk = 0;
        tons = 0;
        if (CarTypes[car].Seats > 0)
        {
            people = Whole(Math.Min(room, car == LuxuryCar ? stock.Vip : stock.People));
            if (people <= 0) return false;
            stock.People = Math.Max(0, stock.People - people);
            stock.Vip = car == LuxuryCar ? Math.Max(0, stock.Vip - people) : Math.Min(stock.People, stock.Vip);
            return true;
        }

        switch (car)
        {
            case BulkCar:
                bulk = Whole(Math.Min(room, stock.Bulk));
                tons = bulk;
                stock.Bulk = Math.Max(0, stock.Bulk - tons);
                break;
            case ChillerCar:
                tons = Whole(Math.Min(room, stock.Fresh));
                stock.Fresh = Math.Max(0, stock.Fresh - tons);
                break;
            case PostalCar:
                tons = Whole(Math.Min(room, stock.Mail) * LettersPerTon) / (double)LettersPerTon;
                stock.Mail = Math.Max(0, stock.Mail - tons);
                break;
            default:
                tons = Whole(Math.Min(room, stock.Tons));
                // Consume generic goods before drawing from specialty pools.
                double left = stock.Tons - tons;
                double oldBulk = stock.Bulk;
                stock.Bulk = Math.Clamp(left - stock.Mail - stock.Fresh, 0, stock.Bulk);
                bulk = Whole(oldBulk) - Whole(stock.Bulk);
                stock.Fresh = Math.Clamp(left - stock.Mail, 0, stock.Fresh);
                stock.Mail = Math.Clamp(left, 0, stock.Mail);
                break;
        }
        if (tons <= 0) return false;
        stock.Tons = Math.Max(0, stock.Tons - tons);
        return true;
    }

    private void Load()
    {
        Span<char> stops = stackalloc char[Cities.Length];
        int count = Destinations(stops);
        Span<Supply> stocks = stackalloc Supply[count];
        for (int j = 0; j < count; j++) stocks[j] = Refill(PairKey(Station, stops[j]));
        Span<double> space = stackalloc double[Cars.Count];
        RemainingSpace(space);
        // Each car index fits in one of 16 bits. Skip full cars on subsequent
        // destinations and avoid entire passes for absent specialist groups.
        Span<uint> available = stackalloc uint[2];
        available.Clear();
        for (int i = 0; i < Cars.Count; i++)
        {
            if (space[i] < .099999) continue;
            int group = Cars[i] is LuxuryCar or BulkCar or ChillerCar or PostalCar ? 0 : 1;
            available[group] |= 1u << i;
        }
        // Split allocates equal shares across reachable stops, then backfills
        // unused seats. Specialist cars get first choice in either strategy.
        for (int group = 0; group < 2; group++)
        for (int pass = Mode == LoadMode.Split ? 0 : 1; pass <= 1; pass++)
        for (int j = 0; j < count && available[group] != 0; j++)
        {
            char dest = stops[j];
            ref var stock = ref stocks[j];
            bool claimed = false;
            for (uint cars = available[group]; cars != 0; cars &= cars - 1)
            {
                int i = System.Numerics.BitOperations.TrailingZeroCount(cars);
                int car = Cars[i];
                double room = space[i];
                if (pass == 0)
                {
                    int units = car == PostalCar ? LettersPerTon : 1;
                    int remaining = count - j;
                    int share = (Whole(room * units) + remaining - 1) / remaining;
                    room = (double)share / units;
                }
                if (!TakeLoad(ref stock, car, room, out int people, out double tons, out int bulk)) continue;
                claimed = true;
                space[i] -= people + tons;
                if (space[i] < .099999) available[group] &= ~(1u << i);
                Manifest.Add(new Shipment(Station, dest, people, tons, i, bulk));
            }
            if (claimed) Supplies[PairKey(Station, dest)] = stock;
        }
    }

    // Mail is sold in tenths of a ton. Keeping that precision through pricing
    // lets each batch round just once, to nearest-even as in the decimal model.
    private static long OrderTenths(in Shipment order, int distance) =>
        (order.People * 20L + Whole(order.Tons * LettersPerTon) * 3L) * distance;

    private static long RoundTicks(long numerator, int denominator)
    {
        var (whole, rest) = Math.DivRem(numerator, (long)denominator);
        return rest * 2 > denominator || rest * 2 == denominator && (whole & 1) != 0 ? whole + 1 : whole;
    }

    private void PriceNewOrders(int first, bool hasMixedLoad)
    {
        bool mixed = Research.Contains(19) && hasMixedLoad;
        int passengerPercent = Cars.Contains(DiningCar) ? 100 + DiningBonusPercent : 100;
        bool express = Flagship == Express && FlagshipCondition(Express) == null;
        bool industrial = Flagship == Industrial && FlagshipCondition(Industrial) == null;
        bool tour = Flagship == Tour && FlagshipCondition(Tour) == null;
        int lab = (Cars.Contains(ResearchCar) ? 25 : 0) + (Flagship == Laboratory ? 35 : 0)
            + (Mode == LoadMode.Split && Research.Contains(12) ? 8 : 0);
        bool fast = Speed >= 120 && Research.Contains(15);
        bool scenic = Research.Contains(21);
        bool longHaul = Research.Contains(18);
        var orders = CollectionsMarshal.AsSpan(Manifest);
        for (int i = first; i < orders.Length; i++)
        {
            ref var batch = ref orders[i];
            int model = Cars[batch.CarIndex];
            int distance = FareDistance(Station, batch.To);
            bool passenger = batch.People > 0;
            long units = OrderTenths(batch, distance);
            int factorTenths = model switch
            {
                LuxuryCar => 24, SleeperCar when distance >= 100 => 18, ChillerCar => 20, PostalCar => 32, _ => 10
            };
            int bonus = (mixed ? 4 : 0) + (industrial && !passenger ? 12 : 0);
            if (passenger)
            {
                if (fast) bonus += 6;
                if (model == LuxuryCar && Research.Contains(20)) bonus += 10;
                if (express && model is LuxuryCar or SleeperCar) bonus += 15;
                if (scenic && (Scenic(Station) || Scenic(batch.To))) bonus += 5;
            }
            int price = 100 + Math.Min(30, bonus) - (Flagship == Laboratory || industrial && passenger ? 10 : 0);
            // Dining applies to the whole passenger fare after the cap and any
            // flagship penalty. Keep both percentages exact until the final rounding.
            int priceBasisPoints = price * (passenger ? passengerPercent : 100);
            int science = lab + (distance >= 100 && longHaul ? 10 : 0)
                + (model is ChillerCar or PostalCar && Research.Contains(23) ? 20 : 0);
            batch = batch with
            {
                FareTicks = RoundTicks(units * (14 + Levels[passenger ? 4 : 5]) * factorTenths * priceBasisPoints, 1_000_000),
                ScienceTicks = RoundTicks(units * (100 + Math.Min(60, science)), 1000),
                Tour = tour
            };
        }

        static bool Scenic(char id) => id is 'E' or 'H' or 'L';
    }
}
