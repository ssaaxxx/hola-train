using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Hola.Desktop;

namespace Hola.Train;

internal partial class TrainWindow
{
    private string stops = "";
    private char origin;
    private char? routeStart;
    private bool quickPlan;
    private bool repeat = true;
    private LoadMode strategy;
    private TextBlock? eta, phase;
    private int tripSecond;
    private TrackMeter? line;
    private bool hasDraft;
    private string StateName => Game.AwaitingDispatch ? "等待调度" : Active.Paused ? "暂停中" :
        Game.Idle ? "待发车" : Game.Moving ? "行驶中" : "装卸中";

    private void PreparePlan()
    {
        if (origin == Game.PlanStart && stops.Any(c => c != (routeStart ?? origin))) return;
        if (hasDraft && stops.Any(c => c != (routeStart ?? Game.PlanStart)))
        {
            RebaseRoute();
            return;
        }
        hasDraft = false;
        origin = Game.PlanStart;
        SetQuickStop(Game.DirectStops().First());
    }

    private void EditTicket()
    {
        // Only an explicit ticket selection carries the suggested trip into planning.
        hasDraft = true;
        EditRoute();
    }

    private void SetQuickStop(char next)
    {
        routeStart = null;
        // The introductory loop visits both villages. A manually drawn itinerary
        // keeps all the player's stops when the return leg is toggled.
        stops = repeat && origin == 'C' && next is 'A' or 'B'
            ? (next == 'A' ? "AB" : "BA") : next.ToString();
        quickPlan = true;
    }

    private void SetRepeat(bool loop)
    {
        repeat = loop;
        if (quickPlan) SetQuickStop(stops[0]);
    }

    private Bezel? boardingPass;
    private static readonly string[] DockNames = ["列车", "路线图", "车库", "研究所", "好友专列"];
    private int dockSize;
    private int DockIconSize => (int)Math.Clamp(Root.Bounds.Width / 12.2, 75, 104);

    private void LayoutHome()
    {
        if (dockSize != DockIconSize) ArrangeDock();
        if (boardingPass == null) return;
        const double ticketLimit = 640;
        // Keep the ticket clear of the four fixed-size signs, including padding and gaps.
        int count = DockNames.Length - 1;
        double ticketLeft = 14 + (dockSize + 4) * count + Rail.ColumnSpacing * (count - 1) + 11;
        double available = Root.Bounds.Width - ticketLeft - 16;
        double gap = Math.Max(0, Math.Floor((available - ticketLimit) / 2));
        Rail.Margin = new Thickness(14 + gap, 0, 0, 21);
        boardingPass.Margin = new Thickness(ticketLeft + gap, 0, 16 + gap, 16);
        boardingPass.Width = Math.Clamp(available, 475, ticketLimit);
        boardingPass.HorizontalAlignment = HorizontalAlignment.Right;
    }

    private void ArrangeDock()
    {
        bool home = ShowingTrain;
        Grid.SetRow(View, home ? 0 : 1);
        Grid.SetRowSpan(View, home ? 3 : 1);
        Rail.Children.Clear();
        Rail.HorizontalAlignment = home ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        Rail.Margin = home ? new Thickness(14, 0, 0, 21) : new Thickness(0, 0, 0, 6);
        int first = home ? 1 : 0;
        Rail.ColumnDefinitions = new ColumnDefinitions(string.Join(',', Enumerable.Repeat("Auto", DockNames.Length - first)));
        dockSize = DockIconSize;
        for (int i = first; i < DockNames.Length; i++)
        {
            int page = i;
            var size = home ? dockSize : 53;
            Control icon = i == LandmarkIcon.Friends ? expressSign = new ExpressSign(size) : new LandmarkIcon(i, size);
            var label = Text(DockNames[i], home ? 16 : 15, i == tab ? Deep : Cream, true);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            var sign = FrameBox(label, i == tab ? "coin" : "sign");
            sign.Width = home ? Math.Min(dockSize, 86) : 78;
            sign.Padding = new Thickness(3, 5, 3, 8);
            var landmark = home ? Col(-5, icon, sign) : Row(-3, icon, sign);
            if (!home) landmark.Margin = new Thickness(12, 0, 0, 0);
            var number = Text((i + 1).ToString(Numbers), 14, Gold, true);
            number.HorizontalAlignment = HorizontalAlignment.Center;
            var key = FrameBox(number, "well");
            key.Classes.Add("keycap");
            key.Width = key.Height = 24;
            key.HorizontalAlignment = HorizontalAlignment.Left;
            key.VerticalAlignment = VerticalAlignment.Top;
            key.IsHitTestVisible = false;
            var content = new Grid { Children = { landmark, key } };
            var button = Btn(content, page == LandmarkIcon.Friends ? OpenExpress :
                page == 1 ? BrowseMap : () => Switch(page), "landmark");
            AutomationProperties.SetName(button, DockNames[i]);
            AutomationProperties.SetAcceleratorKey(button, $"Ctrl+{number.Text}");
            button.Padding = new Thickness(2, 2, home ? 2 : 0, 0);
            Grid.SetColumn(button, i - first);
            Rail.Children.Add(button);
            if (i == LandmarkIcon.Friends) expressButton = button;
        }
        UpdateExpressSign();
    }

