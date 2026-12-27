using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Hola.Train;

internal partial class TrainWindow
{
    private Control PlatformTicket()
    {
        var title = Row(10, Text(Station(Game.Station), 21, "Green", true), Text("等待调度", 14, "Muted"));
        var orders = DeskButton(new Viewbox { Child = Row(6, LoadIcons(Game.People, Game.Tons),
            Text("订单 ›", 14, "Green", true)), Height = 25, StretchDirection = StretchDirection.DownOnly },
            Manifest, "查看订单", "ink");
        orders.HorizontalAlignment = HorizontalAlignment.Left;
        var info = Col(5, title, orders, Text(Game.Manifest.Count == 0 ? "可空车出发" :
            $"还有 {Game.Manifest.Select(b => b.To).Distinct().Count()} 站待送达", 13, "Muted"));
        var main = IllustratedTicket(new Postcard(Game.Station, 114), info, 114);
        var auto = Link("切回自动", SwitchDispatch, "print");
        var dispatch = DeskButton(Row(7, new Pixel("cargo", 23), Text("选站配载", 17, Deep, true)),
            DispatchBoard, "选站配载", "go");
        auto.HorizontalAlignment = dispatch.HorizontalAlignment = HorizontalAlignment.Stretch;
        dispatch.Height = 44;
        return Pass(main, Col(8, auto, dispatch));
    }

    private void SwitchDispatch()
    {
        if (!CanDispatch("切换调度")) return;
        bool manual = Game.Manual;
        var title = manual ? "切回自动调度" : "切换手动调度";
        string hint = manual ? "列车会沿这条线路循环运行，自动接单并送达车上的客货。" :
            $"抵达{Station(Game.Next)}后，每站等你选站和配载。车上订单保留，原定后续线路取消。";
        var body = Col(10, Para(hint, 15, "Ink"));
        if (manual) body.Children.Add(Box(StopOrder(Game.Station + Game.RouteTail()), "Wash", 10, 4));
        else body.Children.Add(Para("离线后恢复自动运营，送完车上的客货。"));
        var version = sessionVersion;
        var next = Game.Next;
        var confirm = Link(manual ? "切回自动" : "下站手动调度", () =>
        {
            if (version != sessionVersion || Game.Manual != manual || Game.Next != next)
            {
                HideDialog();
                Notify("行程已变化，请重新确认调度模式");
                return;
            }
            Change(manual ? Order("automatic") : Order("manual") with { Station = next },
                manual ? "已恢复自动调度" : "下站等你调度");
        }, "action");
        ShowDialogCard(title, body, DialogActions(Link("取消", HideDialog, "print"), confirm), icon: "map", name: "DispatchDialog");
    }

