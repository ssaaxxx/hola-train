namespace Hola.Train;

public sealed record TrainGoal(string Title, string GoalText, string Icon, decimal Progress, decimal Target)
{
    public bool Completed => Progress >= Target;
}

public sealed partial class TrainGame
{
    // Use only cumulative cloud counters and permanent stamps. Spending coins
    // or changing a route cannot undo an achievement.
    public static TrainGoal[] Milestones(TrainGame game) =>
    [
        new("汽笛初响", "抵达第一座车站", "console", game.Km > 0 ? 1 : 0, 1),
        new("兜个圈吧", "完成三城环线委托", "circuit", game.Stamped(1) ? 1 : 0, 1),
        new("一路同行", "送达 1,000 位旅客", "passenger", game.DeliveredPeople, 1000),
        new("满载而归", "送达 500 吨货物", "cargo", game.DeliveredDecitons / (decimal)TrainGame.DecitonsPerTon, 500),
        new("铁道先锋", "完成 10 项研究", "science", game.Research.Count, 10),
        new("万里长途", "累计行驶 10,000 km", "mountain", game.Km, 10_000),
        new("城市名片", "建造首座地标", "pin", game.Landmarks.Count, 1),
        new("环游世界", "到访所有城市", "map", game.Visited.Count, TrainGame.Cities.Length)
    ];
}