    private Control Home()
    {
        eta = phase = null;
        line = null;
        boardingPass = null;
        var landscape = new Grid { ClipToBounds = true, Children = { scenery } };
        AddCameraControls(landscape);
        if (cinema) return landscape;

        var goal = ConductorHint() ?? Milestone();
        if (goal != null) landscape.Children.Add(goal);
        boardingPass = FrameBox(Game.AwaitingDispatch ? PlatformTicket() : Game.Idle ? Departure() : Journey(), "pass");
        boardingPass.Padding = new Thickness(17, 12, 16, 15);
        boardingPass.VerticalAlignment = VerticalAlignment.Bottom;
        landscape.Children.Add(boardingPass);
        LayoutHome();
        return landscape;
    }

    private Control? Milestone()
    {
        var next = TrainGame.Cities.FirstOrDefault(c => !Game.Unlocked(c.Id));
        if (next == null) return null;
        var title = Row(7, Text(next.Name, 14, Gold, true), Text($"还差 {Num(next.UnlockKm - Game.Km)} km", 12, Cream));
        var picture = new Postcard(next.Id, 53);
        var goal = Btn(Row(10, picture, Col(5, title, Bar((double)Game.Km / next.UnlockKm, "#9BDA68", 9))),
            () => { BrowseMap(); Landmark(next.Id); }, "ready", "下一座城市    " + next.Name);
        goal.HorizontalAlignment = HorizontalAlignment.Left;
        goal.VerticalAlignment = VerticalAlignment.Top;
        goal.Margin = new Thickness(15, 66, 0, 0);
        return goal;
    }

    private static Grid Pass(Control main, Control stub)
    {
        var seam = new TicketSeam();
        stub.VerticalAlignment = VerticalAlignment.Center;
        var pass = Side("*,8,148", 10, main, seam, stub);
        pass.MinHeight = 110;
        return pass;
    }

    // The station illustration gives up space before the ticket actions do.
    private static Grid IllustratedTicket(Control picture, Control info, int maxWidth)
    {
        var columns = Side("*,*", 14, new Viewbox
        {
            Child = picture, StretchDirection = StretchDirection.DownOnly,
            VerticalAlignment = VerticalAlignment.Center
        }, info);
        columns.ColumnDefinitions[0].MaxWidth = maxWidth;
        columns.ColumnDefinitions[1].MinWidth = 184;
        return columns;
    }

    private Control LoadIcons(int passengers, double freight) =>
        Row(13, Row(4, new Pixel("passenger", 25), Text($"{passengers}/{Game.Seats}", 13, "Ink", true)),
            Row(4, new Pixel("cargo", 25), Text($"{freight:0.#}/{Game.Capacity:0.#} 吨", 13, "Ink", true)));

