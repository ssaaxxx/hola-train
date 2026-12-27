using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Hola.Train;

internal partial class TrainWindow
{
    private MapTrain? mapTrain;
    private TextBlock? mapTime;
    private int mapSecond;

    private void EditRoute()
    {
        if (Game.Manual) { BrowseMap(); return; }
        editingRoute = true;
        Switch(1);
    }

    private void BrowseMap()
    {
        editingRoute = false;
        Switch(1);
    }

    private Control RailMap(Quote? draft, IReadOnlyList<DeliveryReceipt> arrivals)
    {
        var path = editingRoute ? draft?.Path ?? "" : Game.Idle ? "" : Game.Manual ?
            $"{Game.Station}{Game.Next}" : Game.Station + Game.RouteTail();
        var chart = new Grid { ClipToBounds = true };
        bool night = ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark;
        var next = TrainGame.Cities.FirstOrDefault(c => !Game.Unlocked(c.Id))?.Id;
        var terrain = new Grid();
        void PaintTerrain()
        {
            terrain.Children.Clear();
            terrain.Children.Add(new RailCountry(night));
            terrain.Children.Add(new Tracks(Game, path, night, next));
        }
        PaintTerrain();
        chart.Children.Add(terrain);
        chart.ActualThemeVariantChanged += (_, _) =>
        {
            bool dark = chart.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark;
            if (dark == night || !chart.IsAttachedToVisualTree()) return;
            night = dark;
            PaintTerrain();
        };
        var markers = new List<Button>();
        foreach (var c in TrainGame.Cities)
        {
            var id = c.Id;
            bool open = Game.Unlocked(id);
            int index = path.IndexOf(id);
            // An approach from another city doesn't change the start of a saved loop.
            bool start = id == (editingRoute ? routeStart ?? origin : Game.Station);
            bool named = id == next;
            string hint;
            string? candidate = null, collected = null;
            Control marker;
            if (open)
            {
                var scene = new Grid { Children = { new Postcard(id, 54) } };
                if (Game.Landmarks.Contains(id))
                {
                    var star = Box(Text("★", 13, Gold, true), Deep, 2, 2);
                    star.HorizontalAlignment = HorizontalAlignment.Right;
                    star.VerticalAlignment = VerticalAlignment.Top;
                    scene.Children.Add(star);
                }
                // The editor numbers requested destinations, excluding automatic transfers and the way home.
                int orderIndex = editingRoute ? stops.IndexOf(id) + 1 : 0;
                if (editingRoute && (start || orderIndex > 0))
                {
                    var order = Text(start ? "起" : orderIndex.ToString(), 12, start ? Gold : Cream, true);
                    order.HorizontalAlignment = HorizontalAlignment.Center;
                    var flag = Box(order, start ? Deep : "#17503C", 2, 2);
                    flag.MinWidth = 20;
                    flag.HorizontalAlignment = HorizontalAlignment.Left;
                    flag.VerticalAlignment = VerticalAlignment.Top;
                    scene.Children.Add(flag);
                }
                var name = Text(c.Name, 14, start ? Deep : "Ink", true);
                name.HorizontalAlignment = HorizontalAlignment.Center;
                var income = DeliveryReceipt.AtStation(arrivals, id);
                if (income.Count > 0)
                {
                    scene.Height = 23;
                    scene.ClipToBounds = true;
                    marker = Col(0, scene, name, StationFare(income.Coins));
                    collected = $"{(repeat ? "首圈" : "全程")}到站 {income.Count} 次，共收 {income.Coins:#,0.##} 金币";
                }
                else marker = Col(1, scene, name);
                if (editingRoute)
                {
                    string role = start ? "线路起点" : orderIndex > 0 ? $"第 {orderIndex} 个目的地" :
                        index == 0 ? "接驳出发站" : index > 0 ? "自动经停" : c.Name;
                    var notice = StationNotice(id);
                    if (notice == null) candidate = role;
                    hint = $"{role}    {notice ?? "点击加站"}\n右键查看城市";
                }
                else
                {
                    hint = $"{c.Name}    繁荣 {Game.CityLevel(id)} 级\n{c.Specialty}";
                    if (Game.Landmarks.Contains(id)) hint += $"\n{c.Landmark}已建成";
                }
            }
            else
            {
                marker = named ? Row(3, new Pixel("lock", 16), Text(c.Name, 13, Cream, true))
                    : Box(new Pixel("lock", 15), "#AA19322F", 3, 4);
                hint = $"{c.Name}    再行驶 {c.UnlockKm - Game.Km:N0} km 开放";
            }
            var tile = Btn(marker, () =>
            {
                if (editingRoute && open) SelectStop(id);
                else Landmark(id);
            },
                open ? start ? "go" : index >= 0 ? "on" : "tile" : named ? "plate" : "landmark",
                open ? (editingRoute ? "选择" : "查看") + c.Name : $"累计 {c.UnlockKm:N0} 公里开放");
            tile.ContextRequested += (_, e) => { e.Handled = true; Landmark(id); };
            Hint(tile, collected == null ? hint : collected + "\n" + hint);
            if (candidate != null) ToolTip.SetTip(tile, AdditionTip(id, draft, candidate, collected));
            tile.Width = open ? 66 : named ? 82 : 36;
            tile.Height = open ? 68 : 44;
            tile.Padding = open ? new Thickness(4, 4, 4, 6) : default;
            tile.HorizontalAlignment = HorizontalAlignment.Left;
            tile.VerticalAlignment = VerticalAlignment.Top;
            markers.Add(tile);
            chart.Children.Add(tile);
        }
        chart.SizeChanged += (_, e) =>
        {
            for (int i = 0; i < markers.Count; i++)
            {
                var p = Tracks.Center(i, e.NewSize);
                var tile = markers[i];
                double top = Math.Round(p.Y - tile.Height / 2);
                tile.Margin = new Thickness(Math.Round(p.X - tile.Width / 2), top, 0, 0);
            }
        };

        mapTrain = new MapTrain(Game);
        chart.Children.Add(mapTrain);
        var dock = editingRoute ? RouteBar(draft) : MapStatus();
        dock.VerticalAlignment = VerticalAlignment.Bottom;
        dock.Margin = new Thickness(12, 0, 12, 14);
        chart.Children.Add(dock);
        var frame = FrameBox(chart, "sign", 5);
        frame.Margin = new Thickness(14, 8, 14, 10);
        return frame;
    }

