using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Hola.Train;

internal partial class TrainWindow
{
    private bool editingRoute, orderExpanded;
    private (long Km, long Version)? reviewingRoute;
    private string? stationNotice;
    private sealed record ClearedPlan(string Stops, char? Start, bool Quick, bool Repeat, bool Expanded);
    private ClearedPlan? clearedPlan;

    private static Control StopOrder(string path, bool destinationsOnly = false, Control? preview = null,
        bool expanded = false, Action<bool>? changed = null, IReadOnlyList<DeliveryReceipt>? arrivals = null)
    {
        if (path.Length <= 5) return Para(Names(path), 15, "Ink");

        int columns = arrivals == null ? 3 : 2;
        var count = destinationsOnly ? $"{Station(path[1])} → … → {Station(path[^1])}    已选 {path.Length - 1} 站" :
            $"共停靠 {path.Length - 1} 次";
        var summary = Text(count, 14, "Muted");
        var caption = Text("展开站序  ▼", 13, "Green", true);
        var list = new ContentControl { IsVisible = false, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        if (preview != null) list.Margin = new Thickness(0, 6, 6, 2);
        void Toggle()
        {
            // Keep names aligned past stop 99 without creating a control per stop.
            if (list.Content == null)
            {
                var lines = new List<Control>();
                for (int column = 0; column < columns; column++)
                {
                    var numbers = new List<string>();
                    var names = new List<string>();
                    var amounts = new List<string>();
                    for (int i = column; i < path.Length; i += columns)
                    {
                        numbers.Add(i == 0 ? "起" : i.ToString("00"));
                        names.Add(Station(path[i]));
                        if (arrivals != null) amounts.Add(i == 0 ? "—" : Num(arrivals[i - 1].Coins));
                    }
                    var index = Para(string.Join("\n", numbers), 14, arrivals == null ? "Green" : "Muted");
                    index.TextAlignment = TextAlignment.Right;
                    var places = Para(string.Join("\n", names), 14, "Ink");
                    if (arrivals == null) lines.Add(Side("30,*", 10, index, places));
                    else
                    {
                        var fares = Para(string.Join("\n", amounts), 14, "Green");
                        fares.Name = "StopAmounts";
                        fares.TextAlignment = TextAlignment.Right;
                        fares.FontWeight = FontWeight.SemiBold;
                        lines.Add(Side("30,*,Auto", 8, index, places, fares));
                    }
                    lines[^1].VerticalAlignment = VerticalAlignment.Top;
                }
                list.Content = arrivals == null ? Side("*,*,*", 5, [.. lines]) :
                    Side("*,1,*", 14, lines[0], Box(new Border(), "Edge", 0, 0), lines[1]);
            }
            list.IsVisible = !list.IsVisible;
            if (preview != null) preview.IsVisible = !list.IsVisible;
            summary.Text = list.IsVisible && arrivals != null ? count + "   ·   到站收入（金币）" : count;
            caption.Text = list.IsVisible ? "收起站序  ▲" : "展开站序  ▼";
            changed?.Invoke(list.IsVisible);
        }
        if (expanded) Toggle();
        var toggle = DeskButton(caption, Toggle, "查看停靠顺序");
        toggle.Padding = new Thickness(3, 0);
        var order = Col(4, Side("*,Auto", 6, summary, toggle), list);
        if (preview != null) order.Children.Add(preview);
        return order;
    }

    private void RebaseRoute()
    {
        clearedPlan = null;
        origin = Game.PlanStart;
        if (stops.Length == 0) return;
        // Keep the requested destinations, not automatic transfers from the previous origin.
        if (routeStart == null) stops = stops.TrimStart(origin);
        quickPlan = false;
        Notify($"起点改为{Station(origin)}，请核对行程");
    }

    private Control RoutePlanner()
    {
        if (stationNotice != null && stationNotice == Feedback.Text) Toast.IsVisible = false;
        stationNotice = null;
        if (reviewingRoute != null && reviewingRoute != (Game.Km, sessionVersion))
        {
            HideDialog();
            Notify("列车行程已变化，请重新预览");
        }
        var focus = Mask.IsVisible ? oldFocus : View.IsKeyboardFocusWithin ? FocusManager?.GetFocusedElement() as Control : null;
        var method = focus?.Classes.Contains(":focus-visible") == true ? NavigationMethod.Tab : NavigationMethod.Unspecified;
        string? key = focus is Button ? AutomationProperties.GetName(focus) : null;
        var arrivals = new List<DeliveryReceipt>();
        var content = RailMap(editingRoute ? DraftQuote(arrivals) : null, arrivals);
        if (editingRoute)
        {
            if (stops.Length == 0 && key is ("清空" or "撤销一站")) key = "恢复站序";
            else if (key == "恢复站序") key = "选择" + Station(origin);
            else if (key == "规划路线") key = "选择" + Station(Game.DirectStops().First());
        }
        else if (key is "返回地图" or "常用线路" or "撤销一站" or "清空" or "恢复站序" or "预览行程" ||
            key?.StartsWith("选择", StringComparison.Ordinal) == true)
            key = "规划路线";
        if (key != null)
            content.Loaded += (_, _) =>
            {
                if (!content.IsAttachedToVisualTree()) return;
                var match = content.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => AutomationProperties.GetName(b) == key);
                if (Mask.IsVisible) oldFocus = match;
                else match?.Focus(method);
            };
        return content;
    }

