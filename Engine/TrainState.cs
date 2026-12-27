namespace Hola.Train;

// Only the authority's copy is settled. Desktop preferences never enter this snapshot.
internal class TrainState
{
    public DateTimeOffset Saved { get; set; }
    [System.Text.Json.Serialization.JsonRequired]
    public TrainGame Game { get; set; } = new();
    public bool Paused { get; set; }
    public Report? LastTrip { get; set; }
    public List<Itinerary> Favorites { get; set; } = [];

    public bool Valid() => Saved != default && Game != null && Game.Valid() && Favorites is { Count: <= 3 } &&
        Favorites.All(r => r != null && Game.RouteError(r.Stops, r.Mode, r.Start) == null);

    // Validate the entire command shape before indexing catalogs or allocating a plan.
    public static bool Accepts(TrainCommand c)
    {
        if (c.Action == "open" ? c.ExpectedVersion != null : c.ExpectedVersion is not > 0) return false;
        var blank = new TrainCommand(c.OperationId, c.ExpectedVersion, c.Action);
        static bool Station(int id) => id is >= 'A' and <= 'L';
        return c.Action switch
        {
            "open" or "checkpoint" or "stop" or "automatic" => c == blank,
            "visit" or "express" => c.Peer is { Length: > 0 and <= 450 } && !string.IsNullOrWhiteSpace(c.Peer) && !c.Peer.Any(char.IsControl) &&
                (c.Action == "visit" ? c.Quote == null : c.Quote is { Fare: > 0, Hosting: > 0 } q && Station(q.From) && Station(q.To)) &&
                c == blank with { Peer = c.Peer, Quote = c.Quote },
            "souvenir" => c.TripId is { Length: 32 } && Guid.TryParseExact(c.TripId, "N", out var trip) &&
                trip != Guid.Empty && trip.ToString("N") == c.TripId && c == blank with { TripId = c.TripId },
            "station" or "pause" => c == blank with { Flag = c.Flag },
            "dispatch" => c.Station is char from && Station(from) && c.Stops is { Length: 1 } &&
                Station(c.Stops[0]) && TrainGame.ValidLoad(c.Load) &&
                c == blank with { Station = from, Stops = c.Stops, Load = c.Load },
            "route" or "favorite" => c.Stops is { Length: > 0 and <= 64 } && c.Stops.All(ch => Station(ch)) &&
                (c.Origin == null || Station(c.Origin.Value)) &&
                (c.Action == "route" ? c.Station is char start && Station(start) : c.Station == null && c.Origin != null) &&
                Enum.IsDefined((LoadMode)c.Mode) &&
                c == blank with { Station = c.Station, Flag = c.Flag, Stops = c.Stops, Mode = c.Mode, Origin = c.Origin },
            "manual" or "landmark" => c.Station is char city && Station(city) && c == blank with { Station = city },
            "mount" => (uint)c.Id < TrainGame.CarTypes.Length && c.Count is >= 1 and <= TrainGame.MaxSlots &&
                c == blank with { Id = c.Id, Count = c.Count, Flag = c.Flag },
            "cars" => c.Cars is { Length: > 0 and <= TrainGame.MaxSlots } && c.Cars.All(i => (uint)i < TrainGame.CarTypes.Length) &&
                c == blank with { Cars = c.Cars },
            _ => c == blank with { Id = c.Id } && c.Action switch
            {
                "buy" or "refit" => (uint)c.Id < TrainGame.CarTypes.Length,
                "upgrade" => (uint)c.Id < TrainGame.Upgrades.Length,
                "learn" => (uint)c.Id < TrainGame.Technologies.Length,
                "flagship" => c.Id is >= TrainGame.Express and <= TrainGame.Tour,
                "forget" => c.Id is >= 0 and < 3,
                _ => false
            }
        };
    }

    internal string? Execute(TrainCommand command, DateTimeOffset now)
    {
        if (!Accepts(command)) return "操作参数无效";
        // Only a fresh session hands control back before offline settlement.
        // Online checkpoints stop the clock at the next manual decision.
        if (command.Action == "open" && Game.Manual) Game.Automatic();
        // A checkpoint for an active session advances the same simulation without
        // overwriting the last real trip report on every purchase.
        Resume(now, command.Action == "open");
        return Apply(command);
    }

