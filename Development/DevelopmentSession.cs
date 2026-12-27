using Avalonia.Controls;

namespace Hola.Train;

internal partial class TrainWindow
{
    private const string StorageTitle = "本机开发服";
    private const string StorageDescription = "开发服自动存档";
    private const string AchievementNote = "进度以上次同步的开发服存档为准";
    private const string ConnectedText = "本机";
    private const string ReconnectTip = "请从右上角重新连接本机开发服。";
    private readonly DevelopmentConnection Cloud;
    private static readonly TrainAccount Player = new(DevelopmentConnection.Binding, "列车长");

    internal TrainWindow(string directory, ITrainAudio? audio = null)
    {
        InitializeComponent();
        Title = "果果号 · 开发版";
        dialogShade = Mask.Background;
        draw = Frame;
        slot = new(directory);
        Profile = slot.Open();
        Cloud = new(directory);
        this.audio = audio ?? new TrainAudio();
        InitializeWindow();
    }

    private void OpenSession()
    {
        PrepareStation();
        _ = ConnectAsync();
    }

    private async Task ConnectAsync()
    {
        if (closed || cloudBusy) return;
        openingSession = true;
        Busy(true);
        try
        {
            ShowDialogCard("正在连接本机开发服", Para("正在读取行程和操作回执…"), dismissible: false, icon: "server");
            if (!await LoadCloudAsync(Player))
            {
                if (closed) return;
                var message = Para(connectionError ?? "请检查游戏目录。", 14, "Warm");
                var retry = CloudButton(message, "重新连接", () => _ = ConnectAsync());
                ShowDialogCard("开发服未连接", message,
                    DialogActions(Link("退出", Close, "print"), retry), false, icon: "server", focus: "重新连接");
                return;
            }
            if (closed) return;
            openingSession = false;
            WelcomeCloud();
            if (Cloud.Restored) Notify("开发服已从上一次备份恢复行程。");
            else if (slot.Notice != null) Notify(slot.Notice);
        }
        finally
        {
            openingSession = false;
            if (!closed) Busy(false);
        }
    }

    partial void CloseSession()
    {
        lifetime.Cancel();
        Cloud.Dispose();
        lifetime.Dispose();
    }

    internal Task ReopenAsync(bool fromTray = false)
    {
        Restore();
        return Task.CompletedTask;
    }

    private void FriendProfile(string id)
    {
        if (office?.Open != true || DevelopmentStation.Find(id) is not { } friend) return;
        var city = TrainGame.CityAt(friend.Home);
        var body = Col(12, Side("Auto,*", 12, new Conductor(54),
            Col(4, FellowName(friend.Name), Text($"模拟好友  ·  {city.Name}站", 14, "Muted"))),
            TrainStrip(friend.Train.EngineStage, friend.Train.Cars.ToArray(), 0, false),
            Para($"本站特产  ·  {city.Specialty}"),
            Para("这位列车长由本机开发服模拟。行程和收入只保存在本机。", 13));
        void Back() => OfficePage(0);
        ShowDialogCard("列车长主页", body, DialogActions(Link("返回", Back),
            Link("查看车站", () => ConfirmVisit(friend.Id, friend.Name, 0), "action")), icon: "pin", back: Back);
    }

    private Button StorageButton() => Btn(Row(5, new Pixel("server", 24), cloudStatus), StorageMenu, "hud", StorageTitle);
    private Button SettingsHeader() => Btn(Row(6, new Pixel("server", 20), Text("本机开发服  ›", 14, "Green", true)),
        () => StorageMenu(() => Settings()), "print", StorageTitle);

    private void StorageMenu() => StorageMenu(null);

    private void StorageMenu(Action? back)
    {
        if (cloudBusy) { Notify("正在核对行程，请稍候。"); return; }
        if (account == null) return;
        var status = Text(connected ? "已连接 · 独立于线上进度" : "等待重连", 16, connected ? "Green" : "Warm", true);
        var body = Col(12, Box(Side("Auto,*", 12, new Conductor(54),
                Col(4, status, Text($"上次同步  {Active.Saved.ToLocalTime():MM-dd HH:mm:ss}", 14, "Muted"))), "Wash", 12, 5),
            Para("行程、回执和设置保存在游戏目录的 Saves 文件夹中。"),
            Para("换机时先退出游戏，再复制整个 Saves 文件夹。", 13));
        if (Profile.Pending.ContainsKey(account.Binding))
            body.Children.Add(Para("上次操作仍在等待回执，重连后会自动核对。", 13, "Warm"));
        var save = CloudButton(body, connected ? "同步进度" : "重新连接",
            () => _ = RefreshCloudAsync(checkpoint: connected, manual: true), status);
        ShowDialogCard(StorageTitle, body,
            DialogActions(Link(back == null ? "返回游戏" : "返回设置", back ?? HideDialog, "print"), save),
            icon: "server", focus: connected ? "同步进度" : "重新连接", back: back);
    }
}