    private Quote? DraftQuote(List<DeliveryReceipt> arrivals)
    {
        // A clear can be undone only until the player starts a new draft, changes
        // the departure station, switches saves or commits a new journey.
        if (!hasDraft || stops.Length != 0) clearedPlan = null;
        if (!hasDraft)
        {
            orderExpanded = false;
            origin = Game.PlanStart;
            routeStart = null;
            stops = "";
            quickPlan = false;
            if (!Game.Idle)
            {
                strategy = Game.PendingRoute == null ? Game.Mode : Game.PendingMode;
                repeat = Game.PendingRoute == null ? Game.Repeat : Game.PendingRepeat;
            }
            hasDraft = true;
        }
        else if (origin != Game.PlanStart) RebaseRoute();

        var draft = stops.Length == 0 ? null : Game.Preview(stops, repeat, strategy, routeStart, arrivals);
        if (draft == null || draft.Path.Length <= 5) orderExpanded = false;
        return draft;
    }

    private string? StationNotice(char id)
    {
        if (stops.Length >= 64) return "最多安排 64 个目的地";
        if (stops.Length == 0) return id == (routeStart ?? origin) ? Station(id) + "是出发站，请选其他站" : null;
        return id == stops[^1] ? "不能连续选择" + Station(id) : null;
    }

    private void SelectStop(char id)
    {
        if (StationNotice(id) is { } notice) { Notify(stationNotice = notice); return; }
        stops += id;
        quickPlan = false;
        Rebuild();
    }

    private void ShortenRoute(int count)
    {
        if (count == 0)
        {
            clearedPlan = new(stops, routeStart, quickPlan, repeat, orderExpanded);
            routeStart = null;
            orderExpanded = false;
        }
        stops = stops[..count];
        quickPlan = false;
        Rebuild();
    }

    private void RestoreRoute()
    {
        if (clearedPlan is not { } plan) return;
        stops = plan.Stops;
        routeStart = plan.Start;
        quickPlan = plan.Quick && repeat == plan.Repeat;
        orderExpanded = plan.Expanded;
        Rebuild();
    }

    private static Button DeskButton(Control content, Action click, string label, string style = "print")
    {
        var button = Btn(content, click, style);
        AutomationProperties.SetName(button, label);
        button.Padding = new Thickness(4, 2, 4, 4);
        return button;
    }

