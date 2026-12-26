using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;

namespace Hola.Train;

internal partial class TrainWindow
{
    private int carIndex, pickedSlot = -1, quantity = 1;
    private bool catalog;
    private const int SlotsPerRow = 8;

    private void InspectModel(int model)
    {
        carIndex = model;
        catalog = true;
        pickedSlot = -1;
        quantity = 1;
        Switch(2);
    }

    private Control Garage()
    {
        var consist = Game.PendingCars ?? Game.Cars;
        bool locked = Game.ManualConsistError != null;
        if (locked || pickedSlot >= consist.Count || pickedSlot >= 0 && consist[pickedSlot] != carIndex) pickedSlot = -1;
        void Show(bool book)
        {
            pickedSlot = -1;
            catalog = book;
            RefreshWorkspace(TrainGame.CarTypes[carIndex].Name);
        }
        Button Tab(string name, bool book) =>
            Btn(Text(name, 15, catalog == book ? Deep : Cream, true), () => Show(book),
                catalog == book ? "go" : "landmark", name);
        var tabs = Row(4, Tab("列车升级", false), Tab("车厢仓库", true));
        int researching = TrainGame.CarTypes[carIndex].RequiredTech;
        bool preview = !locked && catalog && pickedSlot < 0 && (researching < 0 || Game.Research.Contains(researching));
        int capacity = Math.Min(Game.Slots - consist.Count, TrainGame.MaxCount(carIndex) - consist.Count(t => t == carIndex));
        // Keep the requested quantity when browsing models with a lower mount limit.
        int added = preview ? Math.Min(capacity, quantity) : 0;
        List<int> shown = added == 0 ? consist : [.. consist, .. Enumerable.Repeat(carIndex, added)];
        var topSpeed = Text($"空载最高 {Game.TopSpeed(shown):0.#} km/h", 14, Gold, true);
        string baseline = added > 0 ? $"加挂前空载最高 {Game.TopSpeed(consist):0.#} km/h。\n" : "";
        Hint(topSpeed, baseline + "按所示编组、当前牵引和科技计算，取已开通路段中的空载最高时速。");
        Grid title;
        if (pickedSlot >= 0)
        {
            var id = consist[pickedSlot];
            void Remove(bool all)
            {
                var plan = consist.ToList();
                if (all) plan.RemoveAll(x => x == id);
                else plan.RemoveAt(pickedSlot);
                ApplyPlan(plan);
            }
            int same = consist.Count(x => x == id);
            bool alternative = consist.Any(x => x != id && TrainGame.CarriesOrders(x));
            var single = Link("卸下此节", () => Remove(false));
            single.IsEnabled = same > 1 || alternative;
            var unload = Link("同型全卸", () => Remove(true));
            unload.IsEnabled = same > 1 && alternative;
            if (unload.IsEnabled)
            {
                var remaining = Game.ConsistStats(consist.Where(x => x != id));
                Hint(unload, $"卸下全部 {same} 节{TrainGame.CarTypes[id].Name}\n剩余 {remaining.Seats} 座、{remaining.Tons} 吨货位");
            }
            if (!single.IsEnabled) Hint(single, "保留最后一节客货车");
            title = Side("*,Auto", 12,
                Row(14, Text($"第 {pickedSlot + 1} 节  {TrainGame.CarTypes[id].Name}", 14, Cream, true), topSpeed),
                Row(6, single, unload, Link("取消选择", () => Show(catalog), "action")));
        }
        else
        {
            var stats = Game.ConsistStats(shown);
            string occupied = added > 0 ? $"{consist.Count} → {shown.Count}" : $"{shown.Count}";
            var numbers = Row(12, Text($"挂位 {occupied} / {Game.Slots}", 14, Cream, true),
                Row(4, new Pixel("passenger", 23), Text($"{stats.Seats} 座", 14, Cream, true)),
                Row(4, new Pixel("cargo", 23), Text($"{stats.Tons} 吨", 14, Cream, true)),
                Text($"自重 {stats.Weight:0.#} 吨", 14, Soft), topSpeed);
            string instruction = locked ? "停站且清空客货后可换编" :
                added > 0 ? $"预览加挂 {added} 节" + (Game.Idle ? "" : "，送达后生效") :
                Game.PendingCars != null ? "送达后换编" : consist.Count == Game.Slots ? "单击选中，拖动调序" :
                catalog && !preview ? "研究解锁后可加挂" : catalog && capacity == 0 ? "选其他车型加挂" :
                consist.Count > 1 ? "拖动调序，点空位加挂" : "点空位预览加挂";
            title = Side("Auto,*", 10, Text(instruction, 14, Soft), new Viewbox
            {
                Child = numbers, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Right
            });
        }
        var moving = Text("", 15, Gold, true);
        var dragTitle = Side("*,Auto", 8, moving, Text("Esc 取消", 14, Soft));
        dragTitle.IsVisible = false;
        var header = Side("Auto,*", 14, tabs, new Grid { Children = { title, dragTitle } });
        void ShowMove(string? message)
        {
            title.IsVisible = message == null;
            dragTitle.IsVisible = message != null;
            moving.Text = message;
        }
        var deck = FrameBox(Rows("36,*", 6, header, Couplers(consist, added, ShowMove)), "sign", 12);
        bool twoRows = Game.Slots > SlotsPerRow;
        var content = Rows(twoRows ? "3*,7*" : "22*,78*", 10, deck,
            catalog ? CarBook(consist, CarDetail(consist, shown, capacity)) : Upgrades());
        // Grow the parked train with the window, keeping enough room for all five rows of models.
        content.RowDefinitions[0].MinHeight = twoRows ? 188 : 132;
        content.RowDefinitions[0].MaxHeight = twoRows ? 224 : 152;
        content.MaxWidth = 1400;
        content.MaxHeight = 820;
        content.Margin = new Thickness(14, 7, 14, 6);
        return content;
    }

