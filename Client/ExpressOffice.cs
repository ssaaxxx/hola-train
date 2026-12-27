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
        var body = new Border { VerticalAlignment = VerticalAlignment.Top };
        var tabs = Choices(["发车", "来访", "行程"], page, i => OfficePage(i));
        tabs.Width = 205;
        var heading = Side("Auto,*,Auto", 10, new Pixel("pin", 26),
            Text(Station(data.Home) + (data.Open ? "站" : "站 · 已关闭"), 16, Cream, true),
            Text($"今日发车  {data.Departures} / {Express.DailyDepartures}", 15, Gold, true));
        var footer = Side("Auto,*,Auto", 10,
            Link(data.Open ? "关闭车站" : "开放车站", () => StationConsent(!data.Open, page), "print"),
            Link("刷新", () => OpenOffice(page), "print"), Link("返回", HideDialog));
        ShowDialogCard("好友专列", body, footer, icon: "stamp", headerTools: tabs, width: 596,
            subheader: FrameBox(heading, "sign", 12), fixedHeight: true, maxHeight: 498,
            focus: new[] { "发车", "来访", "行程" }[page]);
        if (page == 1 && data.Open)
        {
            arrivalsBody = body;
            body.DetachedFromVisualTree += (_, _) => { if (arrivalsBody == body) arrivalsBody = null; };
        }
        var active = data.Visits.FirstOrDefault(t => !t.Inbound && !t.Paid);
        if (page == 0 && data.Open)
        {
            _ = LoadFriendsAsync(body, owner, null);
            return;
        }
        if (page == 0 && active == null)
        {
            body.Child = Para("车站已关闭。重新开放后可以选择好友发车。");
            return;
        }
        var list = Col(10);
        var visits = page == 0 ? new[] { active! } : data.Visits.Where(t => t.Inbound == (page == 1)).ToArray();
        if (visits.Length > 0)
        {
            long collected = visits.Where(t => t.Paid).Sum(VisitIncome);
            list.Children.Add(Side("*,Auto", 10, Text($"最近 {visits.Length} 趟" + (page == 1 ? "来访" : "专列"), 14, "Muted"),
                Text($"已收 {collected:#,0} 金币", 14, "Green", true)));
        }
        if (visits.Length == 0)
            list.Children.Add(Box(Col(9, new Pixel("stamp", 42), Text(page == 1 ? "还没有好友到站" : "还没有发出专列", 17, "Ink", true),
                Para(page == 1 ? "好友到站后自动获得接待费。停靠的半小时内还可以装上返程特产。" : "选择一位好友，开启第一次长途旅行。")), "Wash", 18));
        foreach (var t in visits) list.Children.Add(VisitCard(t, page));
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
            var column = Col(9);
            var quote = Express.Fare(Game);
            var busy = office.Visits.Any(t => !t.Inbound && !t.Paid);
            column.Children.Add(Box(Col(6, Side("*,Auto", 10, Text(busy ? "专列运行中" : "往返 3 小时", 16, "Ink", true),
                Text(busy ? "在行程中查看进度" : $"预计收入  {quote:#,0} 金币", 16, "Green", true)),
                Para($"旅客 {Game.Seats} 人    货物 {Game.Capacity} 吨    ·    每位好友每天可到访一次", 13)), "Wash", 12));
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
        var sign = FrameBox(Col(6, Side("*,Auto", 8,
            Text($"{Station(quote.From)}   →   {city.Name}", 18, Cream, true),
            Text($"{station.Level} 级车站", 14, Gold, true)),
            Text((station.Landmark ? city.Landmark + "    ·    " : "") + city.Specialty +
                $"    ·    已合作 {station.Completed} 趟", 13, Soft)), "sign", 14);
        var revenue = Side("*,*", 10,
            Box(Col(3, Text("我的运费", 13, "Muted"), Text($"+{quote.Fare:#,0} 金币", 17, "Green", true)), "Wash", 12),
            Box(Col(3, Text("好友接待费", 13, "Muted"), Text($"+{quote.Hosting:#,0} 金币", 17, "Green", true)), "Wash", 12));
        var body = Col(10, sign, Side("*,Auto", 8, FellowName(name), Text("好友列车", 13, "Muted")),
            TrainStrip(station.Engine, station.Cars, station.Completed, false),
            Text($"我的专列    {Game.Seats} 名旅客    {Game.Capacity} 吨货物", 14, "Ink", true), revenue,
            Para(station.Unavailable ?? "去程 90 分钟，停靠 30 分钟，返程 1 小时。装上当地特产，运费额外增加 10%。日常线路照常运行。", 13));
        var launch = Link("发出专列", () => SendVisit(order, 2), "action");
        launch.IsEnabled = station.Unavailable == null;
        ShowDialogCard("好友车站", body, DialogActions(Link("返回", back), launch),
            icon: "pin", back: back, width: 540, focus: "返回");
    }

    private static long VisitIncome(TrainVisit t) =>
        t.Inbound ? t.Hosting : t.Fare + (t.Special ? Express.ReturnBonus(t.Fare) : 0);

    private Control VisitCard(TrainVisit t, int page)
    {
        var now = StationTime;
        bool stopped = now >= t.Arrives && now < t.Leaves;
        var label = now < t.Arrives ? "前往好友车站" : stopped ? "到站停靠" : now < t.Returns ? "返程中" : "已返程";
        var name = t.Name ?? "车站已隐藏";
        var fare = VisitIncome(t);
        var title = Side("*,Auto", 10, FellowName(name),
            Text((t.Paid ? "已入账  +" : "预计  +") + $"{fare:#,0}", 16, "Green", true));
        var card = Col(8, title);
        if (t.Peer != null || !t.Inbound)
        {
            card.Children.Add(TrainStrip(t.Engine, t.Cars, t.Partnership, t.Inbound && stopped));
            var caption = t.Peer == null ? label : $"{Station(t.From)} → {Station(t.To)}    ·    {label}";
            card.Children.Add(Side("*,Auto", 8, Text(caption, 14, "Ink", true),
                Text($"{t.Passengers} 人  {t.Tons} 吨", 13, "Muted")));
        }
        var due = now < t.Arrives ? t.Arrives : stopped ? t.Leaves : t.Returns;
        var note = t.Special && t.Peer != null ? TrainGame.CityAt(t.To).Specialty.Split('和')[^1] + "已装车  ·  返程 +10%" :
            t.Peer != null && now >= t.Leaves ? "已自动配货  ·  " + Express.Badge(t.Partnership) :
            t.Peer != null ? Express.Badge(t.Partnership) + $"  ·  合作第 {t.Partnership} 趟" : "按原报价结算";
        var clockLabel = Text("", 13, "Muted");
        card.Children.Add(Side("*,Auto", 8, Text(note, 13, "Green"), clockLabel));
        void Tick()
        {
            var left = (due - StationTime).TotalSeconds;
            clockLabel.Text = left > 0 ? Clock(left) + " 后" + (due == t.Arrives ? "到达" : due == t.Leaves ? "离站" : "返回")
                : $"{t.Departed.ToLocalTime():MM-dd HH:mm} 发车";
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
            clockLabel.AttachedToVisualTree += (_, _) => timer.Start();
            clockLabel.DetachedFromVisualTree += (_, _) => timer.Stop();
        }
        if (t.Peer != null && t.Inbound)
        {
            var actions = Row(8, Link("回访", () => ConfirmVisit(t.Peer, name, page)));
            if (stopped && !t.Special)
                actions.Children.Add(Link("装上返程特产", () => SendVisit(Order("souvenir") with { TripId = t.TripId }, 1), "action"));
            card.Children.Add(actions);
        }
        return Box(card, t.Paid ? "Page" : "Wash", 13);
    }

    private Control TrainStrip(int engine, int[] cars, int partnership, bool visiting)
    {
        var train = Row(0, new Vehicle(-1, engine, 72));
        foreach (var car in cars.Take(6)) train.Children.Add(new Vehicle(car, 0, 53));
        if (cars.Length > 6) train.Children.Add(Text($" +{cars.Length - 6}", 13, partnership >= 2 ? Deep : "Muted"));
        var siding = Box(train, partnership switch { >= 10 => "#F7D881", >= 5 => "#CDDCE4", >= 2 => "#C3E0BE", _ => "Paper" }, 6, 4);
        siding.ClipToBounds = true;
        if (visiting && !Profile.ReducedMotion)
        {
            var move = new TranslateTransform();
            train.RenderTransform = move;
            train.Loaded += (_, _) =>
            {
                var start = watch.Elapsed.TotalSeconds;
                void Arrive(TimeSpan frame)
                {
                    if (!train.IsAttachedToVisualTree()) return;
                    double p = Math.Clamp((watch.Elapsed.TotalSeconds - start) / 1.2, 0, 1);
                    move.X = Profile.ReducedMotion ? 0 : train.Bounds.Width * Math.Pow(1 - p, 3);
                    if (p < 1 && !Profile.ReducedMotion) RequestAnimationFrame(Arrive);
                }
                move.X = train.Bounds.Width;
                RequestAnimationFrame(Arrive);
            };
        }
        return siding;
    }
}
