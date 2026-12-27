using System.Text.Json.Serialization;

namespace Hola.Train;

internal sealed record Fellow(string Id, string Name, bool Playing, char Home, TrainGame Train);
internal sealed record FellowPage(Fellow[] Friends, string? Next = null);

// The development world has a single player and three fictional conductors.
// All choices and payments are settled here, never by a UI timer.
internal sealed record DevelopmentStation([property: JsonRequired] bool Open, DateTimeOffset Synced,
    TrainVisit[] Visits)
{
    private const int History = 12;
    internal static readonly Fellow[] Friends =
    [
        new("harbor", "小满", true, 'D', new() { Cars = [0, 1] }),
        new("spring", "松子", false, 'E', new() { Cars = [1, 0] }),
        new("ridge", "青禾", true, 'H', new() { Cars = [0, 0] })
    ];

    internal static Fellow? Find(string? id) => Array.Find(Friends, f => f.Id == id);

    internal bool Valid() => Synced != default && Visits is { Length: > 0 } && Visits.Length <= History + Friends.Length + 1 &&
        Visits.All(v => v != null && Guid.TryParseExact(v.TripId, "N", out var id) && id != Guid.Empty &&
            Find(v.Peer) is { } f && v.Name == f.Name && v.From is >= 'A' and <= 'L' && v.To is >= 'A' and <= 'L' &&
            v.Arrives - v.Departed == Express.Outward && v.Leaves - v.Arrives == Express.Layover &&
            v.Returns - v.Leaves == Express.Return && v.Partnership > 0 && v.Engine is >= 0 and <= 5 &&
            v.Passengers >= 0 && v.Tons >= 0 && v.Cars is { Length: <= TrainGame.MaxSlots } &&
            v.Cars.All(c => (uint)c < TrainGame.CarTypes.Length) && v.Fare is > 0 and <= 1_200_000 &&
            v.Hosting > 0 && v.Hosting <= v.Fare / 10 && (!v.Inbound || v.Paid)) &&
        Visits.Select(v => v.TripId).Distinct().Count() == Visits.Length &&
        Visits.Count(v => v.Inbound) == 1 && Visits.Count(v => !v.Paid) <= 1;

    private static TrainVisit Trip(Fellow peer, bool inbound, TrainGame train, TrainQuote quote,
        DateTimeOffset start, int partnership)
    {
        var arrival = start + Express.Outward;
        var leave = arrival + Express.Layover;
        return new(Guid.NewGuid().ToString("N"), inbound, peer.Id, peer.Name, quote.From, quote.To,
            start, arrival, leave, leave + Express.Return, train.Seats, (int)train.Capacity, train.EngineStage,
            train.Cars.ToArray(), quote.Fare, quote.Hosting, false, partnership, false);
    }

    private static TrainVisit Hide(TrainVisit visit) => visit.Inbound
        ? visit with { Name = null, Peer = null, From = 'C', Passengers = 0, Tons = 0, Engine = 0, Cars = [], Partnership = 0 }
        : visit with { Name = null, Peer = null, To = 'C', Partnership = 0 };

    internal static (DevelopmentStation? Station, TrainOffice Office, string? Error) Apply(
        DevelopmentStation? prior, TrainCommand command, TrainGame game, DateTimeOffset now)
    {
        bool open = command.Action == "station" ? command.Flag : prior?.Open == true;
        char home = Express.Home(game.Km);
        // Copy before mutation. A failed atomic save must leave the old world retryable.
        var trips = prior?.Visits.ToList() ?? [];
        if (open && prior == null)
        {
            var guest = Friends[0];
            int fare = Express.Fare(guest.Train);
            trips.Add(Trip(guest, true, guest.Train, new(guest.Home, home, fare, Express.Hosting(fare, game.Slots)),
                now - Express.Outward, 1));
        }

        long credited = 0;
        for (int i = 0; i < trips.Count; ++i)
        {
            var v = trips[i];
            if (v.Paid) continue;
            // Simulate an active host at arrival. Reopening later cannot add a missed gift.
            if (!v.Inbound && prior is { Open: true } && prior.Synced < v.Arrives && now >= v.Arrives && Find(v.Peer)!.Playing)
                v = v with { Special = true };
            if (now >= (v.Inbound ? v.Arrives : v.Returns))
            {
                credited += v.Inbound ? v.Hosting : v.Fare + (v.Special ? Express.ReturnBonus(v.Fare) : 0);
                v = v with { Paid = true };
            }
            trips[i] = v;
        }

        bool Today(TrainVisit t) => !t.Inbound && t.Departed.UtcDateTime.AddHours(8).Date == now.UtcDateTime.AddHours(8).Date;
        int departures = trips.Count(Today);
        TrainDestination? destination = null;
        string? error = null;
        if (command.Action == "souvenir")
        {
            int i = trips.FindIndex(t => t.Inbound && t.TripId == command.TripId &&
                !t.Special && t.Arrives <= now && now < t.Leaves);
            if (!open || i < 0) error = "专列未停靠、已装货或车站不可见。";
            else trips[i] = trips[i] with { Special = true };
        }
        if (command.Action is "visit" or "express")
        {
            if (!open || Find(command.Peer) is not { } host) error = "好友车站暂不可访问，请刷新后再试。";
            else
            {
                int fare = Express.Fare(game);
                var quote = new TrainQuote(home, host.Home, fare, Express.Hosting(fare, host.Train.Slots));
                // The welcome train and first departure can overlap. Count both on
                // return, then preserve the total via the last departure per friend.
                var returned = trips.Where(t => t.Peer == host.Id && t.Returns <= now).ToArray();
                int completed = Math.Max(returned.Length, returned.Select(t => t.Partnership).DefaultIfEmpty().Max());
                string? reason = fare <= 0 ? "请先挂载客车或货车。" :
                    departures >= Express.DailyDepartures ? "今天的专列已全部发出。" :
                    trips.Any(t => !t.Inbound && !t.Paid) ? "请等当前专列返程再发车。" :
                    trips.Any(t => Today(t) && t.Peer == host.Id) ? "今天已经去过这位好友的车站。" : null;
                if (command.Action == "visit")
                    destination = new(host.Id, quote, host.Train.CityLevel(host.Home), false,
                        host.Train.EngineStage, host.Train.Cars.ToArray(), completed, reason);
                else if (reason != null) error = reason;
                else if (command.Quote != quote) error = "车站或专列报价已变化，请重新查看好友车站。";
                else
                {
                    trips.Insert(0, Trip(host, false, game, quote, now, completed + 1));
                    departures++;
                }
            }
        }

        var outgoing = trips.Where(t => !t.Inbound).ToArray();
        var recent = outgoing.Take(History).Concat(trips.Where(t => t.Inbound)).ToArray();
        // Keep the last trip to each station even after it leaves the visible history.
        var retained = recent.UnionBy(outgoing.DistinctBy(t => t.Peer), t => t.TripId).ToArray();
        var station = prior == null && !open ? null : new DevelopmentStation(open, now, retained);
        if (station?.Valid() == false) throw new InvalidDataException("无法核对专列行程。");
        return (station, new(open, home, departures, credited, open ? recent : recent.Select(Hide).ToArray(), destination), error);
    }
}
