using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Hola.Train;

internal partial class TrainWindow
{
    private int EarnedStamps => System.Numerics.BitOperations.PopCount((uint)Game.Stamps);

    private void TravelBook(bool jobs = false, Action? report = null, int newStamps = 0, int page = 0)
    {
        string[] tabs = ["城市图鉴", "线路委托"];
        var sections = Choices(tabs, jobs ? 1 : 0, id => TravelBook(id == 1, report, newStamps, page));
        sections.Width = 260;
        Action back = report ?? Journal;
        var exit = Link(report == null ? "返回运营记录" : "返回离线报告", back, "print");
        exit.HorizontalAlignment = HorizontalAlignment.Left;
        var info = jobs ? $"已集 {EarnedStamps} / {TrainGame.Commissions.Length} 枚" :
            $"到访 {Game.Visited.Count} / {TrainGame.Cities.Length} 城     地标 {Game.Landmarks.Count} 座";
        var progress = Row(6, new Pixel(jobs ? "stamp" : "pin", 22), Text(info, 14, "Green", true));
        progress.HorizontalAlignment = HorizontalAlignment.Right;
        var body = new Grid { Height = 396 };
        Control footer;
        if (jobs)
        {
            // Keep this spread stable while the train is moving. The saved stamp ID is independent of display order.
            var tickets = TrainGame.Commissions.Select((job, id) =>
            {
                int unlock = job.Path.Max(c => TrainGame.CityAt(c).UnlockKm);
                JobSection section;
                if (Game.Stamped(id)) section = (newStamps & (1 << id)) != 0 ? JobSection.New : JobSection.Completed;
                else if (Game.Km < unlock) section = JobSection.Locked;
                else if (!job.Circuit && !(Game.PendingCars ?? Game.Cars).Contains(job.Model)) section = JobSection.MissingCar;
                else section = JobSection.Ready;
                return (id, unlock, section);
            }).OrderBy(item => item.section).ThenBy(item => item.unlock).Chunk(4).ToArray();
            var pager = Row(12);
            footer = Side("*,Auto,*", 8, exit, pager, progress);
            Turn(page);

            void Turn(int number)
            {
                var spread = Rows("*,*", 14);
                foreach (var row in tickets[number].Chunk(2))
                {
                    var pair = Side("*,*", 14, row.Select(item => Ticket(item.id, item.unlock, item.section)).ToArray());
                    Grid.SetRow(pair, spread.Children.Count);
                    spread.Children.Add(pair);
                }
                bool turning = number != page;
                body.Children.Clear();
                body.Children.Add(spread);
                page = number;
                var prev = Link("上一页", () => Turn(number - 1));
                var next = Link("下一页", () => Turn(number + 1));
                prev.IsEnabled = page > 0;
                next.IsEnabled = page < tickets.Length - 1;
                pager.Children.Clear();
                pager.Children.AddRange([prev, Text($"{page + 1} / {tickets.Length}", 14, "Ink", true), next]);
                if (!turning) return;
                (next.IsEnabled ? next : prev).Focus();
                if (!Profile.ReducedMotion) Fade(spread);
            }
        }
        else
        {
            body.Children.Add(CityCollection(() => TravelBook(false, report, newStamps, page)));
            footer = Side("*,Auto", 8, exit, progress);
        }
        ShowDialogCard("旅行册", body, footer, icon: "journal", focus: tabs[jobs ? 1 : 0],
            back: back, headerTools: sections, width: 640);
    }

