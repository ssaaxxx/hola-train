using System.Text.Json;
using Hola.Train;

internal static class DevelopmentChecks
{
    private static void Require(bool valid, string label)
    {
        if (!valid) throw new InvalidOperationException(label);
    }

    private static void Reject<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}");
    }

    private static TrainCommand Order(string action, long? version = null) =>
        new(Guid.NewGuid().ToString("N"), version, action);

    internal static void Run()
    {
        var directory = Directory.CreateTempSubdirectory("TrainChecks-");
        try
        {
            CheckStore(directory.FullName);
            CheckStation(Path.Combine(directory.FullName, "charters"));
        }
        finally { directory.Delete(true); }
    }

    private static void CheckStation(string dir)
    {
        var now = new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero);
        string file = Path.Combine(dir, "train.json");
        var friend = DevelopmentStation.Friends[0];
        long Money(TrainResult result) => JsonSerializer.Deserialize<TrainState>(result.State)!.Game.MoneyTicks;
        var open = Order("station", 2) with { Flag = true };
        var visit = Order("visit", 3) with { Peer = friend.Id };
        TrainCommand launch;
        TrainVisit guest;
        int fare;
        long balance;
        using (var store = new DevelopmentStore(dir))
        {
            var initial = store.Send(Order("open"), now);
            Require(initial.Office == null && File.ReadAllText(file).Contains("\"Format\":1"), "legacy save before opt-in");
            Require(store.Send(visit with { OperationId = Guid.NewGuid().ToString("N"), ExpectedVersion = 1 }, now)
                is { Error: not null, Office.Open: false }, "closed by default");
        }
        using (var store = new DevelopmentStore(dir))
        {
            var welcome = store.Send(open, now);
            guest = welcome.Office!.Visits.Single();
            balance = Money(welcome);
            Require(guest.Inbound && guest.Paid && balance == 280L * guest.Hosting && welcome.Office.Credited == guest.Hosting,
                "first arrival credits the host once");
            Require(store.Send(open, now) is { Version: 3, Office: null }, "open replay is a receipt only");
            var quote = store.Send(visit, now).Office!.Destination!.Quote;
            fare = quote.Fare;
            var wrong = Order("express", 4) with { Peer = friend.Id, Quote = quote with { Fare = fare + 1 } };
            Require(store.Send(wrong, now) is { Error: not null, Office.Departures: 0 }, "changed quote rejected");
            launch = Order("express", 5) with { Peer = friend.Id, Quote = quote };
            var trip = store.Send(launch, now);
            Require(trip is { Error: null, Office.Departures: 1 } && Money(trip) == balance, "one trip, no advance fare");
            Require(store.Send(launch, now).ReceiptVersion == trip.Version, "dispatch retry");
            Reject<TrainConflict>(() => store.Send(launch with { Peer = "other" }, now));
            var souvenir = Order("souvenir", 6) with { TripId = guest.TripId };
            Require(store.Send(souvenir, now).Office!.Visits.Single(t => t.Inbound).Special, "return gift");
            Require(store.Send(Order("souvenir", 7) with { TripId = guest.TripId }, now).Error != null, "no second gift");
            var busy = store.Send(Order("visit", 8) with { Peer = DevelopmentStation.Friends[1].Id }, now);
            Require(busy.Office!.Destination!.Unavailable != null, "only one active charter");
        }

        var end = now + Express.Outward + Express.Layover + Express.Return;
        using (var store = new DevelopmentStore(dir))
        {
            var closed = store.Send(Order("station", 9), end.AddTicks(-1));
            Require(closed.Office is { Open: false, Credited: 0 } && closed.Office.Visits.All(t => t.Peer == null &&
                t.Name == null && t.Partnership == 0 && (!t.Inbound || t.Cars.Length == 0)), "closed hides details");
            Require(store.Send(Order("station", 9) with { Flag = true }, end).Error != null, "stale open rejected");
            var checkpoint = Order("checkpoint", 10);
            Directory.CreateDirectory(file + ".new");
            try { store.Send(checkpoint, end); throw new Exception("write should fail"); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            Directory.Delete(file + ".new");
            var returned = store.Send(checkpoint, end);
            int income = fare + Express.ReturnBonus(fare);
            balance += income * 280L;
            Require(returned.Office!.Credited == income && Money(returned) == balance, "locked fare and local host bonus after retry");
        }
        using (var store = new DevelopmentStore(dir))
        {
            Require(Money(store.Send(launch, end)) == balance, "dispatch replay after restart");
            var reopened = store.Send(Order("station", 11) with { Flag = true }, end);
            Require(reopened.Office is { Credited: 0, Visits.Length: 2 } && Money(reopened) == balance,
                "no new arrival or second payment after reopening");
            var repeat = store.Send(Order("visit", 12) with { Peer = friend.Id }, end);
            Require(repeat.Office!.Destination!.Unavailable != null, "one visit per friend and day");
            var tomorrow = store.Send(Order("visit", 13) with { Peer = friend.Id }, now.AddHours(16));
            Require(tomorrow.Office is { Departures: 0, Destination: { Unavailable: null, Completed: 2 } },
                "new day at UTC+8 and both directions counted");
            var start = now.AddHours(16);
            var next = store.Send(Order("express", 14) with { Peer = friend.Id, Quote = tomorrow.Office!.Destination!.Quote }, start);
            Require(next.Office!.Visits[0].Partnership == 3, "third partnership");
            store.Send(Order("station", 15), start.AddMinutes(1));
            var after = store.Send(Order("station", 16) with { Flag = true }, start.AddHours(2));
            Require(!after.Office!.Visits[0].Special, "hidden station receives no new gifts");
            var paid = store.Send(Order("checkpoint", 17), start.AddHours(3));
            Require(paid.Office!.Credited == fare && Money(paid) == balance + fare * 280L, "original fare retained");
        }
    }

    private static void CheckStore(string dir)
    {
        var now = DateTimeOffset.UnixEpoch;
        string file = Path.Combine(dir, "train.json");
        TrainState Read(TrainResult r) => JsonSerializer.Deserialize<TrainState>(r.State)!;
        var dispatch = Order("dispatch", 1) with { Station = 'C', Stops = "A", Load = [new('A', "passenger", 10)] };
        using (var store = new DevelopmentStore(dir))
        {
            Reject<IOException>(() => new DevelopmentStore(dir).Dispose());
            Reject<TrainConflict>(() => store.Send(dispatch, now));
            var initial = store.Send(Order("open"), now);
            Require(initial.Version == 1 && !File.Exists(file + ".new"), "first save");
            var trip = store.Send(dispatch, now);
            Require(trip.Version == 2 && Read(trip).Game.Manifest.Count == 1, "first departure");
            var repeated = store.Send(dispatch, now.AddMinutes(10));
            Require(repeated == trip, "duplicate does not advance time or consume another order");
            Reject<TrainConflict>(() => store.Send(dispatch with { Stops = "B" }, now));
            Reject<TrainConflict>(() => store.Send(dispatch with { OperationId = "bad" }, now));
            var stale = store.Send(Order("pause", 1) with { Flag = true }, now);
            Require(stale.Error != null && stale.Version == 2 && !Read(stale).Paused, "stale version");
        }
        using (var store = new DevelopmentStore(dir))
        {
            var arrival = store.Send(Order("checkpoint", 2), now.AddMinutes(10));
            Require(arrival.Version == 3 && Read(arrival).Game.Coins == 38m, "delivery credited once");
            var replay = store.Send(dispatch, now.AddMinutes(11));
            Require(replay.ReceiptVersion == 2 && replay.Version == 3 && replay.State == arrival.State, "receipt after restart");
            var before = File.ReadAllBytes(file);
            Directory.CreateDirectory(file + ".new");
            var pause = Order("pause", 3) with { Flag = true };
            try { store.Send(pause, now.AddMinutes(12)); throw new Exception("write should fail"); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            Require(before.SequenceEqual(File.ReadAllBytes(file)), "write failure preserves progress");
            Directory.Delete(file + ".new");
            Require(store.Send(pause, now.AddMinutes(12)).Version == 4, "retry failed write");
        }

        File.WriteAllText(file, "{\"Format\":3}");
        Reject<InvalidDataException>(() => new DevelopmentStore(dir).Dispose());
        Require(File.ReadAllText(file) == "{\"Format\":3}", "do not overwrite newer format");
        File.WriteAllText(file, "{");
        using (var recovered = new DevelopmentStore(dir))
        {
            Require(recovered.Restored, "recover incomplete save");
            Require(Read(recovered.Send(Order("open"), now.AddMinutes(13))).Game.Coins == 38m, "backup after delivery");
        }
        File.WriteAllText(file, "{");
        File.WriteAllText(file + ".bak", "{");
        Reject<InvalidDataException>(() => new DevelopmentStore(dir).Dispose());
        Require(File.ReadAllText(file) == "{", "no reset after corrupt files");
    }
}
