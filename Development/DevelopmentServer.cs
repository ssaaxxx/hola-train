using System.Text;
using System.Text.Json;

namespace Hola.Train;

internal sealed record Reply(TrainResult? Result, string? Error = null, bool Restored = false);

// Parent and child have a private pair of redirected pipes. No listener or network account.
internal static class DevelopmentServer
{
    public static int Run()
    {
        if (!Console.IsInputRedirected || !Console.IsOutputRedirected) return 2;
        using var input = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8);
        using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };
        try
        {
            using var store = new DevelopmentStore(Environment.CurrentDirectory);
            bool reportRecovery = store.Restored;
            while (input.ReadLine() is { } line)
            {
                Reply response;
                try
                {
                    var request = JsonSerializer.Deserialize<TrainCommand>(line) ?? throw new JsonException();
                    response = new(store.Send(request, DateTimeOffset.UtcNow), Restored: reportRecovery);
                    reportRecovery = false;
                }
                catch (TrainConflict ex) { response = new(null, ex.Message); }
                catch (JsonException) { response = new(null, "无法识别指令，请检查客户端和开发服版本。"); }
                output.WriteLine(JsonSerializer.Serialize(response));
            }
            return 0;
        }
        catch (InvalidDataException ex) { return Fail(ex.Message); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Fail("无法读写开发服存档。请检查 Saves 目录权限、剩余空间和其他正在运行的窗口。");
        }

        int Fail(string reason)
        {
            try { output.WriteLine(JsonSerializer.Serialize(new Reply(null, reason))); }
            catch (IOException) { }
            return 1;
        }
    }
}
