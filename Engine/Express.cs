namespace Hola.Train;

// A three-hour charter uses a copy of the confirmed consist. It does not remove regular
// cargo, pause the loop, generate research or count towards the mileage leaderboard.
internal static class Express
{
    internal const int DailyDepartures = 3;
    internal const int DailyArrivals = 5;
    internal static readonly TimeSpan Outward = TimeSpan.FromMinutes(90);
    internal static readonly TimeSpan Layover = TimeSpan.FromMinutes(30);
    internal static readonly TimeSpan Return = TimeSpan.FromHours(1);
    internal static char Home(long km) => TrainGame.Cities.Last(c => c.UnlockKm <= km).Id;
    internal static int Fare(TrainGame train) =>
        Math.Min(1_200_000, checked((train.Seats * 140 + (int)train.Capacity * 200) *
            (train.Slots * train.Slots + 20) / 24));
    internal static int ReturnBonus(int fare) => fare / 10;
    internal static int Hosting(int fare, int slots) => Math.Min(fare / 10, 1_000 * slots * slots);
    internal static string Badge(int visits) => visits >= 10 ? "金叶号" : visits >= 5 ? "银叶号" : visits >= 2 ? "青叶号" : "初次通车";
}