    internal string? Apply(TrainCommand c)
    {
        switch (c.Action)
        {
            case "open" or "checkpoint" or "station" or "visit" or "express" or "souvenir": return null;
            case "manual":
                if (Game.Next != c.Station) return "下一站已变化，请重新确认手动调度";
                return Game.StartManual();
            case "automatic": return Game.Automatic();
            case "dispatch":
                if (Game.Station != c.Station) return "已到站，请确认最新行程";
                var dispatchError = Game.Dispatch(c.Stops![0], c.Load!);
                if (dispatchError == null) Paused = false;
                return dispatchError;
            case "route":
                if (Game.PlanStart != c.Station) return "已到站，请确认最新行程";
                bool idle = Game.Idle;
                var error = Game.SetRoute(c.Stops!, c.Flag, (LoadMode)c.Mode, c.Origin);
                if (idle && error == null) Paused = false;
                return error;
            case "stop": return Game.StopAfterDelivery();
            case "pause": Paused = c.Flag; return null;
            case "buy": return Game.BuyCar(c.Id);
            case "mount": return Game.MountCars(c.Id, c.Count, c.Flag);
            case "cars": return Game.SetCars(c.Cars!);
            case "refit": return Game.Refit(c.Id);
            case "upgrade": return Game.Upgrade(c.Id);
            case "learn": return Game.Learn(c.Id);
            case "flagship": return Game.ToggleFlagship(c.Id);
            case "landmark": return Game.BuildLandmark(c.Station!.Value);
            case "favorite":
                var item = new Itinerary(c.Origin!.Value, c.Stops!, c.Flag, (LoadMode)c.Mode);
                if (Game.RouteError(item.Stops, item.Mode, item.Start) is string why) return why;
                if (Favorites.Contains(item)) return "已保存过这条线路";
                if (Favorites.Count >= 3) return "最多保留三条常用线路，请先移除一条";
                Favorites.Add(item);
                return null;
            case "forget":
                if ((uint)c.Id >= Favorites.Count) return "线路已移除";
                Favorites.RemoveAt(c.Id);
                return null;
            default: return "操作参数无效";
        }
    }

    public Report? Resume(DateTimeOffset now, bool reportTrip = true)
    {
        double gap = Math.Max(0, (now - Saved).TotalSeconds);
        if (now > Saved) Saved = now;
        if (Paused || Game.Idle || gap <= 0) return null;
        double duration = Math.Min(Game.OfflineHours * 3600d, gap);
        if (!reportTrip)
        {
            Game.Advance(duration);
            return null;
        }
        var (km, money, science, before) = (Game.Km, Game.Coins, Game.Points, Game.Seconds);
        int stamps = Game.Stamps;
        var load = Game.AdvanceOffline(duration);
        var report = new Report(gap, Game.Seconds - before, Game.Km - km, Game.Coins - money, Game.Points - science,
            gap > duration && !Game.Idle, Game.OfflineHours, Game.Idle, Game.Station, load, Game.Stamps & ~stamps) { At = Saved };
        if (gap >= 60) LastTrip = report;
        return report;
    }
}

internal record Report(double Gap, double Active, long Km, decimal Money, decimal Points, bool Capped,
    int Limit, bool Idle, char Station, TripMeter Load, int NewStamps)
{
    public DateTimeOffset At { get; init; }
    internal bool Valid() => Gap is >= 60 and < 316_000_000_000 && Limit is > 0 and <= 72 &&
        Active >= 0 && Active <= Limit * 3600 + 1 && Km >= 0 && Money >= 0 && Points >= 0 &&
        Station is >= 'A' and <= 'L' && Load is { Lowest: >= 0 and <= 1, EmptyKm: >= 0 } &&
        Load.EmptyKm <= Km && Load.PassengerKm >= 0 && Load.PassengerKm <= Load.SeatKm &&
        Load.TonKm >= 0 && Load.TonKm <= Load.CapacityKm + .001 &&
        (Load.Suggestion == null || Load.Suggestion is >= 'A' and <= 'L' && Load.Level is >= 1 and <= 5 && Load.Needed >= 0) &&
        (Load.Lowest == 1 || Load.From is >= 'A' and <= 'L' && Load.To is >= 'A' and <= 'L');
}
internal record Itinerary(char Start, string Stops, bool Repeat, LoadMode Mode);
