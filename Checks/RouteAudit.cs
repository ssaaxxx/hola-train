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
        var quote = game.Preview("AB", true, LoadMode.Split, 'C');
        Check(quote is { Path: "DCABC", JoinAt: 1, Fare: > 0, Hourly: > 0 }, "one approach plus original loop");
        Check(game.SetRoute("AB", start: 'E') != null && game.SetRoute("C", start: 'C') != null &&
            JsonSerializer.Serialize(game) == unchanged, "invalid or quoted routes have no side effects");
        string full = string.Concat(Enumerable.Repeat("AB", 32));
        Check(game.Preview(full, start: 'C').Path == "DC" + full + "C", "approach does not use a destination slot");
        Check(game.PreviewPath(full, true, LoadMode.Auto, 'C') == game.Preview(full, start: 'C').Path &&
            game.PreviewPath("C", false, LoadMode.Auto, 'C') == "" && JsonSerializer.Serialize(game) == unchanged,
            "map preview agrees with the full 64-stop quote and leaves the game untouched");
        var oneWay = Restore(game);
        var back = oneWay.Preview("D", false, start: 'C');
        Check(back.Path == "DCD" && oneWay.SetRoute("D", false, start: 'C') == null,
            "a remote one-way can end at the current station");
        oneWay.Advance(back.Seconds);
        Check(oneWay.Idle && oneWay.Valid() && oneWay.Station == 'D' && oneWay.Coins - game.Coins == back.Fare,
            "a one-way returns to a full stop");
        Check(game.SetRoute("AB", true, LoadMode.Split, 'C') == null && game.Route == "DC" &&
            !game.Repeat && game.PendingRoute == "CABC" && game.PendingRepeat, "one-time connector is not repeated");
        game = Restore(game);
        Replay(game, quote);
        Check(game.Route == "CABC" && game.PendingRoute == null && game.Repeat && game.Mode == LoadMode.Split,
            "after save and repeated loops, never return to the remote origin");

        var reroute = new TrainGame { Km = 280 };
        Check(reroute.SetRoute("AB", false, LoadMode.Split) == null, "initial split orders");
        reroute.Advance(40.25);
        quote = reroute.Preview("D", true, LoadMode.Long, 'C');
        Check(quote is { Path: "ABCDC", JoinAt: 2 }, "old deliveries precede the connector");
        Check(reroute.PreviewPath("D", true, LoadMode.Long, 'C') == quote.Path &&
            reroute.PreviewPath("C", false, LoadMode.Auto, null) == reroute.Preview("C", false).Path,
            "rerouting on the map preserves deliveries, connectors and the return leg");
        Check(reroute.SetRoute("D", true, LoadMode.Long, 'C') == null && reroute.Next == 'A', "current leg remains committed");
        reroute.Advance(reroute.ToArrival);
        reroute = Restore(reroute);
        Replay(reroute, quote);
        Check(reroute.Route == "CDC" && reroute.Repeat && reroute.Mode == LoadMode.Long, "adopt the saved loop and strategy");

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

    private static void Replay(TrainGame game, Quote quote)
    {
        double start = game.Seconds;
        long income = game.MoneyTicks;
        long km = game.Km;
        Check(game.Speed == quote.Speed, "match departure speed");
        foreach (var station in quote.Path.Skip(1))
        {
            game.Advance(game.ToArrival);
            Check(game.Station == station && game.Valid(), "arrive at every quoted station");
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