    private Control Departure()
    {
        PreparePlan();
        var ticket = Game.Preview(stops, repeat, strategy, routeStart);
        char next = ticket.Path[1];
        var destination = Row(6, Text(Station(next), 23, "Green", true), Text("▼", 11, "Green", true));
        Control first = ticket.Finishing ? Text($"先接驳至{Station(ticket.Path[ticket.JoinAt])}", 13, "Muted") :
            ticket.Path.Length == 2 ? Text("到达终点后停车", 13, "Muted") :
            ticket.FirstFare > 0 ? Row(4, Text("到站可收", 13, "Muted"), new Pixel("coin", 18),
                Text(Num(ticket.FirstFare), 15, "Ink", true)) : Text("此站没有交付", 13, "Muted");
        var choose = Btn(destination, () => ChooseStation(ticket), "ink", "选择下一站");
        choose.MinHeight = 31;
        choose.Padding = default;
        choose.HorizontalAlignment = HorizontalAlignment.Left;
        var picture = Btn(new Postcard(next, 144), () => ChooseStation(ticket), "postcard", "选择下一站");
        picture.Padding = default;
        picture.VerticalAlignment = VerticalAlignment.Center;
        var modes = Box(Side("*,*", 0, Mode(true), Mode(false)), "#28756743", 2, 4);
        var route = Row(5, new Pixel("map", 20), Text("规划路线 ›", 14, "Green", true));
        var details = Btn(new Viewbox { Child = route, Height = 21, StretchDirection = StretchDirection.DownOnly }, EditTicket, "ink", "规划路线");
        details.Padding = new Thickness(0, 3);
        details.MinHeight = 29;
        details.HorizontalAlignment = HorizontalAlignment.Left;
        string estimate = EstimateLabel(ticket);
        Hint(details, $"{estimate} {ticket.Km:N0} km，点击地图调整停站顺序");
        var manual = DeskButton(Text("手动调度 ›", 14, "Green", true), DispatchBoard, "手动调度", "ink");
        manual.MinHeight = 29;
        manual.Padding = new Thickness(3, 2);
        Hint(manual, "高级操作，逐站选择方向和客货，可不装车");
        var heading = Row(8, Text(Station(origin), 16, "Muted", true), Text("→", 16, "Muted"), choose);
        var stats = Row(12, first, Text($"{ticket.Path.Length - 1} 站   {Clock(ticket.Seconds)}", 13, "Muted"));
        var info = Col(6, heading, new Viewbox { Child = stats, Height = 20, HorizontalAlignment = HorizontalAlignment.Left,
            StretchDirection = StretchDirection.DownOnly }, Row(10, details, manual));
        var main = IllustratedTicket(picture, info, 144);
        var launch = Btn(Row(10, new Pixel("go", 24), Text("发车", 21, Deep, true)), StartPlan, "go", "发车");
        launch.HorizontalAlignment = HorizontalAlignment.Stretch;
        launch.Height = 44;
        var fare = Row(5, Text(estimate, 13, "Muted"),
            new Pixel("coin", 19), Text(Num(ticket.Fare), 16, "Green", true));
        if (repeat) ToolTip.SetTip(fare, $"后两圈预计每小时 {ticket.Hourly:#,0} 金币");
        var amount = new Viewbox { Child = fare, Height = 22, StretchDirection = StretchDirection.DownOnly };
        return Pass(main, Col(5, modes, amount, launch));

        Button Mode(bool loop)
        {
            var label = loop ? "循环" : "单程";
            var b = Btn(Text(label, 14, repeat == loop ? Cream : "Muted", true), () =>
            {
                if (repeat == loop) return;
                SetRepeat(loop);
                hasDraft = true;
                RefreshWorkspace();
            }, repeat == loop ? "action" : "print", label);
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            b.MinHeight = 30;
            b.Padding = new Thickness(8, 3, 8, 5);
            return b;
        }
    }

    private void ChooseStation(Quote ticket)
    {
        var options = Col(8);
        foreach (char id in Game.DirectStops())
        {
            bool current = id == ticket.Path[1];
            var distance = Text($"{Game.TrackDistance(origin, id)} km", 14, "Green", true);
            distance.HorizontalAlignment = HorizontalAlignment.Right;
            var choice = Fill(Btn(Side("Auto,*,Auto", 14, new Postcard(id, 84),
                Col(4, Text(Station(id), 18, "Ink", true), Text(TrainGame.CityAt(id).Specialty, 14, "Muted")),
                current ? Col(3, Text("已选下一站", 13, "Ink", true), distance) : distance), () =>
                {
                    HideDialog();
                    hasDraft = true;
                    if (current) return;
                    if (quickPlan) SetQuickStop(id);
                    else
                    {
                        // Keep an explicit destination when only its automatic transfer changes.
                        var requested = ticket.JoinAt > 0 ? routeStart + stops : stops;
                        var onward = requested[0] == ticket.Path[1] ? requested[1..] : requested;
                        if (onward.Length >= 64) { Notify("路线已满，请在地图上调整停站"); return; }
                        routeStart = null;
                        stops = onward.StartsWith(id) ? onward : id + onward;
                    }
                    Rebuild();
                }, current ? "on" : "tile", $"先去{Station(id)}"));
            options.Children.Add(choice);
        }
        var heading = Side("*,Auto", 8, Text(EstimateLabel(ticket), 14, "Green", true),
            Text($"{ticket.Km:N0} km    {Clock(ticket.Seconds)}", 13, "Muted", true));
        options.Children.Add(Box(Col(5, heading, StopOrder(ticket.Path)), "Wash", 12, 4));
        var edit = Link("规划路线", () => { HideDialog(); EditTicket(); }, "action");
        edit.MinWidth = 128;
        edit.Height = 40;
        ShowDialogCard("从" + Station(origin) + "出发", options,
            Side("*,Auto", 10, Row(8, Text("预计装载", 13, "Muted"), LoadIcons(ticket.People, ticket.Tons)), edit),
            icon: "pin", focus: "先去" + Station(ticket.Path[1]));
    }

