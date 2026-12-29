using System.Text.Json;
using Hola.Train;

internal static class EconomyAudit
{
    public static void Run()
    {
        Catalog();
        Boarding();
        PostalSplit();
        FirstStock();
        StationDemand();
        Arrivals();
        Dining();
        DiningExpress();
        Flagships();
    }

    private static void Catalog()
    {
        var g = new TrainGame { ScienceTicks = 10_000_000_000 };
        Check(TrainGame.Cities.Select((c, i) => c.Id == 'A' + i).All(b => b), "city keys are stable");
        Check(TrainGame.CarTypes.Length == g.Owned.Length && g.Owned.Length == g.Refits.Length,
            "one inventory slot and refit per model");
        foreach (var car in TrainGame.CarTypes)
            Check(car.RequiredTech == -1 || TrainGame.Technologies[car.RequiredTech].Effect.Contains(car.Name),
                "car unlock and research description agree");
        for (int i = 0; i < TrainGame.Technologies.Length; i++)
            Check(TrainGame.Prerequisites(i).All(group => group.Length > 0 && group.All(p => p >= 0 && p < i)),
                "prerequisites refer to earlier technologies");
        Check(g.Learn(-1) != null && g.Learn(TrainGame.Technologies.Length) != null && g.Research.Count == 0,
            "invalid research rejected");
    }

    private static void Boarding()
    {
        var g = new TrainGame { ScienceTicks = 49_999 };
        Check(g.Points == 24.9995m && g.Learn(3) != null && g.ScienceTicks == 49_999, "one tick short");
        g.ScienceTicks++;
        Ok(g.SetRoute("AB"));
        string original = JsonSerializer.Serialize(g);
        Check(g.BoardingSecondsSaved() == 3 && JsonSerializer.Serialize(g) == original,
            "next loop saves one second per stop without mutating the game");
        Ok(g.Learn(3));
        Check(g.Remaining == 30 && g.Points == 0, "locked departure");
        g.Advance(g.ToArrival);
        Check(g.Remaining == 42, "full unload and reload saves one second");
        var first = new TrainGame { ScienceTicks = 50_000 };
        Ok(first.Learn(3));
        Ok(first.SetRoute("AB"));
        Check(first.Remaining == 29, "first departure also benefits");
    }

    private static void PostalSplit()
    {
        var g = new TrainGame { Km = 2_500_000, ScienceTicks = 2_000_000, MoneyTicks = 30_000_000 };
        Ok(g.Learn(4));
        Ok(g.Learn(14));
        Ok(g.BuyCar(7));
        Ok(g.SetCars([7]));
        Ok(g.SetRoute("ABDFGIJLKHE", true, LoadMode.Split));
        var letters = g.Manifest.Select(b => (int)Math.Round(b.Tons * 10)).ToArray();
        Check(g.Manifest.Select(b => b.To).Distinct().Count() == 11 &&
            letters.All(n => n is 9 or 10) && letters.Sum() == 100, "share letters rather than tons");
        var saved = JsonSerializer.Serialize(g);
        var restored = JsonSerializer.Deserialize<TrainGame>(saved)!;
        Check(restored.Valid() && restored.Manifest.SequenceEqual(g.Manifest) &&
              saved.Contains("\"Fare\":") && saved.Contains("\"Science\":") && !saved.Contains("\"FareTicks\":"),
            "decimal price fields round trip independent of internal ticks");
        var addressed = restored.Manifest.Where(batch => batch.To == restored.Next).Sum(batch => batch.Tons);
        restored.Advance(restored.ToArrival);
        Check(restored.DeliveredDecitons == (long)Math.Round(addressed * 10) &&
              restored.DeliveredDecitons is 9 or 10 && restored.DeliveredBulk == 0,
            "record only letters delivered at this stop, separately from bulk freight");
        foreach (var b in g.Manifest)
        {
            // Compare to the decimal reference using an independently priced
            // full coach for each destination on the same fare network.
            var direct = new TrainGame { Km = g.Km };
            Ok(direct.SetCars([0]));
            Ok(direct.SetRoute(b.To.ToString(), false, LoadMode.Long));
            decimal distance = direct.Manifest.Single().Fare / 4;
            decimal units = Math.Round((decimal)b.Tons, 1) * 3 * distance;
            Check(b.Fare == Math.Round(units * 14 * 3.2m) / 280 && b.Science == Math.Round(units) / 2000,
                "postal reference prices");
        }

        // 28 letters over 225 km at +55% is exactly 2929.5 ticks. Converting
        // the binary weight directly to decimal used to round down to 2929.
        var half = new TrainGame { Km = 2_500_000, Station = 'E', Next = 'E', Route = "E", ScienceTicks = 5_000_000_000,
            MoneyTicks = 500_000_000 };
        half.Visited.Add('E');
        for (int i = 0; i < 30; i++) Ok(half.Learn(i));
        Ok(half.BuyCar(7));
        Ok(half.BuyCar(9));
        Ok(half.SetCars([7, 9]));
        half.Supplies["EJ"] = new Supply { Mail = 2.8, Tons = 2.8 };
        Ok(half.SetRoute("J", false, LoadMode.Long));
        Check(half.Manifest.Single(b => b.To == 'J').Science == 1.465m, "round half a science tick to even");
        var dispatched = half.Manifest.Sum(batch => (long)Math.Round(10 * batch.Tons));
        Ok(half.StopAfterDelivery());
        half.Advance(86400);
        Check(half.Idle && half.DeliveredDecitons == dispatched && dispatched >= 28,
            "count the 2.8-ton shipment and all intermediate deliveries once");
    }

