using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Hola.Train;

internal partial class TrainWindow
{
    private bool manifestRouteExpanded;
    private readonly HashSet<char> expandedDrops = [];

    private void Manifest()
    {
        var previousOffset = viewingOrders ? Mask.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault()?.Offset : null;
        var focus = viewingOrders && FocusManager?.GetFocusedElement() is Button active
            ? AutomationProperties.GetName(active) : null;
        // Manual dispatch only commits to the next leg. Its recovery loop isn't a delivery schedule.
        var path = Game.Manual ? Game.Idle ? Game.Station.ToString() : $"{Game.Station}{Game.Next}" :
            Game.Station + Game.RouteTail();
        var drops = Game.Manifest.GroupBy(s => s.To)
            .Select(group => (Stop: path.IndexOf(group.Key, 1), Loads: group))
            .OrderBy(drop => drop.Stop < 0 ? int.MaxValue : drop.Stop).ToArray();
        if (!viewingOrders)
        {
            manifestRouteExpanded = false;
            expandedDrops.Clear();
        }
        else expandedDrops.IntersectWith(drops.Select(d => d.Loads.Key));

        var orders = Col(6);
        orders.VerticalAlignment = VerticalAlignment.Top;
        if (previousOffset is { } offset)
            orders.Loaded += (_, _) =>
            {
                if (orders.FindAncestorOfType<ScrollViewer>() is { } scroll) scroll.Offset = offset;
                oldFocus = View.GetVisualDescendants().OfType<Button>()
                    .FirstOrDefault(b => AutomationProperties.GetName(b) == (Game.Idle && !Game.Manual ? "发车" : "查看订单"));
            };

        Control? labels = null, footer = null;
        if (drops.Length == 0)
        {
            string status = Game.AwaitingDispatch ? "车上已没有待送客货，可以选站配载。" :
                Game.Idle ? "已到终点，车上客货已全部送达。" : "本段空车行驶。";
            orders.Children.Add(Row(12, new Conductor(54), Text(status, 15, "Ink", true)));
        }
        else
        {
            static Control Heading(string icon, string text) => Row(4, new Pixel(icon, 20), Text(text, 14, "Muted"));
            labels = ManifestColumns(Text("目的地", 14, "Muted"), Heading("passenger", "旅客"),
                Heading("cargo", "货物"), Heading("coin", "金币"), Heading("science", "科技点"));
            foreach (var drop in drops) orders.Children.Add(DeliveryStop(drop.Loads, drop.Stop, drops.Length > 1));
            var total = ManifestSummary(Text("车上合计", 16, Cream, true), Game.Manifest, total: true);
            total.Height = 49;
            footer = Col(7, FrameBox(total, "sign"), Text("送达目的地后结算，采样和首访奖励另计。", 13, "Muted"));
        }
        if (Game.AwaitingDispatch) orders.Children.Add(Text($"停靠{Station(Game.Station)}，等待调度", 14, "Muted"));
        else if (!Game.Idle && (path.Length > 2 || drops.Length == 0 ||
            Game.Manifest.Any(b => b.From != Game.Station || b.To != Game.Next)))
        {
            var route = StopOrder(path, expanded: manifestRouteExpanded, changed: v => manifestRouteExpanded = v);
            var map = Row(6, new Pixel("map", 20), Text(Game.Manual ? "当前区间" : "停靠顺序", 14, "Muted"));
            map.VerticalAlignment = VerticalAlignment.Top;
            map.Margin = new Thickness(0, path.Length > 5 ? 8 : 2, 0, 0);
            var itinerary = Side("Auto,*", 10, map, route);
            itinerary.Margin = new Thickness(10, 4, 14, 0);
            orders.Children.Add(itinerary);
        }
        // Reserve one extra row and scroll longer breakdowns without moving the dialog.
        const int rowHeight = 62;
        var height = drops.Length > 1 ? Math.Min(570, 232 + (drops.Length + 1) * rowHeight) : 570;
        ShowDialogCard("车上订单", orders, footer, icon: "cargo", focus: focus, subheader: labels,
            scrollName: "ManifestOrders", width: drops.Length > 0 ? 640 : 460, fixedHeight: drops.Length > 1, maxHeight: height);
        viewingOrders = true;
    }

    private static Grid ManifestColumns(Control label, Control people, Control tons, Control coins,
        Control points, Control? arrow = null)
    {
        people.HorizontalAlignment = tons.HorizontalAlignment = HorizontalAlignment.Right;
        coins.HorizontalAlignment = points.HorizontalAlignment = HorizontalAlignment.Right;
        var row = Side("*,74,100,102,92,18", 6, label, people, tons, coins, points, arrow ?? new Panel());
        row.Margin = new Thickness(12, 0, 17, 0);
        return row;
    }