    private Control Journey()
    {
        eta = Text("", 24, "Ink", true);
        phase = Text("", 14, "Muted", true);
        tripSecond = -1;
        line = new TrackMeter(this);
        var title = Row(9, Text(Station(Game.Station), 16, "Muted", true), Text("→", 17, "Muted"),
            Text(Station(Game.Next), 22, "Green", true));
        var mode = Game.Stopping ? "待停车" : Game.PendingRoute != null ? "待换线" : Game.Repeat ? "自动循环" : "自动单程";
        var plan = Game.Manual ? DeskButton(Row(5, new Pixel("map", 21), Text("路线图 ›", 14, "Green", true)), BrowseMap, "查看路线图", "ink") :
            DeskButton(Row(5, new Pixel("map", 21), Text("更改路线 ›", 14, "Green", true)), EditRoute, "更改路线", "ink");
        var header = Side("*,Auto", 8, new Viewbox { Child = title, Height = 32,
            HorizontalAlignment = HorizontalAlignment.Left, StretchDirection = StretchDirection.DownOnly }, plan);
        var load = new Viewbox { Child = LoadIcons(Game.People, Game.Tons), Height = 25,
            StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left };
        var due = Row(5, Text("下站", 13, "Muted"), Price("coin", Game.NextFare), Text("订单 ›", 14, "Green", true));
        var orders = Fill(DeskButton(Side("*,Auto", 6, load, due), Manifest, "查看订单", "ink"));
        orders.Padding = new Thickness(0, 2, 4, 4);
        Hint(orders, "按目的地查看车上的旅客、货物和收益");
        var travel = Col(2, header, line, orders);

        var clock = Row(6, phase, eta);
        clock.HorizontalAlignment = HorizontalAlignment.Center;
        var speed = Text($"{Game.Speed:0.#} km/h", 13, "Muted", true);
        Control status;
        if (Game.Manual || Game.Stopping || Game.PendingCars != null)
            status = Row(8, Text(Game.Manual ? "下站手动" : Game.PendingCars != null ? "待换编" : mode, 13, "Green", true), speed);
        else
        {
            var change = DeskButton(Row(4, Text(mode, 13, "Green", true), Text("▼", 10, "Green"), speed),
                SwitchDispatch, "调度模式", "ink");
            change.Padding = new Thickness(2, 1);
            Hint(change, "切换为每站手动调度");
            status = change;
        }
        status.MinHeight = 22;
        status.HorizontalAlignment = HorizontalAlignment.Center;
        var pause = Active.Paused ? DeskButton(Text("继续运营", 14, Deep, true), Pause, "继续运营", "go")
            : Link("暂停", Pause, "action");
        ToolTip.SetTip(pause, Active.Paused ? "继续运营    P" : "暂停运营    P");
        var stop = Game.Manual ? Link("切回自动", SwitchDispatch, "print") :
            Link(Game.Stopping ? "待停车" : "送完停车", ConfirmStop, "print");
        if (!Game.Manual) ToolTip.SetTip(stop, Game.Stopping ? $"送达后停在{Station(Game.Route[^1])}" : "送完车上的客货后结束行程");
        stop.IsEnabled = !Game.Stopping;
        pause.Padding = stop.Padding = new Thickness(4, 4, 4, 6);
        pause.HorizontalAlignment = stop.HorizontalAlignment = HorizontalAlignment.Stretch;
        var actions = Side("*,*", 3, pause, stop);
        UpdateTrip();
        return Pass(travel, Col(8, new Viewbox { Child = clock, Height = 32, StretchDirection = StretchDirection.DownOnly }, status, actions));
    }

