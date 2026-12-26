using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Hola.Train;

internal partial class TrainWindow
{
    private int selectedTech = TrainGame.QuickBoarding;
    private readonly List<int> researchPath = [];
    private static readonly int[][][] Dependencies =
        Enumerable.Range(0, TrainGame.Technologies.Length).Select(TrainGame.Prerequisites).ToArray();

    private static bool HasPrerequisite(int id, int prerequisite) =>
        Dependencies[id].Any(group => group.Contains(prerequisite));

    private static IEnumerable<int> ChildrenOf(int id) =>
        Enumerable.Range(0, Dependencies.Length).Where(next => HasPrerequisite(next, id));

    private void OpenResearch(int id)
    {
        researchPath.Clear();
        selectedTech = id;
        Switch(3);
    }

    private void SelectTech(int id, bool followLink = false)
    {
        if (!followLink) researchPath.Clear();
        else if (id != selectedTech)
        {
            // A prerequisite may link back to its dependent. Collapse the
            // loop so repeated clicks cannot create an endless back trail.
            int index = researchPath.IndexOf(id);
            if (index < 0) researchPath.Add(selectedTech);
            else researchPath.RemoveRange(index, researchPath.Count - index);
        }
        bool returnFocus = View.IsKeyboardFocusWithin;
        var focused = FocusManager?.GetFocusedElement() as Button;
        var method = focused?.Classes.Contains(":focus-visible") == true ? NavigationMethod.Tab : NavigationMethod.Unspecified;
        selectedTech = id;
        Rebuild();
        if (returnFocus && View.Content is Control page)
            page.Loaded += (_, _) =>
            {
                if (View.Content == page && !Mask.IsVisible)
                    page.GetVisualDescendants().OfType<TreeTracks>().FirstOrDefault()?.Children[id].Focus(method);
            };
    }

    private string ResearchHint(int id)
    {
        var tech = TrainGame.Technologies[id];
        string state = Game.Research.Contains(id) ? "已完成研究" :
            Game.ResearchRequirement(id) ?? (Game.Points < tech.Cost ?
                $"还差 {tech.Cost - Game.Points:#,0.####} 科技点" : $"可研究，需 {tech.Cost:#,0} 科技点");
        return $"{tech.Name}  {state}\n{tech.Effect}";
    }

    private string ResearchPreview(int id)
    {
        if (Game.Research.Contains(id)) return "已学会";
        var tech = TrainGame.Technologies[id];
        if (Game.ResearchRequirement(id) == null)
            return Game.Points >= tech.Cost ? "可研究" : $"需 {Num(tech.Cost)} 点";
        if (Dependencies[id] is [[var first]]) return $"先学{TrainGame.Technologies[first].Name}";
        if (id < 25)
            return string.Join(" × ", Dependencies[id].Select(g => TrainGame.Technologies[g[0]].Branch));
        return id < TrainGame.Express ? tech.Branch + "专精" : "旗舰方案";
    }

