using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Hola.Desktop;

// Overlay popups cannot be drawn in a hidden chat window. This host exists
// only while the shell menu is open and never activates the conversation.
public partial class TrayMenu : Window
{
    internal enum Choice { Dismiss, Escape, Open, Exit }
    internal Choice Result { get; private set; }

    public TrayMenu()
    {
        InitializeComponent();
        OpenButton.Click += (_, _) => Choose(Choice.Open);
        ExitButton.Click += (_, _) => Choose(Choice.Exit);
        AddHandler(KeyDownEvent, Navigate, RoutingStrategies.Tunnel);
        Deactivated += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            if (IsVisible && !IsActive) Close();
        });
    }

    private void Choose(Choice choice)
    {
        Result = choice;
        Close();
    }

    private void Navigate(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                Choose(Choice.Escape);
                break;
            case Key.Up:
            case Key.Down:
                (OpenButton.IsFocused ? ExitButton : OpenButton).Focus(NavigationMethod.Directional);
                break;
            case Key.Home:
                OpenButton.Focus(NavigationMethod.Directional);
                break;
            case Key.End:
                ExitButton.Focus(NavigationMethod.Directional);
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    internal void ShowAt(PixelPoint anchor, bool keyboard)
    {
        var screen = Screens.ScreenFromPoint(anchor) ?? Screens.Primary;
        if (screen != null)
        {
            Measure(Size.Infinity);
            Position = Place(anchor, screen.WorkingArea, DesiredSize, screen.Scaling);
        }
        Show();
        OpenButton.Focus(keyboard ? NavigationMethod.Tab : NavigationMethod.Pointer);
    }

    // Shell coordinates and working areas are physical pixels. The tray can
    // be on a different monitor (and at a different DPI) from the chat.
    internal static PixelPoint Place(PixelPoint anchor, PixelRect area, Size size, double scale)
    {
        int width = (int)Math.Ceiling(size.Width * scale);
        int height = (int)Math.Ceiling(size.Height * scale);
        int gap = (int)Math.Ceiling(6 * scale);
        int x = anchor.X - width / 2;
        int above = anchor.Y - gap - height;
        int y = above >= area.Y + gap ? above : anchor.Y + gap;
        return new PixelPoint(
            Math.Clamp(x, area.X + gap, Math.Max(area.X + gap, area.Right - gap - width)),
            Math.Clamp(y, area.Y + gap, Math.Max(area.Y + gap, area.Bottom - gap - height)));
    }
}