    private Control Couplers(List<int> consist, int added, Action<string?> showMove)
    {
        int columns = Math.Min(SlotsPerRow, Game.Slots + 2);
        var tracks = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("108" + string.Concat(Enumerable.Repeat(",*", columns))),
            RowDefinitions = new RowDefinitions(Game.Slots > SlotsPerRow ? "*,*" : "*"),
            RowSpacing = 2,
            // The sprites scale to the rail height. Do not stretch their couplings
            // across a maximised window when there are only a few cars.
            MaxWidth = 108 + columns * 106
        };
        var engine = new YardBay(-1, Game.EngineStage, preview: false, selected: false);
        tracks.Children.Add(engine);
        if (Game.Slots > SlotsPerRow)
        {
            var more = Text($"接第 {SlotsPerRow} 节 →", 13, Soft);
            more.HorizontalAlignment = HorizontalAlignment.Center;
            Grid.SetRow(more, 1);
            tracks.Children.Add(more);
        }
        var slots = new (Button Node, YardBay Bay)[consist.Count];
        var additions = new List<Button>();
        for (int i = 0; i < Game.Slots; i++)
        {
            int pos = i;
            bool attached = i < consist.Count;
            int need = pos - consist.Count + 1;
            bool preview = !attached && need <= added;
            int? car = attached ? consist[i] : preview ? carIndex : null;
            bool selected = pos == pickedSlot;
            var number = Text((preview ? "＋" : "") + (pos + 1).ToString("00"),
                12, selected || preview ? Gold : Soft, true);
            number.HorizontalAlignment = HorizontalAlignment.Center;
            number.VerticalAlignment = VerticalAlignment.Bottom;
            var sprite = new YardBay(car, Game.EngineStage, preview, selected);
            var bay = new Grid { Children = { sprite, number } };
            var node = Btn(bay, () =>
            {
                if (!attached) { catalog = true; pickedSlot = -1; quantity = need; }
                else if (pickedSlot == pos) pickedSlot = -1;
                else
                {
                    catalog = true;
                    pickedSlot = pos;
                    carIndex = consist[pos];
                    quantity = 1;
                }
                RefreshWorkspace();
            }, "landmark",
                attached ? SlotName(pos, consist[pos]) : $"追加车厢  空位 {pos + 1}");
            if (attached) slots[pos] = (node, sprite);
            else if (preview) additions.Add(node);
            if (Game.ManualConsistError != null) node.IsEnabled = false;
            else if (!attached) Hint(node, $"预览加挂 {need} 节，数量受车型上限限制");
            else if (consist.Count > 1)
                Hint(node, $"{TrainGame.CarTypes[consist[pos]].Name}  拖动调序或按 Alt + ← / →");
            node.Padding = default;
            node.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            node.VerticalContentAlignment = VerticalAlignment.Stretch;
            node.HorizontalAlignment = HorizontalAlignment.Stretch;
            node.VerticalAlignment = VerticalAlignment.Stretch;
            Grid.SetColumn(node, 1 + pos % SlotsPerRow);
            Grid.SetRow(node, pos / SlotsPerRow);
            tracks.Children.Add(node);
        }
        int spare = columns - ((Game.Slots - 1) % SlotsPerRow + 1);
        if (spare != 0)
        {
            Control capacity = spare == 1 ? Text("扩建 ›", 13, Gold, true) : catalog ?
                Row(8, Text("升级挂位", 14, Cream, true), Price("coin", Game.UpgradeCost(1), Gold, 14)) :
                Text($"下一级可挂 {Game.UpgradeValue(1, true)}", 14, Gold, true);
            var unlock = Btn(capacity, () =>
            {
                catalog = false;
                pickedSlot = -1;
                Rebuild();
                if (Game.Coins < Game.UpgradeCost(1)) Notify("金币不足，完成运输可赚取金币");
                else Notify("在「机车改装」中升级挂位");
            }, "landmark", "查看挂位升级");
            unlock.HorizontalAlignment = HorizontalAlignment.Center;
            unlock.Padding = new Thickness(8, 4);
            Grid.SetRow(unlock, Game.Slots / SlotsPerRow);
            Grid.SetColumn(unlock, 1 + Game.Slots % SlotsPerRow);
            Grid.SetColumnSpan(unlock, spare);
            tracks.Children.Add(unlock);
        }
        if (slots.Length > 1 && Game.ManualConsistError == null)
            EnableCarDrag(tracks, slots, consist.ToArray(), message =>
            {
                foreach (var node in additions) node.Opacity = message == null ? 1 : .15;
                showMove(message);
            });
        return Box(tracks, "#1D373A", 2, 3);
    }

    private static string SlotName(int slot, int car) => $"调整第 {slot + 1} 节  {TrainGame.CarTypes[car].Name}";

    private void ApplyPlan(List<int> plan, string? focusAfter = null)
    {
        Change(Order("cars") with { Cars = plan.ToArray() },
            Game.Idle ? "编组已更新" : plan.SequenceEqual(Game.Cars) ? "已保留原编组" : "送完车上客货后自动换编",
            cue: Cue.Coupler, focusAfter: focusAfter);
    }

    private Control CarBook(List<int> consist, Control detail)
    {
        var inventory = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*"),
            RowDefinitions = new RowDefinitions("*,*,*,*,*"),
            ColumnSpacing = 4,
            RowSpacing = 4
        };
        for (int i = 0; i < TrainGame.CarTypes.Length; i++)
        {
            int id = i;
            var type = TrainGame.CarTypes[i];
            bool locked = type.RequiredTech >= 0 && !Game.Research.Contains(type.RequiredTech);
            var stock = Game.Owned[id] - consist.Count(x => x == id);
            var sprite = new Vehicle(id) { Width = double.NaN, Height = double.NaN, MaxWidth = 132, MaxHeight = 78 };
            bool selected = id == carIndex;
            // Custom Skia drawings are not dimmed by a parent opacity on all renderers.
            // Mark the requirement explicitly rather than relying on a faded sprite.
            string status = locked ? TrainGame.Technologies[type.RequiredTech].Name :
                Game.Owned[id] == 0 ? (Game.Coins < type.Price ? "未购入" : "可购买") :
                stock > 0 ? $"库存 {stock} 节" : $"已挂 {Game.Owned[id]} 节";
            bool available = !locked && (stock > 0 || Game.Owned[id] == 0 && Game.Coins >= type.Price);
            var state = Text(status, 12, available ? "Green" : "Muted", available);
            Control description = locked ? Row(3, new Pixel("lock", 16), state) : state;
            var name = Text(type.Name, 15, locked && !selected ? "Muted" : "Ink", true);
            string capacity = type.Seats > 0 ? $"{Game.CarSeats(id)} 座" :
                type.Tons > 0 ? $"{Game.CarTons(id)} 吨" : "功能车";
            var specs = Text($"{capacity}   自重 {Game.CarWeight(id):0.#} 吨", 12, "Muted");
            specs.IsVisible = false;
            var text = Col(3, name, specs, description);
            var item = Fill(Btn(Side("47*,53*", 7, sprite, text),
                () => { carIndex = id; pickedSlot = -1; RefreshWorkspace(); },
                selected ? "on" : "print", type.Name));
            item.VerticalAlignment = VerticalAlignment.Stretch;
            item.VerticalContentAlignment = VerticalAlignment.Stretch;
            item.Padding = new Thickness(9, 4, 5, 5);
            // Use the whole grid so rounding at fractional DPI cannot give adjacent cards different layouts.
            inventory.SizeChanged += (_, e) =>
            {
                bool roomy = e.NewSize.Width >= 2 * 230 + inventory.ColumnSpacing &&
                    e.NewSize.Height >= 5 * 74 + 4 * inventory.RowSpacing;
                specs.IsVisible = roomy;
                name.FontSize = roomy ? 17 : 15;
                state.FontSize = roomy ? 13 : 12;
            };
            string hint = locked ? $"研究「{status}」解锁" : $"已挂 {Game.Owned[id] - stock} 节，库存 {stock} 节";
            Hint(item, $"{type.Name}   {specs.Text}\n{type.Effect}\n{hint}");
            Grid.SetColumn(item, id % 2);
            Grid.SetRow(item, id / 2);
            inventory.Children.Add(item);
        }
        int unlocked = TrainGame.CarTypes.Count(car => car.RequiredTech < 0 || Game.Research.Contains(car.RequiredTech));
        var heading = Side("*,Auto", 8, Text("选择车型", 17, "Ink", true),
            Text($"已解锁 {unlocked} / {TrainGame.CarTypes.Length}", 13, "Green", true));
        heading.Margin = new Thickness(8, 4, 8, 2);
        var book = Side("47*,53*", 11, FrameBox(Rows("Auto,*", 5, heading, inventory), "ticket", 9), detail);
        book.ColumnDefinitions[0].MaxWidth = 610;
        return book;
    }

    private Control CarDetail(List<int> consist, List<int> shown, int maximum)
    {
        int id = carIndex;
        var car = TrainGame.CarTypes[id];
        int attached = consist.Count(x => x == id);
        int available = Game.Owned[id] - attached;
        int vacancies = Game.Slots - consist.Count;
        int canBuy = TrainGame.MaxCount(id) - Game.Owned[id];
        static StackPanel Stat(string name, string value) =>
            Row(4, Text(name, 12, "Muted"), Text(value, 14, "Green", true));
        bool locked = car.RequiredTech >= 0 && !Game.Research.Contains(car.RequiredTech);
        bool carries = TrainGame.CarriesOrders(id);
        var name = Text(car.Name, 18, "Ink", true);
        var stock = Row(9);
        if (!locked)
        {
            stock.Children.AddRange([Stat("已挂", $"{attached}"), Stat("库存", $"{available}")]);
            if (pickedSlot < 0 && canBuy > 0)
            {
                var buy = Btn(Row(4, Text("入库 1 节", 13, "Ink", true), Price("coin", car.Price, "Ink", 13)),
                    () => Change(Order("buy", id), "车厢已入库", cue: Cue.Coupler), "tile", "购入一节");
                buy.IsEnabled = Game.Coins >= car.Price;
                buy.Padding = new Thickness(9, 4, 9, 6);
                Hint(buy, $"花 {car.Price:#,0} 金币买 1 节{car.Name}，只入库，不加挂");
                stock.Children.Add(buy);
            }
        }
        var heading = Row(10, name);
        if (pickedSlot >= 0 && carries)
            heading.Children.Add(Text($"扩容 {Game.Refits[id]} / {TrainGame.MaxRefitLevel} 级", 14, "Green", true));
        var header = Side("*,Auto", 6, heading, stock);
        string capacity = car.Seats > 0 ? $"{Game.CarSeats(id)} 座" : car.Tons > 0 ? $"{Game.CarTons(id)} 吨" : "功能车";
        bool showRefit = carries && !locked && Game.Owned[id] > 0 && pickedSlot < 0;
        var weight = Stat("自重", $"{Game.CarWeight(id):0.#} 吨");
        var specs = Side("*,Auto", 8, Text(car.Effect, 13, "Muted"),
            showRefit ? weight : Row(12, Text(capacity, 14, "Green", true), weight));
        var display = Rows("36,*,Auto", 5, header, new DepotScene(id), specs);
        if (pickedSlot >= 0)
        {
            // The forecast and the controls must refer to the same operation.
            // A selected car can be moved or removed, never implicitly added.
            var proposed = consist.ToList();
            proposed.RemoveAt(pickedSlot);
            bool allowed = proposed.Any(TrainGame.CarriesOrders);
            var impact = allowed ? ConsistForecast(consist, proposed, id, removing: true, out _) :
                Text("这是最后一节客货车，先加挂其他客货车再卸下。", 13, "Warm");
            var stats = Game.ConsistStats(proposed);
            var summary = allowed
                ? Row(14, Text("剩余运力", 14, "Green", true), Stat("座位", $"{stats.Seats}"),
                    Stat("货位", $"{stats.Tons} 吨"), Stat("自重", $"{stats.Weight:0.#} 吨"))
                : Row(5, Text(vacancies > 0 ? "点空位或选择左侧车型可加挂" : "挂位已满，先卸下功能车或升级挂位", 14, "Green", true));
            string note = !allowed ? "再点选中的车厢可取消选择" :
                Game.Idle ? "卸下的车厢会回到仓库，可再次挂载" : "车上客货送达后换编，卸下的车厢会回到仓库";
            return FrameBox(Rows("*,Auto,Auto", 8, display, impact,
                Box(Col(7, summary, Text(note, 13, "Muted")), "Page", 11)), "ticket", 15);
        }
        Control controls;
        if (locked)
        {
            var tech = TrainGame.Technologies[car.RequiredTech];
            var research = Btn(Text("前往研究所  ›", 15, Deep, true), () => OpenResearch(car.RequiredTech),
                "go", $"研究「{tech.Name}」解锁");
            research.HorizontalAlignment = HorizontalAlignment.Stretch;
            var requirement = Side("*,Auto", 8, Row(9, new TechIcon(car.RequiredTech, 33),
                Col(2, Text($"研究「{tech.Name}」解锁", 15, "Ink", true), Text(tech.Branch + "研究", 12, "Muted"))),
                Price("science", tech.Cost, "Green"));
            controls = Rows("*,36", 7, Box(requirement, "Page", 8),
                Side("*,Auto", 12, research, Row(5, Text("单价", 13, "Muted"), Price("coin", car.Price))));
        }
        else
        {
            Control order;
            if (Game.ManualConsistError is { } reasonLocked)
                order = Para(reasonLocked, 14, "Muted");
            else if (maximum > 0)
            {
                int count = shown.Count - consist.Count;
                int missing = Math.Max(0, count - available);
                int cost = missing * car.Price;
                string action = missing > 0 ? "购买并挂载" : "挂上列车";
                bool ready = Game.Coins >= cost;
                string color = ready ? Deep : "Ink";
                var caption = Row(7, Text(action, 15, color, true));
                if (cost > 0) caption.Children.Add(Price("coin", cost, color));
                var mount = Btn(new Viewbox { Child = caption, StretchDirection = StretchDirection.DownOnly }, () =>
                {
                    Change(Order("mount", id) with { Count = count, Flag = missing > 0 },
                        Game.Idle ? $"已加挂 {count} 节{car.Name}" : $"已安排加挂 {count} 节，送完客货后换编", cue: Cue.Coupler);
                }, ready ? "go" : "tile", action);
                mount.IsEnabled = ready;
                mount.Padding = new Thickness(9, 5, 9, 7);
                mount.HorizontalAlignment = HorizontalAlignment.Stretch;
                string payment = missing > 0 ? $"需花 {cost:#,0} 金币，" : "";
                Hint(mount, $"{payment}加挂 {count} 节{car.Name}" + (Game.Idle ? "" : "，车上客货送达后生效"));
                var picker = maximum == 1
                    ? Row(7, Text("加挂 1 节", 16, "Ink", true))
                    : MountQuantity(count, maximum, available, car.Price);
                var changes = ConsistForecast(consist, shown, id, removing: false, out var warning);
                string source = missing == 0 ? "使用库存，无需购买" : available > 0 ? $"库存 {available} 节，补买 {missing} 节" :
                    maximum == 1 ? (vacancies == 1 ? "最后一个挂位" : "每列限一节") : $"需购入 {missing} 节";
                string shortfall = ready ? "" : $"还差 {Num(decimal.Ceiling((cost - Game.Coins) * 100) / 100)} 金币";
                var status = Row(10);
                if (warning == null || missing > 0 && available > 0) status.Children.Add(Text(source, 13, "Muted"));
                if (warning != null) status.Children.Add(Text(warning, 13, "Warm"));
                var costLine = Side("*,Auto", 6, status, Text(shortfall, 13, "Warm", true));
                order = Rows("24,20,38", 5, changes, costLine, Side("Auto,*", 12, picker, mount));
            }
            else
            {
                int last = consist.LastIndexOf(id);
                var tools = Row(5);
                // A second click where the mount button used to be must not
                // immediately dismantle the new consist.
                if (last >= 0)
                    tools.Children.Add(Link("调整编组", () => { pickedSlot = last; quantity = 1; RefreshWorkspace(SlotName(last, id)); }));
                if (vacancies == 0 && Game.UpgradeCost(1) > 0)
                    tools.Children.Add(Link("升级挂位", () => { catalog = false; pickedSlot = -1; Rebuild(); }, "action"));
                var reason = vacancies == 0 ? "挂位已满" : "此车型已挂满";
                var next = vacancies == 0 ? "拖动调序，点选车厢可卸下" : "选其他车型继续加挂";
                order = Side("*,Auto", 4, Col(3, Text(reason, 14, "Ink", true), Text(next, 13, "Muted")), tools);
            }
            var divider = Box(new Panel(), "Edge", 0, 0);
            var panel = Rows("1,Auto", 9, divider, order);
            controls = showRefit ? Rows("36,*", 6, RefitRow(id), panel) : panel;
        }
        return FrameBox(Rows("*,Auto", 7, display, controls), "ticket", 15);
    }

    private Control RefitRow(int id)
    {
        int level = Game.Refits[id], cost = Game.RefitCost(id);
        bool seats = TrainGame.CarTypes[id].Seats > 0;
        int current = seats ? Game.CarSeats(id) : Game.CarTons(id);
        int next = seats ? Game.CarSeats(id, next: true) : Game.CarTons(id, next: true);
        string unit = seats ? "座" : "吨";
        var progress = Row(3);
        for (int i = 0; i < TrainGame.MaxRefitLevel; i++)
            progress.Children.Add(Box(new Panel { Width = 9, Height = 5 }, i < level ? "Green" : "Edge", 0, 0));
        var rank = Col(3, Text($"{level} / {TrainGame.MaxRefitLevel} 级", 14, "Green", true), progress);
        var label = Row(7, Text("同型扩容", 14, "Ink", true), rank);
        if (cost == 0)
            return Side("Auto,*,Auto", 12, label, Text($"每节 {current} {unit}", 14, "Muted"), Text("已满级", 14, "Green", true));
        var gain = Text($"每节 {current} → {next} {unit}", 14, "Green", true);
        var refit = Btn(Row(5, Text($"升至 {level + 1} 级", 13, "Ink", true), Price("coin", cost, "Ink", 13)),
            () => Change(Order("refit", id), $"{TrainGame.CarTypes[id].Name}扩容至 {level + 1} 级，每节 {next} {unit}", cue: Cue.Upgrade),
            "tile", "同型扩容");
        refit.Padding = new Thickness(9, 4, 9, 6);
        refit.IsEnabled = Game.Coins >= cost;
        Hint(refit, $"花 {cost:#,0} 金币升级所有{TrainGame.CarTypes[id].Name}，每节 {current} → {next} {unit}");
        return Side("Auto,*,Auto", 8, label, new Viewbox
        {
            Child = gain, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left
        }, refit);
    }

    private StackPanel MountQuantity(int count, int maximum, int available, int price)
    {
        void SetQuantity(int n)
        {
            quantity = n;
            RefreshWorkspace(n > 1 ? "−" : "＋");
        }
        var minus = Link("−", () => SetQuantity(count - 1));
        var plus = Link("＋", () => SetQuantity(count + 1));
        int affordable = (int)Math.Min(maximum, available + decimal.Floor(Game.Coins / price));
        bool limited = affordable > 0 && affordable < maximum;
        var fill = limited ? Link($"可挂 {affordable} 节", () => SetQuantity(affordable))
            : Link("挂满", () => SetQuantity(maximum));
        if (limited) fill.Width = 90;
        minus.IsEnabled = count > 1;
        plus.IsEnabled = count < maximum;
        fill.IsEnabled = limited ? count != affordable : count < maximum;
        Hint(minus, "减少一节");
        Hint(plus, "增加一节");
        Hint(fill, limited ? "按库存和余额预览可挂数量" : "预览最大挂载数量");
        return Row(6, minus, Text($"{count} 节", 15, "Ink", true), plus, fill);
    }

    private Control ConsistForecast(List<int> current, List<int> proposed, int id, bool removing, out string? warning)
    {
        warning = null;
        int count = proposed.Count - current.Count;
        var car = TrainGame.CarTypes[id];
        string benefit = removing ? "卸下后" : car.Seats > 0 ? $"座位 +{Game.CarSeats(id) * count}" :
            car.Tons > 0 ? $"货位 +{Game.CarTons(id) * count} 吨" : "加挂后";
        var change = Text(benefit, 15, "Ink", true);
        if (Game.Manual) return Side("Auto,*", 14, change, Text("本次收入取决于手动配载的订单", 13, "Muted"));
        if (Game.Idle && !hasDraft) PreparePlan();
        var comparison = Game.CompareConsists(proposed, stops, repeat, strategy, routeStart);
        if (comparison is not { } pair)
            return Side("Auto,*", 14, change, Text(Game.Idle ? "先选好线路，再查看编组收益" : "换编后将停靠，请规划下一趟线路", 13, "Muted"));

        var (before, after) = pair;
        bool unused = !removing && (car.Seats > 0 || car.Tons > 0) && (after.LoadedCarMask >> current.Count) == 0;
        decimal from = decimal.Round(before.Hourly), to = decimal.Round(after.Hourly);
        string tone = to < from ? "Warm" : to > from ? "Green" : "Ink";
        string delta = to == from ? "持平" : (to > from ? "+" : "−") + Num(Math.Abs(to - from));
        var speed = Text($"首段 {after.Speed:0.#} km/h", 14, "Muted");
        speed.HorizontalAlignment = HorizontalAlignment.Center;
        var preview = Side("Auto,*,Auto", 10, change, speed,
            Row(6, new Pixel("coin", 18), Text("时薪", 14, "Muted"), Text(delta, 17, tone, true)));
        bool loop = Game.Idle ? repeat : Game.PendingRoute == null ? Game.Repeat : Game.PendingRepeat;
        string range = loop ? "按后两圈折算时薪" : "按剩余行程折算时薪";
        Hint(preview, $"从{Station(after.Path[0])}出发的首段速度 {before.Speed:0.#} → {after.Speed:0.#} km/h。\n" +
            $"{range} {from:#,0} → {to:#,0} 金币，不扣购车费用。");
        warning = unused ? "新车暂无订单" :
            !removing && after.Hourly < before.Hourly && after.Speed < before.Speed
                ? "减速后收入下降" : null;
        return preview;
    }

    private Control Shortfall(int cost) => Row(7, Text("还差", 14, "Muted", true),
        Price("coin", decimal.Ceiling((cost - Game.Coins) * 100) / 100, "Ink", 14));

    private Control Upgrades()
    {
        string[] about = [Game.Idle ? "提高列车基础时速" : "下次发车时提速", "多挂一节，车厢另购", "减轻重载时的降速",
            "缩短上下客和装卸时间", "提高每位旅客的票价", "提高每吨货物的运价"];
        if (Game.Slots == TrainGame.MaxSlots) about[1] = "已达到挂位上限";
        int[] icons = [15, 12, 6, 22, 1, 27];
        var bench = Side("*,*", 12, Rack(0, "机车改装"), Rack(3, "运营升级"));
        return Scroll(bench);

        Control Rack(int first, string heading)
        {
            var title = Row(8, new Pixel(first == 0 ? "gear" : "journal", 22), Text(heading, 17, Gold, true));
            var paper = Rows("*,1,*,1,*", 0, Upgrade(first), Box(new Panel(), "Edge", 0, 0),
                Upgrade(first + 1), Box(new Panel(), "Edge", 0, 0), Upgrade(first + 2));
            paper.MinHeight = 270;
            title.Margin = new Thickness(8, 0, 0, 0);
            return Rows("26,*", 5, title, FrameBox(paper, "ticket", 13));
        }

        Control Upgrade(int i)
        {
            int id = i, level = Game.Levels[i], cost = Game.UpgradeCost(i);
            string name = TrainGame.Upgrades[i];
            bool ready = cost > 0 && Game.Coins >= cost;
            var label = Row(10, Text(name, 18, "Ink", true),
                Text($"{level} / {TrainGame.MaxUpgradeLevel} 级", 13, "Muted"));
            var current = Game.UpgradeValue(i);
            var values = cost == 0 ? Row(0, Text(current, 18, "Green", true)) :
                Row(6, Text(current.Split(' ')[0], 16, "Muted", true), Text("→", 15, "Warm", true),
                    Text(Game.UpgradeValue(i, true), 18, "Green", true));
            var preview = new Viewbox
            {
                Child = values,
                StretchDirection = Avalonia.Media.StretchDirection.DownOnly,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            var details = Col(4, label, preview, Text(about[i], 13, "Muted"));
            var dial = new UpgradeDial(icons[i], level) { MaxWidth = 122, MaxHeight = 122 };
            bool suggested = ready && i == 0 && Game.Levels.All(n => n == 0);
            if (suggested) label.Children.Add(Text("推荐", 12, "Warm", true));
            string color = suggested ? Deep : Cream;
            Control caption = ready ? Row(6, Text("升级", 14, color, true), Price("coin", cost, color, 14)) :
                cost > 0 ? Shortfall(cost) : Text("已达满级", 14, "Green", true);
            var pay = Btn(new Viewbox
            {
                Child = caption,
                StretchDirection = StretchDirection.DownOnly
            }, () => Change(Order("upgrade", id), !Game.Idle && id == 0 ? "速度升级完成，下次发车生效" :
                name + "升级完成", cue: Cue.Upgrade),
                !ready ? "print" : suggested ? "go" : "action", cost == 0 ? "已达满级" : "升级" + name);
            pay.IsEnabled = ready;
            if (!ready) pay.Opacity = 1;
            if (cost > 0) Hint(pay, $"花 {cost:#,0} 金币升级{name}，升至 {Game.UpgradeValue(i, true)}");
            pay.Height = 42;
            pay.Padding = new Thickness(7, 5, 7, 7);
            pay.HorizontalAlignment = HorizontalAlignment.Stretch;
            pay.VerticalAlignment = VerticalAlignment.Center;
            var action = new Grid { MaxWidth = 150, Children = { pay } };
            return Side("23*,44*,33*", 8, dial, details, action);
        }
    }

}

