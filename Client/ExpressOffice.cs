using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Hola.Train;

internal partial class TrainWindow
{
    private TrainOffice? office;
    private Border? arrivalsBody;
    private DateTimeOffset officeAt;
    private double officeTick;
    private DateTimeOffset StationTime => officeAt.AddSeconds(Math.Max(0, watch.Elapsed.TotalSeconds - officeTick));

    private static bool ValidOffice(TrainOffice? data) => data == null ||
        data is { Home: >= 'A' and <= 'L', Credited: >= 0, Departures: >= 0 and <= Express.DailyDepartures,
            Visits.Length: <= 24 } && (data.Destination == null || data.Destination is
            {
                Peer.Length: > 0 and <= 450, Level: >= 1 and <= 5, Engine: >= 0 and <= 5, Cars.Length: <= TrainGame.MaxSlots,
                Quote: { From: >= 'A' and <= 'L', To: >= 'A' and <= 'L', Fare: >= 0, Hosting: >= 0 }
            } d && d.Cars.All(c => (uint)c < TrainGame.CarTypes.Length)) && data.Visits.All(v => v is
            {
                TripId.Length: 32, From: >= 'A' and <= 'L', To: >= 'A' and <= 'L', Engine: >= 0 and <= 5,
                Passengers: >= 0, Tons: >= 0, Fare: > 0, Hosting: > 0, Partnership: >= 0, Cars.Length: <= TrainGame.MaxSlots
            } && v.Cars.All(c => (uint)c < TrainGame.CarTypes.Length) && v.Departed < v.Arrives &&
            v.Arrives < v.Leaves && v.Leaves < v.Returns && (v.Peer == null && v.Name == null ||
                v.Peer is { Length: > 0 and <= 450 } && !string.IsNullOrWhiteSpace(v.Name)));

    // A replay after reopening has a newer snapshot and the original compact receipt.
    // An initial successful response must also contain the requested station result.
    private static bool ConfirmedVisit(TrainResult result, TrainCommand? command)
    {
        if (command == null || result.Error != null || result.Version > result.ReceiptVersion) return true;
        var data = result.Office;
        return command.Action switch
        {
            "station" => data?.Open == command.Flag,
            "visit" => data?.Destination?.Peer == command.Peer,
            "express" => data?.Visits.Any(t => !t.Inbound && !t.Paid && (t.Peer == null || t.Peer == command.Peer) &&
                t.Fare == command.Quote?.Fare && t.Hosting == command.Quote.Hosting) == true,
            "souvenir" => data?.Visits.Any(t => t.Inbound && t.Special && t.TripId == command.TripId) == true,
            _ => true
        };
    }

    private void RememberOffice(TrainOffice? data, DateTimeOffset now)
    {
        office = data;
        officeAt = now;
        officeTick = watch.Elapsed.TotalSeconds;
        UpdateExpressSign();
        if (data is { Credited: > 0 })
        {
            bool arrived = data.Open && data.Visits.Any(t => t.Inbound && t.Peer != null && !t.Special && now < t.Leaves);
            Notify((arrived ? "好友到站 · 来访可装特产" : "专列收入") + $"  +{data.Credited:#,0} 金币");
        }
    }

    private async void OpenOffice(int? page = null)
    {
        if (account == null || !CanDispatch("好友专列")) return;
        if (cloudBusy) { Notify("正在同步，请稍候"); return; }
        if (office == null) { StationConsent(true); return; }
        var dock = expressButton;
        var dialog = Mask.Children.FirstOrDefault();
        var owner = account;
        var requested = page ?? ExpressNow().Page;
        await RefreshCloudAsync(checkpoint: true);
        if (closed || away || !connected || owner != account) return;
        // A delayed refresh must not replace another dialog or follow the player to a new page.
        if (page == null)
        {
            if (Mask.IsVisible || dock != expressButton || !Rail.IsVisible) return;
            // Prefer an arrival discovered by this refresh. Keep the selected history
            // visible if the last leg completed while we were fetching it.
            int current = ExpressNow().Page;
            if (current == 1 || requested == 0) requested = current;
            if (office?.Open != true && requested == 0) { StationConsent(true); return; }
        }
        else if (!Mask.IsVisible || Mask.Children.FirstOrDefault() != dialog) return;
        OfficePage(requested);
    }

