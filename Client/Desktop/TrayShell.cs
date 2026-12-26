using System;
using Avalonia;
using System.Runtime.InteropServices;

namespace Hola.Desktop;

// The shell keys an icon by HWND and ID. Each app owns its window, artwork, menu and lifetime.
internal static class TrayShell
{
    internal const uint Callback = 0x8000 + 71; // WM_APP
    internal const uint IconId = 1;
    internal const uint Add = 0, Modify = 1, Delete = 2, SetFocus = 3, SetVersion = 4;
    internal const uint Message = 1, Icon = 2, Tip = 4, Info = 16, ShowTip = 128;
    internal const int ContextMenu = 0x7B, Select = 0x400, KeySelect = 0x401, BalloonClick = 0x405;

    internal static bool InstallIcon(ref IconData data)
    {
        if (!Shell_NotifyIconW(Add, ref data) && !Shell_NotifyIconW(Modify, ref data)) return false;
        data.Version = 4;
        if (Shell_NotifyIconW(SetVersion, ref data)) return true;
        Shell_NotifyIconW(Delete, ref data);
        return false;
    }

    internal static PixelPoint MenuAnchor(nint hwnd, int x, int y, out bool keyboard)
    {
        keyboard = x == -1 && y == -1;
        if (keyboard)
        {
            // A keyboard context-menu request may omit the pointer location.
            var id = new IconIdentifier { Size = (uint)Marshal.SizeOf<IconIdentifier>(), Window = hwnd, Id = IconId };
            if (Shell_NotifyIconGetRect(ref id, out var rect) == 0)
            {
                x = (rect.Left + rect.Right) / 2;
                y = (rect.Top + rect.Bottom) / 2;
            }
        }
        return new PixelPoint(x, y);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct IconData
    {
        public uint Size;
        public nint Window;
        public uint Id, Flags, CallbackMessage;
        public nint Handle;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tooltip;
        public uint State, StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Body;
        public uint Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string Title;
        public uint InfoFlags;
        public Guid Guid;
        public nint BalloonIcon;
    }

    [DllImport("shell32.dll")] internal static extern bool Shell_NotifyIconW(uint command, ref IconData data);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] internal static extern uint ExtractIconExW(string file, int index, nint large, out nint small, uint count);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern uint RegisterWindowMessageW(string message);
    [DllImport("shell32.dll")] internal static extern int Shell_NotifyIconGetRect(ref IconIdentifier id, out IconRect rect);

    [StructLayout(LayoutKind.Sequential)]
    internal struct IconIdentifier
    {
        public uint Size;
        public nint Window;
        public uint Id;
        public Guid Guid;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct IconRect
    {
        public int Left, Top, Right, Bottom;
    }
}
