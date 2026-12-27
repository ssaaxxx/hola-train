using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Hola.Train;

// Monotonic seconds on the existing visible-window clock. Only automatic
// contacts use this schedule; a click or a fresh launch always goes directly.
internal sealed class CloudSchedule(Random random)
{
    private const int CheckpointSeconds = 4 * 3600;
    private const int CheckpointSpreadSeconds = 120;
    // Stagger open stations across the first third of a 30-minute stop.
    private const int StationSeconds = 9 * 60;
    private const int StationSpreadSeconds = 60;
    private const int WakeSpreadSeconds = 8;
    private const int InitialRetrySeconds = 30;
    private const int MaxRetrySeconds = 300;
    private const int AwaySeconds = 5 * 60;
    private const int MaxBackoffStep = 3;
    private int backoffStep;
    internal bool Retrying => backoffStep > 0;
    internal bool Reopen { get; private set; }
    internal double DueAt { get; private set; } = double.PositiveInfinity;

    internal void Accepted(double now, double? stationSince = null, double? returnsIn = null)
    {
        backoffStep = 0;
        Reopen = false;
        DueAt = now + CheckpointSeconds + (random.NextDouble() * 2 - 1) * CheckpointSpreadSeconds;
        // Other commands do not fetch visits. They must not keep delaying a station check.
        if (stationSince is { } at)
            DueAt = Math.Min(DueAt, at + StationSeconds + (random.NextDouble() * 2 - 1) * StationSpreadSeconds);
        if (returnsIn is { } remaining)
            DueAt = Math.Min(DueAt, now + Math.Max(0, remaining) + 2);
    }

    internal void Failed(double now)
    {
        int minimum = InitialRetrySeconds << backoffStep;
        backoffStep = Math.Min(MaxBackoffStep, backoffStep + 1);
        Reopen = true;
        // Bound the interval before sampling so even long outages retain the full 240–300 s spread.
        DueAt = now + minimum + random.NextDouble() * Math.Min(minimum / 3, MaxRetrySeconds - minimum);
    }

    internal void Resumed(double now, double awaySince)
    {
        // A short sleep can still collapse distinct retry times into the first tick after wake-up.
        if (Retrying ? now < DueAt : now - awaySince < AwaySeconds) return;
        Reopen = true;
        DueAt = now + random.NextDouble() * WakeSpreadSeconds;
    }
}

internal partial class TrainWindow
{
    partial void BeforeWelcome();
    partial void EndPlay();
    partial void UpdatePlay();
    partial void ReceivedState(TrainState state);
    partial void OnSessionTick();

    private void ResumeSession()
    {
        if (!cloudBusy && !loginRequired && (!connected || !Game.Manual && !Game.Idle && !Active.Paused))
            contacts.Resumed(watch.Elapsed.TotalSeconds, previous);
    }

    private Task? FinishSession()
    {
        if (!connected || cloudBusy || account == null || !Game.AwaitingDispatch ||
            Profile.Pending.ContainsKey(account.Binding)) return null;
        var checkpoint = CheckpointOnExitAsync(account.Binding);
        if (!checkpoint.IsCompleted) Busy(true);
        return checkpoint;
    }

    private const string SaveFailureTitle = "设置未写入";
    private const string OpenFailureTitle = "无法打开设置";
    private const string SaveFailureDetail = "请检查磁盘空间和目录权限。直接退出会丢失未保存的本机设置，已确认的行程不受影响。";
    private const string SaveFailureNotice = "本机设置写入失败，请检查磁盘空间。";

    private bool CanDispatch(string action)
    {
        if (connected) return true;
        Notify(action + $"需要连接，请先重连{StorageTitle}");
        return false;
    }

    private readonly CancellationTokenSource lifetime = new();
    private readonly TextBlock cloudStatus = Text(ConnectedText, 12, Cream, true);
    private TrainAccount? account;
    private bool cloudBusy, connected, loginRequired;
    private readonly CloudSchedule contacts = new(Random.Shared);
    private string? recoveryMessage, connectionError;
    private Action<bool>? cloudMenuProgress;
    private bool reconnectDispatch { get; set; }
    private bool DispatchDialog => Mask.Children.FirstOrDefault()?.Name == "DispatchDialog";

    private void Busy(bool value)
    {
        cloudBusy = value;
        cloudStatus.Text = value ? "同步" : connected ? ConnectedText : "离线";
        cloudStatus.Foreground = Brush.Parse(value ? Gold : connected ? "#B8EB95" : "#FFB289");
        cloudMenuProgress?.Invoke(value);
    }