    private static Control StationFare(decimal coins)
    {
        var amount = Row(3, new Pixel("coin", 15), Text(Num(coins), 13, coins == 0 ? Soft : Gold, true));
        var strip = Box(new Viewbox { Child = amount, Height = 18, StretchDirection = StretchDirection.DownOnly },
            Deep, 1, 3);
        strip.Name = "StationFare";
        strip.Margin = new Thickness(-6, 1, -6, -5);
        return strip;
    }

    private Control AdditionTip(char id, Quote? draft, string role, string? collected)
    {
        // Simulate only the station whose tooltip opens, never every marker on a redraw.
        var tip = new Border { MinWidth = 244 };
        tip.AttachedToVisualTree += (_, _) =>
        {
            if (tip.Child != null) return;
            var arrivals = new List<DeliveryReceipt>();
            var quote = Game.Preview(stops + id, repeat, strategy, routeStart, arrivals);
            if (quote.Error != null) { tip.Child = Text(quote.Error, 13, "Warm"); return; }
            var title = Side("*,Auto", 12, Text($"加站后  ·  {Station(id)}", 15, "Ink", true),
                Row(4, new Pixel("clock", 17), Text(Clock(quote.Seconds), 13, "Muted")));
            var previous = draft?.Error == null ? draft : null;
            var content = Col(6);
            if (collected != null) content.Children.Add(Text("当前" + collected, 13, "Muted"));
            content.Children.Add(title);
            var atStation = DeliveryReceipt.AtStation(arrivals, id);
            content.Children.Add(Estimate(atStation.Count > 1 ? "本站合计" : "本站可收", atStation.Coins, null));
            content.Children.Add(Estimate(EstimateLabel(quote), quote.Fare, previous?.Fare));
            if (repeat)
                content.Children.Add(Estimate("后续每小时", decimal.Round(quote.Hourly),
                    previous == null ? null : decimal.Round(previous.Hourly)));
            var prefix = role == Station(id) ? "" : role + "  ·  ";
            content.Children.Add(Text(prefix + "点击加站，右键查看城市", 13, "Muted"));
            tip.Child = content;
        };
        return tip;

        static Control Estimate(string label, decimal value, decimal? before)
        {
            var amount = Row(6, new Pixel("coin", 18), Text(Num(value), 15, "Ink", true));
            var change = value - before;
            var delta = change is null ? "" : change == 0 ? "持平" : (change > 0 ? "+" : "−") + Num(Math.Abs(change.Value));
            return Side("72,*,Auto", 10, Text(label, 13, "Muted"), amount,
                Text(delta, 14, change > 0 ? "Green" : change < 0 ? "Warm" : "Muted", true));
        }
    }

