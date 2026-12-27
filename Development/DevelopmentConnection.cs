using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Hola.Train;

// The game opens one channel and sends one operation at a time. After a lost
// reply, reopen the world and reconcile the original operation before allowing more orders.
internal sealed class DevelopmentConnection(string directory) : ITrainConnection, IDisposable
{
    internal const string Binding = "development";
    private Process? child;
    private bool disposed;
    internal bool Restored { get; private set; }

    private Process Start()
    {
        var options = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "Hola.Train.exe"))
        {
            ArgumentList = { "--dev-server" },
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = directory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8
        };
        return Process.Start(options) ?? throw new TrainConnectionException("无法启动本机开发服。", false);
    }

    public async Task<TrainResult> SendAsync(string binding, TrainCommand input, CancellationToken ct)
    {
        if (disposed || binding != Binding) throw new TrainConnectionException("开发服会话已关闭。", false);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        bool sent = false;
        try
        {
            if (child is not { HasExited: false })
            {
                Stop();
                child = Start();
            }
            var process = child;
            string line = JsonSerializer.Serialize(input);
            sent = true;
            await process.StandardInput.WriteLineAsync(line.AsMemory(), timeout.Token);
            await process.StandardInput.FlushAsync(timeout.Token);
            var json = await process.StandardOutput.ReadLineAsync().WaitAsync(timeout.Token) ?? throw new EndOfStreamException();
            var reply = JsonSerializer.Deserialize<Reply>(json) ?? throw new JsonException();
            if (reply.Result == null)
            {
                Stop();
                throw new TrainConnectionException(reply.Error ?? "开发服未返回行程。", reply.Error == null);
            }
            Restored |= reply.Restored;
            return reply.Result;
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException or InvalidOperationException or
            UnauthorizedAccessException or System.ComponentModel.Win32Exception or JsonException)
        {
            Stop();
            ct.ThrowIfCancellationRequested();
            throw new TrainConnectionException(sent ? "未收到开发服回执，请重新连接以核对进度。" :
                "无法启动开发服，请检查游戏文件和 Saves 目录权限。", sent);
        }
    }

    internal Task<FellowPage> FriendsAsync(string binding, string? after, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (disposed || binding != Binding || after != null)
            throw new TrainConnectionException("请重新打开好友车站。", false);
        return Task.FromResult(new FellowPage(DevelopmentStation.Friends));
    }

    private void Stop()
    {
        if (child is not { } process) return;
        child = null;
        using (process)
        {
            try { process.StandardInput.Close(); } catch (IOException) { }
            // EOF releases the writer lock. Give a pending replacement time to finish.
            if (!process.HasExited) process.WaitForExit(500);
        }
    }

    public void Dispose()
    {
        disposed = true;
        Stop();
    }
}
