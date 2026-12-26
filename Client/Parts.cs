using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Markup.Xaml.MarkupExtensions;
using System.Globalization;

namespace Hola.Train;

internal partial class TrainWindow
{
    private const string Cream = "#FFF6D9", Gold = "#FFCF65", Soft = "#C3D7C9", Deep = "#562F1E";
    private static readonly CultureInfo Numbers = CultureInfo.InvariantCulture;

    private static string Num(decimal value) => value switch
    {
        >= 100_000_000 => (value / 100_000_000).ToString("0.##", Numbers) + " 亿",
        >= 100_000 => (value / 10_000).ToString("0.##", Numbers) + " 万",
        _ => value.ToString("#,0.##", Numbers)
    };
    private static string Clock(double seconds)
    {
        var t = (long)Math.Max(0, Math.Ceiling(seconds));
        if (t >= 86400) return $"{t / 86400}天 {t / 3600 % 24:00}:{t / 60 % 60:00}";
        return t < 3600 ? $"{t / 60:00}:{t % 60:00}" : $"{t / 3600}:{t / 60 % 60:00}:{t % 60:00}";
    }
    private static string Station(char id) => TrainGame.CityAt(id).Name;
    private static string Names(string path) => string.Join(" → ", path.Select(Station));

    private static TextBlock Text(string value, double size = 14, string color = "Ink", bool bold = false)
    {
        var label = new TextBlock { Text = value, FontSize = size, FontWeight = bold ? FontWeight.Bold : FontWeight.Normal };
        if (color.StartsWith('#')) label.Foreground = Brush.Parse(color);
        else label.Bind(TextBlock.ForegroundProperty, new DynamicResourceExtension(color));
        return label;
    }

    private static TextBlock Para(string value, double size = 14, string color = "Muted")
    {
        var t = Text(value, size, color);
        t.TextWrapping = TextWrapping.Wrap;
        t.LineHeight = size * 1.65;
        return t;
    }

    private static Button Btn(Control label, Action click, string styles = "", string? tip = null)
    {
        var button = new Button { Content = label };
        foreach (var part in styles.Split(' ', StringSplitOptions.RemoveEmptyEntries)) button.Classes.Add(part);
        if (tip != null)
        {
            if (!button.Classes.Contains("ink") && (label is not TextBlock caption || caption.Text != tip))
                ToolTip.SetTip(button, tip);
            AutomationProperties.SetName(button, tip);
        }
        button.Click += (_, _) => click();
        return button;
    }
    private static Button Link(string name, Action click, string styles = "tile") =>
        Btn(Text(name, 14, styles == "action" ? Cream : "Ink", true), click, styles, name);

    private static void Hint(Control c, string text)
    {
        ToolTip.SetTip(c, text);
        AutomationProperties.SetHelpText(c, text);
    }

    private static Button Fill(Button button)
    {
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        return button;
    }
    private static Button Sign(string icon, string label, Action click, string styles = "night")
    {
        var b = Btn(new Pixel(icon, 24), click, styles, label);
        b.Padding = new Thickness(9, 5, 9, 7);
        return b;
    }

    private static Bezel FrameBox(Control child, string kind, double padding = 0) =>
        new() { Face = kind, Child = child, Padding = new Thickness(padding) };

    private static Border Box(Control child, string color = "Paper", int padding = 14, int radius = 9)
    {
        var box = new Border { Child = child, Padding = new Thickness(padding), CornerRadius = new CornerRadius(radius) };
        if (color == "Paper")
        {
            box.Child = null;
            box.Child = FrameBox(child, "ticket", padding + 3);
            box.Padding = default;
            return box;
        }
        if (color.StartsWith('#')) box.Background = Brush.Parse(color);
        else box.Bind(Border.BackgroundProperty, new DynamicResourceExtension(color));
        return box;
    }

    private static StackPanel Row(double gap, params Control[] children) =>
        Stack(Orientation.Horizontal, gap, children);
    private static StackPanel Col(double gap, params Control[] children) =>
        Stack(Orientation.Vertical, gap, children);
    private static StackPanel Stack(Orientation orientation, double gap, Control[] children)
    {
        var stack = new StackPanel { Orientation = orientation, Spacing = gap, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.AddRange(children);
        return stack;
    }

    private static Grid Side(string widths, double gap, params Control[] children)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions(widths), ColumnSpacing = gap };
        for (int i = 0; i < children.Length; ++i)
        {
            Grid.SetColumn(children[i], i);
            g.Children.Add(children[i]);
        }
        return g;
    }
    private static Grid Rows(string heights, double gap, params Control[] children)
    {
        var g = new Grid { RowDefinitions = new RowDefinitions(heights), RowSpacing = gap };
        for (int i = 0; i < children.Length; ++i)
        {
            Grid.SetRow(children[i], i);
            g.Children.Add(children[i]);
        }
        return g;
    }

    private static ScrollViewer Scroll(Control inner) => new()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        Content = inner
    };

    private static Grid Bar(double value, string color = "#55A279", int height = 8)
    {
        double fraction = Math.Clamp(value, 0, 1);
        var fill = Box(new Grid { Children = { new Border { Height = 2, Background = Brush.Parse("#70FFF4AD"), VerticalAlignment = VerticalAlignment.Top } } }, color, 0, 0);
        var g = Side("*,*", 0, fill);
        g.ColumnDefinitions[0].Width = new GridLength(fraction, GridUnitType.Star);
        g.ColumnDefinitions[1].Width = new GridLength(1 - fraction, GridUnitType.Star);
        g.Margin = new Thickness(2);
        return new Grid { Height = height, Children = { Box(new Panel(), "#77503C", 0, 2), g } };
    }

    private static Control Choices(string[] names, int selected, Action<int> choose)
    {
        var group = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions(string.Join(',', Enumerable.Repeat("*", names.Length))),
            ColumnSpacing = 3
        };
        void Mark(int index, bool active)
        {
            var button = (Button)group.Children[index];
            button.Classes.Set("action", active);
            button.Classes.Set("print", !active);
            var caption = (TextBlock)button.Content!;
            if (active) caption.Foreground = Brush.Parse(Cream);
            else caption.ClearValue(TextBlock.ForegroundProperty);
        }

        for (int i = 0; i < names.Length; i++)
        {
            int id = i;
            var caption = new TextBlock { Text = names[id], FontSize = 14, FontWeight = FontWeight.Bold };
            var b = Btn(caption, () =>
            {
                if (selected == id) return;
                if ((uint)selected < names.Length) Mark(selected, false);
                selected = id;
                Mark(selected, true);
                if (!group.Children[id].IsFocused) group.Children[id].Focus();
                choose(id);
            }, tip: names[id]);
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            b.Padding = new Thickness(4, 4, 4, 6);
            Grid.SetColumn(b, id);
            group.Children.Add(b);
            Mark(id, id == selected);
        }
        return Box(group, "#28756743", 3, 4);
    }

    private static StackPanel Price(string icon, decimal amount, string color = "Ink", double size = 15) =>
        Row(6, new Pixel(icon, 20), Text(Num(amount), size, color, true));
}