    private Control RouteBar(Quote? draft)
    {
        var back = DeskButton(Text("‹  返回地图", 14, "Green", true), BrowseMap, "返回地图");
        var saved = DeskButton(Row(5, new Pixel("journal", 20), Text("常用线路", 14, "Green", true)), Favorites, "常用线路");
        var actions = Row(6);
        var summary = new Border { Name = "DraftSummary", MinHeight = 45 };
        string heading;
        if (draft == null)
        {
            heading = Game.Idle ? $"从{Station(origin)}出发" : $"到达{Station(origin)}后改线";
            var hint = clearedPlan == null ? "点站牌加站，悬停可预估收益" : "已清空，可重新选站或恢复站序";
            summary.Child = Col(3, Text(heading, 16, "Ink", true), Text(hint, 13, "Muted"));
            actions.Children.Add(clearedPlan == null ? Text("右键可查看城市详情", 14, "Muted") :
                Link("恢复站序", RestoreRoute, "action"));
        }
        else
        {
            string requested = (routeStart ?? origin) + stops;
            heading = requested.Length <= 5 ? Names(requested) :
                $"{Station(requested[0])} → … → {Station(requested[^2])} → {Station(requested[^1])}";
            var context = routeStart is char start && start != origin ? $"从{Station(origin)}接驳" :
                !Game.Idle ? "到站后改线" : $"已选 {stops.Length} 站";
            // A five-station name fits the whole row even on the smallest map.
            Control route = requested.Length == 5 ? Text(heading, 15, "Ink", true)
                : Side("*,Auto", 8, Text(heading, 16, "Ink", true), Text(context, 13, "Muted"));
            summary.Child = Col(3, route, DraftEarnings(draft));
            if (draft.Error == null)
                Hint(summary, $"{EstimateLabel(draft)}  {draft.Fare:#,0.##} 金币\n" +
                    (repeat ? $"第 2、3 圈预计每小时 {decimal.Round(draft.Hourly):#,0} 金币\n" : "") +
                    $"已选 {stops.Length} 站    {draft.Km:N0} km    用时 {Clock(draft.Seconds)}");
            var undo = DeskButton(Text("撤销", 14, "Green", true), () => ShortenRoute(stops.Length - 1), "撤销一站");
            Hint(undo, "撤销最后一个目的地 " + Station(stops[^1]));
            var preview = DeskButton(Text("预览行程  ›", 16, Deep, true), () => ReviewRoute(), "预览行程", "go");
            preview.Padding = new Thickness(16, 8, 16, 10);
            actions.Children.AddRange([undo, Link("清空", () => ShortenRoute(0), "print"), preview]);
        }
        AutomationProperties.SetName(summary, heading);
        // Keep preview at the outer edge, clear of the launch button on a second click.
        var content = Side("Auto,1,*,Auto", 12, Row(6, back, saved), Box(new Panel(), "Edge", 0, 0), summary, actions);
        var dock = FrameBox(content, "pass");
        dock.Padding = new Thickness(12, 11, 12, 14);
        dock.MaxWidth = 846;
        return dock;
    }

    private Control DraftEarnings(Quote quote)
    {
        if (quote.Error != null) return Text(quote.Error, 14, "Warm", true);
        var fare = Row(5, new Pixel("coin", 19), Text(EstimateLabel(quote), 13, "Green", true),
            Text(Num(quote.Fare), 16, "Green", true));
        var rate = repeat ? $"后续约 {Num(decimal.Round(quote.Hourly))} 金币/时" : $"{quote.Km:N0} km";
        var info = Row(13, fare, Text(rate, 13, "Muted"),
            Row(4, new Pixel("clock", 17), Text(Clock(quote.Seconds), 13, "Muted")));
        return new Viewbox { Child = info, Height = 21, StretchDirection = StretchDirection.DownOnly,
            HorizontalAlignment = HorizontalAlignment.Left };
    }

    // Forecast includes any one-time travel before joining the new route.
    private bool Connecting(Quote quote) => quote.Finishing && routeStart != null && routeStart != origin;

    private string EstimateLabel(Quote quote)
    {
        if (!quote.Finishing) return repeat ? "首圈预计" : "全程预计";
        if (Connecting(quote)) return repeat ? "接驳及首圈" : "全程含接驳";
        return repeat ? "原单及首圈" : "全程含原单";
    }

    private void ReviewRoute(string? focus = null)
    {
        var arrivals = new List<DeliveryReceipt>();
        var quote = Game.Preview(stops, repeat, strategy, routeStart, arrivals);
        if (quote.Error != null)
        {
            HideDialog();
            Notify(quote.Error);
            return;
        }
        var mode = Choices(["循环", "单程"], repeat ? 0 : 1, i =>
        {
            SetRepeat(i == 0);
            Rebuild();
            ReviewRoute(i == 0 ? "循环" : "单程");
        });
        var loads = DeskButton(Row(7, Text(LoadName(strategy), 14, "Ink", true), Text("▼", 11, "Muted")),
            ChooseLoad, "装载策略", "tile");
        loads.HorizontalAlignment = HorizontalAlignment.Stretch;
        var distance = Row(6, new Pixel("map", 21), Text($"{quote.Km:N0} km", 15, "Ink", true));
        var duration = Row(6, new Pixel("clock", 20), Text(Clock(quote.Seconds), 15, "Ink", true));
        var fare = Row(8, Text(EstimateLabel(quote), 14, "Green", true), Price("coin", quote.Fare, "Green", 17));
        var hourly = Text(repeat ? $"第 2、3 圈约 {Num(decimal.Round(quote.Hourly))} 金币/时" : "", 14, "Muted");
        var summary = Col(7, Side("Auto,*,Auto", 18, distance, duration, fare),
            Side("*,Auto", 8, PreviewLoad(quote), hourly));
        string action = Game.Idle ? "确认发车" : "安排换线";
        var launch = Btn(Row(8, new Pixel("go", 22), Text(action, 17, Deep, true)),
            () => { if (ReviewCurrent()) StartPlan(); }, "go", action);
        var save = DeskButton(Row(6, new Pixel("journal", 21), Text("保存线路", 14, "Green", true)),
            () => { if (ReviewCurrent()) KeepPlan(); }, "保存线路");
        var footer = Col(12, Side("*,164", 10, mode, loads), summary, DialogActions(save, launch));
        ShowDialogCard(Game.Idle ? "行程预览" : "改线预览", RouteSheet(quote, arrivals), footer,
            icon: "map", focus: focus, scrollName: "Itinerary");
        reviewingRoute = (Game.Km, sessionVersion);
    }