    private static void FirstStock()
    {
        var g = new TrainGame { ScienceTicks = 100_000 };
        Ok(g.Learn(1));
        Ok(g.Learn(2));
        g.Levels[1] = 14;
        g.Owned[0] = 14;
        g.Owned[1] = 7;
        Ok(g.SetCars(Enumerable.Repeat(0, 14)));
        Check(g.Preview("B", false).People == 432, "new reserve starts with twelve minutes");
        Ok(g.SetCars([0, 1]));
        Ok(g.SetRoute("AC", false));
        g.Advance(1000);
        Check(g.Idle && g.Station == 'C' && g.Seconds >= 180, "three minutes on another line");
        Ok(g.SetCars(Enumerable.Repeat(0, 14)));
        Check(g.Preview("B", false).People == 540, "first ticket sale reaches fifteen minutes");
        var sparse = JsonSerializer.Deserialize<TrainGame>(JsonSerializer.Serialize(g))!;
        sparse.Supplies.Remove("CB");
        Check(sparse.Preview("B", false).People == 540, "untouched pair in a sparse save");
        var saved = JsonSerializer.Serialize(sparse);
        var stock = sparse.StationDemand('C').Single(row => row.To == 'B').Stock;
        Check(stock.People == 540 && stock.Tons == 195 && JsonSerializer.Serialize(sparse) == saved,
            "viewing a sparse save includes extended reserves without writing back any pair");
        Ok(g.SetCars(Enumerable.Repeat(1, 7)));
        Check(g.Preview("B", false).Tons == 195, "first freight sale reaches fifteen minutes");
        g.Km = 279;
        Ok(g.SetRoute("A", false));
        g.Advance(g.ToArrival);
        Check(g.Supplies["CD"].At == g.Seconds && g.Supplies["DC"].People == 432,
            "new city reserve starts when the station opens");
    }

