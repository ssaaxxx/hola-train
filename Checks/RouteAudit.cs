using System.Text.Json;
using Hola.Train;

internal static class RouteAudit
{
    public static void Run()
    {
        var game = new TrainGame { Km = 280 };
        Check(game.SetRoute("D", false) == null, "reach remote station");
        game.Advance(game.ToArrival);
        var unchanged = JsonSerializer.Serialize(game);
        var arrivals = new List<DeliveryReceipt>();
        var quote = game.Preview("AB", true, LoadMode.Split, 'C', arrivals);
        var loopReceipts = arrivals.ToArray();
        Check(quote is { Path: "DCABC", JoinAt: 1, Fare: > 0, Hourly: > 0 }, "one approach plus original loop");
        Check(game.SetRoute("AB", start: 'E') != null && game.SetRoute("C", start: 'C') != null &&
            JsonSerializer.Serialize(game) == unchanged, "invalid or quoted routes have no side effects");
        string full = string.Concat(Enumerable.Repeat("AB", 32));
        var longest = game.Preview(full, true, LoadMode.Auto, 'C', arrivals);
        Check(arrivals.Count == longest.Path.Length - 1 && arrivals.Select(a => a.Station).SequenceEqual(longest.Path.Skip(1)) &&
            arrivals.Sum(a => a.MoneyTicks) / 280m == longest.Fare && arrivals[0].Coins == longest.FirstFare,
            "the 64-stop breakdown includes each arrival exactly once and excludes subsequent loops");
        Check(longest.Path == "DC" + full + "C", "approach does not use a destination slot");
        Check(longest is { Fare: > 0, Hourly: > 0 } &&
            game.Preview("C", false, LoadMode.Auto, 'C', arrivals) is { Path: "", Error: not null } &&
            arrivals.Count == 0 && JsonSerializer.Serialize(game) == unchanged,
            "64-stop and invalid forecasts leave the game untouched");
        var repeated = game.Preview("ABA", true, LoadMode.Auto, null, arrivals);
        var station = DeliveryReceipt.AtStation(arrivals, 'A');
        Check(repeated.Path.Count(c => c == 'A') == 2 && station.Count == 2 &&
            station.Coins == arrivals.Where(t => t.Station == 'A').Sum(t => t.MoneyTicks) / 280m,
            "map totals combine repeat visits by destination before rounding");
        var oneWay = Restore(game);
        var back = oneWay.Preview("D", false, LoadMode.Auto, 'C', arrivals);
        Check(arrivals.Count == 2 && arrivals[0].Station == 'C' && arrivals[1].Station == 'D' &&
            arrivals.Sum(a => a.MoneyTicks) / 280m == back.Fare, "one-way receipts include the approach and final stop");
        Check(back.Path == "DCD" && oneWay.SetRoute("D", false, start: 'C') == null,
            "a remote one-way can end at the current station");
        oneWay.Advance(back.Seconds);
        Check(oneWay.Idle && oneWay.Valid() && oneWay.Station == 'D' && oneWay.Coins - game.Coins == back.Fare,
            "a one-way returns to a full stop");
        Check(game.SetRoute("AB", true, LoadMode.Split, 'C') == null && game.Route == "DC" &&
            !game.Repeat && game.PendingRoute == "CABC" && game.PendingRepeat, "one-time connector is not repeated");
        game = Restore(game);
        Replay(game, quote, loopReceipts);
        Check(game.Route == "CABC" && game.PendingRoute == null && game.Repeat && game.Mode == LoadMode.Split,
            "after save and repeated loops, never return to the remote origin");

        var reroute = new TrainGame { Km = 280 };
        Check(reroute.SetRoute("AB", false, LoadMode.Split) == null, "initial split orders");
        reroute.Advance(40.25);
        quote = reroute.Preview("D", true, LoadMode.Long, 'C', arrivals);
        Check(quote is { Path: "ABCDC", JoinAt: 2 }, "old deliveries precede the connector");
        unchanged = JsonSerializer.Serialize(reroute);
        Check(reroute.Preview("C", false) is { Path: "ABC", JoinAt: 1, Fare: > 0 } &&
            JsonSerializer.Serialize(reroute) == unchanged,
            "one-way rerouting includes outstanding deliveries without changing the running train");
        Check(reroute.SetRoute("D", true, LoadMode.Long, 'C') == null && reroute.Next == 'A', "current leg remains committed");
        reroute.Advance(reroute.ToArrival);
        reroute = Restore(reroute);
        Replay(reroute, quote, arrivals);
        Check(reroute.Route == "CDC" && reroute.Repeat && reroute.Mode == LoadMode.Long, "adopt the saved loop and strategy");

        var empty = new TrainGame();
        empty.Supplies["CB"] = new Supply();
        var dry = empty.Preview("B", false, LoadMode.Auto, null, arrivals);
        Check(empty.Valid() && dry.Fare == 0 && arrivals is [{ Station: 'B', MoneyTicks: 0 }], "a stop with no delivery still has a zero receipt");

        var garage = new TrainGame();
        garage.Levels[1] = 1;
        unchanged = JsonSerializer.Serialize(garage);
        var comparison = garage.CompareConsists([0, 1, 0], "AB", true, LoadMode.Auto, null)!.Value;
        Check(comparison.Before == garage.Preview("AB") && comparison.After.Speed < comparison.Before.Speed &&
            comparison.After.Hourly > comparison.Before.Hourly && (comparison.After.LoadedCarMask & 4) != 0,
            "an additional coach increases revenue but slows the train");
        var bulk = garage.CompareConsists([0, 1, 5], "B", true, LoadMode.Auto, null)!.Value;
        Check((bulk.After.LoadedCarMask & 4) == 0 && JsonSerializer.Serialize(garage) == unchanged,
            "detect unused freight cars without purchasing them");
        Check(garage.SetRoute("AB", true, LoadMode.Split) == null, "garage on active route");
        unchanged = JsonSerializer.Serialize(garage);
        var swap = garage.CompareConsists([1], "", false, LoadMode.Auto, null)!.Value;
        Check(swap.After.Path[0] == 'B' && swap.After.People == 0 && swap.Before.People > 0 &&
            JsonSerializer.Serialize(garage) == unchanged, "compare from the first possible swap point");
        Check(garage.SetCars([1]) == null, "schedule freight only");
        while (garage.PendingCars != null) garage.Advance(garage.ToArrival);
        Replay(garage, swap.After);
        Check(garage.StopAfterDelivery() == null && garage.CompareConsists([0], "", false, LoadMode.Auto, null) == null,
            "parking after delivery has no route to estimate");
    }

