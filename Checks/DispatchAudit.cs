using System.Text.Json;
using Hola.Train;

internal static class DispatchAudit
{
    public static void Run()
    {
        TourRewards();
        Commands();
        ThroughOrders();
        Specialists();
        Takeover();
        SmallBatches();
    }

    private static TrainCommand Command(string action) =>
        new(Guid.NewGuid().ToString("N"), action == "open" ? null : 1, action);

    private static void Commands()
    {
        var pick = new TrainLoad('A', "passenger", 2);
        var valid = Command("dispatch") with { Station = 'C', Stops = "B", Load = [pick] };
        Check(TrainState.Accepts(valid) && TrainState.Accepts(valid with { Load = [] }), "empty departure is explicit");
        foreach (var bad in new[]
        {
            valid with { Station = null }, valid with { Station = '?' }, valid with { Stops = "BA" },
            valid with { Stops = "Z" }, valid with { Flag = true }, valid with { Origin = 'B' },
            valid with { Mode = 1 }, valid with { Cars = [0] }, valid with { Action = "route" },
            valid with { Load = null }, valid with { Load = [null!] }, valid with { Load = [pick, pick] },
            valid with { Load = [pick with { Kind = null! }] }, valid with { Load = [pick with { Kind = "Vip" }] },
            valid with { Load = [pick with { To = '?' }] }, valid with { Load = [pick with { Quantity = 0 }] },
            valid with { Load = [pick with { Quantity = -1 }] }, valid with { Load = [pick with { Quantity = 2401 }] },
            valid with { Load = [pick with { Quantity = int.MaxValue }] }, valid with { Load = new TrainLoad[67] },
            Command("manual"), Command("manual") with { Station = '?' },
            Command("manual") with { Station = 'A', Stops = "A" }, Command("automatic") with { Load = [] }
        }) Check(!TrainState.Accepts(bad), "malformed manual command accepted");

        var state = new TrainState { Saved = DateTimeOffset.UnixEpoch, Paused = true };
        string saved = JsonSerializer.Serialize(state);
        foreach (var bad in new[]
        {
            valid with { Station = 'A' }, valid with { Stops = "C" }, valid with { Stops = "D" },
            valid with { Load = [pick, new('D', "freight", 2)] }, valid with { Load = [new('C', "freight", 2)] },
            valid with { Load = [pick, new('B', "passenger", 39)] }, valid with { Load = [new('A', "vip", 1)] },
            Command("manual") with { Station = 'C' }, Command("automatic")
        }) Check(state.Execute(bad, state.Saved) != null && JsonSerializer.Serialize(state) == saved,
            "business rejection changed stock, route or pause");
        Check(!saved.Contains("\"Manual\"") && !JsonSerializer.Serialize(Command("route")).Contains("\"Load\""),
            "legacy automatic saves and commands omit new fields");
        Ok(state.Execute(valid with { Load = [] }, state.Saved));
        var game = state.Game;
        Check(!state.Paused && game.Manual && !game.Idle && game.Manifest.Count == 0 && game.Supplies.Count == 0,
            "empty train consumes no stock");
        Check(state.Execute(valid, state.Saved) != null && game.Manifest.Count == 0, "cannot replace a committed leg");
        game.Advance(game.ToArrival);
        Ok(game.SetCars([0]));
        Check(game.AwaitingDispatch && game.Valid(), "can reconfigure an empty waiting train");
        Ok(state.Execute(Command("automatic"), state.Saved));
        Check(!game.Manual && !game.Idle && game.Repeat && game.Route == "CBC" && game.Valid(),
            "empty manual leg becomes an automatic shuttle");
    }