    private static Grid ManifestSummary(Control label, IEnumerable<Shipment> loads, Control? arrow = null, bool total = false)
    {
        int people = loads.Sum(b => b.People);
        double tons = loads.Sum(b => b.Tons);
        var ink = total ? Cream : "Ink";
        return ManifestColumns(label, Text(people > 0 ? $"{people:#,0} 人" : "—", 15, ink, true),
            Text(tons > 0 ? $"{tons:#,0.#} 吨" : "—", 15, ink, true),
            Text($"{Shipment.TotalFare(loads):#,0.##}", 15, total ? Gold : ink, true),
            Text($"{Shipment.TotalScience(loads):#,0.####}", 15, total ? "#99E3FF" : ink, true), arrow);
    }

    private Control DeliveryStop(IGrouping<char, Shipment> loads, int stop, bool collapsible)
    {
        var id = loads.Key;
        string when = stop == 1 ? "下站交付" : stop < 0 ? "随车待送" : $"第 {stop} 站";
        var city = Row(10, new Postcard(id, 60), Col(1, Text(Station(id), 16, "Ink", true),
            Text(when, 13, "Green", true)));
        var background = stop == 1 ? "Wash" : "Page";
        if (!collapsible)
        {
            var line = ManifestSummary(city, loads);
            line.Height = 56;
            return Box(Col(0, line, DeliveryDetails(loads)), background, 0, 5);
        }
        var arrow = Text("▼", 11, "Green");
        arrow.HorizontalAlignment = HorizontalAlignment.Right;
        var detail = new ContentControl { IsVisible = false, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var content = Col(0);
        var card = Box(content, background, 0, 5);
        var summary = Fill(DeskButton(ManifestSummary(city, loads, arrow), Toggle, $"查看送往{Station(id)}的订单"));
        summary.Padding = new Thickness(0, 8);
        content.Children.AddRange([summary, detail]);
        if (expandedDrops.Contains(id)) Expand();
        return card;

        void Expand()
        {
            detail.Content ??= DeliveryDetails(loads);
            detail.IsVisible = true;
            arrow.Text = "▲";
        }

        void Toggle()
        {
            if (expandedDrops.Remove(id))
            {
                detail.IsVisible = false;
                arrow.Text = "▼";
                return;
            }
            expandedDrops.Add(id);
            Expand();
            if (!Profile.ReducedMotion) Fade(detail);
            Dispatcher.UIThread.Post(() =>
            {
                if (detail.IsEffectivelyVisible && detail.IsAttachedToVisualTree()) card.BringIntoView();
            }, DispatcherPriority.Loaded);
        }
    }

    private Control DeliveryDetails(IGrouping<char, Shipment> loads)
    {
        var rows = Col(6);
        rows.Margin = new Thickness(0, 0, 0, 12);
        var origins = loads.GroupBy(b => b.From).ToArray();
        foreach (var origin in origins)
        {
            var rule = Box(new Panel(), "Edge", 0, 0);
            rule.Height = 1;
            rule.Margin = new Thickness(12, 0, 17, 0);
            rows.Children.Add(rule);
            var route = Text($"{Station(origin.Key)} → {Station(loads.Key)}", 14, "Green", true);
            if (origins.Length > 1) rows.Children.Add(ManifestSummary(route, origin));
            else
            {
                route.Margin = new Thickness(12, 0);
                rows.Children.Add(route);
            }
            foreach (var group in origin.GroupBy(b => Game.Cars[b.CarIndex])
                         .OrderByDescending(g => TrainGame.CarTypes[g.Key].Seats > 0).ThenBy(g => g.Key))
                rows.Children.Add(ServiceRow(group));
        }
        return rows;
    }

    private static Grid ServiceRow(IGrouping<int, Shipment> group)
    {
        // Ordinary cars can take leftover specialist stock. Only bulk tonnage is
        // recorded separately, and it is already included in the ordinary fare.
        var kind = TrainGame.CarKind(group.Key)!;
        var car = TrainGame.CarTypes[group.Key];
        bool passenger = car.Seats > 0;
        var item = Side("88,*", 4, Row(5, new Pixel(passenger ? "passenger" : "cargo", 19), Text(LoadLabel(kind).Name)),
            Text(car.Name, 13, "Muted"));
        Control people = passenger ? Text($"{group.Sum(b => b.People):#,0} 人") : new Panel();
        Control cargo = passenger ? new Panel() : Freight();
        return ManifestColumns(item, people, cargo, Text($"{Shipment.TotalFare(group):#,0.##}"),
            Text($"{Shipment.TotalScience(group):#,0.####}"));

        Control Freight()
        {
            double tons = group.Sum(b => b.Tons);
            int bulk = group.Sum(b => b.Bulk);
            var weight = Text($"{tons:#,0.#} 吨");
            string? note = kind switch
            {
                "mail" => $"{tons * TrainGame.LettersPerTon:#,0} 件",
                "freight" when bulk > 0 => $"含大宗 {bulk} 吨",
                _ => null
            };
            if (note == null) return weight;
            var extra = Text(note, 13, "Muted");
            weight.HorizontalAlignment = extra.HorizontalAlignment = HorizontalAlignment.Right;
            return Col(0, weight, extra);
        }
    }
}
