using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Hola.Train;

internal partial class TrainWindow
{
    private sealed class CompanionPanel : Grid
    {
        private readonly TrainWindow window;
        private readonly TextBlock destination = Text("", 14, Cream, true);
        private readonly TextBlock remaining = Text("", 13, Gold, true);
        private readonly Border tools;
        private double hideAt;
        private bool keyboard;

        public CompanionPanel(TrainWindow window)
        {
            this.window = window;
            Background = Brushes.Transparent;
            string PinText() => window.Topmost ? "取消置顶" : "置顶";
            var label = Text(PinText(), 13, window.Topmost ? Gold : Cream, true);
            var pin = Btn(label, () =>
            {
                window.Profile.TopmostMini = window.Topmost = !window.Topmost;
                label.Text = PinText();
                label.Foreground = Brush.Parse(window.Topmost ? Gold : Cream);
                window.Save();
            }, "hud", "切换置顶");
            var expand = Btn(Text("展开", 13, Cream, true), window.ToggleMini, "hud", "展开列车");
            pin.Padding = expand.Padding = new Thickness(9, 4);
            // Reserve the width of 取消置顶 so toggling doesn't move either target.
            pin.MinWidth = pin.Padding.Left + pin.Padding.Right + 4 * label.FontSize;
            var divider = Box(new Panel(), "#7289ACA1", 0, 0);
            divider.Height = 16;
            var dock = Side("*,Auto,1,Auto,Auto", 5, destination, remaining, divider, WithFocus(pin), WithFocus(expand));
            tools = Box(dock, "#EB163331", 0, 5);
            tools.Margin = new Thickness(8);
            tools.HorizontalAlignment = HorizontalAlignment.Right;
            tools.VerticalAlignment = VerticalAlignment.Top;
            tools.Padding = new Thickness(11, 2, 2, 2);
            // Keep the buttons in the tab order, but let drags pass through hidden controls.
            tools.Opacity = 0;
            tools.IsHitTestVisible = false;
            if (!window.Profile.ReducedMotion)
                tools.Transitions = new Transitions
                {
                    new DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromMilliseconds(165), Easing = new CubicEaseOut() }
                };
            Children.Add(tools);
            PointerEntered += (_, _) => Reveal();
            PointerMoved += (_, _) => Reveal();
            PointerExited += (_, _) => Hide();
            PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
                if (e.ClickCount == 2) window.ToggleMini();
                else window.BeginMoveDrag(e);
            };
        }

        private Grid WithFocus(Button button)
        {
            // Keep the focus ring inside the fading overlay, in the same coordinates as the button.
            button.FocusAdorner = null;
            var ring = new Border
            {
                IsHitTestVisible = false, IsVisible = false, BorderBrush = Brush.Parse(Gold),
                BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(5)
            };
            button.GotFocus += (_, e) =>
            {
                keyboard = ring.IsVisible = e.NavigationMethod != NavigationMethod.Pointer;
                Reveal();
            };
            button.LostFocus += (_, _) => keyboard = ring.IsVisible = false;
            return new Grid { Children = { button, ring } };
        }

        private void Reveal()
        {
            hideAt = window.watch.Elapsed.TotalSeconds + 2;
            if (tools.IsHitTestVisible) return;
            tools.IsHitTestVisible = true;
            Refresh();
            tools.Opacity = 1;
        }

        private void Hide()
        {
            if (keyboard) return;
            if (tools.IsKeyboardFocusWithin) window.FocusManager?.ClearFocus();
            tools.IsHitTestVisible = false;
            tools.Opacity = 0;
        }

        // The game clock also ticks when paused or using reduced motion.
        public void Refresh()
        {
            if (!tools.IsHitTestVisible) return;
            if (!keyboard && !tools.IsPointerOver && window.watch.Elapsed.TotalSeconds >= hideAt)
            {
                Hide();
                return;
            }
            var game = window.Game;
            destination.Text = Station(game.Idle ? game.Station : game.Next);
            remaining.Text = game.AwaitingDispatch ? "等待调度" : game.Idle ? "待发车" : window.Active.Paused ? "已暂停" : Clock(game.ToArrival);
        }
    }
}
