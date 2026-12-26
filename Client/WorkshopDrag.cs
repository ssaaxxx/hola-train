using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace Hola.Train;

internal partial class TrainWindow
{
    private Action? cancelYardDrag;

    private void EnableCarDrag(Grid tracks, (Button Node, YardBay Bay)[] slots, int[] order, Action<string?> showMove)
    {
        static bool WithinClickRange(Point delta) => Math.Max(Math.Abs(delta.X), Math.Abs(delta.Y)) < 6;
        var offset = new TranslateTransform();
        var ghost = new Image { IsVisible = false, RenderTransform = offset };
        RenderOptions.SetBitmapInterpolationMode(ghost, BitmapInterpolationMode.MediumQuality);
        var overlay = new Canvas { IsHitTestVisible = false, Children = { ghost } };
        Grid.SetColumnSpan(overlay, tracks.ColumnDefinitions.Count);
        Grid.SetRowSpan(overlay, tracks.RowDefinitions.Count);
        tracks.Children.Add(overlay);

        IPointer? pointer = null;
        Point start = default;
        int from = -1, target = -1;
        bool dragging = false;
        List<int>? plan = null;

        bool Current() => !away && session != null && tab == 2 && !Mask.IsVisible &&
            tracks.IsAttachedToVisualTree() && Game.ManualConsistError == null &&
            (Game.PendingCars ?? Game.Cars).SequenceEqual(order);

        // The destination is the final numbered bay, including when moving across rows.
        List<int>? Move(int source, int destination)
        {
            if (source == destination || destination < 0 || destination >= order.Length) return null;
            var result = order.ToList();
            result.RemoveAt(source);
            result.Insert(destination, order[source]);
            return result.SequenceEqual(order) ? null : result;
        }

        int Hit(Point at) => Array.FindIndex(slots, slot => slot.Node.Bounds.Contains(at));

        void Cancel()
        {
            if (pointer is not { } active) return;
            pointer = null;
            cancelYardDrag = null;
            if (dragging)
            {
                ghost.IsVisible = false;
                showMove(null);
                foreach (var slot in slots) slot.Bay.PreviewMove(null, false);
                dragging = false;
                plan = null;
            }
            if (active.Captured == slots[from].Node) active.Capture(null);
        }

        void Preview(Point at)
        {
            var delta = at - start;
            var source = slots[from].Node;
            if (!dragging)
            {
                if (WithinClickRange(delta)) return;
                dragging = true;
                ToolTip.SetIsOpen(source, false);
                var sprite = MiniTrain.Sprite(order[from], 0, ActualThemeVariant == ThemeVariant.Dark, 3);
                ghost.Source = sprite;
                (ghost.Width, ghost.Height) = YardBay.SpriteSize(slots[from].Bay.Bounds.Size, sprite.PixelSize);
            }
            offset.X = Math.Round(source.Bounds.Center.X + delta.X - ghost.Width / 2);
            offset.Y = Math.Round(Math.Clamp(source.Bounds.Bottom + delta.Y - YardBay.RailInset - 8 - ghost.Height,
                0, Math.Max(0, tracks.Bounds.Height - ghost.Height)));
            var next = Hit(at);
            if (target == next) return;
            target = next;
            ghost.IsVisible = target >= 0;
            plan = Move(from, target);
            string action = target < 0 ? "松开取消" : plan == null ? "顺序不变" : $"松开移至第 {target + 1} 节";
            showMove($"第 {from + 1} 节  {TrainGame.CarTypes[order[from]].Name}    {action}");
            for (int i = 0; i < slots.Length; i++)
                slots[i].Bay.PreviewMove(target < 0 ? null : plan?[i] ?? order[i], i == target);
        }

        tracks.DetachedFromVisualTree += (_, _) => Cancel();
        for (int i = 0; i < slots.Length; i++)
        {
            int pos = i;
            var node = slots[pos].Node;
            // Own the press before Button starts its click gesture. Only a stationary
            // release on the original bay may activate the normal selection action.
            node.AddHandler(PointerPressedEvent, (_, e) =>
            {
                if (e.GetCurrentPoint(node).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed) return;
                e.Handled = true;
                if (pointer != null || !Current()) return;
                start = e.GetPosition(tracks);
                from = pos;
                target = -2;
                pointer = e.Pointer;
                cancelYardDrag = Cancel;
                node.Focus(NavigationMethod.Pointer);
                pointer.Capture(node);
            }, RoutingStrategies.Tunnel);
            node.PointerMoved += (_, e) =>
            {
                if (e.Pointer != pointer) return;
                e.Handled = true;
                if (!e.GetCurrentPoint(node).Properties.IsLeftButtonPressed) Cancel();
                else Preview(e.GetPosition(tracks));
            };
            node.PointerCaptureLost += (_, e) => { if (e.Pointer == pointer) Cancel(); };
            node.AddHandler(PointerReleasedEvent, (_, e) =>
            {
                if (e.Pointer != pointer || e.InitialPressMouseButton != MouseButton.Left) return;
                e.Handled = true;
                var at = e.GetPosition(tracks);
                var hit = Hit(at);
                var click = !dragging && hit == pos && WithinClickRange(at - start);
                var move = dragging && hit == target ? plan : null;
                Cancel();
                if (!node.IsEffectivelyEnabled || !Current()) return;
                if (click) node.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                else if (move != null) ApplyPlan(move);
            }, RoutingStrategies.Tunnel);
            node.KeyDown += (_, e) =>
            {
                if (e.KeyModifiers != KeyModifiers.Alt || e.Key is not (Key.Left or Key.Right)) return;
                e.Handled = true;
                if (pointer != null || !Current()) return;
                int to = pos + (e.Key == Key.Left ? -1 : 1);
                if (Move(pos, to) is { } moved) ApplyPlan(moved, SlotName(to, order[pos]));
                else if (to >= 0 && to < slots.Length) slots[to].Node.Focus(NavigationMethod.Tab);
            };
        }
    }
}