    private static void StationDemand()
    {
        var g = new TrainGame();
        string Destinations(char from) => string.Concat(g.StationDemand(from).Select(row => row.To));
        Check(Destinations('C') == "BA" && Destinations('D') == "" && Destinations('?') == "",
            "show only other open stations and hide demand at closed origins");
        Ok(g.SetRoute("B", false));
        var left = g.StationDemand('C').First().Stock;
        Check(left.People == 432 - g.People && left.Tons == 156 - g.Tons,
            "passengers and freight already on board have left the station");
        g.Advance(60);
        var saved = JsonSerializer.Serialize(g);
        var refilled = g.StationDemand('C').First().Stock;
        var reverse = g.StationDemand('B').Single(row => row.To == 'C').Stock;
        Check(refilled.People == left.People + 36 && refilled.Tons == left.Tons + 13 &&
              reverse.People == 432 && reverse.Tons == 156 && JsonSerializer.Serialize(g) == saved,
            "one minute of refill is visible without changing the trip, stock timestamps or reverse demand");

        g = new TrainGame { Km = 2_500_000 };
        Check(Destinations('D') == "FBCGAEHIJKL", "direct stops first, then shortest distance and station ID");
        Check(Destinations('L') == "JIKGFHDCBEA", "indirect destinations before the shortcut");
        g.Research.Add(24);
        Check(Destinations('L') == "JIKGHFDCEBA", "sort by current track distances after the shortcut");

        foreach (char from in "AB")
        {
            var train = new TrainGame { Station = from, Next = from, Route = from.ToString(), Visited = [from],
                Research = [9, 10, 14, 26], MoneyTicks = 100_000_000 };
            train.Levels[1] = 3;
            int freight = from == 'A' ? 5 : 6;
            foreach (int car in new[] { 3, freight, 7 }) Ok(train.BuyCar(car));
            Ok(train.SetCars([3, freight, 7, 0, 1]));
            train.Supplies[from + "C"] = new Supply
            {
                People = 11.9, Vip = 3 - 1e-9, Tons = 7.39, Mail = .3 - 1e-10,
                Bulk = from == 'A' ? 3.8 : 0, Fresh = from == 'B' ? 3.8 : 0
            };
            var units = TrainGame.DemandUnits(train.StationDemand(from).Single(row => row.To == 'C').Stock);
            Check(units == (11, 3, 73, from == 'A' ? 3 : 0, from == 'B' ? 3 : 0, 3),
                "round passengers, decitons, specialty tons and individual letters down with loading tolerance");
            Ok(train.SetRoute("C", false));
            Shipment Load(int index) => train.Manifest.Single(batch => batch.CarIndex == index);
            Check(train.Valid() && train.People == units.People && Math.Round(train.Tons * 10) == units.Decitons &&
                  Load(0).People == units.Vip && Load(1).Tons == units.Bulk + units.Fresh && Load(2).Tons * 10 == units.Mail,
                "specialist loads are included in station totals and match the actual manifest");
        }
    }

    private static void Arrivals()
    {
        var g = new TrainGame { Km = 65_000, ScienceTicks = 2_000_000 };
        Ok(g.Learn(4));
        Check(g.Points == 980 && g.Log.Any(line => line.Contains("补记")), "retroactive survey recorded");
        Ok(g.Learn(13));
        Ok(g.SetRoute("H", false));
        g.Advance(g.ToArrival);
        var before = g.Points;
        g.Advance(g.ToArrival);
        Check(g.LastDelivery is { Station: 'H', OrderPoints: 6.97m, SamplePoints: .5575m, SurveyPoints: 5, Points: 12.5275m }
            && g.Points - before == g.LastDelivery.Points && g.Log[0].Contains(g.LastDelivery.Breakdown) && !g.HasSamples,
            "orders, samples and first visit all reconcile");

        var empty = new TrainGame { ScienceTicks = 2_000_000, MoneyTicks = 30_000_000 };
        Ok(empty.Learn(2));
        Ok(empty.Learn(4));
        Ok(empty.Learn(9));
        Ok(empty.BuyCar(5));
        Ok(empty.SetCars([5]));
        Ok(empty.SetRoute("B", false));
        empty.Advance(empty.ToArrival);
        Check(empty.LastDelivery is { Coins: 0, SurveyPoints: 5, Points: 5 } && empty.Log[0].Contains("首访"),
            "empty first visit is not silent");
    }

