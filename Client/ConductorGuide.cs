using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Hola.Train;

internal partial class TrainWindow
{
    private bool tipsHidden;
    private TextBlock? firstTripHeading;
    private string FirstTripTitle => Game.Moving ? "第一趟车出发啦！" : "正在装车，马上出发！";

    // Guidance follows the simulation, including a custom first route and offline delivery.
    // Visiting a page never completes a lesson or spends the player's resources.
    private Control? ConductorHint()
    {
        if (tipsHidden || Active.Paused) return null;
        if (Game.AwaitingDispatch)
            return Say("这一站由你调度", "不接新订单也能出发，远单会留在车上。", "配载", DispatchBoard);
        if (Game.Km == 0)
        {
            if (Game.Idle)
                return Say($"欢迎来到{Station(Game.Station)}！",
                    "从这座宁静的小镇出发，开启属于你的铁路之旅吧。\n点「发车」，我来安排乘客和货物。", "手册", Handbook);
            return Say(FirstTripTitle, "点「订单」看客货去哪儿、每站赚多少。", "订单", Manifest, followDeparture: true);
        }
        // Leave the next city in view once the initial network has expanded.
        int newStations = TrainGame.Cities.Count(c => c.UnlockKm > 0 && Game.Unlocked(c.Id));
        if (newStations < 2 && Game.Research.Count == 0)
        {
            var (first, suggestion) = Game.Seats == 0
                ? (TrainGame.ReserveFreight, "试试货场扩建，为长线多备些货。")
                : Game.Idle || !Game.Repeat
                    ? (TrainGame.Survey, "试试随车测绘，到访过的车站也能得分。")
                    : (TrainGame.QuickBoarding, "试试快速检票，缩短上下车时间。");
            if (Game.Points >= TrainGame.Technologies[first].Cost)
                return Say("可以研究第一项科技了", suggestion, "研究所",
                    () => OpenResearch(first));
        }
        if (newStations == 0 && Game.Levels.All(l => l == 0))
        {
            if (Game.Coins >= Game.UpgradeCost(0))
                return Say("够给列车提速了！", $"花 {Num(Game.UpgradeCost(0))} 金币，时速升至 {Game.UpgradeValue(0, true)}。",
                    "车库", VisitUpgrades);
            if (Enumerable.Range(0, Game.Levels.Length).Any(i => Game.UpgradeCost(i) <= Game.Coins))
                return Say("可以升级列车了！", "试试加快装卸，也可以攒钱添挂位。", "车库", VisitUpgrades);
        }
        return null;

        Control Say(string title, string message, string action, Action open, bool followDeparture = false)
        {
            var heading = Text(title, 16, Gold, true);
            if (followDeparture) firstTripHeading = heading;
            var line = Side("*,Auto", 12, heading, Text(action + " ›", 13, "#B9EFCC", true));
            var bubble = Btn(Col(4, line, Text(message, 13, Cream)), open, "ready", "列车长提示    " + message + "    " + action);
            bubble.Padding = new Thickness(14, 9, 14, 12);
            bubble.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            bubble.HorizontalAlignment = HorizontalAlignment.Left;
            bubble.VerticalAlignment = VerticalAlignment.Top;
            bubble.Margin = new Thickness(0, 12, 0, 0);
            var tail = new Pixel("tail", 30) { Margin = new Thickness(13, -6, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            return new Grid { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(15, 55, 0, 0), Children = { bubble, tail } };
        }
    }

    private void VisitUpgrades()
    {
        catalog = false;
        pickedSlot = -1;
        Switch(2);
    }

    private void Handbook()
    {
        var pages = Col(3,
            Page(0, "发车和交付", "点「发车」自动装载，点「手动调度」逐站接单。\n远单到目的地才结算，离线后恢复自动。", () => Switch(0)),
            Page(1, "安排线路", "按顺序点地图上的站牌，再点「预览行程」。\n单程到终点停车，循环会自动开回起点。", EditRoute),
            Page(2, "升级列车", "用金币提速或增加挂位，点空位预览加挂。\n单击车厢查看详情，拖动调整顺序。", VisitUpgrades),
            Page(3, "研究科技", $"选一项科技，沿高亮连线找到需要先学的项目。\n研究能延长离线运营时间，当前上限 {Game.OfflineHours} 小时。", () => Switch(3)));
        var toggle = Link(tipsHidden ? "开启提示" : "本次隐藏提示", () =>
        {
            tipsHidden = !tipsHidden;
            HideDialog();
            if (tab == 0) Rebuild();
        }, "print");
        var footer = Side("*,Auto", 6, Text("按住 Ctrl 查看页面快捷键    P 暂停或继续    F11 风景", 13, "Muted"), toggle);
        ShowDialogCard("列车长手册", pages, footer);

        Button Page(int index, string title, string text, Action go)
        {
            var info = Col(3, Text(title, 16, "Green", true), Para(text, 14, "Ink"));
            var entry = Fill(DeskButton(Side("Auto,*,Auto", 14, new LandmarkIcon(index, 54), info,
                Text("›", 22, "Green", true)), () => { HideDialog(); go(); }, "手册前往" + title));
            entry.Padding = new Thickness(7, 9, 12, 9);
            return entry;
        }
    }
}