    private void StationConsent(bool opening, int? returnPage = null)
    {
        Action back = returnPage is int page ? () => OfficePage(page) : HideDialog;
#if TRAIN_DEVELOPMENT
        const string invitation = "本机开发服使用模拟好友，无需登录，也不会分享你的资料。首次开放时会有一趟专列到站，可在「来访」里装上返程特产。";
#else
        const string invitation = "把车站开放给同样玩果果号的好友。双方都同意后，可以互看昵称、头像、账号标识、本游戏游玩状态、车站和列车编组。";
#endif
        var intro = opening ? invitation :
            "关闭后，好友无法再向这里发车，你也不能发出新专列。已出发的列车仍会如期返回，已约定的收入照常到账。";
        var body = Col(13, FrameBox(Side("*,Auto", 10,
            Col(5, Text("好友长途专列", 18, Cream, true), Text("往返 3 小时    ·    离线也能运行", 14, Soft)),
            new Vehicle(-1, Game.EngineStage, 110)), "sign", 14),
            Para(intro, 15, "Ink"), Para(opening
                ? "专列按你的编组另行调配，日常线路照常运行。来访可获得接待收入。随时可以关闭车站。"
                : "关闭后双方的来访记录将隐藏对方资料。"));
        ShowDialogCard(opening ? "开放好友车站" : "关闭好友车站", body,
            DialogActions(Link("返回", back), Link(opening ? "同意并开放" : "确认关闭",
                () => SendVisit(Order("station") with { Flag = opening }, 0), "action")),
            icon: "pin", width: 512, back: back, focus: "返回");
    }

    private async void SendVisit(TrainCommand command, int page)
    {
        var dialog = Mask.Children.FirstOrDefault();
        if (!slot.Writable || session == null || !await SubmitAsync(command) || closed) return;
        RefreshWorkspace();
        if (!Mask.IsVisible || Mask.Children.FirstOrDefault() != dialog) return;
        if (command.Action == "express") audio.Play(Cue.Whistle);
        if (command.Action == "station" && !command.Flag) HideDialog();
        else OfficePage(page);
    }

    private static TextBlock FellowName(string name)
    {
        var t = Text(name, 15, "Ink", true);
        t.TextTrimming = TextTrimming.CharacterEllipsis;
        return t;
    }