    private Control PreviewLoad(Quote quote)
    {
        Control load;
        if (quote.LoadedCarMask == 0)
            load = Text("全程空载，可调整线路或编组", 14, "Warm", true);
        else if (quote.Finishing)
            load = Text(Connecting(quote) ? $"仅本次接驳至{Station(quote.Path[quote.JoinAt])}" : "先送完车上客货，再换线", 14, "Muted");
        else
        {
            var first = Row(8, Text(quote.People == 0 && quote.Tons == 0 ? "首段空载" : "首段装载", 14, "Muted"));
            if (quote.People > 0) first.Children.Add(Row(3, new Pixel("passenger", 21), Text($"{quote.People} 人")));
            if (quote.Tons > 0) first.Children.Add(Row(3, new Pixel("cargo", 21), Text($"{quote.Tons:0.#} 吨")));
            load = first;
        }
        load.MinHeight = 21;
        return load;
    }

    private bool ReviewCurrent()
    {
        // Arrival or a cloud refresh invalidates the estimate, even if the next station repeats.
        Tick();
        return reviewingRoute == (Game.Km, sessionVersion) && Game.PlanStart == origin;
    }

    private Control RouteSheet(Quote quote, IReadOnlyList<DeliveryReceipt> arrivals)
    {
        string path = quote.Path;
        var rows = Col(0);
        // Keep the mode buttons in place when a return trip changes the stop count.
        const int sheetHeight = 160;
        bool compact = path.Length > 5;
        int height = compact ? 40 : sheetHeight / path.Length;
        int pictureWidth = path.Length switch { 2 => 90, 3 => 66, 5 => 36, _ => 48 };
        int previous = -1;
        Stop(0);
        if (compact)
        {
            // Prefer a requested destination over a transfer or the one-time approach.
            int destination = path.IndexOf(stops[0], quote.JoinAt + 1);
            Stop(destination > 0 && destination < path.Length - 1 ? destination : 1);
        }
        else
        {
            for (int i = 1; i < path.Length - 1; i++) Stop(i);
        }
        Stop(path.Length - 1);
        var body = compact ? StopOrder(path, preview: rows, expanded: orderExpanded,
            changed: v => orderExpanded = v, arrivals: arrivals) : rows;
        body.MinHeight = sheetHeight;
        var sheet = Box(body, "Wash", 8, 4);
        AutomationProperties.SetName(sheet, compact ? $"共停靠 {path.Length - 1} 次" : Names(path));
        return sheet;

        void Stop(int i)
        {
            bool start = i == 0;
            bool last = i == path.Length - 1;
            var number = Text(start ? "起" : last ? repeat ? "回" : "终" : i.ToString(), i >= 100 ? 11 : 12, start ? Deep : Cream, true);
            number.HorizontalAlignment = HorizontalAlignment.Center;
            var stamp = Box(number, start ? Gold : "#357657", 0, 4);
            stamp.Width = stamp.Height = 24;
            stamp.VerticalAlignment = VerticalAlignment.Center;
            var node = new Grid { Width = 30, Height = height };
            node.Children.Add(new Border { Width = 3, Background = Brush.Parse("#819D7B"),
                Margin = new Thickness(0, start ? height / 2 : 0, 0, last ? height / 2 : 0) });
            node.Children.Add(stamp);
            int skipped = i - previous - 1;
            string caption = start ? Game.Idle ? "出发站" : quote.Finishing ? "下一站" : "到站后改线" :
                skipped > 0 ? $"途经 {skipped} 站" : $"{Game.TrackDistance(path[i - 1], path[i])} km";
            Control amount = start ? Text("到站收入", 13, "Muted") :
                Price("coin", arrivals[i - 1].Coins, arrivals[i - 1].MoneyTicks > 0 ? "Green" : "Muted");
            amount.HorizontalAlignment = HorizontalAlignment.Right;
            rows.Children.Add(Side("Auto,Auto,*,Auto,110", 10, node, new Postcard(path[i], pictureWidth),
                Text(Station(path[i]), 16, "Ink", true), Text(caption, 14, "Muted"), amount));
            previous = i;
        }
    }

