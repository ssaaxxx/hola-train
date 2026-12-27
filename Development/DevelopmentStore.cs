using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hola.Train;

// The process owns one development world. Neither the connection nor a command
// supplies a player ID, filesystem path, game state or authoritative clock.
internal sealed class DevelopmentStore : IDisposable
{
    private sealed record World : ITrainRecord
    {
        public int Format { get; set; } = 1;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public DevelopmentStation? Station { get; set; }
        [JsonRequired] public long Version { get; set; }
        [JsonRequired] public string State { get; set; } = "";
        [JsonRequired] public string Receipts { get; set; } = "[]";
    }

    private readonly string file;
    private readonly FileStream lease;
    private World current;
    private bool recovering;
    internal bool Restored { get; }

    internal DevelopmentStore(string directory)
    {
        Directory.CreateDirectory(directory);
        file = Path.Combine(directory, "train.json");
        lease = new FileStream(file + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        try
        {
            current = Read();
            Restored = recovering;
        }
        catch { lease.Dispose(); throw; }
    }

    private World Read()
    {
        bool found = false;
        foreach (var path in new[] { file, file + ".bak" })
        {
            try
            {
                using var stream = File.OpenRead(path);
                found = true;
                using var doc = JsonDocument.Parse(stream, new() { AllowDuplicateProperties = false });
                var root = doc.RootElement;
                if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(nameof(World.Format), out var v) ||
                    v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out int version)) continue;
                if (version > 2) throw new InvalidDataException("进度来自更新的开发服，请升级后再打开。");
                if (version < 1 || root.Deserialize<World>() is not { Version: > 0, State.Length: > 0, Receipts.Length: > 0 } world ||
                    (version == 1 ? world.Station != null : world.Station?.Valid() != true) ||
                    JsonSerializer.Deserialize<TrainState>(world.State) is not { } state || !state.Valid() ||
                    state.LastTrip?.Valid() == false || !TrainSettlement.ValidReceipts(world)) continue;
                recovering = path != file;
                return world;
            }
            catch (FileNotFoundException) { }
            catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException or
                NullReferenceException or IndexOutOfRangeException or OverflowException) { }
        }
        if (found || File.Exists(file + ".new"))
            throw new InvalidDataException("进度或回执无法读取，已保留 Saves 目录中的原文件。");
        return new();
    }

    internal TrainResult Send(TrainCommand command, DateTimeOffset now)
    {
        if (!Guid.TryParseExact(command.OperationId, "N", out var id) || id == Guid.Empty ||
            id.ToString("N") != command.OperationId || !TrainState.Accepts(command))
            throw new TrainConflict("请核对操作编号、进度版本和指令参数。");

        var next = current with { };
        var decision = TrainSettlement.Apply(next, command, TrainSettlement.RequestHash(command), now, supportsVisits: true);
        var result = decision.Result!;
        if (decision.Updated != null && (next.Station != null || command.Action is "station" or "visit" or "express" or "souvenir"))
        {
            var (station, office, error) = DevelopmentStation.Apply(next.Station, command, decision.Updated.Game, now);
            result = TrainSettlement.Finish(next, decision, office, error);
            // Keep the original format until the player opts in. Old builds must refuse a
            // world with unpaid trips rather than silently discarding the station on save.
            if (station != null)
            {
                next.Format = 2;
                next.Station = station;
            }
        }
        if (decision.Changed)
        {
            // Commit a single file. Preserve both generations until the replacement is durable.
            string pending = file + ".new";
            using (var stream = new FileStream(pending, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, next);
                stream.Flush(true);
            }
            if (File.Exists(file))
                File.Replace(pending, file, recovering ? file + ".damaged-" + Guid.NewGuid().ToString("N") : file + ".bak");
            else File.Move(pending, file);
            recovering = false;
            current = next;
        }
        return result;
    }

    public void Dispose() => lease.Dispose();
}
