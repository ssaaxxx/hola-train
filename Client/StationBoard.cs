using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace Hola.Train;

internal partial class TrainWindow
{
    private void StationBoard(char from, Action back)
    {
        var rows = Col(2);
        var fields = new Dictionary<char, (TextBlock People, TextBlock Freight, TextBlock Detail)>();
        var people = Text("", 15, "Green", true);
        var freight = Text("", 15, "Green", true);
        var updated = -1L;
        (TextBlock Arrow, Border Detail)? expanded = null;

        static Grid Columns(Control city, Control passengers, Control cargo, Control? arrow = null)
        {
            passengers.HorizontalAlignment = cargo.HorizontalAlignment = HorizontalAlignment.Right;
            var grid = Side("*,105,116,22", 8, city, passengers, cargo, arrow ?? new Panel());
            grid.Margin = new Thickness(10, 0, 17, 0);
            return grid;
        }

        (TextBlock, TextBlock, TextBlock) AddStation(char id)
        {
            var pax = Text("", 15, "Ink", true);
            var tons = Text("", 15, "Ink", true);
            var description = Para("", 14, "Ink");
            var detail = Box(description, "Wash", 10, 4);
            detail.Margin = new Thickness(10, 0, 16, 4);
            detail.IsVisible = false;
            var arrow = Text("▼", 11, "Green");
            arrow.HorizontalAlignment = HorizontalAlignment.Right;
            var city = Row(10, new Postcard(id, 54), Text(Station(id), 16, "Ink", true));
            var button = Fill(DeskButton(Columns(city, pax, tons, arrow), Toggle, "查看去往" + Station(id) + "的客货"));
            button.Padding = new Thickness(0, 6);
            rows.Children.Add(Col(2, button, detail));
            return (pax, tons, description);

            void Toggle()
            {
                bool open = !detail.IsVisible;
                if (expanded is { } old)
                {
                    old.Detail.IsVisible = false;
                    old.Arrow.Text = "▼";
                    expanded = null;
                }
                if (!open) return;
                arrow.Text = "▲";
                detail.IsVisible = true;
                expanded = (arrow, detail);
                if (!Profile.ReducedMotion) Fade(detail);
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    if (detail.IsEffectivelyVisible && detail.IsAttachedToVisualTree()) detail.BringIntoView();
                }, Avalonia.Threading.DispatcherPriority.Loaded);
            }
        }

        void Refresh()
        {
            int waiting = 0, decitons = 0;
            foreach (var (to, stock) in Game.StationDemand(from))
            {
                if (!fields.TryGetValue(to, out var field)) fields.Add(to, field = AddStation(to));
                var units = TrainGame.DemandUnits(stock);
                waiting += units.People;
                decitons += units.Decitons;
                field.People.Text = $"{units.People:N0} 人";
                field.Freight.Text = Tons(units.Decitons);
                var goods = new List<string>(2);
                if (units.Bulk > 0) goods.Add($"大宗货物 {units.Bulk:N0} 吨");
                if (units.Fresh > 0) goods.Add($"生鲜 {units.Fresh:N0} 吨");
                if (units.Mail > 0) goods.Add($"邮件 {units.Mail:N0} 件（{Tons(units.Mail)}）");
                string travel = Game.TrackDistance(from, to) > 0 ? $"可直达{Station(to)}。" : $"前往{Station(to)}需经停其他站。";
                string guest = units.Vip > 0 ? $"旅客中有 {units.Vip:N0} 位贵宾。" : "";
                field.Detail.Text = travel + guest +
                    (goods.Count > 0 ? "\n货物中含" + string.Join("、", goods) + "。" : "");
            }
            people.Text = $"{waiting:N0} 人";
            freight.Text = Tons(decitons);
            updated = (long)Game.Seconds;
        }

        static string Tons(int decitons) => $"{(decimal)decitons / TrainGame.DecitonsPerTon:#,0.#} 吨";

        // The live board reads the local simulation, never a second cloud request.
        void TickBoard(object? sender, EventArgs e)
        {
            if (session != null && updated != (long)Game.Seconds) Refresh();
        }
        Refresh();
        rows.AttachedToVisualTree += (_, _) => clock.Tick += TickBoard;
        rows.DetachedFromVisualTree += (_, _) => clock.Tick -= TickBoard;
        var labels = Columns(Text("目的地", 14, "Muted"), Row(4, new Pixel("passenger", 20), Text("候车旅客", 14, "Muted")),
            Row(4, new Pixel("cargo", 20), Text("待运货物", 14, "Muted")));
        var total = Columns(Text("合计", 15, "Green", true), people, freight);
        var footer = Col(10, Box(total, "Wash", 0, 4), Link("‹  返回地标", back, "print"));
        total.Height = 42;
        ShowDialogCard($"从{Station(from)}出发", rows, footer, icon: "pin", back: back, subheader: labels,
            scrollName: "StationDemand");
    }
}
