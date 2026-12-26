using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Threading;
using Hola.Desktop;
using static Hola.Desktop.TrayShell;

namespace Hola.Train;

// This object exists only while the train is parked in the notification area.
internal sealed class TrainTray(TrainWindow window, nint hwnd, nint icon) : IDisposable
{
    private readonly uint taskbarCreated = RegisterWindowMessageW("TaskbarCreated");
    internal TrayMenu? Menu { get; private set; }
    private bool disposed;

    internal static TrainTray? Create(TrainWindow window, nint handle)
    {
        if (handle == 0) return null;
        ExtractIconExW(Path.Combine(AppContext.BaseDirectory, "Hola.Train.exe"), 0, 0, out var small, 1);
        if (small == 0) return null;
        var tray = new TrainTray(window, handle, small);
        if (tray.Install())
        {
            Win32Properties.AddWndProcHookCallback(window, tray.WndProc);
            return tray;
        }
        DestroyIcon(small);
        return null;
    }

    private IconData Data(uint flags = 0) => new()
    {
        Size = (uint)Marshal.SizeOf<IconData>(), Window = hwnd, Id = IconId, Flags = flags,
        CallbackMessage = Callback, Handle = icon, Tooltip = "果果号", Body = "", Title = ""
    };

    private bool Install()
    {
        var data = Data(Message | Icon | Tip | ShowTip);
        return InstallIcon(ref data);
    }

    private nint WndProc(nint handle, uint msg, nint wParam, nint lParam, ref bool handled)
    {
        if (disposed || handle != hwnd) return 0;
        if (taskbarCreated != 0 && msg == taskbarCreated)
        {
            Menu?.Close();
            // Explorer may still be restarting. Never leave a hidden game without an entry point.
            if (!Install()) DispatcherTimer.RunOnce(() =>
            {
                if (!disposed && !Install()) _ = window.ReopenAsync(fromTray: true);
            }, TimeSpan.FromSeconds(2));
            return 0;
        }
        if (msg != Callback || (uint)(lParam >> 16) != IconId) return 0;
        handled = true;
        switch ((ushort)lParam)
        {
            case Select:
            case KeySelect:
                _ = window.ReopenAsync(fromTray: true);
                break;
            case TrayShell.ContextMenu:
                ShowMenu((short)wParam, (short)(wParam >> 16));
                break;
        }
        return 0;
    }

    private void ShowMenu(int x, int y)
    {
        Menu?.Close();
        var anchor = MenuAnchor(hwnd, x, y, out bool keyboard);
        var popup = Menu = new TrayMenu
        {
            RequestedThemeVariant = window.ActualThemeVariant, Icon = window.Icon,
            ShowActivated = window.ShowActivated, Opacity = window.Opacity
        };
        popup.Closed += (_, _) =>
        {
            if (Menu != popup || disposed) return;
            Menu = null;
            switch (popup.Result)
            {
                case TrayMenu.Choice.Open:
                    _ = window.ReopenAsync(fromTray: true);
                    break;
                case TrayMenu.Choice.Exit:
                    Dispatcher.UIThread.Post(window.Close);
                    break;
                case TrayMenu.Choice.Escape:
                    var data = Data();
                    Shell_NotifyIconW(SetFocus, ref data);
                    break;
            }
        };
        popup.ShowAt(anchor, keyboard);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Menu?.Close();
        Win32Properties.RemoveWndProcHookCallback(window, WndProc);
        var data = Data();
        Shell_NotifyIconW(Delete, ref data);
        DestroyIcon(icon);
    }

    [DllImport("user32.dll")] private static extern bool DestroyIcon(nint handle);
}
