using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Hola.Desktop;

namespace Hola.Train;

internal partial class TrainWindow
{
    private bool cinema;
    private double? grab;
    private double anchor, camera, target, returnTime;
    private Button? focusToggle;
    private readonly DispatcherTimer hideTools = new() { Interval = TimeSpan.FromSeconds(2) };

    private void AttachCamera()
    {
        hideTools.Tick += (_, _) =>
        {
            hideTools.Stop();
            if (!cinema || focusToggle == null || focusToggle.IsKeyboardFocusWithin || focusToggle.IsPointerOver) return;
            focusToggle.IsHitTestVisible = false;
            focusToggle.Opacity = 0;
        };
        Closed += (_, _) => hideTools.Stop();
        scenery.PointerPressed += (_, e) =>
        {
            if (mini || !e.GetCurrentPoint(scenery).Properties.IsLeftButtonPressed) return;
            if (e.ClickCount == 2) { ToggleCinema(); return; }
            if (MaxPan() <= 0) return;
            grab = e.GetPosition(scenery).X;
            anchor = target = camera;
            e.Pointer.Capture(scenery);
            e.Handled = true;
        };
        scenery.PointerMoved += (_, e) =>
        {
            if (cinema) Reveal();
            if (grab is not double x) return;
            var size = scenery.Bounds;
            double scale = TrainScene.Scale((float)size.Width, (float)size.Height - SceneFooter);
            Pan(anchor + (e.GetPosition(scenery).X - x) / scale);
        };
        scenery.PointerReleased += (_, e) =>
        {
            if (grab != null) e.Pointer.Capture(null);
        };
        scenery.PointerCaptureLost += (_, _) => { grab = null; returnTime = watch.Elapsed.TotalSeconds + 5; };
        scenery.PointerWheelChanged += (_, e) =>
        {
            if (mini || MaxPan() <= 0) return;
            Pan(target + (e.Delta.X - e.Delta.Y) * 45);
            e.Handled = true;
        };
        scenery.SizeChanged += (_, _) => RefreshCamera();
    }

    private float SceneFooter => mini || cinema ? 0 : 152;
    private double MaxPan() => TrainScene.MaxCamera((float)scenery.Bounds.Width, (float)scenery.Bounds.Height - SceneFooter, Game.EngineStage, cars);

    private void Pan(double value)
    {
        target = Math.Clamp(value, 0, MaxPan());
        returnTime = watch.Elapsed.TotalSeconds + 5;
        if (!Animate) { camera = target; DrawNow(); }
    }
    private void RefreshCamera()
    {
        if (!started || closed || session == null) return;
        var max = mini ? 0 : MaxPan();
        camera = Math.Clamp(camera, 0, max);
        target = Math.Clamp(target, 0, max);
    }
    private float CameraPosition(double dt)
    {
        if (grab == null && watch.Elapsed.TotalSeconds > returnTime && !Profile.ReducedMotion) target = 0;
        camera += (target - camera) * (1 - Math.Exp(-dt * (grab == null ? 6 : 32)));
        if (Math.Abs(target - camera) < .02) camera = target;
        return (float)camera;
    }
    private void ToggleCinema()
    {
        cinema = !cinema;
        if (cinema) { previousWindow = WindowChrome.RememberWindow(this); WindowState = WindowState.FullScreen; }
        else { hideTools.Stop(); WindowChrome.RestoreWindow(this, previousWindow); }
        Rail.IsVisible = Grip.IsVisible = !cinema;
        Root.RowDefinitions[0].Height = new GridLength(cinema ? 0 : 56);
        Root.RowDefinitions[2].Height = new GridLength(cinema ? 0 : 70);
        Switch(tab);
    }
    private void Reveal()
    {
        if (focusToggle is not null)
        {
            focusToggle.IsHitTestVisible = true;
            focusToggle.Opacity = 1;
        }
        hideTools.Stop();
        hideTools.Start();
    }
    private void AddCameraControls(Grid canvas)
    {
        RefreshCamera();
        var icon = Text(cinema ? "\uE73F" : "\uE740", 16, Cream);
        icon.FontFamily = new Avalonia.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        focusToggle = Btn(icon, ToggleCinema, "night", cinema ? "返回调度台    Esc" : "风景模式    F11");
        focusToggle.HorizontalAlignment = HorizontalAlignment.Right;
        focusToggle.VerticalAlignment = VerticalAlignment.Top;
        focusToggle.Margin = new Thickness(14, cinema ? 14 : 68, 14, 10);
        canvas.Children.Add(focusToggle);
        if (!cinema) return;
        // Even hidden, the exit stays in the tab order like the companion controls.
        focusToggle.GotFocus += (_, _) => Reveal();
        focusToggle.LostFocus += (_, _) => { if (cinema && !closed) Reveal(); };
        focusToggle.PointerExited += (_, _) => { if (cinema && !closed) Reveal(); };
        Reveal();
    }
}
