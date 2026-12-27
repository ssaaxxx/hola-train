using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Hola.Train;

internal static class DesktopChecks
{
    private sealed class QuietAudio : ITrainAudio
    {
        public int CurrentSong => 1;
        public void Update(SoundScene scene) { }
        public void Play(Cue cue) { }
        public void Dispose() { }
    }

    [STAThread]
    public static int Main(string[] args)
    {
        Program.Builder().SetupWithoutStarting();
        using var stop = new CancellationTokenSource();
        int result = 1;
        Dispatcher.UIThread.Post(async () =>
        {
            var folder = Directory.CreateTempSubdirectory("HolaTrain-");
            try
            {
                foreach (var theme in new[] { 1, 2 })
                    await Exercise(Path.Combine(folder.FullName, theme.ToString()), theme, args.FirstOrDefault());
                Console.WriteLine("PASS development host, synced save, train, journal, charters, settings, restart and locked directory");
                result = 0;
            }
            catch (Exception e) { Console.Error.WriteLine(e); }
            finally { stop.Cancel(); folder.Delete(recursive: true); }
        });
        Dispatcher.UIThread.MainLoop(stop.Token);
        return result;
    }

    private static async Task Exercise(string dir, int theme, string? output)
    {
        using (var seed = new SaveSlot(dir))
        {
            var profile = seed.Open();
            profile.Theme = theme;
            profile.ReducedMotion = theme == 2;
            if (!seed.Write(profile)) throw new IOException("Settings");
        }
        TrainWindow Open() => new(dir, new QuietAudio())
        {
            ShowActivated = false, ShowInTaskbar = false, Opacity = 0,
            Width = theme == 1 ? 1140 : 850, Height = theme == 1 ? 772 : 640
        };
        var w = Open();
        IEnumerable<Button> Buttons() => w.GetVisualDescendants().OfType<Button>()
            .Where(b => b.IsEffectivelyEnabled && b.IsEffectivelyVisible);
        async Task Click(string label)
        {
            var target = Buttons().FirstOrDefault(b => AutomationProperties.GetName(b)?.Split("  ")[0] == label);
            if (target == null) throw new Exception($"Missing {label} among " +
                string.Join(" / ", Buttons().Select(AutomationProperties.GetName)));
            target.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Task.Delay(90);
            for (int i = 0; i < 100 && w.Profile.Pending.Count > 0; i++) await Task.Delay(50);
        }
        async Task SyncProgress()
        {
            // Manual checkpoints do not enter Profile.Pending. Wait for the acknowledged sync
            // to close the dialog before sending another command or reopening the save.
            await Click("同步进度");
            for (int i = 0; i < 200 && w.Mask.IsVisible; i++) await Task.Delay(50);
            if (w.Mask.IsVisible) throw new TimeoutException("Progress sync did not close the development server dialog.");
        }
        async Task Shot(string name)
        {
            if (output == null) return;
            Directory.CreateDirectory(output);
            await Task.Delay(200);
            w.UpdateLayout();
            var root = w.GetVisualChildren().First();
            using var bmp = new RenderTargetBitmap(PixelSize.FromSize(root.Bounds.Size, 1));
            bmp.Render(root);
            bmp.Save(Path.Combine(output, $"{theme}-{name}.png"));
        }
        try
        {
            w.Show();
            await Task.Delay(420);
            for (int i = 0; i < 90 && !Buttons().Any(b => AutomationProperties.GetName(b) == "发车"); i++) await Task.Delay(100);
            if (w.Icon == null || !w.Game.Valid()) throw new Exception("Initial state");
            await Shot("home");
            await Click("本机开发服");
            await Shot("save");
            await SyncProgress();
            await Click("发车");
            for (int i = 0; i < 400 && !w.Game.Moving; i++) await Task.Delay(100);
            if (!w.Game.Moving) throw new Exception("Train did not leave");
            await Shot("run");
            await Task.Delay(350);
            await Shot("moving");
            await Click("好友专列");
            await Shot("consent");
            await Click("同意并开放");
            await Shot("friends");
            await Click("主页");
            await Shot("profile");
            await Click("查看车站");
            await Shot("quote");
            await Click("发出专列");
            await Shot("trip");
            await Click("来访");
            await Shot("arrival");
            await Click("装上返程特产");
            await Shot("loaded");
            if (!w.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.Contains("已装车") == true))
                throw new Exception("Failed to load return cargo");
            await Click("返回");
            await Shot("active");
            await Click("暂停");
            await Click("游戏设置");
            await Shot("settings");
            await Click("本机开发服");
            await Click("返回设置");
            await Click("关闭");
            await Click("运营记录");
            await Shot("journal");
            await Click("列车成就");
            await Shot("goals");
            await Click("返回运营记录");
            await Click("关闭");
            await Click("本机开发服");
            await SyncProgress();
            w.Close();
            w = Open();
            w.Show();
            for (int i = 0; i < 90 && !Buttons().Any(b => AutomationProperties.GetName(b) == "继续运营"); i++) await Task.Delay(100);
            if (!w.Active.Paused || !w.Game.Moving || w.Game.Manifest.Count == 0 ||
                w.Profile.Theme != theme) throw new Exception($"Restart paused={w.Active.Paused}, moving={w.Game.Moving}, orders={w.Game.Manifest.Count}, theme={w.Profile.Theme}");
            await Click("继续运营");
            await Click("好友专列");
            await Click("行程");
            await Shot("resumed");
            if (!w.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.Contains("小满") == true))
                throw new Exception("Missing saved charter");
            await Click("关闭车站");
            await Shot("close");
            await Click("确认关闭");
            await Click("好友专列");
            await Shot("private");
            if (w.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.Contains("小满") == true))
                throw new Exception("Closed station disclosed a friend");
            await Click("返回");
            var primary = w;
            w = Open();
            try
            {
                w.Show();
                await Task.Delay(200);
                if (!w.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "无法打开设置"))
                    throw new Exception("Second writer was not blocked");
                await Shot("locked");
            }
            finally { w.Close(); w = primary; }
        }
        finally { w.Close(); }
    }
}