    private Control Research()
    {
        int n = Game.Research.Count;
        var next = Game.NextOfflineTier;
        string milestone = next.Count == 0 ? "已达上限" : $"再学 {next.Count - n} 项升至 {next.Hours} 小时";
        var headingRow = Row(9, new Pixel("science", 28), Text("科技树", 19, Gold, true), Text($"{n} / {Dependencies.Length}", 14, Cream, true));
        int model = Array.FindIndex(TrainGame.CarTypes, car => car.RequiredTech == selectedTech);
        if (researchPath.Count > 0)
        {
            int previous = researchPath[^1];
            headingRow.Children.Add(Link("返回" + TrainGame.Technologies[previous].Name, () => SelectTech(previous, true)));
        }
        int available = 0;
        var tree = new TreeTracks(selectedTech, Game.Research, Game.ResearchRequirement(selectedTech) != null);
        for (int i = 0; i < Dependencies.Length; i++)
        {
            int id = i;
            var tech = TrainGame.Technologies[id];
            bool done = Game.Research.Contains(id);
            bool locked = Game.ResearchRequirement(id) != null;
            bool ready = !done && !locked && Game.Points >= tech.Cost;
            if (ready) available++;
            bool chosen = id == selectedTech;
            bool needed = tree.Needs(id);
            bool related = tree.Following.Contains(id);
            string style = chosen ? "go" : ready ? "action" : !locked && !done ? "plate" : "landmark";
            string color = chosen ? Deep : ready ? Cream : done ? "#A1F6D0" : needed ? Gold :
                related ? "#CCF3E5" : locked ? "#B3CAC9" : Cream;
            bool active = Game.Flagship == id;
            var icon = new TechIcon(i, 18) { Opacity = locked && !chosen && !needed && !related ? .68 : 1 };
            var title = Text(tech.Name, tech.Name.Length > 4 ? 12 : 13, color, !locked || chosen || needed || related);
            var label = Row(2, icon, title);
            if (active || done) label.Children.Add(Text(active ? "★" : "✓", 12, chosen ? Deep : active ? Gold : "#A1F6D0", true));
            // Completed groups may have no lit track. They still offer the
            // same return path as the corresponding links in the inspector.
            bool linked = chosen || related || HasPrerequisite(selectedTech, id);
            var item = Btn(label, () => SelectTech(id, linked), style, tech.Name);
            Hint(item, ResearchHint(id));
            item.Padding = new Thickness(3, 1, 3, 2);
            item.MinHeight = 0;
            item.HorizontalAlignment = HorizontalAlignment.Stretch;
            item.VerticalAlignment = VerticalAlignment.Stretch;
            // Keep Chinese text at a native font size instead of scaling glyphs.
            item.SizeChanged += (_, e) =>
            {
                bool compact = e.NewSize.Width < 116;
                bool roomy = e.NewSize.Width >= 148 && e.NewSize.Height >= 42;
                icon.IsVisible = !compact || !done || tech.Name.Length <= 4;
                icon.Width = icon.Height = compact ? 18 : roomy ? 32 : 24;
                label.Spacing = compact ? 2 : roomy ? 6 : 4;
                title.FontSize = compact && tech.Name.Length > 4 ? 12 : roomy ? 15 : 13;
            };
            tree.Children.Add(item);
        }
        var progress = Bar((double)n / Dependencies.Length, "#9FCC65", 11);
        progress.MaxWidth = 260;
        var status = Side("Auto,*,Auto", 15, headingRow, progress,
            Row(9, new Pixel("clock", 24), Text($"离线运营 {Game.OfflineHours} 小时", 14, Cream, true),
                Text(milestone, 13, Cream)));
        if (available > 0) headingRow.Children.Add(Text($"可研究 {available} 项", 14, "#B5F39D", true));
        status.Margin = new Thickness(10, 0, 10, 0);
        foreach (var (name, first) in new[] { ("基础", 0), ("分支", 5), ("交叉研究", 15), ("专精", 25), ("旗舰方案", TrainGame.Express) })
        {
            var price = Price("science", TrainGame.Technologies[first].Cost, "#9DE7F3", 13);
            var heading = Row(8, Text(name, 14, Soft, true), price);
            heading.HorizontalAlignment = HorizontalAlignment.Center;
            tree.SizeChanged += (_, e) => price.IsVisible = e.NewSize.Width >= 740;
            tree.Children.Add(heading);
        }
        var discovery = Text("行车发现", 14, Gold, true);
        discovery.HorizontalAlignment = HorizontalAlignment.Center;
        tree.Children.Add(discovery);
        var detail = TechCard(selectedTech, model);
        var chart = FrameBox(new Grid { Children = { tree.Lines, tree } }, "blueprint", 9);
        var panels = Side("3*,*", 10, chart, detail);
        panels.ColumnDefinitions[1].MinWidth = 242;
        panels.ColumnDefinitions[1].MaxWidth = 354;
        var content = Rows("38,*", 6, status, panels);
        content.Margin = new Thickness(13, 3, 13, 6);
        return content;
    }