    private void OfficePage(int page)
    {
        if (office is not { } data || account is not { } owner) { StationConsent(true); return; }
        var entering = page == 1 && arrivalsBody == null;
        var body = new Border { VerticalAlignment = VerticalAlignment.Top };
        var tabs = Choices(["发车", "来访", "行程"], page, i => OfficePage(i));
        tabs.Width = 238;
        var quota = Text($"今日发车  {data.Departures} / {Express.DailyDepartures}", 14, "Muted", true);
        quota.HorizontalAlignment = HorizontalAlignment.Center;
        quota.VerticalAlignment = VerticalAlignment.Center;
        var footer = Col(9, Box(new Border { Height = 1 }, "Edge", 0, 0),
            Side("Auto,*,Auto", 10,
                Row(4, new Pixel("pin", 22), Text(Station(data.Home) + "站", 15, "Ink", true),
                    Link(data.Open ? "关闭车站" : "开放车站", () => StationConsent(!data.Open, page), "print")),
                quota, Row(10, Link("刷新", () => OpenOffice(page), "print"), Link("返回", HideDialog))));
        ShowDialogCard("好友专列", body, footer, icon: "stamp", headerTools: tabs, width: 646,
            fixedHeight: true, maxHeight: 550, focus: new[] { "发车", "来访", "行程" }[page]);
        if (page == 1 && data.Open)
        {
            arrivalsBody = body;
            body.DetachedFromVisualTree += (_, _) => { if (arrivalsBody == body) arrivalsBody = null; };
        }
        if (page == 0 && data.Open)
        {
            _ = LoadFriendsAsync(body, owner, null);
            return;
        }
        var inbound = page == 1;
        var visits = data.Visits.Where(t => t.Inbound == inbound && (page != 0 || !t.Paid)).ToArray();
        if (visits.Length == 0)
        {
            var empty = Col(12, TrainStrip(), Text(inbound ? "还没有好友到站" : "还没有发出专列", 19, "Ink", true),
                Para(!data.Open ? "车站已关闭。重新开放后，就可以和好友互发专列。" :
                    inbound ? "好友到站后就能收到接待费。停靠的半小时里，还能为好友装上当地特产。" :
                    "在发车页选择一位好友，开始第一趟长途旅行。"));
            if (!inbound && data.Open) empty.Children.Add(Link("去发车", () => OfficePage(0), "action"));
            foreach (var child in empty.Children) child.HorizontalAlignment = HorizontalAlignment.Center;
            body.VerticalAlignment = VerticalAlignment.Center;
            body.Child = empty;
            return;
        }

        var now = StationTime;
        if (visits.Length == 1 && (!inbound || visits[0].Peer != null))
        {
            body.VerticalAlignment = VerticalAlignment.Center;
            body.Child = VisitCard(visits[0], page, now, entering: entering);
            return;
        }
        // A paid visitor can still be at the platform. Show the first to leave first.
        var list = Col(12);
        var groups = visits.ToLookup(t => inbound ? t.Peer != null && now < t.Leaves : !t.Paid);
        var current = groups[true].OrderBy(t => t.Leaves).ToArray();
        if (inbound && current.Length > 1)
            list.Children.Add(Text($"正在停靠    {current.Length} 趟", 16, "Ink", true));
        foreach (var trip in current) list.Children.Add(VisitCard(trip, page, now, entering: entering));
        var past = groups[false].ToArray();
        if (past.Length > 0)
        {
            var history = inbound ? "来访记录" : "过往行程";
            var title = Text($"{history}    {past.Length} 趟", 16, "Ink", true);
            Control header = Side("*,Auto", 10, title,
                Text($"已收 {past.Where(t => t.Paid).Sum(VisitIncome):#,0} 金币", 14, "Green", true));
            if (current.Length > 0)
            {
                title.Text += "  ↓";
                var jump = Fill(Btn(header, () =>
                {
                    if (list.FindAncestorOfType<ScrollViewer>() is { } scroll)
                        scroll.Offset = new Vector(0, header.Bounds.Top);
                }, "print", "查看" + history));
                jump.Padding = default;
                jump.MinHeight = 0;
                jump.Height = 24;
                header = jump;
            }
            header.Margin = new Thickness(0, 0, 12, 0);
            list.Children.Add(header);
            foreach (var trip in past) list.Children.Add(VisitCard(trip, page, now, compact: true));
        }
        body.Child = list;
    }