// Adjacent bays share a rail and couplers, while each position keeps its own
// keyboard, tooltip and hit target. A preview never replaces an attached car.
internal sealed class YardBay(int? car, int stage, bool preview, bool selected) : Control
{
    static YardBay() => AffectsRender<YardBay>(ThemeVariantScope.ActualThemeVariantProperty);

    internal const int RailInset = 21;
    private static readonly IBrush Ballast = Brush.Parse("#11242A");
    private static readonly IBrush Rail = Brush.Parse("#B5C4BB");
    private static readonly IBrush Timber = Brush.Parse("#A26B42");
    private static readonly IBrush Brass = Brush.Parse("#FFC257");
    private static readonly IBrush Chosen = Brush.Parse("#4B6147");
    private static readonly IBrush Shadow = Brush.Parse("#132D32");
    private int? movedCar;
    private bool dropTarget;

    internal void PreviewMove(int? model, bool target)
    {
        if (movedCar == model && dropTarget == target) return;
        movedCar = model;
        dropTarget = target;
        InvalidateVisual();
    }

    internal static Size SpriteSize(Size bay, PixelSize sprite)
    {
        var scale = Math.Min((bay.Width - 4) / sprite.Width, (bay.Height - RailInset - 2) / sprite.Height);
        return new Size(Math.Round(sprite.Width * scale), Math.Round(sprite.Height * scale));
    }

