using System.Security.Cryptography;
using System.Text.Json;

namespace Hola.Train;

internal sealed class TrainConflict(string message) : Exception(message);

// Store the state, counters and receipts together under the same writer lock.
// A caller discards the working row on failure and replies only after durable commit.
internal interface ITrainRecord
{
    long Version { get; set; }
    string State { get; set; }
    string Receipts { get; set; }
    void UpdateStatistics(TrainState state, DateTime? playedUtc) { }
}

internal static class TrainSettlement
{
    private const int ReceiptLimit = 16;
    private static readonly TimeSpan BackgroundGap = TimeSpan.FromMinutes(5);
    private sealed record Receipt(string OperationId, string Hash, long Version, DateTimeOffset Time, string? Error);
    internal sealed record Work(long Version, TrainState State);
    internal sealed record Settlement(Work Work, DateTimeOffset At, string? Error);
    internal sealed record Decision(TrainResult? Result, Work? Deferred, bool Changed, TrainState? Updated = null);

    // The host owns cross-player transactions. Only finish a newly advanced version,
    // never a replay or a stale command. The receipt and both credits commit with the save.
    internal static TrainResult Finish(ITrainRecord row, Decision change, TrainOffice office, string? error)
    {
        var result = change.Result!;
        if (change.Updated is not { } state || result.Version != row.Version) throw new InvalidOperationException();
        if (office.Credited > 0)
        {
            state.Game.MoneyTicks = checked(state.Game.MoneyTicks + 280L * office.Credited);
            if (!state.Valid()) throw new InvalidDataException("专列结算结果校验失败。");
            row.State = JsonSerializer.Serialize(state);
        }
        if (error != null)
        {
            var receipts = JsonSerializer.Deserialize<List<Receipt>>(row.Receipts)!;
            receipts[^1] = receipts[^1] with { Error = error };
            row.Receipts = JsonSerializer.Serialize(receipts);
        }
        return result with { State = row.State, Office = office, Error = error ?? result.Error };
    }

    // A file-backed host can check both the snapshot and the receipt log before recovery.
    internal static bool ValidReceipts(ITrainRecord row)
    {
        var receipts = JsonSerializer.Deserialize<List<Receipt>>(row.Receipts);
        return receipts is { Count: > 0 and <= ReceiptLimit } && receipts.All(r =>
            r is { OperationId.Length: 32, Hash.Length: > 0, Version: > 0 } && r.Time != default && r.Version <= row.Version) &&
            receipts[^1].Version == row.Version &&
            receipts.Select(r => r.OperationId).Distinct().Count() == receipts.Count;
    }

    internal static string RequestHash(TrainCommand input) =>
        Convert.ToBase64String(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(input)));

    internal static Decision Apply(ITrainRecord row, TrainCommand input, string hash, DateTimeOffset now,
        bool deferLongTrips = false, Settlement? prepared = null, bool supportsVisits = false)
    {
        if (row.Version == 0 && input.Action != "open")
            throw new TrainConflict("请先打开果果号，读取本人的云存档。");
        // A rejected stale command may append a receipt without changing Version.
        // Always use the freshly locked receipt list, even when the state matches.
        if (prepared?.Work.Version != row.Version) prepared = null;
        var state = prepared?.Work.State ?? (row.Version == 0
            ? new TrainState { Saved = now } : JsonSerializer.Deserialize<TrainState>(row.State));
        if (state == null || !state.Valid()) throw new InvalidDataException("果果号存档校验失败。");

        // Acknowledgements retain the original outcome, never a second copy of the entire simulation.
        TrainResult Snapshot(Receipt receipt) =>
            new(row.Version, state.Saved, row.State, receipt.Error, receipt.Version, receipt.Time);
        var receipts = JsonSerializer.Deserialize<List<Receipt>>(row.Receipts)
            ?? throw new InvalidDataException("果果号操作记录缺失。");
        if (receipts.Find(x => x.OperationId == input.OperationId) is { } prior)
        {
            if (prior.Hash != hash) throw new TrainConflict("同一操作编号不能用于不同的果果号指令。");
            return new(Snapshot(prior), null, false);
        }

        bool updated = false;
        string? error;
        if (input.ExpectedVersion is { } expected && row.Version != expected)
            error = "云存档已更新，请核对当前进度后重新操作。";
        else
        {
            if (prepared != null)
            {
                now = prepared.At;
                error = prepared.Error;
            }
            // Opening a manual stop resumes automatic running before settling the offline gap.
            else if (deferLongTrips && !state.Paused && now - state.Saved >= BackgroundGap &&
                (!state.Game.Idle || input.Action == "open" && state.Game.AwaitingDispatch))
            {
                return new(null, new Work(row.Version, state), false);
            }
            else error = state.Execute(input, now);
            if (!state.Valid()) throw new InvalidDataException("果果号结算结果校验失败。");
            updated = true;
            if (!supportsVisits && input.Action is "visit" or "express" or "station" or "souvenir") error = "当前服务未开放好友专列。";
            bool played = error == null && input.Action is not ("open" or "checkpoint" or "visit");
            row.Version++;
            row.State = JsonSerializer.Serialize(state);
            row.UpdateStatistics(state, played ? now.UtcDateTime : null);
        }
        var receipt = new Receipt(input.OperationId, hash, row.Version, now, error);
        receipts.Add(receipt);
        if (receipts.Count > ReceiptLimit) receipts.RemoveAt(0);
        row.Receipts = JsonSerializer.Serialize(receipts);
        return new(Snapshot(receipt), null, true, updated ? state : null);
    }
}
