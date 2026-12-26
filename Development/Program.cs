using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace Hola.Train;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--dev-server"]) return DevelopmentServer.Run();
        return Builder().StartWithClassicDesktopLifetime(args);
    }

    internal static AppBuilder Builder() => AppBuilder.Configure<TrainApp>()
        .UseWin32().With(new Win32PlatformOptions
        {
            RenderingMode = [Win32RenderingMode.AngleEgl, Win32RenderingMode.Software],
            CompositionMode = [Win32CompositionMode.WinUIComposition, Win32CompositionMode.DirectComposition,
                               Win32CompositionMode.RedirectionSurface]
        }).UseSkia().With(new SkiaOptions { MaxGpuResourceSizeBytes = 64 * 1024 * 1024 });
}

internal sealed class TrainApp : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new TrainWindow(Path.Combine(AppContext.BaseDirectory, "Saves"));
        base.OnFrameworkInitializationCompleted();
    }
}
