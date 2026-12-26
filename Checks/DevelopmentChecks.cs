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
        try { CheckStore(directory.FullName); }
        finally { directory.Delete(true); }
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

        File.WriteAllText(file, "{\"Format\":2}");
        Reject<InvalidDataException>(() => new DevelopmentStore(dir).Dispose());
        Require(File.ReadAllText(file) == "{\"Format\":2}", "do not overwrite newer format");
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