    private sealed class TicketSeam : Control
    {
        private static readonly IBrush Perforation = Brush.Parse("#997D6035");
        public override void Render(DrawingContext context)
        {
            for (int y = 1; y < Bounds.Height - 3; y += 9)
                context.FillRectangle(Perforation, new Rect(3, y, 2, 5));
        }
    }

    private void UpdateTrip()
    {
        if (mini && View.Content is CompanionPanel panel) { panel.Refresh(); return; }
        int seconds = (int)Math.Ceiling(Game.Remaining);
        if (eta is not null && tripSecond != seconds)
        {
            tripSecond = seconds;
            eta.Text = Clock(seconds);
        }
        if (phase is not null)
            phase.Text = Active.Paused ? "已暂停" : Game.Moving ? "距到站" : "装卸中";
        line?.Update(Game.Moving ? Game.Progress : 0);
    }

    private void Pause() => Change(Order("pause") with { Flag = !Active.Paused }, null);

    private void ConfirmStop()
    {
        if (Game.Idle || Game.Stopping) { HideDialog(); return; }
        var trip = (Game.Km, Game.Station, Game.PendingRoute, Game.People, Game.Tons, Active.Paused);
        var finish = Game.FinishPath();
        var destination = Station(finish[^1]);
        var preview = Box(Side("Auto,*", 14, new Postcard(finish[^1], 96),
            Col(5, Text($"停靠在{destination}", 18, "Green", true),
                Text(finish.Length == 1 ? "下一站停车" : $"还需行驶 {finish.Length} 站", 14, "Muted"))), "Wash", 12, 4);
        var details = Col(10, preview, Para(Game.PendingRoute != null
            ? "停止接单，送完车上的客货后停车。已安排的换线将取消。"
            : "停止接单，送完车上的客货后结束本次行程。", 15, "Ink"));
        if (Active.Paused) details.Children.Add(Text("列车仍会暂停，点「继续运营」后出发。", 14, "Green", true));
        ShowDialogCard("送完停车", details, DialogActions(Link("取消", HideDialog, "print"),
            Link("确认停车", Confirm, "action")), icon: "pin", focus: "取消");

        void Confirm()
        {
            // The train keeps running while the player reads the ticket.
            Tick();
            if (Game.Idle || Game.Stopping) { HideDialog(); return; }
            if (trip != (Game.Km, Game.Station, Game.PendingRoute, Game.People, Game.Tons, Active.Paused)
                || finish != Game.FinishPath())
            {
                ConfirmStop();
                Notify("行程有变化，请重新确认停靠站");
                return;
            }
            Change(Order("stop"), $"已安排在{destination}停车");
        }
    }

    private void StartPlan()
    {
        if (Game.PlanStart != origin) { HideDialog(); EditRoute(); Notify("已到站，请确认最新行程"); return; }
        bool idle = Game.Idle;
        Change(Order("route") with { Station = origin, Stops = stops, Flag = repeat, Mode = (int)strategy, Origin = routeStart },
            idle ? null : "新行程已安排，优先送达车上客货", 0, idle ? Cue.Boarding : Cue.None);
    }
    private static string LoadName(LoadMode mode) => mode switch
    {
        LoadMode.Auto => "顺路装载",
        LoadMode.Short => "短途优先",
        LoadMode.Long => "长途优先",
        _ => "分段装载"
    };

    private Control Companion()
    {
        eta = phase = null;
        line = null;
        // Rebuild detaches the scenery, but an arrival must not reset hover, focus or a pending click.
        var panel = View.Content as CompanionPanel ?? new CompanionPanel(this);
        panel.Children.Insert(0, scenery);
        panel.Refresh();
        return panel;
    }
    private void ToggleMini()
    {
        if (!mini)
        {
            previousWindow = WindowChrome.RememberWindow(this);
            Topmost = Profile.TopmostMini;
            MinWidth = 370; MinHeight = 130;
            // Leave room for the Win32 minimum tracking size at 100% as well as higher DPI.
            Width = 510; Height = 186;
        }
        else
        {
            Topmost = false;
            MinWidth = 850; MinHeight = 640;
            WindowChrome.RestoreWindow(this, previousWindow, anchorAtCurrentPosition: true);
        }
        mini = !mini;
        Rail.IsVisible = Grip.IsVisible = !mini;
        Root.RowDefinitions[0].Height = new GridLength(mini ? 0 : 56);
        Root.RowDefinitions[2].Height = new GridLength(mini ? 0 : 70);
        Switch(tab);
    }
}
