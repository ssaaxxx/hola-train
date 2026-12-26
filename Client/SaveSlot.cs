using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hola.Train;

// Preferences and unconfirmed requests stay on this device. Never persist the game snapshot here.
internal sealed class Profile
{
    public int Version { get; set; } = 1;
    public string? CloudBinding { get; set; }
    [JsonRequired]
    public Dictionary<string, TrainCommand> Pending { get; set; } = [];
    public int Theme { get; set; }
    public bool ReducedMotion { get; set; }
    public int FrameLimit { get; set; }
    public bool TopmostMini { get; set; }
    public bool EcoMini { get; set; }
    public bool MinimizeToTray { get; set; }
    public int Song { get; set => field = value is >= 1 and <= RailPlaylist.Count ? value : 0; }
    public bool Muted { get; set; }
    public int MusicVolume { get; set => field = Math.Clamp(value, 0, 100); } = 30;
    public int EffectsVolume { get; set => field = Math.Clamp(value, 0, 100); } = 50;
}

internal sealed class SaveSlot(string directory) : IDisposable
{
    private readonly string file = Path.Combine(directory, "settings.json");
    private bool restored;
    private FileStream? lease;
    internal string? Notice { get; private set; }
    internal bool Writable { get; private set; }
    public void Dispose()
    {
        Writable = false;
        lease?.Dispose();
    }

    public Profile Open()
    {
        try
        {
            Directory.CreateDirectory(directory);
            lease = new FileStream(file + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            bool found = false;
            foreach (var path in new[] { file, file + ".bak" })
            {
                if (!File.Exists(path)) continue;
                found = true;
                try
                {
                    // Check the version before binding today's fields. A newer format may not
                    // deserialize and must never be replaced with an older backup.
                    using var json = JsonDocument.Parse(File.ReadAllBytes(path), new() { AllowDuplicateProperties = false });
                    var root = json.RootElement;
                    if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(nameof(Profile.Version), out var format) ||
                        format.ValueKind != JsonValueKind.Number || !format.TryGetInt32(out var version)) continue;
                    if (version > 1)
                    {
                        Notice = "设置来自更新版本，请升级后再打开。";
                        return new();
                    }
                    if (version != 1 || root.Deserialize<Profile>() is not { Pending: not null } profile) continue;
                    restored = path != file;
                    if (restored) Notice = "已从备份恢复设置，请核对最新进度。";
                    Writable = true;
                    return profile;
                }
                catch (JsonException) { }
            }
            if (found) Notice = "无法读取本机设置，已保留原文件，请检查设置目录。";
            else Writable = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Notice = "设置目录不可写或游戏已在运行。请关闭其他窗口后再试。";
        }
        return new();
    }

    // A command may only be sent after its exact payload has reached disk.
    public bool Write(Profile profile)
    {
        if (!Writable) return false;
        var next = file + ".new";
        try
        {
            using (var stream = File.Create(next))
            {
                JsonSerializer.Serialize(stream, profile);
                stream.Flush(true);
            }
            if (File.Exists(file)) File.Replace(next, file, restored ? null : file + ".bak");
            else File.Move(next, file);
            restored = false;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