    private async Task LoadFriendsAsync(Border body, TrainAccount owner, string? after)
    {
        using var request = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        void Cancel(object? sender, VisualTreeAttachmentEventArgs args) => request.Cancel();
        body.DetachedFromVisualTree += Cancel;
        body.Child = Text("正在查找开放的好友车站…", 14, "Muted");
        try
        {
            var result = await Cloud.FriendsAsync(owner.Binding, after, request.Token);
            if (request.IsCancellationRequested || owner != account || office == null) return;
            var column = Col(10);
            var active = office.Visits.FirstOrDefault(t => !t.Inbound && !t.Paid);
            var summary = active == null
                ? JourneyFigures("往返时长", Text("3 小时", 19, Cream, true),
                    Game.Seats, (int)Game.Capacity, "预计运费", Express.Fare(Game))
                : JourneyFigures("返回时间", Text(VisitTime(active.Departed, active.Returns), 19, Cream, true),
                    active.Passengers, active.Tons, "预计运费", VisitIncome(active));
            column.Children.Add(FrameBox(Col(0,
                TrainStrip(active?.Engine ?? Game.EngineStage, active?.Cars ?? Game.Cars.ToArray()), summary), "sign", 6));
            var stations = Side("*,Auto", 6, Text("好友车站", 16, "Ink", true), active == null
                ? Text("每天可向每位好友发车一次", 13, "Muted")
                : Link("查看行程", () => OfficePage(2), "print"));
            stations.Margin = new Thickness(0, 0, 12, 0);
            column.Children.Add(stations);
            if (result.Friends.Length == 0)
                column.Children.Add(Para("暂时没有开放车站的好友。你和好友在 Hola Chat 互相发过消息，并都开放车站后，就能在这里发车。"));
            foreach (var f in result.Friends)
            {
                var today = office.Visits.Any(v => !v.Inbound && v.Peer == f.Id &&
                    v.Departed.UtcDateTime.AddHours(8).Date == StationTime.UtcDateTime.AddHours(8).Date);
                var send = Link("查看车站", () => ConfirmVisit(f.Id, f.Name, 0), today ? "tile" : "action");
                column.Children.Add(Box(Side("Auto,*,Auto,Auto", 10, new Pixel(f.Playing ? "passenger" : "pin", 26),
                    Col(3, FellowName(f.Name), Text(today ? "今日已到访" : f.Playing ? "正在玩果果号" : "车站开放中", 13, f.Playing ? "Green" : "Muted")),
                    Link("主页", () => FriendProfile(f.Id), "print"), send), "Page", 10));
            }
            if (after != null) column.Children.Add(Link("回到首页", () => _ = LoadFriendsAsync(body, owner, null)));
            if (result.Next != null) column.Children.Add(Link("下一页", () => _ = LoadFriendsAsync(body, owner, result.Next)));
            body.Child = column;
        }
        catch (TrainConnectionException ex)
        {
            if (!request.IsCancellationRequested && owner == account) body.Child = Para(ex.Message);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        finally { body.DetachedFromVisualTree -= Cancel; }
    }

#if !TRAIN_DEVELOPMENT
    private async void FriendProfile(string id)
    {
        if (account is not { } owner) return;
        try
        {
            if (!await Cloud.OpenProfileAsync(owner.Binding, id, lifetime.Token) && account == owner && !closed)
                Notify("无法打开主页，请核对好友关系和 Hola Chat 版本");
        }
        catch (TrainConnectionException ex) { if (!closed && account == owner) Notify(ex.Message); }
        catch (OperationCanceledException) when (closed) { }
    }

#endif
    private async void ConfirmVisit(string peer, string name, int page)
    {
        if (office is not { Open: true } || !slot.Writable) return;
        var dialog = Mask.Children.FirstOrDefault();
        if (!await SubmitAsync(Order("visit") with { Peer = peer }) || closed || !Mask.IsVisible ||
            Mask.Children.FirstOrDefault() != dialog) return;
        RefreshWorkspace();
        if (office?.Destination is not { } station || station.Peer != peer)
        {
            Notify("未能确认好友车站，请刷新");
            return;
        }
        var quote = station.Quote;
        var city = TrainGame.CityAt(quote.To);
        var order = Order("express") with { Peer = peer, Quote = quote };
        Action back = () => OfficePage(page);
        var revenue = Side("*,*", 10,
            Box(Col(3, Text("我的运费", 13, "Muted"), Text($"+{quote.Fare:#,0} 金币", 17, "Green", true)), "Wash", 12),
            Box(Col(3, Text("好友接待费", 13, "Muted"), Text($"+{quote.Hosting:#,0} 金币", 17, "Green", true)), "Wash", 12));
        var body = Col(12,
            FrameBox(Col(0, JourneyRoute(quote.From, quote.To, "我的车站", name, "好友列车"),
                TrainStrip(station.Engine, station.Cars)), "sign", 6),
            Side("*,Auto", 8, Text($"{station.Level} 级车站    " + (station.Landmark ? city.Landmark + "    ·    " : "") + city.Specialty, 14, "Ink", true),
                Text($"已合作 {station.Completed} 趟", 14, "Muted")),
            Text($"我的专列    {Game.Seats} 名旅客    {Game.Capacity} 吨货物", 14, "Ink", true), revenue,
            Para(station.Unavailable ?? "去程 90 分钟，停靠 30 分钟，返程 1 小时。装上当地特产，运费额外增加 10%。日常线路照常运行。", 13));
        var launch = Link("发出专列", () => SendVisit(order, 2), "action");
        launch.IsEnabled = station.Unavailable == null;
        ShowDialogCard("好友车站", body, DialogActions(Link("返回", back), launch),
            icon: "pin", back: back, width: 540, focus: "返回");
    }

    private static long VisitIncome(TrainVisit t) =>
        t.Inbound ? t.Hosting : t.Fare + (t.Special ? Express.ReturnBonus(t.Fare) : 0);

    private static Control JourneyRoute(char? from, char? to, string origin, string destination, string status)
    {
        static Control End(string owner, char? station, bool right)
        {
            var person = Text(owner, 15, Soft, true);
            person.TextTrimming = TextTrimming.CharacterEllipsis;
            Hint(person, owner);
            var city = Text(station is char id ? Station(id) + "站" : "已隐藏", 21, Cream, true);
            if (right) city.TextAlignment = person.TextAlignment = TextAlignment.Right;
            return Col(2, person, city);
        }

        static Control Line() => new Border { Height = 2, Background = Brush.Parse("#71998B") };
        var direction = Side("*,Auto,*,Auto", 6, Line(), Text(status, 15, Gold, true), Line(), Text("▶", 12, Gold));
        direction.VerticalAlignment = VerticalAlignment.Center;
        var route = Side("*,200,*", 12, End(origin, from, false), direction, End(destination, to, true));
        route.Margin = new Thickness(15, 6, 15, 10);
        return route;
    }

    private static Control JourneyFigures(string timing, TextBlock clock, int passengers, int tons, string payment, long income)
    {
        static Control Figure(string icon, string label, TextBlock value)
        {
            var heading = Row(5, new Pixel(icon, 19), Text(label, 13, Soft));
            heading.HorizontalAlignment = value.HorizontalAlignment = HorizontalAlignment.Center;
            return Col(3, heading, value);
        }
        static Control Rule() => new Border { Width = 1, Height = 32, Background = Brush.Parse("#588579") };
        var figures = Side("1.15*,Auto,*,Auto,*,Auto,1.35*", 4,
            Figure("clock", timing, clock), Rule(),
            Figure("passenger", "旅客", Text($"{passengers} 人", 18, Cream, true)), Rule(),
            Figure("cargo", "货物", Text($"{tons} 吨", 18, Cream, true)), Rule(),
            Figure("coin", payment, Text($"+{income:#,0}", 20, Gold, true)));
        figures.Margin = new Thickness(5, 10, 5, 9);
        return figures;
    }

    private static string VisitTime(DateTimeOffset departed, DateTimeOffset time)
    {
        var local = time.ToLocalTime();
        return (local.Date > departed.ToLocalTime().Date ? "次日 " : "") + $"{local:HH:mm}";
    }

    private static Control VisitSchedule(TrainVisit trip, DateTimeOffset now, ScaleTransform progress)
    {
        Control Stop(string title, DateTimeOffset time)
        {
            bool reached = now >= time;
            var mark = Box(new Border { Width = 10, Height = 10 }, reached ? "Green" : "Edge", 0, 2);
            mark.HorizontalAlignment = HorizontalAlignment.Center;
            var caption = Text($"{title}  {VisitTime(trip.Departed, time)}", 14, reached ? "Green" : "Muted", reached);
            caption.HorizontalAlignment = HorizontalAlignment.Center;
            return Col(5, mark, caption);
        }
        var fill = Box(new Border(), "Green", 0, 0);
        fill.RenderTransformOrigin = RelativePoint.TopLeft;
        fill.RenderTransform = progress;
        var track = Side("*,6*,*", 0, new Border(), Box(fill, "Edge", 0, 0));
        track.Height = 3;
        track.Margin = new Thickness(0, 4, 0, 0);
        track.VerticalAlignment = VerticalAlignment.Top;
        return new Grid { Children = { track, Side("*,*,*,*", 0, Stop("发车", trip.Departed), Stop("到达", trip.Arrives),
            Stop("离站", trip.Leaves), Stop("返回", trip.Returns)) } };
    }

    private Control VisitCard(TrainVisit t, int page, DateTimeOffset now, bool compact = false, bool entering = false)
    {
        bool stopped = now >= t.Arrives && now < t.Leaves;
        bool returning = now >= t.Leaves;
        bool completed = now >= t.Returns && t.Paid;
        var name = t.Name ?? "车站已隐藏";
        var (leg, since, due, timing, label) = now < t.Arrives
            ? (1, t.Departed, t.Arrives, "到达倒计时", t.Inbound ? "正在来访" : "前往好友车站")
            : stopped ? (2, t.Arrives, t.Leaves, "离站倒计时", "到站停靠")
            : (3, t.Leaves, t.Returns, "返回倒计时", now < t.Returns ? "返程中" : completed ? "已返回" : "等待结算");
        var progress = new ScaleTransform();
        var clock = Text("", compact ? 14 : 20, compact ? "Muted" : Cream, true);
        void Tick()
        {
            var left = (due - StationTime).TotalSeconds;
            // The four stops are evenly spaced, but each leg has its own duration.
            progress.ScaleX = (leg - Math.Clamp(left / (due - since).TotalSeconds, 0, 1)) / 3;
            clock.Text = left > 0 ? (compact ? timing + "  " : "") + Clock(left)
                : due < t.Returns ? "即将刷新" : t.Paid ? "已返回" : "结算中";
        }
        Tick();
        if (due > now)
        {
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            timer.Tick += (_, _) =>
            {
                Tick();
                if (StationTime < due || cloudBusy || !connected || away) return;
                timer.Stop();
                OpenOffice(page);
            };
            clock.AttachedToVisualTree += (_, _) => timer.Start();
            clock.DetachedFromVisualTree += (_, _) => timer.Stop();
        }

        var fare = VisitIncome(t);
        var product = t.Peer == null ? "" : TrainGame.CityAt(t.To).Specialty.Split('和')[^1];
        var note = t.Peer == null ? "按原报价结算" :
            t.Special ? product + "已装车  ·  " + (t.Inbound ? "好友运费 +10%" : "运费 +10%") :
            returning ? "已自动配货" : "";
        var actions = Row(8);
        if (t.Peer != null && t.Inbound)
        {
            actions.Children.Add(Link("回访", () => ConfirmVisit(t.Peer, name, page)));
            if (stopped && !t.Special)
                actions.Children.Add(Link("装上返程特产", () => SendVisit(Order("souvenir") with { TripId = t.TripId }, 1), "action"));
        }

        if (compact)
        {
            var date = $"{t.Departed.ToLocalTime():MM-dd HH:mm} 发车";
            var route = t.Peer == null ? date : $"{Station(t.From)} → {Station(t.To)}    ·    {date}";
            var load = t.Peer == null && t.Inbound ? "" : $"{t.Passengers} 人    {t.Tons} 吨    ·    ";
            Control title = FellowName(name);
            if (t.Peer != null || !t.Inbound)
                title = Side("*,Auto", 8, title, ConsistSprite(t.Engine, t.Cars, 158, 22));
            var info = Col(4, title, Text(route, 13, "Muted"), Text(load + note, 13, "Green"));
            var amount = Text((t.Paid ? "已收  " : "预计  ") + $"+{fare:#,0}", 16, "Green", true);
            return Box(Side("*,Auto,Auto", 12, info, Col(4, amount, clock), actions), "Page", 13);
        }

        var origin = t.Inbound ? name : "我的车站";
        var destination = t.Inbound ? "我的车站" : t.Name ?? "好友车站";
        char? to = t.Peer == null ? null : t.To;
        var heading = returning ? JourneyRoute(to, t.From, destination, origin, label)
            : JourneyRoute(t.From, to, origin, destination, label);
        var payment = t.Inbound ? t.Paid ? "已收接待费" : "预计接待费" : t.Paid ? "已收运费" : "预计运费";
        if (completed)
        {
            timing = "发车日期";
            clock.Text = $"{t.Departed.ToLocalTime():M 月 d 日}";
        }
        var ticket = FrameBox(Col(0, heading, TrainStrip(t.Engine, t.Cars, entering && stopped),
            JourneyFigures(timing, clock, t.Passengers, t.Tons, payment, fare)), "sign", 6);
        var badge = Express.Badge(t.Partnership) + (t.Partnership > 1 ? $"  ·  合作第 {t.Partnership} 趟" : "");
        var caption = t.Peer == null ? note : badge + (note.Length > 0 ? "    ·    " + note : "");
        if (!t.Inbound && note.Length == 0)
            actions.Children.Add(Text($"停靠时好友可装上{product}，运费增加 10%", 13, "Muted"));
        var tail = Side("*,Auto", 8, Row(7, new Pixel("stamp", 23), Text(caption, 14, "Green", true)), actions);
        tail.MinHeight = 36;
        return Col(10, ticket, VisitSchedule(t, now, progress), tail);
    }

    private static MiniTrain ConsistSprite(int engine, int[] cars, double width, double height)
    {
        var train = new MiniTrain(engine, cars, new SceneDetails(0, uint.MaxValue, 0));
        var size = train.Fit(width, height);
        train.Width = size.Width;
        train.Height = size.Height;
        return train;
    }

    private Control TrainStrip(int engine = -1, int[]? cars = null, bool visiting = false)
    {
        var track = new Grid
        {
            Width = ExpressPanorama.Span, Height = ExpressPanorama.Depth, ClipToBounds = true,
            Children = { new ExpressPanorama() }
        };
        var scene = new Viewbox { Child = track, Stretch = Stretch.Uniform };
        if (cars == null) return scene;
        var train = ConsistSprite(engine, cars, ExpressPanorama.Span - 50, 53);
        train.HorizontalAlignment = HorizontalAlignment.Center;
        train.VerticalAlignment = VerticalAlignment.Bottom;
        train.Margin = new Thickness(0, 0, 0, ExpressPanorama.Depth - ExpressPanorama.Rail);
        track.Children.Add(train);
        if (visiting && !Profile.ReducedMotion)
        {
            double offset = -(track.Width + train.Width) / 2;
            var move = new TranslateTransform(offset, 0);
            train.RenderTransform = move;
            train.Loaded += (_, _) =>
            {
                var start = watch.Elapsed.TotalSeconds;
                void Arrive(TimeSpan frame)
                {
                    if (!train.IsAttachedToVisualTree()) return;
                    double p = Math.Clamp((watch.Elapsed.TotalSeconds - start) / 1.2, 0, 1);
                    move.X = Profile.ReducedMotion ? 0 : offset * Math.Pow(1 - p, 3);
                    if (p < 1 && !Profile.ReducedMotion) RequestAnimationFrame(Arrive);
                }
                RequestAnimationFrame(Arrive);
            };
        }
        return scene;
    }
}