    private Control TechCard(int id, int model)
    {
        var tech = TrainGame.Technologies[id];
        bool done = Game.Research.Contains(id);
        bool flagship = id is >= TrainGame.Express and <= TrainGame.Tour;
        string? unmet = Game.ResearchRequirement(id);
        string? condition = flagship ? Game.FlagshipCondition(id) : null;
        bool affordable = Game.Points >= tech.Cost;
        string state = Game.Flagship == id ? condition == null ? "已启用" : "待生效" :
            done ? flagship ? "未启用" : "已学会" : unmet != null ? "待解锁" :
            affordable ? "可研究" : "点数不足";
        bool ready = done ? !flagship || Game.Flagship == id && condition == null : unmet == null && affordable;
        var title = Col(5, Row(10, Text(tech.Branch, 13, Soft), Text(state, 13, ready ? "#BCF094" : Gold, true)),
            Text(tech.Name, 19, Cream, true));
        Control artwork = model < 0 ? new TechIcon(id, 48) : new Vehicle(model, 0, 72);
        artwork.HorizontalAlignment = HorizontalAlignment.Center;
        artwork.VerticalAlignment = VerticalAlignment.Center;
        var figure = new Grid { Width = 74, Height = 64, Children = { new DraftingGrid(), artwork } };
        var top = FrameBox(Side("Auto,*", 9, figure, title), "blueprint", 8);
        var effect = Para(tech.Effect, 15, "Ink");
        effect.FontWeight = FontWeight.Bold;
        var info = Col(7, effect);
        info.Margin = new Thickness(0, 0, 8, 0);
        info.VerticalAlignment = VerticalAlignment.Top;
        var previews = new List<Control>();
        var requires = Dependencies[id];
        if (model >= 0)
        {
            var car = TrainGame.CarTypes[model];
            info.Children.Add(Para(car.Effect, 13));
            var depot = Btn(Side("*,Auto", 4, Text("查看" + car.Name + "  ›", 14, "Green", true),
                Price("coin", car.Price, "Muted", 13)), () => InspectModel(model), "tile", "查看" + car.Name);
            depot.Padding = new Thickness(9, 5, 9, 7);
            info.Children.Add(Fill(depot));
        }
        if (flagship)
        {
            if (condition != null)
                info.Children.Add(Para("生效条件    " + condition, 13, "Warm"));
            if (Game.Flagship != id && Game.Flagship != -1)
            {
                var active = TrainGame.Technologies[Game.Flagship];
                var impact = Game.FlagshipCondition(Game.Flagship) == null ? "失去以下效果" : "以下效果当前未生效";
                info.Children.Add(Para($"启用后将替换「{active.Name}」，{impact}", 13, "Warm"));
                info.Children.Add(Para(active.Effect, 13));
            }
            else info.Children.Add(Para("同时只能启用一项。切换不影响当前路段和已接订单。", 13));
        }
        if (requires.Length > 0)
        {
            string hint = flagship ? $"任选两项，已学 {requires.Count(g => g.Any(Game.Research.Contains))} 项" :
                requires.Length > 1 ? "每组任选一项" : unmet == null ? "已满足" : "先学这一项";
            info.Children.Add(Section("前置研究", hint));
            if (flagship)
                info.Children.Add(Choices(requires.SelectMany(group => group), compare: true));
            else
            {
                foreach (var group in requires)
                {
                    if (group.Length > 1)
                        info.Children.Add(Side("*,Auto", 4, Text(TrainGame.Technologies[group[0]].Branch + "研究", 13, "Muted"),
                            group.Any(Game.Research.Contains) ? Text("已满足", 12, "Green", true) : Text("还需 1 项", 12, "Warm")));
                    info.Children.Add(Choices(group));
                }
            }
        }
        if (id >= 35)
        {
            info.Children.Add(Section("行车目标"));
            info.Children.Add(Para(unmet ?? "已达成行车目标", 14, unmet == null ? "Green" : "Muted"));
            if (!done && unmet != null)
            {
                info.Children.Add(Section("当前编组", $"{cars.Length} 节    {cars.Distinct().Count()} 种车厢"));
                var train = new MiniTrain(Game.EngineStage, cars, world);
                var size = train.Fit(192, 44);
                train.Width = size.Width;
                train.Height = size.Height;
                info.Children.Add(train);
            }
        }
        else if (id < 30)
        {
            if (id < 5)
            {
                string help = id switch
                {
                    0 => "适合单向运货、空车折返的线路。满载运行时不提速。",
                    TrainGame.ReservePassengers => "适合班次较少的客运线。两站开放后，旅客就会开始候车。",
                    TrainGame.ReserveFreight => "适合班次较少的货运线。两站开放后，货场就会开始备货。",
                    TrainGame.QuickBoarding when Game.Seats == 0 => "当前没有客车。试试货场扩建，储备更多货物。",
                    TrainGame.QuickBoarding => Game.BoardingSecondsSaved() switch
                    {
                        > 0 and int saved => $"按当前线路估算，从下一站起每圈节省 {saved} 秒。",
                        null => "适合频繁停站的客运列车。安排循环线可估算每圈节省的时间。",
                        _ => "按当前客流和编组估算，下圈用时不会缩短。"
                    },
                    _ => done ? $"已测绘 {Game.Visited.Count} 座车站。" :
                        $"已到访 {Game.Visited.Count} 站，研究后立即补发 {Game.Visited.Count * TrainGame.SurveyPoints} 科技点。"
                };
                info.Children.Add(Para(help, 13));
            }
            info.Children.Add(Section("后续研究", "点选查看"));
            info.Children.Add(Choices(ChildrenOf(id), compare: id < 5));
            if (id < 5 && Game.Research.Count == 0)
            {
                string start = affordable ? "点「研究」立即学会。\n其他方向以后也能学。" :
                    "送达旅客或货物可赚科技点。\n攒够后任选一项基础研究。";
                info.Children.Add(Box(Para(start, 13, "Green"), "Wash", 9, 4));
            }
        }
        var footer = Col(8);
        if (!done && (unmet != null || !affordable))
        {
            footer.Children.Add(Side("*,Auto", 4, Text("研究费用", 13, "Muted"), Price("science", tech.Cost)));
            if (unmet == null)
            {
                footer.Children.Add(Bar((double)(Game.Points / tech.Cost), "#5ABB98", 10));
                footer.Children.Add(Text($"还差 {tech.Cost - Game.Points:#,0.####} 科技点", 14, "Warm", true));
            }
            else if (requires.Length > 0)
                footer.Children.Add(Text("沿金线查看前置，按 Esc 返回", 13, "Warm", true));
            else footer.Children.Add(Text("达成行车目标后可研究", 13, "Warm", true));
        }
        else if (!done || flagship)
        {
            if (flagship && !done) footer.Children.Add(Text("研究后手动启用", 13, "Green", true));
            string action = !done ? "研究" : Game.Flagship == id ? "停用" : "启用";
            Control label = done ? Text(action, 16, Cream, true) :
                Row(18, Text(action, 16, Deep, true), Price("science", tech.Cost, Deep));
            var button = Btn(label, () =>
            {
                Change(Order(done ? "flagship" : "learn", id),
                    action + "成功    " + tech.Name, cue: done ? Cue.None : Cue.Research);
            }, done ? "action" : "go", action);
            button.Height = 42;
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            footer.Children.Add(button);
        }
        var card = FrameBox(Rows("Auto,*,Auto", 10, top, Scroll(info), footer), "ticket", 14);
        card.SizeChanged += (_, e) =>
        {
            bool roomy = e.NewSize.Width >= 300 && e.NewSize.Height >= 620;
            figure.Width = roomy ? 104 : 74;
            figure.Height = roomy ? 88 : 64;
            artwork.Width = model < 0 ? roomy ? 64 : 48 : roomy ? 100 : 72;
            artwork.Height = model < 0 ? artwork.Width : artwork.Width * .54;
            info.Spacing = roomy ? 11 : 7;
            foreach (var preview in previews)
                preview.IsVisible = e.NewSize.Height >= 565;
        };
        return card;

        Control Section(string title, string hint = "")
        {
            var rule = Box(new Panel { Height = 1 }, "Edge", 0, 0);
            rule.VerticalAlignment = VerticalAlignment.Center;
            return Side("Auto,*,Auto", 6, Text(title, 14, "Green", true), rule, Text(hint, 12, "Muted"));
        }

        Control Choices(IEnumerable<int> values, bool compare = false)
        {
            var ids = values.ToArray();
            int columns = compare || ids.Length == 1 ? 1 : 2;
            var buttons = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions(columns == 1 ? "*" : "*,*"),
                RowSpacing = 4,
                ColumnSpacing = 4
            };
            for (int i = 0; i < ids.Length; i++)
            {
                int dest = ids[i];
                if (i % columns == 0) buttons.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                bool has = Game.Research.Contains(dest);
                var other = TrainGame.Technologies[dest];
                var name = Text(other.Name, columns > 1 && other.Name.Length > 4 ? 12 : 13, has ? "Green" : "Ink", true);
                var mark = Text(has ? "✓" : "›", 14, "Green", true);
                Control label;
                if (columns == 1)
                {
                    // Compare the effects of the two forks or three flagship
                    // options without opening each one and losing the overview.
                    var cost = has ? "已学会" : $"{Num(other.Cost)} 点";
                    var line = Side("Auto,*,Auto,Auto", 5, new TechIcon(dest, 18), name,
                        Text(cost, 12, has ? "Green" : "Muted"), mark);
                    label = compare ? Col(2, line, Para(other.Effect, 12)) : line;
                }
                else
                {
                    var preview = Text(ResearchPreview(dest), 12, has ? "Green" : "Muted");
                    preview.HorizontalAlignment = HorizontalAlignment.Center;
                    previews.Add(preview);
                    label = Col(1, Row(3, new TechIcon(dest, 16), name, mark), preview);
                }
                var b = Btn(label, () => SelectTech(dest, true), has ? "on" : "tile", "查看" + other.Name);
                Hint(b, ResearchHint(dest));
                b.MinHeight = 33;
                b.Padding = new Thickness(columns == 1 ? 9 : 3, 5, columns == 1 ? 9 : 3, 7);
                b.HorizontalAlignment = HorizontalAlignment.Stretch;
                if (columns == 1) b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                Grid.SetColumn(b, i % columns);
                Grid.SetRow(b, i / columns);
                buttons.Children.Add(b);
            }
            return buttons;
        }
    }

    private sealed class DraftingGrid : Control
    {
        private static readonly IBrush Line = Brush.Parse("#385CABA2"), Corner = Brush.Parse("#86C9BD");
        public override void Render(DrawingContext context)
        {
            double w = Bounds.Width, h = Bounds.Height;
            for (int x = 4; x < w; x += 8) context.FillRectangle(Line, new Rect(x, 0, 1, h));
            for (int y = 4; y < h; y += 8) context.FillRectangle(Line, new Rect(0, y, w, 1));
            foreach (int a in new[] { 0, 1 })
            foreach (int b in new[] { 0, 1 })
            {
                context.FillRectangle(Corner, new Rect(a * (w - 7), b * (h - 2), 7, 2));
                context.FillRectangle(Corner, new Rect(a * (w - 2), b * (h - 7), 2, 7));
            }
        }
    }

    // Only the five basic forks have fixed routes. Draw the cross-links from
    // the inspected tech so unrelated branches never appear to be required.
    private sealed class TreeTracks(int selected, HashSet<int> learned, bool blocked) : Panel
    {
        private static readonly int[] FlagRows = [1, 2, 4, 0, 3];
        private static readonly IBrush GridLine = Brush.Parse("#0C99C1B2"), Wire = Brush.Parse("#3A5658"),
            Back = Brush.Parse("#1E363C"), Next = Brush.Parse("#7DDEBB"), Required = Brush.Parse(Gold);
        private static readonly IBrush Done = Brush.Parse("#245650"), Goal = Brush.Parse("#4C4840"),
            Related = Brush.Parse("#28494D"), Stripe = Brush.Parse("#0D8CB8C8");
        // Flagships only need two of three options. The engine decides when to stop
        // highlighting missing prerequisites, even if a third path is still open.
        private readonly HashSet<int> litParents = blocked ? Dependencies[selected]
            .Where(group => !group.Any(learned.Contains)).SelectMany(g => g).ToHashSet() :
            Dependencies[selected].SelectMany(g => g).Where(learned.Contains).ToHashSet();
        internal bool Needs(int id) => blocked && litParents.Contains(id);
        internal readonly HashSet<int> Following = ChildrenOf(selected).ToHashSet();
        private const int Header = 31, DiscoveryGap = 28;
        private readonly Rect[] nodes = new Rect[Dependencies.Length];
        private TrackLayer? layer;
        public Control Lines => layer ??= new TrackLayer(this);
        private sealed class TrackLayer(TreeTracks chart) : Control
        {
            public override void Render(DrawingContext c) => chart.Draw(c);
        }

        protected override Size MeasureOverride(Size available)
        {
            foreach (var child in Children) child.Measure(available);
            return available;
        }

        protected override Size ArrangeOverride(Size size)
        {
            double pitch = size.Width / 5;
            double step = (size.Height - Header - DiscoveryGap) / 11;
            double width = Math.Min(196, pitch - Math.Clamp((pitch - 110) * .3 + 14, 14, 50));
            double height = Math.Min(58, step - 7);
            for (int i = 0; i < nodes.Length; i++)
            {
                int col = i switch { < 5 => 0, < 15 => 1, < 25 => 2, < 30 => 3, < 35 => 4, _ => i - 35 };
                double row = i switch
                {
                    < 5 => i * 2 + 1,
                    < 15 => i - 4.5,
                    < 25 => i - 14.5,
                    < 30 => (i - 25) * 2 + 1,
                    < 35 => FlagRows[i - 30] * 2 + 1,
                    _ => 10.5
                };
                double center = Header + row * step + (i >= 35 ? DiscoveryGap : 0);
                nodes[i] = new Rect(Math.Round((col + .5) * pitch - width / 2), Math.Round(center - height / 2),
                    Math.Floor(width), Math.Floor(height));
                Children[i].Arrange(nodes[i]);
            }
            for (int i = 0; i < 5; i++) Children[nodes.Length + i].Arrange(new Rect(i * pitch, 0, pitch, Header - 3));
            Children[^1].Arrange(new Rect(0, Header + 10 * step, size.Width, DiscoveryGap));
            Lines.InvalidateVisual();
            return size;
        }

        private void Draw(DrawingContext c)
        {
            var size = Bounds.Size;
            c.FillRectangle(Back, new Rect(size));
            for (int x = 8; x < size.Width; x += 20) c.FillRectangle(GridLine, new Rect(x, 0, 1, size.Height));
            for (int y = 8; y < size.Height; y += 20) c.FillRectangle(GridLine, new Rect(0, y, size.Width, 1));
            if (nodes[0].Width == 0) return;
            double rule = Math.Floor(Children[^1].Bounds.Center.Y);
            double stepHeight = (size.Height - Header - DiscoveryGap) / 11;
            for (int band = 0; band < 5; band += 2)
                c.FillRectangle(Stripe, new Rect(0, Header + 2 * band * stepHeight, size.Width, 2 * stepHeight));
            c.FillRectangle(Wire, new Rect(6, rule, size.Width / 2 - 44, 1));
            c.FillRectangle(Wire, new Rect(size.Width / 2 + 38, rule, size.Width / 2 - 44, 1));
            for (int i = 5; i < 15; i++) Connect(Dependencies[i][0][0], i, Wire, 2);
            foreach (int child in Following) Connect(selected, child, Next, 2);
            foreach (int parent in litParents) Connect(parent, selected, blocked ? Required : Next, 3);
            for (int i = 0; i < nodes.Length; i++)
            {
                if (i == selected) continue;
                var fill = learned.Contains(i) ? Done : Needs(i) ? Goal : Following.Contains(i) ? Related : null;
                var rect = nodes[i];
                if (fill != null) c.FillRectangle(fill, rect.Deflate(new Thickness(0, 1)), 3);
                if (litParents.Contains(i) || Following.Contains(i))
                    c.FillRectangle(Needs(i) ? Required : Next, new Rect(
                        litParents.Contains(i) ? rect.Right : rect.Left - 3, rect.Top + 4, 3, rect.Height - 8));
            }

            void Connect(int from, int to, IBrush color, int stroke)
            {
                var a = nodes[from]; var b = nodes[to];
                var start = new Point(a.Right, a.Center.Y);
                double endX = b.Left;
                if (color == Wire && Children[to] is Button { Content: Control label })
                    endX = Math.Max(endX, b.Center.X - label.DesiredSize.Width / 2 - 7);
                var end = new Point(endX, b.Center.Y);
                double pitch = size.Width / 5;
                double left = Math.Round((Math.Floor(a.Center.X / pitch) + 1) * pitch);
                double right = Math.Round(Math.Floor(b.Center.X / pitch) * pitch);
                Segment(start.X, start.Y, left, start.Y);
                if (left == right) Segment(left, start.Y, left, end.Y);
                else
                {
                    // Every link skipping a column shares one crossing near the
                    // selection. Even rows are gaps in all five columns.
                    double row = Math.Clamp(Math.Round((nodes[selected].Center.Y - Header) / (2 * stepHeight)), 1, 4);
                    double center = Math.Round(Header + 2 * row * stepHeight);
                    Segment(left, start.Y, left, center);
                    Segment(left, center, right, center);
                    Segment(right, center, right, end.Y);
                }
                Segment(right, end.Y, end.X, end.Y);
                void Segment(double x, double y, double x2, double y2)
                {
                    c.FillRectangle(color, new Rect(Math.Round(Math.Min(x, x2)) - 1, Math.Round(Math.Min(y, y2)) - 1,
                        Math.Abs(x2 - x) + stroke, Math.Abs(y2 - y) + stroke));
                }
            }
        }
    }
}