    private static void ThroughOrders()
    {
        var state = new TrainState { Saved = DateTimeOffset.UnixEpoch };
        var g = state.Game;
        TrainLoad[] orders = [new('A', "passenger", 10), new('B', "passenger", 5), new('B', "freight", 11)];
        string before = JsonSerializer.Serialize(g);
        var options = g.LoadOptions(orders).ToArray();
        var quote = g.PreviewDispatch('B', orders);
        Check(options.Length == 4 && options.Contains(('A', "passenger", 378, 35)) &&
              options.Contains(('B', "passenger", 432, 30)) && options.Contains(('A', "freight", 187, 19)) &&
              quote is { Path: "CB", People: 15, Tons: 11, Km: 30, Error: null, LoadedCarMask: 3 } &&
              quote.Fare == quote.FirstFare && JsonSerializer.Serialize(g) == before, "options and first-leg preview are read-only");
        Ok(g.Dispatch('B', orders));
        var onward = g.Manifest.Single(b => b.To == 'A');
        Check(g.Valid() && g.ToArrival == quote.Seconds && g.Speed == quote.Speed && g.NextFare == quote.Fare &&
              g.People == quote.People && g.Tons == quote.Tons && g.Manifest.Count == 3,
            "dispatch matches preview without automatically topping up");
        Ok(state.Execute(Command("checkpoint"), state.Saved.AddHours(1)));
        Check(g.AwaitingDispatch && g.Seconds == quote.Seconds && g.Coins == quote.Fare &&
              g.Manifest.SequenceEqual([onward]) && g.DeliveredPeople == 5 && g.DeliveredDecitons == 110 &&
              g.Supplies.Count == 2 && g.Valid(), "only current deliveries settle, no automatic orders while waiting");
        state = Restore(state);
        g = state.Game;
        before = JsonSerializer.Serialize(g);
        Ok(state.Execute(Command("checkpoint"), state.Saved.AddHours(2)));
        Check(g.LoadOptions([]).Single(o => o.To == 'A' && o.Kind == "passenger").Max == 30 &&
              g.PreviewDispatch('A', [new('A', "passenger", 31)]).Error != null &&
              g.SetCars([1]) != null && g.MountCars(0, 1, true) != null && g.SetRoute("A") != null &&
              g.StopAfterDelivery() != null && JsonSerializer.Serialize(g) == before, "held orders keep their car and capacity");

        // A fresh session restores the delivery loop before settling elapsed
        // time. A normal checkpoint with the same gap never restarts the train.
        var reconnect = Restore(state);
        var automatic = Restore(state);
        var now = state.Saved.AddHours(24);
        Ok(automatic.Execute(Command("automatic"), automatic.Saved));
        Ok(automatic.Execute(Command("checkpoint"), now));
        Ok(reconnect.Execute(Command("open"), now));
        Check(reconnect.LastTrip is { Active: 43200, Capped: true } && !reconnect.Game.Manual && reconnect.Valid() &&
              JsonSerializer.Serialize(automatic.Game) == JsonSerializer.Serialize(reconnect.Game),
            "reconnect with through orders matches an automatic capped run");

        var handoff = g.PreviewDispatch('A', []);
        Check(handoff.People == 10 && handoff.Fare == onward.Fare, "next quote includes held passengers");
        Ok(g.Dispatch('A', []));
        Check(g.UnloadedPeople == 0 && g.UnloadedTons == 0 && g.Manifest.Single() == onward &&
              g.ToArrival == handoff.Seconds, "original ticket and price survive the second departure");
        g.Advance(86400);
        Check(g.Valid() && g.AwaitingDispatch && g.Manifest.Count == 0 && g.DeliveredPeople == 15 &&
              g.Coins == quote.Fare + onward.Fare && g.DeliveredDecitons == 110, "one settlement per destination");
        var invalid = Restore(state).Game;
        invalid.Manual = false;
        Check(!invalid.Valid(), "waiting loop cannot masquerade as a parked automatic save");
    }