    // The station is a backdrop only. Until a verified snapshot arrives there
    // is no runnable train, command version, or simulation timer.
    private void PrepareStation()
    {
        EndPlay();
        clock.Stop();
        mapTrain = null;
        mapTime = null;
        account = null;
        office = null;
        session = null;
        sessionVersion = 0;
        connected = loginRequired = reconnectDispatch = false;
        oldFocus = null;
        boardingPass = null;
        foreach (var control in gameControls) control.IsVisible = false;
        Grid.SetRow(View, 0);
        Grid.SetRowSpan(View, 3);
        if (scenery.Parent is Panel parent) parent.Children.Remove(scenery);
        View.Content = new Grid { ClipToBounds = true, IsHitTestVisible = false, Children = { scenery } };
        DrawStation();
        UpdateSound();
    }

    private Button CloudButton(Control body, string action, Action attempt, TextBlock? status = null)
    {
        bool boarding = account == null;
        var caption = Text(action, 16, boarding ? Deep : Cream, true);
        var submit = boarding ? Btn(Row(8, new Pixel("go", 21), caption), attempt, "go", action)
                              : Btn(caption, attempt, "action", action);
        submit.HorizontalAlignment = HorizontalAlignment.Stretch;
        submit.MinHeight = 42;
        var ready = status?.Text;
        var progress = loginRequired ? "核对账号中" : connected ? "同步中" : "正在重连";
        void Update(bool busy)
        {
            body.IsEnabled = submit.IsEnabled = !busy;
            if (status != null) status.Text = busy ? progress : ready;
            caption.Text = busy ? "正在核对…" : action;
        }
        cloudMenuProgress = Update;
        body.DetachedFromVisualTree += (_, _) => { if (cloudMenuProgress == Update) cloudMenuProgress = null; };
        return submit;
    }

    private void WelcomeCloud()
    {
        BeforeWelcome();
        foreach (var control in gameControls) control.IsVisible = true;
        stops = "";
        routeStart = null;
        hasDraft = editingRoute = orderExpanded = false;
        clearedPlan = null;
        repeat = true;
        strategy = LoadMode.Auto;
        pickedSlot = -1;
        quantity = 1;
        tab = 0;
        Resume();
        CheckPresence();
        if (!away && Active.LastTrip is { } report && report.At == Active.Saved) Summary(report);
        if (!saveFailed && recoveryMessage != null) Notify(recoveryMessage);
    }

    private void TickSession()
    {
        OnSessionTick();
        if (office != null && Rail.IsVisible && !Mask.IsVisible) UpdateExpressSign();
        if (session == null || cloudBusy || loginRequired || previous < contacts.DueAt) return;
        if (!contacts.Reopen && (office?.Open == true || office?.Visits.Any(t => !t.Inbound && !t.Paid) == true))
        {
            if (arrivalsBody != null) OpenOffice(1);
            else if (!Mask.IsVisible) _ = RefreshCloudAsync(checkpoint: true);
        }
        else if (contacts.Reopen || !Game.Idle && !Active.Paused && !DispatchDialog)
            _ = RefreshCloudAsync(checkpoint: !contacts.Reopen);
    }