    private static void Replay(TrainGame game, Quote quote, IReadOnlyList<DeliveryReceipt>? arrivals = null)
    {
        double start = game.Seconds;
        long income = game.MoneyTicks;
        long km = game.Km;
        Check(game.Speed == quote.Speed, "match departure speed");
        if (arrivals != null) Check(arrivals.Count == quote.Path.Length - 1, "every forecast leg has one receipt");
        for (int i = 1; i < quote.Path.Length; i++)
        {
            game.Advance(game.ToArrival);
            Check(game.Station == quote.Path[i] && game.Valid(), "arrive at every quoted station");
            if (arrivals != null) Check(game.LastDelivery == arrivals[i - 1], "forecast matches the actual delivery at each stop");
        }
        Check(game.Seconds - start == quote.Seconds && (game.MoneyTicks - income) / 280m == quote.Fare &&
            game.Km - km == quote.Km, "match one-time income, travel time and distance");
        start = game.Seconds;
        income = game.MoneyTicks;
        for (int leg = 0; leg < 2 * (game.Route.Length - 1); leg++) game.Advance(game.ToArrival);
        Check((game.MoneyTicks - income) * 3600m / (280 * (decimal)(game.Seconds - start)) == quote.Hourly,
            "hourly income uses only loops two and three");
    }

    private static TrainGame Restore(TrainGame game)
    {
        var copy = JsonSerializer.Deserialize<TrainGame>(JsonSerializer.Serialize(game))!;
        Check(copy.Valid(), "queued loop survives save and reload");
        return copy;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