    public override void Render(DrawingContext dc)
    {
        double width = Bounds.Width, rail = Bounds.Height - RailInset;
        if (width < 8 || rail < 8) return;
        using var pixels = dc.PushRenderOptions(new RenderOptions { EdgeMode = EdgeMode.Aliased,
            BitmapInterpolationMode = BitmapInterpolationMode.MediumQuality });
        bool highlight = dropTarget || (selected && movedCar == null);
        if (highlight)
        {
            dc.FillRectangle(Chosen, new Rect(1, 0, width - 2, Bounds.Height));
            dc.FillRectangle(Brass, new Rect(1, dropTarget ? rail - 2 : 0, width - 2, 2));
        }
        dc.FillRectangle(Ballast, new Rect(0, rail, width, 4));
        dc.FillRectangle(highlight ? Brass : Rail, new Rect(0, rail, width, 1));
        for (double x = 3; x + 6 < width; x += 12)
            dc.FillRectangle(Timber, new Rect(x, rail + 2, 6, 2));
        if (dropTarget) return;
        if ((movedCar ?? car) is not int type)
        {
            dc.FillRectangle(Shadow, new Rect(3, 2, width - 6, rail - 4));
            dc.FillRectangle(Rail, new Rect(width / 2 - 1, rail / 2 - 7, 2, 14));
            dc.FillRectangle(Rail, new Rect(width / 2 - 7, rail / 2 - 1, 14, 2));
            return;
        }
        bool engine = type < 0;
        var sprite = MiniTrain.Sprite(type, engine ? stage : 0, ActualThemeVariant == ThemeVariant.Dark, 3);
        var (w, h) = SpriteSize(Bounds.Size, sprite.PixelSize);
        dc.FillRectangle(Ballast, new Rect(engine ? width / 2 : 0, rail - 9, engine ? width / 2 : width, 3));
        using var opacity = dc.PushOpacity(preview ? .65 : 1);
        // Preserve slot order from left to right, with the cab outboard.
        using var placement = dc.PushTransform(Matrix.CreateScale(engine ? -1 : 1, 1) *
            Matrix.CreateTranslation(Math.Round(width / 2), rail));
        dc.DrawImage(sprite, new Rect(-Math.Round(w / 2), -h, w, h));
    }
}
