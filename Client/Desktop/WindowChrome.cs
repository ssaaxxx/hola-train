using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;

namespace Hola.Desktop;

internal static class WindowChrome
{
    internal readonly record struct RestorePoint(WindowState State, Size Size, PixelPoint Position, PixelRect Screen);

    // Win32's maximized rectangle includes invisible borders. Switching straight
    // between maximized and full screen can select the other monitor's DPI.
    internal static RestorePoint RememberWindow(Window window)
    {
        var state = window.WindowState;
        window.WindowState = WindowState.Normal;
        return new(state, window.ClientSize, window.Position, window.Screens.ScreenFromWindow(window)?.Bounds ?? default);
    }

    internal static void RestoreWindow(Window window, RestorePoint saved, bool anchorAtCurrentPosition = false)
    {
        var screen = window.Screens.ScreenFromWindow(window) ?? window.Screens.Primary;
        var anchor = window.Position;
        window.WindowState = WindowState.Normal;
        var size = saved.Size;
        var position = saved.Position;
        if (screen is { WorkingArea: { Width: > 0, Height: > 0 } area, Scaling: > 0 })
        {
            // The window size is in DIPs. Placement and work areas use desktop pixels,
            // which may be negative or refer to a screen that has been disconnected.
            var scale = screen.Scaling;
            size = new Size(Math.Min(size.Width, area.Width / scale), Math.Min(size.Height, area.Height / scale));
            var pixels = PixelSize.FromSize(size, scale);
            if (saved.Screen != screen.Bounds)
                position = anchorAtCurrentPosition ? anchor :
                    new PixelPoint(area.Center.X - pixels.Width / 2, area.Center.Y - pixels.Height / 2);
            position = ClampToArea(position, pixels, area);
        }
        if (window.Position != position) window.Position = position;
        window.Width = size.Width;
        window.Height = size.Height;
        // At minimum size the native frame can impose different limits at the new DPI.
        // Keep the final rectangle inside the work area before Windows saves it on maximize.
        window.UpdateLayout();
        if (screen is { WorkingArea: { Width: > 0, Height: > 0 } work, Scaling: > 0 })
        {
            var final = ClampToArea(position, PixelSize.FromSize(window.ClientSize, screen.Scaling), work);
            if (window.Position != final) window.Position = final;
        }
        if (saved.State == WindowState.Maximized) window.WindowState = WindowState.Maximized;

        static PixelPoint ClampToArea(PixelPoint p, PixelSize pixels, PixelRect area) =>
            new(Math.Clamp(p.X, area.X, Math.Max(area.X, area.Right - pixels.Width)),
                Math.Clamp(p.Y, area.Y, Math.Max(area.Y, area.Bottom - pixels.Height)));
    }

    public static void Attach(Window window, Grid titleGrip, Button minimize, Button maximize, Button close)
    {
        minimize.Click += (_, _) => window.WindowState = WindowState.Minimized;
        maximize.Click += (_, _) => ToggleMaximize();
        close.Click += (_, _) => window.Close();

        // Only the unoccupied title area starts a drag. Windows handles
        // snapping, dragging out of maximized state and screen transitions.
        titleGrip.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(window).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed) return;
            e.Handled = true;
            if (e.ClickCount == 2) ToggleMaximize();
            else window.BeginMoveDrag(e);
        };
        titleGrip.PointerReleased += (_, e) =>
        {
            if (e.InitialPressMouseButton != MouseButton.Right || window.TryGetPlatformHandle() is not { } platform) return;
            var p = window.PointToScreen(e.GetPosition(window));
            // WM_NCRBUTTONUP over HTCAPTION opens the native system menu.
            PostMessageW(platform.Handle, 0x00A5, 2, (p.Y << 16) | (p.X & 0xffff));
            e.Handled = true;
        };
        window.PropertyChanged += (_, e) =>
        {
            if (e.Property == Window.WindowStateProperty || e.Property == Window.CanResizeProperty) UpdateCaption();
        };
        UpdateCaption();

        void ToggleMaximize()
        {
            if (window.CanResize)
                window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        void UpdateCaption()
        {
            bool maximized = window.WindowState == WindowState.Maximized;
            string label = maximized ? "还原" : "最大化";
            maximize.IsEnabled = window.CanResize;
            maximize.Content = maximized ? "\uE923" : "\uE922";
            AutomationProperties.SetName(maximize, label);
            ToolTip.SetTip(maximize, label);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool PostMessageW(nint window, uint message, nint wParam, nint lParam);
}