    private static void Specialists()
    {
        foreach (char from in "AB")
        {
            bool bulk = from == 'A';
            int model = bulk ? 5 : 6;
            string kind = bulk ? "bulk" : "fresh";
            var g = new TrainGame { Station = from, Next = from, Route = from.ToString(), Visited = [from],
                Research = [9, 10, 14, 26], MoneyTicks = 100_000_000 };
            g.Levels[1] = 3;
            foreach (int car in new[] { 3, model, 7 }) Ok(g.BuyCar(car));
            Ok(g.SetCars([0, 1, 3, model, 7]));
            g.Supplies[from + "C"] = new Supply { People = 10, Vip = 6, Tons = 8.79, Mail = .79,
                Bulk = bulk ? 4 : 0, Fresh = bulk ? 0 : 4 };
            TrainLoad[] picks = [new('C', "passenger", 5), new('C', "freight", 4), new('C', "vip", 5),
                new('C', kind, 4), new('C', "mail", 7)];
            var choices = g.LoadOptions(picks).Where(o => o.To == 'C').ToArray();
            Check(choices.Contains(('C', "vip", 6, 5)) && choices.Contains(('C', "freight", 8, 4)) &&
                  choices.Contains(('C', kind, 4, 4)) && choices.Contains(('C', "mail", 7, 7)),
                "shared pools constrain both generic and specialist choices");
            string saved = JsonSerializer.Serialize(g);
            foreach (var row in picks)
            {
                var over = picks.Select(p => p == row ? p with { Quantity = p.Quantity + 1 } : p).ToArray();
                Check(g.Dispatch('C', over) != null && JsonSerializer.Serialize(g) == saved, "no partial specialty load");
            }
            var quote = g.PreviewDispatch('C', picks);
            Ok(g.Dispatch('C', picks.Reverse().ToArray()));
            Check(g.Valid() && g.NextFare == quote.Fare && g.Manifest.Count == 5 && g.People == 10 &&
                  g.Manifest.Single(b => b.CarIndex == 2).People == 5 && g.Manifest.Single(b => b.CarIndex == 3).Tons == 4 &&
                  g.Manifest.Single(b => b.CarIndex == 4).Tons == .7 && g.Supplies[from + "C"].Tons < .1,
                "specialists draw first regardless of command order");
            g.Advance(g.ToArrival);
            Check(g.Valid() && g.DeliveredDecitons == 87 && g.DeliveredBulk == (bulk ? 4 : 0), "mail and bulk settle once");
        }
    }

    private static void Takeover()
    {
        var state = new TrainState { Saved = DateTimeOffset.UnixEpoch };
        Ok(state.Game.SetRoute("BA"));
        var takeover = Command("manual") with { Station = 'B' };
        var arrivalTime = state.Saved.AddSeconds(state.Game.ToArrival);
        Check(TrainState.Accepts(takeover) && state.Execute(takeover, arrivalTime) != null &&
              state.Game is { Station: 'B', Next: 'A', Manual: false } && state.Valid(),
            "a confirmation for B must not take over at A after an intervening arrival");
        Ok(state.Execute(takeover with { OperationId = Guid.NewGuid().ToString("N"), Station = 'A' }, arrivalTime));
        Check(state.Game.Manual && state.Game.Next == 'A', "fresh confirmation takes over the requested leg");

        var g = new TrainGame { Km = 2_500_000 };
        Check(g.PreviewDispatch('L', []).Error != null, "cannot jump to a nonadjacent open station");
        Ok(g.SetRoute("BA", false, LoadMode.Split));
        g.Advance(50);
        Ok(g.SetRoute("D", true, LoadMode.Long));
        Check(g.PendingRoute != null && g.PendingRepeat, "queued replacement before manual takeover");
        var orders = g.Manifest.ToArray();
        double arrival = g.ToArrival;
        Ok(g.StartManual());
        Check(g.Valid() && g.Manual && !g.Stopping && g.PendingRoute == null && !g.PendingRepeat &&
              g.PendingMode == LoadMode.Auto && g.ToArrival == arrival && g.Manifest.SequenceEqual(orders) &&
              g.BoardingSecondsSaved() == null && g.CompareConsists([0], "B", true, LoadMode.Auto, null) == null,
            "taking over a moving train preserves every contract and the current leg");
        var paused = Restore(new TrainState { Game = g, Saved = DateTimeOffset.UnixEpoch, Paused = true });
        Ok(paused.Execute(Command("open"), paused.Saved.AddHours(8)));
        Check(paused.Paused && !paused.Game.Manual && paused.Game.ToArrival == arrival &&
              paused.Game.Manifest.SequenceEqual(orders) && paused.LastTrip == null,
            "reopening in transit respects an explicit pause without losing through orders");
        Ok(g.Automatic());
        Check(g.Manifest.SequenceEqual(orders) && g.ToArrival == arrival, "automatic handoff never loads in transit");
        Ok(g.StartManual());
        g.Advance(3600);
        Check(g.AwaitingDispatch && g.Station == 'B' && g.People == 20 && g.Tons == 15 && g.Valid(),
            "manual takeover parks at the next arrival");
        Ok(g.Automatic());
        Check(!g.Stopping && g.PendingRoute == null && g.Next == 'A' && g.Valid(),
            "restoring from a waiting station follows outstanding deliveries without the cancelled reroute");
        Ok(g.SetCars([1]));
        Check(g.StartManual() != null && !g.Manual, "respect the pending consist");
        var stopping = new TrainGame();
        Ok(stopping.SetRoute("A"));
        Ok(stopping.StopAfterDelivery());
        Check(stopping.StartManual() != null && !stopping.Manual, "respect stop after delivery");
    }