    private static (string Name, string Unit) LoadLabel(string kind) => kind switch
    {
        "passenger" => ("旅客", "人"), "vip" => ("贵宾", "人"), "freight" => ("通用货物", "吨"),
        "bulk" => ("大宗货物", "吨"), "fresh" => ("生鲜", "吨"), "mail" => ("邮件", "件"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private void DispatchBoard()
    {
        if (!CanDispatch("手动调度")) return;
        if (!Game.Idle) { Notify("请等列车到站后再调度"); return; }
        var game = Game;
        long version = sessionVersion;
        var stock = game.LoadOptions([]).ToLookup(x => x.To);
        var selected = new Dictionary<(char To, string Kind), int>();
        var direct = game.DirectStops().ToArray();
        char next = direct.FirstOrDefault(to => game.Manifest.Any(b => b.To == to),
            !game.Manual && stops.Length > 0 && direct.Contains(stops[0]) ? stops[0] : direct[0]);
        ChooseTrack();

        // Navigation only changes this draft. Keep the next leg independent of
        // the destinations printed on tickets, including when revisiting a stop.
        void ChooseTrack()
        {
            var rows = Col(5);
            foreach (char id in direct)
            {
                var due = game.Manifest.Where(x => x.To == id).ToArray();
                var hint = due.Length == 0 ? Text($"{game.TrackDistance(game.Station, id)} km", 14, "Muted") :
                    Text($"到站可收 {Num(Shipment.TotalFare(due))} 金币", 14, "Green", true);
                var city = Side("Auto,*,Auto,Auto", 12, new Postcard(id, 72), Text(Station(id), 17, "Ink", true),
                    hint, Text("›", 20, "Green", true));
                var button = Fill(DeskButton(city, () => { next = id; Edit(next); }, "下一站" + Station(id)));
                button.Padding = new Thickness(7, 6, 12, 6);
                rows.Children.Add(button);
            }
            ShowDialogCard($"从{Station(game.Station)}出发", rows,
                Text("每站等你调度，离线后恢复自动运营。", 14, "Muted"),
                icon: "map", focus: "下一站" + Station(next), width: 426, subheader: Text("选择下一站", 15, "Green", true),
                name: "DispatchDialog");
        }

        // Preserve the order of the editor even if the last change was to an earlier field.
        string[] Items(char to) => stock[to].Where(x => selected.ContainsKey((to, x.Kind))).Select(x =>
        {
            var (name, unit) = LoadLabel(x.Kind);
            return $"{name} {selected[(to, x.Kind)]} {unit}";
        }).ToArray();

        string ExtraSummary()
        {
            var stations = selected.Keys.Select(k => k.To).Where(id => id != next).Distinct().ToArray();
            if (stations.Length == 0) return "其他目的地  ›";
            if (stations.Length > 1) return $"另带 {stations.Length} 站订单  ›";
            var items = Items(stations[0]);
            string detail = items.Length > 2 ? $"已选 {items.Length} 项" : string.Join("    ", items);
            return $"另往{Station(stations[0])}    {detail}  ›";
        }

        void OtherOrders()
        {
            var rows = Col(5);
            var choices = new List<Button>();
            foreach (var group in stock.Where(g => g.Key != next))
            {
                char to = group.Key;
                var selection = Items(to);
                var info = Col(3, Text(Station(to), 16, "Ink", true));
                if (selection.Length > 0) info.Children.Add(Text($"已选 {selection.Length} 项", 13, "Green", true));
                var city = Side("Auto,*,Auto", 11, new Postcard(to, 66), info, Text("›", 20, "Green", true));
                var choose = Fill(DeskButton(city, () => Edit(to), "接往" + Station(to) + "的订单"));
                if (selection.Length > 0) Hint(choose, string.Join("\n", selection));
                choose.Padding = new Thickness(7, 6, 10, 7);
                choices.Add(choose);
            }
            if (choices.Count > 5)
                foreach (var pair in choices.Chunk(2)) rows.Children.Add(Side("*,*", 10, pair));
            else rows.Children.AddRange(choices);
            void Back() => Edit(next);
            ShowDialogCard("其他目的地", rows, Link("‹  返回配载", Back, "print"), back: Back, icon: "pin",
                subheader: Para($"先到{Station(next)}，其他客货随车到各自的目的地。"),
                scrollName: "DispatchDestinations", width: 456, name: "DispatchDialog");
        }

        void Edit(char to)
        {
            bool along = to != next;
            // An unfinished edit cannot leak into another destination or the command.
            var draft = new Dictionary<(char To, string Kind), int>(selected);
            var controls = Col(10);
            var message = Text("", 14, "Warm", true);
            var total = Text("", 14, "Ink", true);
            var earnings = Text("", 14, "Green", true);
            var title = Text("", 16, along ? Cream : Deep, true);
            var fields = new Dictionary<string, (TextBox Input, Button Minus, Button Plus, Button Fill, TextBlock Limit)>();
            var limits = new Dictionary<string, int>();
            var confirm = DeskButton(title, Accept, along ? "确认带单" : "手动发车", along ? "action" : "go");
            var otherLabel = Text(along ? "" : ExtraSummary(), 14, "Green", true);
            var other = DeskButton(otherLabel, () => { selected = draft; OtherOrders(); }, "其他目的地");
            var replace = DeskButton(Text("换站", 14, "Green", true), () => { selected = draft; ChooseTrack(); }, "换站");
            var clear = Link("清空选择", () =>
            {
                if (along)
                {
                    foreach (var field in fields.Values) field.Input.Text = "0";
                }
                else { selected.Clear(); Edit(next); }
            }, "print");
            void Back()
            {
                if (along) OtherOrders();
                else ChooseTrack();
            }
            foreach (var (_, kind, available, _) in stock[to])
            {
                if (available == 0 && kind is not ("passenger" or "freight")) continue;
                var (name, unit) = LoadLabel(kind);
                string label = Station(to) + name;
                var input = new TextBox
                {
                    Width = 62, MinHeight = 36, Height = 36, Padding = new Thickness(3, 2),
                    TextAlignment = TextAlignment.Center, MaxLength = 4, FontWeight = FontWeight.Bold,
                    Text = draft.GetValueOrDefault((to, kind)).ToString(Numbers)
                };
                AutomationProperties.SetName(input, label + "数量");
                input.GotFocus += (_, _) => input.SelectAll();
                input.TextChanging += (_, _) => Refresh();
                void Set(int n) => input.Text = Math.Clamp(n, 0, limits[kind]).ToString(Numbers);
                var minus = Step("−", () => Set(draft.GetValueOrDefault((to, kind)) - 1), "减少" + label);
                var plus = Step("+", () => Set(draft.GetValueOrDefault((to, kind)) + 1), "增加" + label);
                var fill = Step("装满", () => Set(limits[kind]), "装满" + label);
                fill.Width = 55;
                var limit = Text("", 13, "Muted");
                fields.Add(kind, (input, minus, plus, fill, limit));
                var caption = Row(8, new Pixel(unit == "人" ? "passenger" : "cargo", 25),
                    Col(1, Text(name, 15, "Ink", true), limit));
                Hint(caption, $"本站有 {available:N0} {unit}去往{Station(to)}，可装量已扣除其他订单占用的空间。");
                controls.Children.Add(Side("*,Auto", 6, caption, Row(5, minus, input, plus, fill)));
            }
            if (fields.Count == 0) controls.Children.Add(Para("本站没有适合当前车厢的订单。"));
            Refresh();

            var main = Col(10, controls);
            if (!along) main.Children.Add(other);
            else main.Children.Add(Para($"下一站是{Station(next)}，这批客货将随车前往{Station(to)}。"));
            var totals = Side("*,Auto", 5, total, earnings);
            var footer = Col(10, new Grid { Children = { totals, message } },
                DialogActions(along ? Link("取消", Back, "print") : clear, confirm, along ? clear : null));
            Control? route = along ? null : Box(Side("Auto,*,Auto", 12, new Postcard(next, 78),
                Col(3, Text("下一站", 13, "Muted"), Text(Station(next), 19, "Ink", true)), replace), "Wash", 9, 4);
            ShowDialogCard(along ? $"带往{Station(to)}" : "本站配载", main, footer, icon: "cargo", back: Back,
                width: 458, subheader: route, name: "DispatchDialog");

            void Refresh()
            {
                string? problem = null;
                foreach (var (kind, field) in fields)
                {
                    draft.Remove((to, kind));
                    if (field.Input.Text is not { Length: > 0 } raw) continue;
                    if (!raw.All(char.IsAsciiDigit) || !int.TryParse(raw, out int n) || n > TrainGame.MaxLoadQuantity)
                        problem = "请输入可装范围内的整数";
                    else if (n > 0) draft[(to, kind)] = n;
                }
                var chosen = Selection();
                foreach (var (id, kind, _, max) in game.LoadOptions(chosen))
                {
                    if (id != to || !fields.TryGetValue(kind, out var field)) continue;
                    int count = draft.GetValueOrDefault((to, kind));
                    var (name, unit) = LoadLabel(kind);
                    if (count > max) problem ??= $"{name}最多可装 {max} {unit}";
                    limits[kind] = max;
                    field.Minus.IsEnabled = count != 0;
                    field.Plus.IsEnabled = count < max;
                    field.Fill.IsEnabled = max > 0 && count != max;
                    field.Limit.Text = $"上限 {max} {unit}";
                }
                var quote = game.PreviewDispatch(next, chosen);
                problem ??= quote.Error;
                confirm.IsEnabled = other.IsEnabled = replace.IsEnabled = problem == null;
                clear.IsEnabled = problem != null || (along ? draft.Keys.Any(x => x.To == to) : draft.Count > 0);
                message.Text = problem;
                total.Text = problem == null ? $"车上合计 {quote.People:N0} 人    {quote.Tons:#,0.#} 吨" : "";
                earnings.Text = problem != null || along ? "" : quote.FirstFare > 0 ? $"下站可收 {Num(quote.FirstFare)} 金币" :
                    quote.People > 0 || quote.Tons > 0 ? "下站无交付" : "";
                title.Text = along ? "确认带单" : draft.Count > 0 ? $"发往{Station(next)}" :
                    game.Manifest.Count == 0 ? "空车发车" : "不加装，继续走";
            }

            TrainLoad[] Selection() => draft.Select(x => new TrainLoad(x.Key.To, x.Key.Kind, x.Value)).ToArray();

            void Accept()
            {
                if (version != sessionVersion || game != Game || !game.Idle)
                {
                    HideDialog();
                    Notify("行程已变化，请重新配载");
                    return;
                }
                if (along) { selected = draft; Edit(next); return; }
                Change(Order("dispatch") with { Station = game.Station, Stops = next.ToString(), Load = Selection() },
                    null, 0, Cue.Boarding);
            }
        }
    }

    private static Button Step(string caption, Action action, string label)
    {
        var button = DeskButton(Text(caption, caption.Length == 1 ? 18 : 14, "Ink", true), action, label, "tile");
        button.Width = 36;
        return button;
    }
}
