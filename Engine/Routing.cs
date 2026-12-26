using System.Text;

namespace Hola.Train;

public sealed partial class TrainGame
{
    // Connectivity varies only by the last opened station and the mountain shortcut.
    // Fares always use the shortest distances on the complete original network.
    private sealed class Network
    {
        public readonly int[,] Track = new int[12,12];
        public readonly int[,] Distance = new int[12,12];
        public readonly int[,] NextHop = new int[12,12];
        public readonly int LongestTrack;

        public Network(int count, bool shortcut)
        {
            foreach (var edge in shortcut ? Edges.Append(Shortcut) : Edges)
            {
                int a = edge.A - 'A', b = edge.B - 'A';
                if (a >= count || b >= count) continue;
                Track[a,b] = Track[b,a] = edge.Km;
                LongestTrack = Math.Max(LongestTrack, edge.Km);
            }
            for (int i = 0; i < count; i++)
            for (int j = 0; j < count; j++)
            {
                Distance[i,j] = Track[i,j] > 0 || i == j ? Track[i,j] : 99999;
                NextHop[i,j] = j;
            }
            for (int k = 0; k < count; k++)
            for (int i = 0; i < count; i++)
            for (int j = 0; j < count; j++)
            {
                int km = Distance[i,k] + Distance[k,j];
                if (km < Distance[i,j])
                {
                    Distance[i,j] = km;
                    NextHop[i,j] = NextHop[i,k];
                }
            }
        }
    }

    private static class Routes
    {
        public static readonly Network[] Networks =
            Enumerable.Range(0, 20).Select(n => new Network(3 + n % 10, n >= 10)).ToArray();
    }

    private Network OpenNetwork
    {
        get
        {
            // Also called from the visible countdown. Do not allocate a
            // predicate or rebuild the graph for each frame.
            int count = 3;
            while (count < Cities.Length && Km >= Cities[count].UnlockKm) count++;
            return Routes.Networks[count - 3 + (Research.Contains(24) ? 10 : 0)];
        }
    }
    private static int FareDistance(char from, char to) => Routes.Networks[9].Distance[from - 'A', to - 'A'];
    internal int TrackDistance(char from, char to) => OpenNetwork.Track[from - 'A', to - 'A'];
    internal IEnumerable<char> DirectStops() =>
        Cities.Select(c => c.Id).Where(id => TrackDistance(PlanStart, id) > 0);

    private string Expand(char from, string stops, bool repeat)
    {
        var map = OpenNetwork;
        var path = new StringBuilder().Append(from);
        if (repeat && stops[^1] != from) stops += from;
        foreach (char stop in stops)
        {
            while (path[^1] != stop)
                path.Append((char)('A' + map.NextHop[path[^1] - 'A', stop - 'A']));
        }
        return path.ToString();
    }

    // During manual dispatch only the next leg is confirmed. The saved
    // handoff route becomes an active loop when automatic service resumes.
    private bool AutomaticLoop => Repeat && !Manual;

    internal string RouteTail()
    {
        var tail = Route[(RouteIndex + 1)..];
        return Repeat ? tail + Route[1..(RouteIndex + 1)] : tail + PendingRoute?[1..];
    }

    internal string FinishPath()
    {
        string tail = RouteTail();
        int last = 0;
        foreach (var batch in Manifest)
            last = Math.Max(last, tail.IndexOf(batch.To));
        return tail[..(last + 1)];
    }

    internal string? RouteError(string destinations, LoadMode mode, char entry)
    {
        if (string.IsNullOrEmpty(destinations)) return "请选择下一站";
        if (destinations.Length > 64) return "最多安排 64 个目的地";
        if (destinations.All(c => c == entry)) return "请选择下一站";
        if (!Unlocked(entry) || !destinations.All(Unlocked)) return "路线包含尚未开放的站点";
        if (!Enum.IsDefined(mode)) return "请选择装载策略";
        return null;
    }

    public string? SetRoute(string destinations, bool repeat = true, LoadMode mode = LoadMode.Auto, char? start = null)
    {
        if (Manual) return "请先切回自动调度再更改路线";
        char entry = start ?? Next;
        if (RouteError(destinations, mode, entry) is { } error) return error;
        // A saved loop always closes at its own origin. Keep the one-time approach
        // outside it, using the same persisted handoff as an in-flight reroute.
        string plan = Expand(entry, destinations, repeat);
        string approach = Next == entry ? entry.ToString() : Expand(Next, entry.ToString(), false);
        Stopping = false;
        if (Idle)
        {
            Begin(approach.Length > 1 ? approach : plan, approach.Length == 1 && repeat, mode);
            if (approach.Length > 1) QueuePlan(plan, repeat, mode);
            Depart(UnloadedPeople, UnloadedTons);
            UnloadedPeople = UnloadedTons = 0;
        }
        else
        {
            // Commit to the current leg until it arrives. The original route stays
            // responsible for any deliveries the new one would otherwise strand.
            if (!Manifest.All(b => plan.Contains(b.To) || approach.Contains(b.To)))
            {
                approach = FinishPath();
                if (repeat || start != null)
                    approach += Expand(approach[^1], entry.ToString(), false)[1..];
                else
                    plan = Expand(approach[^1], destinations, false);
            }
            Queue(approach, plan, repeat, mode);
        }
        return null;
    }