    private Control CityCollection(Action returnToBook)
    {
        var pages = Col(6);
        foreach (var row in TrainGame.Cities.Chunk(4))
        {
            var stamps = new List<Control>();
            foreach (var city in row)
            {
                char id = city.Id;
                bool built = Game.Landmarks.Contains(id);
                bool visited = Game.Visited.Contains(id);
                bool open = Game.Unlocked(id);
                Control picture = built ? new CityMedallion(id, 72) : new Postcard(id, 114);
                picture.Opacity = visited ? 1 : open ? .75 : .32;
                var print = new Grid { Width = 114, Height = 76, Children = { picture } };
                if (!open || visited)
                {
                    Control mark = open ? Text(built ? "★" : "✓", 13, built ? Gold : Cream, true) : new Pixel("lock", 16);
                    var corner = Box(mark, open ? built ? Deep : "#24533E" : "#B519332F", 2, 2);
                    corner.MinWidth = 20;
                    mark.HorizontalAlignment = HorizontalAlignment.Center;
                    corner.HorizontalAlignment = HorizontalAlignment.Right;
                    corner.VerticalAlignment = VerticalAlignment.Bottom;
                    print.Children.Add(corner);
                }
                string label = built ? city.Landmark : visited ? $"繁荣 {Game.CityLevel(id)} 级" :
                    open ? "待到访" : $"{Num(city.UnlockKm)} km";
                var name = Text(city.Name, 14, open ? "Ink" : "Muted", true);
                var status = Text(label, 12, open ? "Green" : "Muted");
                name.HorizontalAlignment = status.HorizontalAlignment = HorizontalAlignment.Center;
                var stamp = Fill(Btn(Col(2, print, name, status), () => Landmark(id, returnToBook), "print", city.Name + "地标"));
                stamp.Padding = new Thickness(2, 3);
                Hint(stamp, open ? $"查看{city.Landmark}" : $"再行驶 {city.UnlockKm - Game.Km:N0} km 开放{city.Name}");
                stamps.Add(stamp);
            }
            pages.Children.Add(Side("*,*,*,*", 5, stamps.ToArray()));
        }
        return pages;
    }

    private enum JobSection { New, Ready, MissingCar, Completed, Locked }

    private Control Ticket(int id, int unlock, JobSection section)
    {
        var job = TrainGame.Commissions[id];
        bool done = section is JobSection.New or JobSection.Completed;
        bool locked = section == JobSection.Locked;
        var art = new TourPrint(id) { Opacity = locked ? .58 : 1 };
        var banner = new Grid { Children = { art } };
        var route = job.Circuit ? "自选循环线路" : $"{Station(job.Origin)} → {Station(job.Path[^1])}";
        var goal = job.Circuit ? $"一圈停靠至少 {job.Units} 座不同城市" :
            $"单节{TrainGame.CarTypes[job.Model].Name}送达 {job.Units} " + (TrainGame.CarTypes[job.Model].Seats > 0 ? "人" : "吨");
        var detail = Col(4, Text(job.Name, 17, "Ink", true), Text(route, 14, "Green", true), Text(goal, 13, "Muted"));
        Control action;
        if (done)
        {
            banner.Children.Add(new Pixel("stamp", 38)
            {
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(6)
            });
            action = Text(section == JobSection.New ? "新印章" : "已集章", 15, "Green", true);
        }
        else if (locked)
        {
            var mark = Row(3, new Pixel("lock", 16), Text("累计里程", 13, "Muted"));
            var km = Text($"{Num(unlock)} km", 14, "Muted", true);
            mark.HorizontalAlignment = km.HorizontalAlignment = HorizontalAlignment.Center;
            action = Col(4, mark, km);
            Hint(action, $"再行驶 {unlock - Game.Km:N0} km 可规划这条线路");
        }
        else
        {
            bool missing = section == JobSection.MissingCar;
            var preview = Link("预览", () => OpenTour(job.Origin, job.Stops, job.Circuit, job.Mode),
                missing ? "print" : "action");
            AutomationProperties.SetName(preview, "预览  " + job.Name);
            preview.MinWidth = 68;
            Hint(preview, $"在地图预览{job.Name}，不会发车");
            if (missing)
            {
                var model = TrainGame.CarTypes[job.Model].Name;
                var car = DeskButton(Text("去配车 ›", 14, "Green", true),
                    () => { HideDialog(); InspectModel(job.Model); }, "查看" + model, "tile");
                car.MinWidth = 68;
                Hint(car, $"编组中缺少{model}，前往车库查看");
                action = Col(2, car, preview);
            }
            else action = preview;
        }
        action.VerticalAlignment = VerticalAlignment.Center;
        var seam = new TicketSeam { Height = 62, VerticalAlignment = VerticalAlignment.Center, Opacity = .65 };
        action.HorizontalAlignment = HorizontalAlignment.Center;
        var stub = Side("*,8,78", 4, detail, seam, action);
        stub.Margin = new Thickness(8, 0, 4, 0);
        return Box(Rows("90,*", 0, banner, stub), done ? "Wash" : "Page", 4, 4);
    }
}