    private void ChooseLoad()
    {
        var list = Col(5);
        foreach (var mode in Enum.GetValues<LoadMode>())
        {
            var hint = mode switch
            {
                LoadMode.Short => "先接计费里程短的订单，沿途绕行不计入票价。",
                LoadMode.Long => "先接计费里程长的订单，余位再留给短途客货。",
                LoadMode.Split => "先给各站均分空位，再按停靠顺序补满。",
                _ => "按停靠顺序接单，跳过绕路太远的订单。"
            };
            bool active = mode == strategy;
            var line = Side("*,Auto", 8, Col(4, Text(LoadName(mode), 16, "Ink", true), Text(hint, 14, "Muted")),
                Text(active ? "✓" : "", 18, "Green", true));
            var option = Fill(DeskButton(line, () =>
            {
                if (!ReviewCurrent()) return;
                strategy = mode;
                Rebuild();
                ReviewRoute("装载策略");
            }, LoadName(mode), active ? "on" : "print"));
            option.Padding = new Thickness(14, 12);
            list.Children.Add(option);
        }
        void Back() => ReviewRoute("装载策略");
        // Keep a second click in the gap between saving and confirming the trip.
        var back = DeskButton(Text("‹  返回预览", 14, "Green", true), Back, "返回预览");
        back.HorizontalAlignment = HorizontalAlignment.Center;
        ShowDialogCard("装载策略", list, back,
            icon: "cargo", focus: LoadName(strategy), back: Back);
        reviewingRoute = (Game.Km, sessionVersion);
    }

    private void Landmark(char id, Action? returnToBook = null)
    {
        var c = TrainGame.CityAt(id);
        var done = Game.Landmarks.Contains(id);
        var info = Col(7, Text(c.Landmark, 20, "Ink", true), Text(c.Specialty, 14, "Muted"));
        if (Game.Unlocked(id))
        {
            var board = DeskButton(Row(6, new Pixel("cargo", 21), Text("查看本站客货  ›", 14, "Green", true)),
                () => StationBoard(id, () => Landmark(id, returnToBook)), "查看本站客货", "ink");
            board.HorizontalAlignment = HorizontalAlignment.Left;
            board.Padding = new Thickness(0, 2);
            board.MinHeight = 28;
            info.Children.Add(board);
        }
        else info.Children.Add(Row(12, Row(4, new Pixel("passenger", 21), Text($"客源 {c.Passengers} 级", 14, "Green", true)),
            Row(4, new Pixel("cargo", 21), Text($"货源 {c.Freight} 级", 14, "Green", true))));
        var cover = Side("Auto,*,Auto", 16, new Postcard(id, 144), info, done ? new CityMedallion(id, 96) : new Panel());
        var body = Col(16, cover);
        Control footer;
        if (!Game.Unlocked(id))
        {
            // A station opens on mileage alone. Construction has its own cost later.
            body.Children.Add(Col(7, Side("*,Auto", 6, Text("累计里程", 15, "Green", true),
                Text($"{Game.Km:N0} / {c.UnlockKm:N0} km", 14, "Muted")), Bar((double)Game.Km / c.UnlockKm, height: 11)));
            footer = Box(Row(8, new Pixel("lock", 20), Text($"再行驶 {c.UnlockKm - Game.Km:N0} km 即可停靠{c.Name}", 15, "Ink", true)), "Wash", 12);
        }
        else
        {
            int level = Game.CityLevel(id);
            int top = TrainGame.CityThresholds.Length + 1;
            double prosperity = Game.Prosperity[id - 'A'];
            var rank = Text($"繁荣 {level} 级", 15, "Green", true);
            if (level < top)
            {
                int goal = TrainGame.CityThresholds[level - 1];
                var progress = Text($"{Math.Floor(prosperity):N0} / {goal:N0}", 14, "Muted");
                body.Children.Add(Col(7, Side("*,Auto", 5, rank, progress), Bar(prosperity / goal, height: 11),
                    Text("送达本站时，旅客每人提供 1 点基础繁荣，货物每吨 2 点。", 14, "Muted")));
            }
            else
            {
                body.Children.Add(Side("*,Auto", 6, rank, Text($"已满级    累计 {prosperity:N0} 点", 14, "Muted")));
            }
            var cost = TrainGame.LandmarkCost;
            if (done)
                footer = Box(Row(8, new Pixel("journal", 22), Text("地标已落成，旅行册已换上专属图章", 14, "Green", true)), "Wash", 12);
            else if (level == top && Game.Coins >= cost)
                footer = Link($"建造地标    {Num(cost)} 金币", () => Change(Order("landmark") with { Station = id },
                    c.Landmark + "已落成", cue: Cue.Upgrade), "action");
            else
            {
                string message = level < top ? $"繁荣达到 {top} 级可建造" : $"还差 {Num(cost - Game.Coins)} 金币";
                footer = Box(Side("*,Auto", 6, Text(message, 14, "Ink", true),
                    Row(6, Text("建造费", 14, "Muted"), Price("coin", cost))), "Wash", 12);
            }
        }
        footer.HorizontalAlignment = HorizontalAlignment.Stretch;
        if (returnToBook != null) footer = Col(8, footer, Link("返回旅行册", returnToBook, "print"));
        ShowDialogCard(c.Name + "地标", body, footer, icon: "pin", back: returnToBook);
    }

