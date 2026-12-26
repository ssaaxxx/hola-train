using Hola.Train;

if (args is ["check"])
{
    RouteAudit.Run();
    DispatchAudit.Run();
    EconomyAudit.Run();
    Console.WriteLine("PASS  路线、手动调度与经营规则");
    return 0;
}
if (args.Length != 0)
{
    Console.Error.WriteLine("比较两条路线请运行 dotnet run，验证规则请运行 dotnet run -- check。");
    return 2;
}

// 两次从同一初始条件发车，只调整停站顺序。中途不补载，方便核对每一站的交付。
TrainLoad[] orders = [new('A', "passenger", 10), new('B', "passenger", 5), new('B', "freight", 11)];
RunTrip("AB", orders);
RunTrip("BA", orders);
return 0;

static void RunTrip(string stops, TrainLoad[] orders)
{
    var train = new TrainGame();
    Console.WriteLine(string.Join(" → ", (train.Station + stops).Select(id => TrainGame.CityAt(id).Name)));
    foreach (char next in stops)
    {
        if (train.Dispatch(next, orders) is { } error) throw new InvalidOperationException(error);
        orders = [];
        foreach (var group in train.Manifest.GroupBy(order => order.To).OrderBy(group => group.Key))
        {
            Console.WriteLine($"  去{TrainGame.CityAt(group.Key).Name}  {group.Sum(x => x.People)} 人、{group.Sum(x => x.Tons):0.#} 吨" +
                $"  待收 {Shipment.TotalFare(group):0.##} 金币、{Shipment.TotalScience(group):0.####} 科技点");
        }
        train.Advance(train.ToArrival);
        var receipt = train.LastDelivery;
        Console.WriteLine($"第 {train.Seconds:0} 秒到达{TrainGame.CityAt(receipt.Station).Name}" +
            $"  实收 {receipt.Coins:0.##} 金币、{receipt.Points:0.####} 科技点");
    }
    Console.WriteLine($"全程 {train.Km} 公里，{train.Seconds:0} 秒，合计 {train.Coins:0.##} 金币、{train.Points:0.####} 科技点。");
    Console.WriteLine();
}