    private Control MapStatus()
    {
        string leg = Game.Idle ? Station(Game.Station) : Names($"{Game.Station}{Game.Next}");
        var location = Row(8, new Pixel("pin", 23), Text(leg, 16, Cream, true));
        mapTime = Text("", 14, Gold, true);
        mapTime.TextAlignment = TextAlignment.Center;
        // Keep the route button stationary across loading, departure and hour rollovers.
        if (!Game.Idle && !Active.Paused) mapTime.MinWidth = Game.ToArrival >= 3600 ? 140 : 102;
        mapSecond = -1;
        UpdateMap();
        var action = Game.AwaitingDispatch ? "选站配载" : Game.Manual ? "切回自动" : "规划路线";
        var plan = DeskButton(Row(7, new Pixel("map", 23), Text(action, 16, Deep, true)),
            Game.AwaitingDispatch ? DispatchBoard : Game.Manual ? SwitchDispatch : EditRoute, action, "go");
        plan.Padding = new Thickness(14, 6, 14, 8);
        var content = Row(15, location, mapTime, plan);
        var sign = FrameBox(content, "sign");
        sign.Padding = new Thickness(16, 7, 8, 10);
        sign.HorizontalAlignment = HorizontalAlignment.Center;
        return sign;
    }

    private void UpdateMap()
    {
        mapTrain?.Update(Game, 0);
        if (mapTime == null) return;
        int seconds = (int)Math.Ceiling(Game.ToArrival);
        if (seconds == mapSecond) return;
        mapSecond = seconds;
        mapTime.Text = Game.Moving && !Active.Paused ? "距到站 " + Clock(seconds) : StateName;
    }
}

internal sealed class Tracks : Control
{
    private static readonly (int X, int Y)[] Positions =
        [(0, 0), (0, 2), (1, 1), (2, 2), (2, 0), (3, 1), (3, 2), (3, 0), (4, 1), (4, 2), (5, 0), (5, 1)];
    private static readonly Pen Bed = new(Brush.Parse("#CA422B28"), 5);
    private static readonly Pen Ties = new(Brush.Parse("#E9DAB8"), 2.5, new DashStyle([2, 1], 0));
    private static readonly Pen PlannedBed = new(Brush.Parse("#803520"), 9);
    private static readonly Pen PlannedTies = new(Brush.Parse("#FFD34F"), 5, new DashStyle([1.7, .45], 0));
    private readonly List<(Edge Edge, Pen Base, Pen? Pattern)> rails = [];

    public Tracks(TrainGame game, string path, bool night, char? next)
    {
        IsHitTestVisible = false;
        var edges = game.Research.Contains(24) ? TrainGame.Edges.Append(TrainGame.Shortcut) : TrainGame.Edges;
        var extension = new Pen(Brush.Parse(night ? "#98E4E8C5" : "#9958402A"), 2, new DashStyle([3, 3], 0));
        var planned = new List<Edge>();
        foreach (var e in edges)
        {
            bool a = game.Unlocked(e.A), b = game.Unlocked(e.B);
            if (!a || !b)
            {
                char locked = a ? e.B : e.A;
                if (a != b && locked == next) rails.Add((e, extension, null));
            }
            else if (path.Contains($"{e.A}{e.B}") || path.Contains($"{e.B}{e.A}")) planned.Add(e);
            else rails.Add((e, Bed, Ties));
        }
        // Draw selected rails last, including where the shortcut crosses another line.
        foreach (var e in planned) rails.Add((e, PlannedBed, PlannedTies));
    }

    public static Point Center(int i, Size s)
    {
        var (x, y) = Positions[i];
        return new Point(56 + (s.Width - 112) * x / 5, 74 + (s.Height - 202) * y / 2);
    }
    public override void Render(DrawingContext context)
    {
        var s = Bounds.Size;
        foreach (var (e, bed, pattern) in rails)
        {
            var a = Center(e.A - 'A', s); var b = Center(e.B - 'A', s);
            context.DrawLine(bed, a, b);
            if (pattern != null) context.DrawLine(pattern, a, b);
        }
    }
}