    private void KeepPlan()
    {
        Change(Order("favorite") with { Origin = routeStart ?? origin, Stops = stops, Flag = repeat, Mode = (int)strategy },
            "已保存到常用线路");
    }

    private void OpenTour(char origin, string stops, bool repeat, LoadMode mode)
    {
        if (Game.Manual) { Notify("切回自动调度后可使用预设线路"); return; }
        if (Game.RouteError(stops, mode, origin) is string why) { Notify(why); return; }
        this.origin = Game.PlanStart;
        routeStart = origin;
        this.stops = stops;
        this.repeat = repeat;
        strategy = mode;
        quickPlan = orderExpanded = false;
        hasDraft = true;
        HideDialog();
        EditRoute();
    }

    private void Favorites()
    {
        var list = Col(10);
        foreach (var r in Active.Favorites)
        {
            var button = Link("使用", () => OpenTour(r.Start, r.Stops, r.Repeat, r.Mode), "action");
            var actions = Row(8, button, Link("移除", () => ConfirmRemoval(r)));
            list.Children.Add(Box(SavedRoute(r, actions), "Page", 12, 4));
        }
        if (list.Children.Count == 0)
            list.Children.Add(Row(14, new Conductor(64), Col(6, Text("还没有常用线路", 17, "Ink", true),
                Text("选好车站后，在「预览行程」里点「保存线路」。", 14, "Muted"))));
        else
            list.Children.Add(Text("使用后可继续选站，确认行程后才生效。", 14, "Muted"));
        ShowDialogCard($"常用线路    {Active.Favorites.Count} / 3", list, icon: "journal");
    }

    private static Control SavedRoute(Itinerary route, Control? actions = null)
    {
        var summary = Col(4, Text($"从{Station(route.Start)}出发", 16, "Ink", true),
            Text((route.Repeat ? "循环" : "单程") + "    " + LoadName(route.Mode), 14, "Muted"));
        var head = Side("Auto,*,Auto", 12, new Postcard(route.Start, 72), summary, actions ?? new Panel());
        return Col(8, head, StopOrder(route.Start + route.Stops, destinationsOnly: true));
    }

    private void ConfirmRemoval(Itinerary route)
    {
        void Remove()
        {
            int index = Active.Favorites.IndexOf(route);
            if (index < 0) { Favorites(); Notify("这条线路已移除"); return; }
            Change(Order("forget", index), "已移除常用线路");
        }
        // Keep the destructive action clear of the original button on a double click.
        var actions = Row(20, Link("确认移除", Remove), Link("取消", Favorites));
        actions.HorizontalAlignment = HorizontalAlignment.Right;
        ShowDialogCard("移除常用线路？", Col(10, SavedRoute(route),
                Para("只从常用线路中移除，不影响当前行程。")),
            actions, icon: "journal", focus: "取消", back: Favorites);
    }
}
