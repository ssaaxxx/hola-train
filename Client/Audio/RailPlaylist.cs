namespace Hola.Train;

// Stable device preference IDs. Zero follows the active theme.
internal static class RailPlaylist
{
    internal const int Fields = 1, Harbor = 2, Valley = 3, Pines = 4, Rain = 5, Aurora = 6;
    public const int Count = Aurora;

    public static string Name(int song) => song switch
    {
        Fields => "麦田慢车",
        Harbor => "海风邮差",
        Valley => "山谷圆舞曲",
        Pines => "松林月台",
        Rain => "雨窗来信",
        Aurora => "极光远行",
        _ => "随主题轮播"
    };

    public static int First(bool night) => night ? Pines : Fields;

    public static int ForTheme(bool night, int song) =>
        song is >= 1 and <= Count && (song >= Pines) == night ? song : First(night);

    internal static int Next(int song) => song switch
    {
        Valley => Fields,
        Aurora => Pines,
        _ => song + 1
    };
}