    // A normal exit ends online waiting. Only the server records that instant.
    // If it is unreachable, the next open falls back to the last confirmed save.
    private async Task CheckpointOnExitAsync(string binding)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        timeout.CancelAfter(TimeSpan.FromMilliseconds(1500));
        try { await Cloud.SendAsync(binding, Order("checkpoint"), timeout.Token).WaitAsync(timeout.Token); }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested) { }
        catch (TrainConnectionException) { }
    }

    private async Task RefreshCloudAsync(bool checkpoint = false, bool manual = false)
    {
        if (cloudBusy || account == null) return;
        var menu = cloudMenuProgress;
        bool wasConnected = connected;
        Busy(true);
        bool loaded;
        try
        {
            loaded = await LoadCloudAsync(account, checkpoint, manual);
            if (loaded && !away)
            {
                if (DispatchDialog) HideDialog();
                RefreshWorkspace();
            }
        }
        finally { if (!closed) Busy(false); }
        if (closed || away) return;
        // A scheduled reconnect can finish while this menu is open. Never
        // replace another dialog the player has since opened.
        if (menu != null && menu == cloudMenuProgress)
        {
            if (manual && loaded) HideDialog();
            else if (wasConnected != connected || loginRequired) StorageMenu();
        }
        if (loaded && !checkpoint && (!Mask.IsVisible || recoveryMessage != null))
            Notify(recoveryMessage ?? "行程已同步");
    }

    private async Task<bool> LoadCloudAsync(TrainAccount owner, bool checkpoint = false, bool manual = false)
    {
        try
        {
            recoveryMessage = null;
            var request = checkpoint ? Order("checkpoint") : new TrainCommand(Guid.NewGuid().ToString("N"), null, "open");
            var result = await Cloud.SendAsync(owner.Binding, request, lifetime.Token);
            if (closed) return false;
            var state = ReadState(result);
            var confirmed = result.Office;
            // Opening consumes the old version even if the previous packet never arrived.
            // Only then may we query its receipt without placing a delayed order.
            if (Profile.Pending.TryGetValue(owner.Binding, out var pending))
            {
                if (pending?.ExpectedVersion is not > 0 || pending.ExpectedVersion >= result.Version ||
                    !TrainState.Accepts(pending)) throw new TrainConnectionException("上次操作尚未核对，请稍后重连。");
                result = await Cloud.SendAsync(owner.Binding, pending, lifetime.Token);
                if (closed) return false;
                state = ReadState(result, pending);
                Profile.Pending.Remove(owner.Binding);
                recoveryMessage = result.Error ?? "上次操作已确认";
            }
            account = owner;
            RememberOffice(result.Office ?? confirmed, result.ServerTime);
            AcceptState(state, result.Version);
            if (Profile.CloudBinding != owner.Binding || recoveryMessage != null || saveFailed)
            {
                Profile.CloudBinding = owner.Binding;
                Save();
            }
            return true;
        }
        catch (OperationCanceledException) when (closed) { return false; }
        catch (TrainConnectionException ex)
        {
            if (!closed) Disconnect(ex, manual);
            return false;
        }
    }

    private async Task<bool> SubmitAsync(TrainCommand command)
    {
        if (account == null) return false;
        if (cloudBusy) { Notify($"正在核对{StorageTitle}，请稍候"); return false; }
        if (!connected) { Notify(ReconnectTip); return false; }
        string binding = account.Binding;
        Profile.Pending[binding] = command;
        if (!Save()) { Profile.Pending.Remove(binding); return false; }
        Busy(true);
        try
        {
            var result = await Cloud.SendAsync(binding, command, lifetime.Token);
            if (closed) return false;
            var state = ReadState(result, command);
            if (result.Office != null) RememberOffice(result.Office, result.ServerTime);
            AcceptState(state, result.Version);
            Profile.Pending.Remove(binding);
            Save();
            if (result.Error == null) return true;
            HideDialog();
            RefreshWorkspace();
            Notify(result.Error);
            return false;
        }
        catch (TrainConnectionException ex)
        {
            if (closed) return false;
            if (!ex.Uncertain) { Profile.Pending.Remove(binding); Save(); }
            Disconnect(ex);
            return false;
        }
        catch (OperationCanceledException) when (closed) { return false; }
        finally { if (!closed) Busy(false); }
    }

    private static TrainState ReadState(TrainResult result, TrainCommand? command = null)
    {
        try
        {
            if (result is { Version: > 0, ReceiptVersion: > 0, State.Length: > 0 } &&
                result.ReceiptVersion <= result.Version && result.ReceiptTime != default &&
                (command == null || result.Error != null || result.ReceiptVersion == command.ExpectedVersion + 1) &&
                JsonSerializer.Deserialize<TrainState>(result.State) is { } state && state.Saved == result.ServerTime &&
                state.Valid() && state.LastTrip?.Valid() != false && ValidOffice(result.Office) &&
                ConfirmedVisit(result, command)) return state;
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException or
            NullReferenceException or IndexOutOfRangeException or OverflowException) { }
        throw new TrainConnectionException($"无法核对{StorageTitle}，请更新游戏后重试");
    }

    private void AcceptState(TrainState state, long version)
    {
        session = state;
        sessionVersion = version;
        // A reconnect can refresh an open order list before the disconnect notice expires.
        if (connectionError != null && Feedback.Text == connectionError) Toast.IsVisible = false;
        connectionError = null;
        connected = true;
        loginRequired = reconnectDispatch = false;
        previous = watch.Elapsed.TotalSeconds;
        projectionUntil = previous + Game.OfflineHours * 3600;
        var traveling = office?.Visits.FirstOrDefault(t => !t.Inbound && !t.Paid);
        contacts.Accepted(previous, office?.Open == true ? officeTick : null,
            traveling == null ? null : (traveling.Returns - StationTime).TotalSeconds);
        // This is the last confirmed state, before the visual projection advances.
        milestones = TrainGame.Milestones(state.Game);
        ReceivedState(state);
    }

    private void Disconnect(TrainConnectionException error, bool manual = false)
    {
        connected = false;
        UpdatePlay();
        connectionError = error.Message;
        loginRequired = error.LoginRequired;
        if (session != null && (Game.Manual || DispatchDialog))
        {
            reconnectDispatch = true;
            if (DispatchDialog) HideDialog();
            // Project only the last accepted train. An unconfirmed departure
            // stays in Profile.Pending until open and the original receipt.
            if (Game.Manual)
            {
                AccountTime();
                Game.Automatic();
                if (!away) RefreshWorkspace();
            }
        }
        if (session != null && (manual || !contacts.Retrying || loginRequired)) Notify(error.Message);
        contacts.Failed(watch.Elapsed.TotalSeconds);
    }
}
