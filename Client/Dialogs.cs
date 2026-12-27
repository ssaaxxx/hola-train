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
    private static readonly IBrush StationShade = Brush.Parse("#290E2522");
    private readonly IBrush? dialogShade;
    private bool viewingOrders;
    private Action? dialogBack;

    private static Grid DialogActions(Button back, Button primary, Button? alternative = null)
    {
        back.MinWidth = 78;
        primary.MinWidth = alternative == null ? 166 : 132;
        if (alternative != null) alternative.Height = 40;
        back.Height = primary.Height = 40;
        back.HorizontalAlignment = HorizontalAlignment.Left;
        return Side("*,Auto", 10, back, alternative == null ? primary : Row(9, alternative, primary));
    }

    private void ShowDialogCard(string title, Control body, Control? footer = null, bool dismissible = true,
        string? icon = null, string? focus = null, Action? back = null, string? scrollName = null,
        Control? subheader = null, Control? headerTools = null, double width = 500, string? name = null,
        bool fixedHeight = false, double maxHeight = 570)
    {
        cancelYardDrag?.Invoke();
        dialogBack = back;
        reviewingRoute = null;
        var boarding = session == null && slot.Writable;
        Mask.Background = boarding ? StationShade : dialogShade;
        Grip.ZIndex = boarding ? 1 : 0;
        var opening = !Mask.IsVisible;
        if (opening)
        {
            oldFocus = FocusManager?.GetFocusedElement() as Control;
            if (!saveFailed) Toast.IsVisible = false;
        }
        viewingOrders = false;
        Mask.Children.Clear();
        var close = Btn(Text("×", 24, "Muted", true), boarding && back != null ? back : HideDialog, "print", "关闭");
        close.Width = 34;
        close.Padding = default;
        close.IsVisible = dismissible;
        var label = Text(title, 20, "Ink", true);
        Control heading = icon switch
        {
            null => label,
            "boarding" => FrameBox(Side("Auto,*,Auto", 12, new Conductor(56),
                Col(2, Text("果果号", 23, Gold, true), Text("列车长，欢迎上车！", 14, Cream)),
                Row(6, new Pixel("cloud", 26), Text(StorageTitle, 14, Soft, true))), "sign", 12),
            "gear" => Row(9, Box(new Pixel(icon, 23), "#335956", 5, 5), label),
            _ => Row(8, new Pixel(icon, 29), label)
        };
        var header = headerTools != null ? Side("*,Auto,*", 8, heading, headerTools, close)
            : dismissible ? Side("*,Auto", 6, heading, close) : heading;
        close.HorizontalAlignment = HorizontalAlignment.Right;
        Control top = subheader == null ? header : Col(10, header, subheader);
        var scroll = Scroll(body);
        scroll.Name = scrollName;
        var content = footer == null ? Rows("Auto,*", 12, top, scroll)
            : Rows("Auto,*,Auto", 12, top, scroll, footer);
        var card = Box(content, "Paper", 19);
        card.Name = name;
        AutomationProperties.SetName(card, title);
        card.Width = width;
        card.MaxHeight = Math.Min(maxHeight, Math.Max(420, Bounds.Height - 70));
        if (fixedHeight) card.Height = card.MaxHeight;
        card.HorizontalAlignment = HorizontalAlignment.Center;
        card.VerticalAlignment = boarding ? VerticalAlignment.Top : VerticalAlignment.Center;
        if (boarding) card.Margin = new Thickness(0, 64, 0, 0);
        // The replacement controls inside the ScrollViewer are focusable after its template is attached.
        card.Loaded += (_, _) =>
        {
            if (!card.IsAttachedToVisualTree()) return;
            var target = focus == null ? null : card.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(b => b.IsEnabled && b.IsVisible && AutomationProperties.GetName(b) == focus);
            (target ?? (dismissible ? close : footer as Button))?.Focus();
        };
        Mask.Children.Add(card);
        Mask.IsVisible = true;
        Grip.IsEnabled = boarding;
        View.IsEnabled = Rail.IsEnabled = false;
        KeyboardNavigation.SetTabNavigation(Mask, KeyboardNavigationMode.Cycle);
        if (opening && !Profile.ReducedMotion) Fade(card);
    }

    private void HideDialog()
    {
        if (!Mask.IsVisible || session == null) return;
        Grip.ZIndex = 0;
        refreshSoundPanel = null;
        dialogBack = null;
        reviewingRoute = null;
        viewingOrders = false;
        Mask.IsVisible = false;
        Mask.Children.Clear();
        Grip.IsEnabled = View.IsEnabled = Rail.IsEnabled = true;
        oldFocus?.Focus();
        oldFocus = null;
    }

    private static Control JourneyStat(string icon, string label, decimal amount, string unit = "", string color = Cream)
    {
        var suffix = unit == "" ? "" : " " + unit;
        var value = Text(Num(amount) + suffix, 17, color, true);
        var entry = Row(6, new Pixel(icon, 25), Col(2, Text(label, 13, Soft), value));
        var fit = new Viewbox { Child = entry, Height = 43, StretchDirection = StretchDirection.DownOnly };
        ToolTip.SetTip(fit, $"{label}  {amount:#,0.####}{suffix}");
        return fit;
    }

    partial void AddJournalTools(List<Control> actions, List<Control> tools);

    private void Journal()
    {
        var totals = FrameBox(Side("*,*,*", 6,
            JourneyStat("pin", "累计行驶", Game.Km, "km"),
            JourneyStat("passenger", "送达旅客", Game.DeliveredPeople, "人"),
            JourneyStat("cargo", "送达货物", Game.DeliveredDecitons / (decimal)TrainGame.DecitonsPerTon, "吨")), "sign", 12);
        var lines = Col(0);
        lines.Margin = new Thickness(4, 0, 10, 0);
        for (int i = 0; i < Game.Log.Count; i++)
        {
            var track = Box(new Panel(), "Edge", 0, 0);
            track.Width = 2;
            track.Margin = new Thickness(0, i == 0 ? 17 : 0, 0, i == Game.Log.Count - 1 ? 17 : 0);
            var stop = Box(new Panel(), i == 0 ? "Green" : "Edge", 0, 2);
            stop.Width = stop.Height = i == 0 ? 12 : 8;
            var entry = Para(Game.Log[i], 14, i == 0 ? "Green" : "Ink");
            entry.Margin = new Thickness(0, 6);
            if (i == 0) entry.FontWeight = FontWeight.Bold;
            lines.Children.Add(Side("14,*", 12, new Grid { Children = { track, stop } }, entry));
        }
        if (Game.Log.Count == 0)
            lines.Children.Add(Row(15, new Conductor(62), Col(5, Text("准备好第一趟行程了吗？", 17, "Ink", true),
                Text("到站收入、新车站和升级都会记在这里。", 14, "Muted"))));
        if (office != null)
        {
            var history = office.Visits.Where(t => t.Paid).OrderByDescending(SettledAt).ToArray();
            if (history.Length > 0)
            {
                var record = Fill(Btn(Side("Auto,*,Auto", 10, new Pixel("stamp", 27),
                    Text("专列记录", 16, "Ink", true), Text($"最近 {history.Length} 趟   +{history.Sum(VisitIncome):#,0}   ›",
                    14, "Green", true)), () => ExpressHistory(history), "tile", "专列记录"));
                record.Margin = new Thickness(0, 0, 0, 10);
                lines.Children.Insert(0, record);
            }
        }
        var book = Fill(Btn(Side("Auto,*,Auto", 8, new Pixel("journal", 22), Text("旅行册", 15, Cream, true),
            Row(5, new Pixel("stamp", 18), Text($"{EarnedStamps} 枚    {Game.Visited.Count} / {TrainGame.Cities.Length} 城  ›", 14, Cream))), () => TravelBook(), "action", "旅行册"));
        var actions = new List<Control> { book };
        if (Active.LastTrip is { } report)
            actions.Add(Btn(Row(6, new Pixel("clock", 21), Text("离线报告", 14, "Ink", true)),
                () => Summary(report, true), "tile", "离线报告"));
        var badges = Btn(Row(6, new Pixel("medal", 23), Text("列车成就", 14, "Ink", true),
            Text($"{CompletedGoals} / {milestones.Length}", 13, "Green", true)), Achievements, "tile", "列车成就");
        var tools = new List<Control> { badges };
        AddJournalTools(actions, tools);
        var footer = Side("*" + string.Concat(Enumerable.Repeat(",Auto", actions.Count - 1)), 10, [.. actions]);
        ShowDialogCard("运营记录", lines, footer, icon: "journal", subheader: totals,
            headerTools: Row(8, [.. tools]), width: 566);
    }

    private static DateTimeOffset SettledAt(TrainVisit t) => t.Inbound ? t.Arrives : t.Returns;

    private void ExpressHistory(TrainVisit[] entries)
    {
        var list = Col(8);
        foreach (var t in entries)
        {
            string type = t.Inbound ? "接待费" : t.Special ? "运费和特产" : "运费";
            string route = t.Peer == null ? "" : $"{Station(t.From)} → {Station(t.To)}";
            var row = Side("*,Auto", 12, FellowName(t.Name ?? "车站已隐藏"),
                Text($"+{VisitIncome(t):#,0} 金币", 15, "Green", true));
            var info = Side("*,Auto", 12, Text($"{SettledAt(t).ToLocalTime():MM-dd HH:mm}   ·   {type}", 13, "Muted"),
                Text(route, 13, "Muted"));
            list.Children.Add(Box(Col(6, row, info), "Wash", 12));
        }
        ShowDialogCard("专列记录", list, Side("*,Auto", 8,
            Text($"最近 {entries.Length} 趟已收 {entries.Sum(VisitIncome):#,0} 金币", 15, "Green", true),
            Link("返回运营记录", Journal)), icon: "stamp", back: Journal, width: 506);
    }

    private void Summary(Report r, bool review = false)
    {
        static string Duration(double seconds)
        {
            var span = TimeSpan.FromSeconds(seconds);
            if (span.TotalMinutes < 1) return $"{span.Seconds} 秒";
            if (span.Days > 0 && span.Minutes == 0 && span.Hours == 0) return $"{span.Days} 天";
            if (span.TotalHours < 1) return $"{span.Minutes} 分钟";
            return $"{(int)span.TotalHours} 小时" + (span.Minutes == 0 ? "" : $" {span.Minutes} 分钟");
        }
        var greeting = Side("Auto,*", 12, new Conductor(60), Col(4,
            Text($"离开 {Duration(r.Gap)}", 16, "Ink", true),
            Para(r.Capped ? $"离线运营达到 {r.Limit} 小时上限，超出时间不计收益。" :
                $"运营 {Duration(r.Active)}，" + (r.Idle ? $"已停在{Station(r.Station)}。" : $"上次停靠在{Station(r.Station)}。"))));
        var rewards = Side("*,*,*", 6, JourneyStat("coin", "赚取金币", r.Money, color: Gold),
            JourneyStat("science", "获得科技点", r.Points, color: "#99E3FF"), JourneyStat("pin", "行驶里程", r.Km, "km"));
        var content = Col(13, greeting, FrameBox(rewards, "sign", 12));
        if (r.Km > 0)
        {
            var load = r.Load;
            var chart = Col(6);
            void Utilization(string label, double used, double total, string color)
            {
                if (total <= 0) return;
                var bar = Bar(used / total, color, 12);
                bar.VerticalAlignment = VerticalAlignment.Center;
                chart.Children.Add(Side("Auto,*,54", 7, Text(label, 14, "Ink", true), bar,
                    Text($"{used / total:P0}", 14, "Green", true)));
            }
            Utilization("客座率", load.PassengerKm, load.SeatKm, "#55A279");
            Utilization("货载率", load.TonKm, load.CapacityKm, "#DB903E");
            chart.Children.Add(Para(load.EmptyKm == 0 ? "已完成的路段均有载客或运货。" : $"空驶 {load.EmptyKm:N0} km，试试在沿途增设停站。", 13));
            ToolTip.SetTip(chart, "客座率和货载率按已完成区间的里程加权");
            if (load.Lowest < .75)
                chart.Children.Add(Para($"{Station(load.From)} → {Station(load.To)} 曾仅装载 {load.Lowest:P0}，试试调整车厢比例或增加沿途停站。", 14, "Green"));
            content.Children.Add(chart);
            if (load.Suggestion is char city)
            {
                var status = load.Needed == 0 ? "当时已达到地标建造等级" :
                    $"再增 {load.Needed:N0} 繁荣可升至 {load.Level + 1} 级";
                content.Children.Add(Box(Side("Auto,*", 10, new Postcard(city, 66),
                    Col(4, Text($"这次没停靠{Station(city)}", 14, "Ink", true), Text(status, 13, "Green"))), "Page", 9, 4));
            }
        }
        if (r.NewStamps != 0)
        {
            var stamps = Side("Auto,*,Auto", 8, new Pixel("stamp", 23),
                Para("新印章    " + TrainGame.StampNames(r.NewStamps), 14, "Green"), Text("查看  ›", 14, "Green", true));
            content.Children.Add(Fill(Btn(stamps, () => TravelBook(true, () => Summary(r, review), r.NewStamps), "tile", "查看新印章")));
        }
        var ok = review ? Link("返回运营记录", Journal, "action") : Link("知道了", HideDialog, "action");
        ok.HorizontalAlignment = HorizontalAlignment.Stretch;
        ok.Height = 42;
        ShowDialogCard(review ? "最近一次离线报告" : "欢迎回来", content, ok, review, icon: "clock", back: review ? Journal : null);
    }

    private void Settings() => Settings(null);

    private void Settings(string? focus)
    {
        Control Options(string[] names, int selected, Action<int> apply) =>
            Choices(names, selected, id =>
            {
                apply(id);
                Save();
            });

        int[] rates = [0, 120, 60, 30];
        static Control Setting(string title, Control choices) =>
            Side("74,*", 10, Text(title, 15, "Ink", true), choices);

        var rule = Box(new Panel(), "Edge", 0, 0);
        rule.Height = 1;
        var options = Col(6,
            Setting("外观", Options(["跟随系统", "晴昼", "星夜"], Profile.Theme,
                i => { Profile.Theme = i; ApplyTheme(); })),
            Setting("画面刷新", Options(["垂直同步", "120 帧", "60 帧", "30 帧"], Array.IndexOf(rates, Profile.FrameLimit),
                i => { Profile.FrameLimit = rates[i]; nextFrame = 0; })),
            Setting("陪伴小窗", Options(["跟随主窗", "节能 30 帧"], Profile.EcoMini ? 1 : 0,
                i => { Profile.EcoMini = i == 1; nextFrame = 0; })),
            Setting("场景动效", Options(["完整动效", "减少动态效果"], Profile.ReducedMotion ? 1 : 0,
                i =>
                {
                    Profile.ReducedMotion = i == 1;
                    if (mapTrain != null) UpdateMap();
                    else DrawNow();
                    Schedule();
                })),
            Setting("最小化到", Options(["任务栏", "系统托盘"], Profile.MinimizeToTray ? 1 : 0,
                i => Profile.MinimizeToTray = i == 1)),
            rule, SoundOptions());
        var save = Box(Row(12, new Pixel("clock", 30), Col(4,
            Text($"{StorageDescription}    离线最多运营 {Game.OfflineHours} 小时", 14, "Green", true),
            Text("研究能延长上限。单程到终点停车，暂停期间没有收入。", 13, "Muted"))), "Wash", 11, 4);
        ShowDialogCard("游戏设置", options, save, icon: "gear", focus: focus,
            headerTools: SettingsHeader());
    }
}