    private static void Dining()
    {
        var g = new TrainGame { Research = [21], MoneyTicks = 500_000_000 };
        g.Levels[1] = 2;
        Ok(g.BuyCar(0));
        Ok(g.BuyCar(8));
        Ok(g.SetCars([0, 1, 0]));
        Check(g.Preview("A", false).Fare == 475, "owning an unmounted dining car gives no bonus");
        Ok(g.SetCars([8, 0, 1, 0]));
        g.Research.Add(TrainGame.Laboratory);
        Ok(g.ToggleFlagship(TrainGame.Laboratory));
        Check(g.PreviewDispatch('A', [new('A', "passenger", 25)]).Fare == 95 * .90m * 1.15m,
            "dining multiplies the fare after the laboratory penalty");
        Ok(g.ToggleFlagship(TrainGame.Laboratory));
        var quote = g.Preview("A", false);
        Ok(g.SetRoute("A", false));
        var coaches = g.Manifest.Where(b => b.People > 0).ToArray();
        Check(coaches.Length == 2 && coaches.All(b => b.Fare == 152 * 1.15m && b.Science == 1.52m),
            "both adjacent and distant coaches receive dining service without extra science");
        Check(g.Manifest.Single(b => b.Tons > 0) is { Fare: 171, Science: 1.71m } &&
            g.NextFare == 520.6m && quote is { Fare: 520.6m, FirstFare: 520.6m },
            "dining leaves freight unchanged and quotes the full passenger fare");

        // A legacy departure sold the distant coach at the regular price.
        g.Advance(g.Remaining);
        int distant = g.Manifest.FindIndex(b => b.CarIndex == 3);
        g.Manifest[distant] = g.Manifest[distant] with { Fare = 152 };
        var old = JsonSerializer.Deserialize<TrainGame>(JsonSerializer.Serialize(g))!;
        Check(old.Valid() && old.Moving && old.NextFare == 497.8m, "restore booked dining fares");
        old.Advance(old.ToArrival);
        Check(old.LastDelivery is { Coins: 497.8m, OrderPoints: 4.75m } && old.Preview("C", false).Fare == 520.6m,
            "settle legacy fares unchanged and apply train-wide dining from the next departure");

        old.Levels[0] = old.Levels[2] = 14;
        old.Research.Add(15);
        Ok(old.Dispatch('C', [new('C', "passenger", 3)]));
        // 3 × 38 × 28 × 1.06 × 1.15 = 3891.048 ticks. Rounding before dining yields 3892.
        Check(old.Manifest.Single().FareTicks == 3891, "round only after applying dining");
    }

    private static void DiningExpress()
    {
        var g = new TrainGame { Km = 2_500_000, Station = 'K', Next = 'K', Route = "K", Visited = ['K'],
            Research = [7, 8, 15, 19, 20, 21, 26, 30], MoneyTicks = 500_000_000 };
        g.Levels[0] = g.Levels[2] = 14;
        g.Levels[1] = 3;
        foreach (int car in new[] { 2, 3, 4, 8 }) Ok(g.BuyCar(car));
        Ok(g.SetCars([8, 4, 3, 2, 1]));
        Ok(g.ToggleFlagship(30));
        TrainLoad[] load = [new('L', "passenger", 40), new('L', "vip", 20), new('L', "freight", 1)];
        var quote = g.PreviewDispatch('L', load);
        Ok(g.Dispatch('L', load));
        decimal Fare(int index) => g.Manifest.Single(b => b.CarIndex == index).Fare;
        Check(Fare(1) == 540 * 1.30m * 1.15m && Fare(2) == 480 * 1.30m * 1.15m &&
            Fare(3) == 100 * 1.15m * 1.15m && Fare(4) == 15 * 1.04m,
            "cap express and other ticket bonuses before dining, including on distant luxury and double-deck cars");
        Check(quote.Fare == g.NextFare && quote.Fare == quote.FirstFare, "manual dining quote matches departure");
        g.Advance(g.ToArrival);
        Check(g.LastDelivery is { OrderPoints: 6.15m } && g.LastDelivery.Coins == quote.Fare,
            "manual delivery honors the quoted fares and ordinary research points");
    }

    private static void Flagships()
    {
        var g = new TrainGame { ScienceTicks = 10_000_000_000 };
        Check(g.ToggleFlagship(30) != null, "cannot activate locked flagship");
        for (int i = 0; i <= 29; i++) if (i != 21) Ok(g.Learn(i));
        Ok(g.SetCars([1]));
        Ok(g.Learn(31));
        Ok(g.ToggleFlagship(31));
        Ok(g.Learn(30));
        Check(g.Flagship == 31 && g.FlagshipCondition(30)?.Contains("观光旅行") == true &&
            g.FlagshipCondition(31) == null, "research does not replace the freight flagship");
        var before = g.Points;
        Check(g.Learn(30) != null && g.Flagship == 31 && g.Points == before, "second research is inert");
        Ok(g.SetRoute("B", false));
        Ok(g.ToggleFlagship(30));
        Check(g.Flagship == 30 && g.Points == before && g.NextFare == Math.Round(33 * 30 * 3 * 14 * 1.12m) / 280,
            "manual switch is free and does not reprice in-flight orders");
        Ok(g.ToggleFlagship(30));
        Check(g.Flagship == -1, "explicit disable");
    }

    private static void Ok(string? error)
    {
        if (error != null) throw new InvalidOperationException(error);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
