namespace Hola.Train;

public sealed partial class TrainGame
{
    public bool Valid()
    {
        if (Levels is not { Length: 6 } || Levels.Any(n => n is < 0 or > MaxUpgradeLevel) ||
            Owned is not { Length: 10 } || Owned[0] < 1 || Owned[1] < 1 ||
            Refits is not { Length: 10 } || Refits.Any(n => n is < 0 or > MaxRefitLevel) ||
            Research is null || Research.Any(id => id < 0 || id >= Technologies.Length) ||
            Flagship != -1 && (Flagship is < 30 or > 34 || !Research.Contains(Flagship)) ||
            InvalidCounter(Km) || InvalidCounter(MoneyTicks) || InvalidCounter(ScienceTicks) ||
            InvalidCounter(DeliveredPeople) || InvalidCounter(DeliveredDecitons) || InvalidCounter(DeliveredBulk) ||
            (Stamps & ~AllStamps) != 0 ||
            Prosperity is not { Length: 12 } || Prosperity.Any(v => !double.IsFinite(v) || v < 0) ||
            Cars is null || CompositionError(Cars) != null ||
            PendingCars != null && CompositionError(PendingCars) != null ||
            Visited is null || !Visited.All(Unlocked) || !Visited.Contains(Station) ||
            Landmarks is null || !Landmarks.All(c => Unlocked(c) && CityLevel(c) == 5) ||
            !double.IsFinite(Seconds) || Seconds < 0 || !double.IsFinite(Remaining) ||
            !double.IsFinite(UnloadedPeople + UnloadedTons) || UnloadedPeople < 0 || UnloadedTons < 0 ||
            !double.IsFinite(Duration) || !double.IsFinite(Speed) || Speed < 0 ||
            Log is null || Log.Count > LogLimit || Log.Any(string.IsNullOrEmpty) ||
            !Enum.IsDefined(Mode) || !Enum.IsDefined(PendingMode)) return false;

        for (int id = 0; id < Owned.Length; id++)
        {
            int tech = CarTypes[id].RequiredTech;
            if (Owned[id] < 0 || Owned[id] > MaxCount(id) ||
                Owned[id] > 0 && tech >= 0 && !Research.Contains(tech)) return false;
        }
        if (Supplies is null) return false;
        foreach (var (key, s) in Supplies)
        {
            if (key.Length != 2 || key[0] == key[1] || !key.All(Unlocked) ||
                s.At < 0 || s.At > Seconds || !double.IsFinite(s.At) ||
                !double.IsFinite(s.People + s.Vip + s.Tons + s.Fresh + s.Bulk + s.Mail) ||
                s.People < 0 || s.Vip < 0 || s.Vip > s.People + 1e-6 ||
                s.Tons < 0 || s.Bulk < 0 || s.Fresh < 0 || s.Mail < 0 ||
                s.Bulk + s.Fresh + s.Mail > s.Tons + 1e-6) return false;
        }

        if (Manifest is null || !ValidPath(Route, Repeat) ||
            RouteIndex < 0 || RouteIndex >= Route.Length || Route[RouteIndex] != Station) return false;
        if (Manual && (Stopping || PendingCars != null || PendingRoute != null || !Repeat ||
            Route.Length < 3 || RouteIndex != (Idle ? 1 : 0))) return false;
        if (Idle && !Manual)
            return !Moving && Route.Length == 1 && PendingRoute is null && PendingCars is null &&
                   Manifest.Count == 0 && Speed == 0 && Remaining == 0 && Duration == 0;
        if (AwaitingDispatch)
        {
            if (Moving || Speed != 0 || Remaining != 0 || Duration != 0) return false;
        }
        else if (Remaining <= 0 || Remaining > Duration || Speed is < 0.1 or > 500 ||
            RouteIndex + 1 >= Route.Length || Route[RouteIndex + 1] != Next ||
            PendingRoute != null && (Repeat || !ValidPath(PendingRoute, PendingRepeat) ||
                                      PendingRoute[0] != Route[^1]) ||
            Moving && Duration != TravelSeconds) return false;

        string tail = RouteTail();
        Span<double> usage = stackalloc double[Cars.Count];
        usage.Clear();
        foreach (var b in Manifest)
        {
            if (!Unlocked(b.From) || !tail.Contains(b.To) || b.From == b.To || AwaitingDispatch && b.To == Station ||
                b.CarIndex < 0 || b.CarIndex >= Cars.Count ||
                b.People < 0 || b.Tons < 0 || !double.IsFinite(b.Tons) ||
                b.Bulk < 0 || b.Bulk > b.Tons ||
                b.Fare is <= 0 or > 1000000 || b.Science is < 0 or > 1000000) return false;
            int car = Cars[b.CarIndex];
            if ((b.People > 0) != (CarSeats(car) > 0) || (b.Tons > 0) != (CarTons(car) > 0))
                return false;
            usage[b.CarIndex] += b.People + b.Tons;
            if (usage[b.CarIndex] > CarSeats(car) + CarTons(car) + 1e-6) return false;
        }
        return true;
    }

    // Leave arithmetic headroom for the next offline settlement.
    private static bool InvalidCounter(long value) => value is < 0 or > long.MaxValue / 2;

    private bool ValidPath(string? route, bool repeat)
    {
        if (string.IsNullOrEmpty(route) || route.Length > 512 || !route.All(Unlocked) ||
            repeat && (route.Length == 1 || route[0] != route[^1])) return false;
        for (int i = 1; i < route.Length; i++)
            if (TrackDistance(route[i - 1], route[i]) == 0) return false;
        return true;
    }
}