    private static void TourRewards()
    {
        var g = new TrainGame { Km = 65_000, Research = [TrainGame.Tour], Flagship = TrainGame.Tour };
        var selection = "ABDEFGH".Select(to => new TrainLoad(to, "passenger", 1)).ToArray();
        Ok(g.Dispatch('B', selection));
        Check(g.Route.Distinct().Count() == 8, "manual fallback visits eight cities");
        g.Advance(g.ToArrival);
        Check(g.Prosperity['B' - 'A'] == 1, $"unconfirmed recovery loop earned {g.Prosperity['B' - 'A']} prosperity");
        Check(g.AwaitingDispatch && g.FlagshipCondition(TrainGame.Tour) != null &&
              g.Manifest.All(b => !b.Tour) && !g.Stamped(7), "manual reservations are not an active eight-city loop");
        var held = g.Manifest.ToArray();
        Ok(g.Automatic());
        Check(g.FlagshipCondition(TrainGame.Tour) == null && g.Manifest.Take(held.Length).SequenceEqual(held) &&
              g.Manifest.Skip(held.Length).Any(b => b.Tour), "only new orders on the confirmed loop earn the tour bonus");
        for (int i = g.RouteIndex; i < g.Route.Length - 1; i++) g.Advance(g.ToArrival);
        Check(g.Stamped(7), "a completed automatic eight-city loop still awards its stamp");
        var booked = g.Manifest.ToArray();
        Ok(g.StartManual());
        Check(booked.Any(b => b.Tour) && g.Manifest.SequenceEqual(booked),
            "taking over a confirmed tour preserves bonuses already booked");
    }

    private static void SmallBatches()
    {
        var state = new TrainState { Saved = DateTimeOffset.UnixEpoch };
        var g = state.Game;
        g.Levels[1] = 14;
        g.Research.Add(14);
        g.Refits[7] = 5;
        g.Owned[7] = 16;
        Ok(g.SetCars(Enumerable.Repeat(7, 16)));
        // Avoid the delivery station and take exactly one letter at every
        // stop until all sixteen cars are full. This maximizes manifest rows.
        TrainLoad[] letter = [new('A', "mail", 1)];
        for (int i = 0; i < 2400; i++)
        {
            Ok(g.Dispatch(g.Station == 'C' ? 'B' : 'C', letter));
            g.Advance(g.ToArrival);
        }
        Check(g.Valid() && g.Manifest.Count == 2400 && g.Coins == 0 && g.Dispatch('B', letter) != null,
            "one-letter orders cannot overfill the train or earn before delivery");
        var result = new TrainResult(1, state.Saved, JsonSerializer.Serialize(state), null, 1, state.Saved);
        int bytes = JsonSerializer.SerializeToUtf8Bytes(result).Length;
        Check(bytes < 4 * 1024 * 1024, "largest valid manual manifest fits the desktop response buffer");
        Console.WriteLine($"2400 individual letters, serialized train result {bytes} bytes");
        g = Restore(state).Game;
        long fare = g.Manifest.Sum(b => b.FareTicks);
        Check(g.PreviewDispatch('A', []).Fare == fare / 280m, "quote rounds only after summing all letter fares");
        Ok(g.Dispatch('A', []));
        g.Advance(3600);
        Check(g.AwaitingDispatch && g.Valid() && g.MoneyTicks == fare && g.DeliveredDecitons == 2400 && g.Manifest.Count == 0,
            "every outstanding letter delivered and paid exactly once");
    }

    private static TrainState Restore(TrainState state)
    {
        var restored = JsonSerializer.Deserialize<TrainState>(JsonSerializer.Serialize(state))!;
        Check(restored.Valid(), "manual save must round trip");
        return restored;
    }

    private static void Ok(string? error)
    {
        if (error != null) throw new InvalidOperationException(error);
    }

    private static void Check(bool value, string label)
    {
        if (!value) throw new InvalidOperationException(label);
    }
}