    private void Begin(string route, bool repeat, LoadMode mode)
    {
        Route = route;
        Stopping = false;
        RouteIndex = 0;
        Repeat = repeat;
        Mode = mode;
        QueuePlan(null, false, LoadMode.Auto);
    }

    private void Queue(string finish, string? plan, bool repeat, LoadMode mode)
    {
        Route = Station + finish;
        RouteIndex = 0;
        Repeat = false;
        QueuePlan(plan, repeat, mode);
    }

    private void QueuePlan(string? plan, bool repeat, LoadMode mode)
    {
        PendingRoute = plan;
        PendingRepeat = repeat;
        PendingMode = mode;
    }

    public string? StopAfterDelivery()
    {
        if (Manual) return "请先切回自动调度再安排停车";
        if (Idle) return "列车已停靠";
        Queue(FinishPath(), null, false, Mode);
        Stopping = true;
        Note("本次交付完成后停靠");
        return null;
    }

    private TrainGame Simulation()
    {
        // Preview uses the actual event loop, with detached copies of the mutable
        // values it can change. Current in-flight income belongs to the old trip.
        var copy = (TrainGame)MemberwiseClone();
        copy.meter = null;
        copy.Manifest = [.. Manifest];
        copy.Prosperity = [.. Prosperity];
        copy.Log = [];
        copy.Visited = [.. Visited];
        copy.Supplies = new(Supplies);
        return copy;
    }

    private TrainGame PreviewDeparture(string destinations, bool repeat, LoadMode mode, char? start, out string? error)
    {
        var copy = Simulation();
        error = copy.SetRoute(destinations, repeat, mode, start);
        if (error == null && !Idle) copy.Advance(copy.ToArrival);
        return copy;
    }

    // Drawing a draft needs the same transfers and outstanding deliveries as a quote,
    // but no fare simulation over the following laps on each station click.
    internal string PreviewPath(string destinations, bool repeat, LoadMode mode, char? start)
    {
        var copy = PreviewDeparture(destinations, repeat, mode, start, out var error);
        return error == null ? copy.Station + copy.RouteTail() : "";
    }

    public Quote Preview(string destinations, bool repeat = true, LoadMode mode = LoadMode.Auto, char? start = null)
    {
        var copy = PreviewDeparture(destinations, repeat, mode, start, out var error);
        return error == null ? copy.Forecast() : new Quote("", 0, 0, 0, 0, 0, error);
    }

    // In the garage we can compare unpurchased cars without changing stock. Make
    // both trials reach the actual swap station before comparing their departures.
    internal (Quote Before, Quote After)? CompareConsists(List<int> proposed, string destinations,
        bool repeat, LoadMode mode, char? start)
    {
        if (Manual) return null;
        var before = Simulation();
        var after = Simulation();
        after.ApplyCars(proposed);
        if (Idle)
        {
            if (before.SetRoute(destinations, repeat, mode, start) != null ||
                after.SetRoute(destinations, repeat, mode, start) != null) return null;
        }
        else
        {
            do
            {
                before.Advance(before.ToArrival);
                after.Advance(after.ToArrival);
                if (after.Idle) return null;
            } while (before.PendingCars != null || after.PendingCars != null);
        }
        return (before.Forecast(), after.Forecast());
    }

    private Quote Forecast()
    {
        string path = Station + RouteTail();
        int joinAt = PendingRoute == null ? 0 : Route.Length - RouteIndex - 1;
        int people = People, loaded = 0;
        decimal firstFare = NextFare;
        double tons = Tons, start = Seconds, speed = Speed;
        long income = MoneyTicks, distance = Km;
        Run(path.Length - 1);
        int duration = (int)Math.Round(Seconds - start);
        decimal fare = (MoneyTicks - income) / 280m;
        int km = (int)(Km - distance);
        // The first pass may include an approach, one-time deliveries and a full
        // initial stock. Price the following two loops at the actual refill rate.
        if (Repeat)
        {
            start = Seconds;
            income = MoneyTicks;
            Run(2 * (Route.Length - 1));
        }
        decimal hourly = Seconds > start ? (MoneyTicks - income) * 3600m / (280 * (decimal)(Seconds - start)) : 0;
        return new Quote(path, km, duration, fare, people, tons, null, firstFare, speed, hourly, joinAt, loaded);

        void Run(int count)
        {
            for (int i = 0; i < count; i++)
            {
                foreach (var order in Manifest) loaded |= 1 << order.CarIndex;
                Advance(ToArrival);
            }
        }
    }
}
