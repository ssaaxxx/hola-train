using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Hola.Desktop;

namespace Hola.Train;

internal partial class TrainWindow : Window
{
    private TrainState? session;
    private long sessionVersion;
    private bool openingSession;
    private double projectionUntil = double.PositiveInfinity;
    private Control[] gameControls = [];

    partial void CloseSession();

    private readonly SaveSlot slot;
    internal Profile Profile { get; }
    internal TrainState Active => session ?? throw new InvalidOperationException("存档尚未打开。");
    internal TrainGame Game => Active.Game;
    private readonly DispatcherTimer clock = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private readonly DispatcherTimer dismiss = new() { Interval = TimeSpan.FromSeconds(2.6) };
    private readonly Stopwatch watch = Stopwatch.StartNew();
    private readonly Scenery scenery = new();
    private readonly TextBlock money = Text("", 16, Gold, true), points = Text("", 16, "#9DE7F3", true),
                               mileage = Text("", 14, Soft, true);
    private readonly StackPanel counters = Row(7);
    private readonly Viewbox counterRack = new()
    {
        Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly,
        HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 10, 0)
    };
    private readonly StackPanel controls = Row(0);
    private readonly TextBlock stationName = Text("", 12, Cream, true);
    private bool started, away, locked, sleeping, closed, requested, mini, saveFailed;
    private int tab;
    private bool ShowingTrain => tab == 0 || mini || cinema;
    private double previous, lastSave, lastFrame, nextFrame, distance, sceneTime;
    private int[] cars = [];
    private SceneDetails world;
    private WindowChrome.RestorePoint previousWindow;
    private Control? oldFocus;
    private readonly Action<TimeSpan> draw;
    internal long Drawn { get; private set; }
    private nint handle;
    internal TrainTray? Tray { get; private set; }
    private WindowState beforeMinimize;

    private void InitializeWindow()
    {
        ApplyTheme();
        AttachSound();
        BuildChrome();
        AttachCamera();
        // During a double-click, a receipt or a new dialog can put another action under the pointer.
        // Keep repeated presses on the same command (e.g. adding cars) responsive across redraws.
        string? pressedAction = null;
        AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            var button = (e.Source as Visual)?.FindAncestorOfType<Button>(includeSelf: true);
            var action = button == null ? null : AutomationProperties.GetName(button);
            if (e.ClickCount == 1) pressedAction = action;
            else if (pressedAction != null && action != pressedAction) e.Handled = true;
        }, RoutingStrategies.Tunnel);
        Board.SizeChanged += (_, e) =>
        {
            // Grow the game controls along with the scenery on large desktops.
            // The available size is already in DIPs, independent of monitor DPI.
            double zoom = Math.Min(e.NewSize.Width / 1536, e.NewSize.Height / 928);
            Board.LayoutTransform = zoom > 1 ? new ScaleTransform(zoom, zoom) : null;
        };
        Root.SizeChanged += (_, e) =>
        {
            if ((e.PreviousSize.Width < 950) != (e.NewSize.Width < 950)) FitCounters(e.NewSize.Width);
            if (started && session != null && tab == 0 && !mini && !cinema) LayoutHome();
        };
        Grip.LayoutUpdated += (_, _) => { if (Toast.IsVisible) PositionToast(); };
        clock.Tick += (_, _) => Tick();
        dismiss.Tick += (_, _) => { Toast.IsVisible = false; dismiss.Stop(); };
        ActualThemeVariantChanged += (_, _) =>
        {
            if (!started) return;
            if (session == null) { DrawStation(); return; }
            DrawNow();
            UpdateSound();
            refreshSoundPanel?.Invoke();
        };
        Opened += (_, _) =>
        {
            if (started) return;
            handle = this.TryGetPlatformHandle()?.Handle ?? 0;
            Win32Properties.AddWndProcHookCallback(this, SessionMessage);
            if (handle != 0) WTSRegisterSessionNotification(handle, 0);
            started = true;
            if (!slot.Writable)
            {
                ShowDialogCard(OpenFailureTitle, Para(slot.Notice ?? "无法继续游戏。"), Link("关闭", Close, "action"), false);
                return;
            }
            OpenSession();
        };
        Task? exitCheckpoint = null;
        Closing += async (_, e) =>
        {
            if (exitCheckpoint != null)
            {
                e.Cancel = !exitCheckpoint.IsCompleted && e.CloseReason == WindowCloseReason.WindowClosing;
                return;
            }
            if (!slot.Writable || openingSession || abandon) return;
            if ((saveFailed || session != null && !away) && !Save())
            {
                e.Cancel = true;
                closePending = true;
                Dispatcher.UIThread.Post(ShowSaveFailure);
                return;
            }
            if (e.CloseReason != WindowCloseReason.WindowClosing) return;
            exitCheckpoint = FinishSession();
            if (exitCheckpoint == null || exitCheckpoint.IsCompleted) return;
            e.Cancel = true;
            IsEnabled = false;
            await exitCheckpoint;
            if (!closed) Close();
        };
        Closed += (_, _) =>
        {
            closed = true;
            CloseSession();
            clock.Stop();
            dismiss.Stop();
            if (handle != 0) WTSUnRegisterSessionNotification(handle);
            Win32Properties.RemoveWndProcHookCallback(this, SessionMessage);
            Tray?.Dispose();
            Tray = null;
            this.audio.Dispose();
            scenery.Dispose();
            slot.Dispose();
        };
        PropertyChanged += (_, e) =>
        {
            if (e.Property == WindowStateProperty && WindowState == WindowState.Minimized)
            {
                beforeMinimize = e.OldValue is WindowState state ? state : WindowState.Normal;
                if (Profile.MinimizeToTray) Dispatcher.UIThread.Post(MinimizeToTray);
            }
            if (e.Property == WindowStateProperty || e.Property == IsVisibleProperty) CheckPresence();
        };
        AttachShortcuts();
    }

    private void AttachShortcuts()
    {
        var held = new HashSet<Key>();
        // A quick Ctrl+number switches pages without flashing the shortcut labels.
        var revealKeys = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
        revealKeys.Tick += (_, _) =>
        {
            revealKeys.Stop();
            if (Rail.IsVisible && Rail.IsEnabled) Rail.Classes.Set("shortcuts", true);
        };
        void HideKeys()
        {
            revealKeys.Stop();
            Rail.Classes.Set("shortcuts", false);
        }
        AddHandler(KeyUpEvent, (_, e) =>
        {
            held.Remove(e.Key);
            if (e.Key is Key.LeftCtrl or Key.RightCtrl && !held.Contains(Key.LeftCtrl) && !held.Contains(Key.RightCtrl))
                HideKeys();
        }, handledEventsToo: true);
        Rail.PropertyChanged += (_, e) =>
        {
            if ((e.Property == IsVisibleProperty || e.Property == IsEnabledProperty) && e.NewValue is false)
                HideKeys();
        };
        Deactivated += (_, _) => { held.Clear(); HideKeys(); cancelYardDrag?.Invoke(); };
        Closed += (_, _) => revealKeys.Stop();
        KeyDown += (_, e) =>
        {
            if (!slot.Writable || openingSession && e.Key != Key.Escape) return;
            if (e.Key is Key.LeftCtrl or Key.RightCtrl)
            {
                if (e.KeyModifiers == KeyModifiers.Control && Rail.IsVisible && Rail.IsEnabled && held.Add(e.Key))
                    revealKeys.Start();
                return;
            }
            if (e.KeyModifiers == KeyModifiers.Control) revealKeys.Stop();
            else HideKeys();
            // Key repeat must not drill through a stack of dialogs, resume a
            // paused train or continually flip between windowed and full screen.
            if (held.Contains(e.Key)) { e.Handled = true; return; }
            if (session != null && e.Key == Key.M && e.KeyModifiers == KeyModifiers.None && FocusManager?.GetFocusedElement() is not TextBox)
                ToggleMute();
            else if (e.Key == Key.Escape)
            {
                if (cancelYardDrag is { } cancel) cancel();
                else if (Mask.IsVisible && Mask.Children.FirstOrDefault()?.IsEnabled == true) (dialogBack ?? HideDialog)();
                else if (Mask.IsVisible || session == null) return;
                else if (cinema) ToggleCinema();
                else if (mini) ToggleMini();
                else if (tab == 1 && editingRoute) BrowseMap();
                else if (tab == 2 && pickedSlot >= 0) { pickedSlot = -1; Rebuild(); }
                else if (tab == 3 && researchPath.Count > 0) SelectTech(researchPath[^1], true);
                else if (tab != 0) Switch(0);
            }
            else if (session == null || Mask.IsVisible || mini) return;
            else if (e.Key == Key.F11 && e.KeyModifiers == KeyModifiers.None) ToggleCinema();
            else if (cinema) return;
            else if (e.Key == Key.F1 && e.KeyModifiers == KeyModifiers.None) Handbook();
            else if (e.Key == Key.P && e.KeyModifiers == KeyModifiers.None && tab == 0 && !Game.Idle) Pause();
            else if (e.KeyModifiers == KeyModifiers.Control && e.Key is >= Key.D1 and <= Key.D5)
            {
                int page = e.Key - Key.D1;
                if (page == LandmarkIcon.Friends) OpenExpress();
                else if (page == 1 && editingRoute) BrowseMap();
                else if (page != tab) Switch(page);
            }
            else return;
            held.Add(e.Key);
            e.Handled = true;
        };
    }

    private bool abandon, closePending;

    private void ShowSaveFailure()
    {
        if (closed || !closePending || sleeping || locked) return;
        closePending = false;
        if (!IsVisible || WindowState == WindowState.Minimized) Restore();
        if (!saveFailed) { Close(); return; }
        HideDialog();
        if (mini) ToggleMini();
        if (cinema) ToggleCinema();
        Toast.IsVisible = false;
        ShowDialogCard(SaveFailureTitle, Para(SaveFailureDetail),
            DialogActions(Link("直接退出", () => { abandon = true; Close(); }, "print"), Link("重试", Close, "action")), focus: "重试",
            back: session == null ? StorageMenu : null);
    }

    private void MinimizeToTray()
    {
        if (closed || !IsVisible || WindowState != WindowState.Minimized || !Profile.MinimizeToTray || Tray != null) return;
        // Finish the native minimize first. If the shell is unavailable leave the taskbar button intact.
        Tray = TrainTray.Create(this, handle);
        if (Tray != null) Hide();
    }

    internal void Restore()
    {
        if (closed) return;
        if (WindowState == WindowState.Minimized) WindowState = beforeMinimize;
        if (!IsVisible) Show();
        Tray?.Dispose();
        Tray = null;
        if (ShowActivated) Activate();
    }

    private void ApplyTheme() => RequestedThemeVariant = Profile.Theme switch
    {
        1 => ThemeVariant.Light,
        2 => ThemeVariant.Dark,
        _ => ThemeVariant.Default
    };

    private void DrawStation() =>
        scenery.Update(new SceneFrame(0, 0, 0, 'C' - 'A', 0, [0, 1], ActualThemeVariant == ThemeVariant.Dark, 0, -1, 0, 0));

    private void BuildChrome()
    {
        var badge = FrameBox(Col(0, Text("果果号", 18, Gold, true), stationName), "sign");
        badge.Padding = new Thickness(24, 3, 14, 4);
        badge.Margin = new Thickness(38, 5, 7, 1);
        var mascot = new Conductor(56) { Margin = new Thickness(1, 4, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        var help = new Pixel("help", 21) { HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom };
        var brand = Btn(new Grid { Children = { badge, mascot, help } }, Handbook, "print", "列车长手册    F1");
        brand.Padding = default;
        brand.Margin = new Thickness(10, 0, 7, 0);
        brand.VerticalContentAlignment = VerticalAlignment.Stretch;
        counters.Children.AddRange([Counter("coin", money, "金币"), Divider(), Counter("science", points, "科技点"),
            Divider(), Counter("pin", mileage, "累计里程")]);
        static StackPanel Counter(string icon, TextBlock value, string help)
        {
            var counter = Row(6, new Pixel(icon, 26), value);
            ToolTip.SetTip(counter, help);
            return counter;
        }
        static Border Divider() => new() { Width = 2, Height = 17, Background = Brush.Parse("#668CC1AE") };
        var min = Sign("mini", "最小化", () => { }, "caption night");
        var max = Sign("mini", "最大化", () => { }, "caption night");
        var close = Sign("mini", "关闭", () => { }, "caption night close");
        min.Content = "\uE921";
        close.Content = "\uE8BB";
        var storage = StorageButton();
        storage.Padding = new Thickness(7, 4, 9, 5);
        var settings = Sign("gear", "游戏设置", Settings, "hud");
        var tools = Row(1, storage, Divider(), Sign("journal", "运营记录", Journal, "hud"),
            Sign("mini", "陪伴小窗", ToggleMini, "hud"), settings, Divider());
        var toolbar = FrameBox(Row(2, tools, min, max, close), "sign");
        toolbar.Padding = new Thickness(6, 1, 6, 2);
        controls.Children.Add(toolbar);
        gameControls = [brand, tools, counterRack, Rail];
        var wallet = FrameBox(counters, "sign");
        wallet.Padding = new Thickness(14, 9, 16, 11);
        counterRack.Child = wallet;
        FitCounters(Width);
        Grid.SetColumn(counterRack, 1);
        Grid.SetColumn(controls, 2);
        Grip.Children.AddRange([brand, counterRack, controls]);
        WindowChrome.Attach(this, Grip, min, max, close);
    }

    private void FitCounters(double width)
    {
        bool compact = width < 950;
        counters.Spacing = compact ? 8 : 13;
        foreach (var item in counters.Children.OfType<StackPanel>())
        {
            item.MinWidth = compact ? 58 : 72;
            item.Spacing = compact ? 4 : 7;
        }
        money.FontSize = points.FontSize = compact ? 14 : 16;
        mileage.FontSize = compact ? 13 : 14;
    }

    private void Switch(int page)
    {
        if (!slot.Writable || session == null || Mask.IsVisible) return;
        bool changed = page != tab;
        if (changed) { pickedSlot = -1; Toast.IsVisible = false; }
        if (page != 1) editingRoute = false;
        tab = page;
        ArrangeDock();
        Rebuild();
        if (changed && !Profile.ReducedMotion && View.Content is Control content) Fade(content);
    }

    private void RefreshTrain()
    {
        stationName.Text = Game.Idle ? Station(Game.Station) : StateName;
        money.Text = Num(Game.Coins);
        ToolTip.SetTip(money, $"{Game.Coins:#,0.##} 金币");
        decimal unit = Game.Points >= 100_000_000 ? 100_000_000 : Game.Points >= 100_000 ? 10_000 : 1;
        points.Text = Game.Points < 100 ? Game.Points.ToString("0.####", Numbers) :
            Num(decimal.Truncate(Game.Points / unit * 100) * unit / 100);
        ToolTip.SetTip(points, $"{Game.Points:#,0.####} 科技点");
        mileage.Text = Num(Game.Km) + " km";
        ToolTip.SetTip(mileage, $"累计行驶 {Game.Km:N0} km");
        cars = Game.Cars.ToArray();
        world = SceneDetails.Capture(Game);
    }

    private void Rebuild()
    {
        if (session == null) return;
        RefreshTrain();
        firstTripHeading = null;
        mapTrain = null;
        mapTime = null;
        // Detach the shared animation surface before reparenting it.
        if (scenery.Parent is Panel panel) panel.Children.Remove(scenery);
        View.Content = mini ? Companion() : cinema ? Home() : tab switch { 1 => RoutePlanner(), 2 => Garage(), 3 => Research(), _ => Home() };
        // A refresh or a manual handoff can replace the manifest between arrivals.
        if (viewingOrders) Manifest();
        UpdateSound();
        DrawNow();
        Schedule();
    }

    private void Fade(Control control)
    {
        var origin = watch.Elapsed.TotalSeconds;
        control.Opacity = .74;
        RequestAnimationFrame(Step);
        void Step(TimeSpan _)
        {
            double v = (watch.Elapsed.TotalSeconds - origin) / .16;
            if (v >= 1 || closed || away || Profile.ReducedMotion || !control.IsAttachedToVisualTree()) control.Opacity = 1;
            else
            {
                control.Opacity = 1 - .26 * (1 - v) * (1 - v);
                RequestAnimationFrame(Step);
            }
        }
    }

    private void Notify(string message)
    {
        Feedback.Text = message;
        PositionToast();
        Toast.IsVisible = true;
        dismiss.Stop();
        dismiss.Start();
    }

    private void PositionToast()
    {
        double left = counterRack.Bounds.Right + 8;
        double right = controls.Bounds.X - 8;
        bool inline = !mini && !cinema && !Mask.IsVisible && right - left >= 175;
        // At narrow widths use the free space beside the navigation, clear of the page's controls.
        double dockSpace = Root.Bounds.Width - Rail.Bounds.Right;
        bool besideDock = !inline && !Mask.IsVisible && !ShowingTrain && dockSpace >= 118 &&
            Feedback.Text?.Length <= Math.Floor((dockSpace - 24) / 13) * 3;
        bool aboveDialog = Mask.IsVisible && Mask.Children.FirstOrDefault()?.Bounds.Top >= 120;
        // The left side of the sky is reserved for the conductor. Keep the tracks
        // and the arrival receipt clear even when a sync result arrives mid-trip.
        bool sky = !inline && ShowingTrain && !mini && !cinema && !Mask.IsVisible;
        Toast.VerticalAlignment = inline || sky || cinema || Mask.IsVisible ? VerticalAlignment.Top : VerticalAlignment.Bottom;
        Toast.Margin = inline ? new Thickness(left, 5, Math.Max(0, Root.Bounds.Width - right), 0) :
            sky ? new Thickness(334, 67, 74, 0) :
            besideDock ? new Thickness(Rail.Bounds.Right + 4, 0, 8, 8) :
            new Thickness(8, aboveDialog ? 62 : 3, 8, mini ? 6 : 76);
        Toast.MaxWidth = inline ? right - left : 480;
        Toast.Padding = besideDock ? new Thickness(6, 4) : new Thickness(10, 7);
    }

    private TrainCommand Order(string action, int id = -1) =>
        new(Guid.NewGuid().ToString("N"), sessionVersion, action, id);

    private async void Change(TrainCommand command, string? success, int? page = null, Cue cue = Cue.None,
        string? focusAfter = null)
    {
        if (!slot.Writable || session == null) return;
        int hours = Game.OfflineHours;
        var oldTab = tab;
        var dialog = Mask.Children.FirstOrDefault();
        if (!await SubmitAsync(command)) return;
        // A delayed receipt still commits the submitted draft, never a newer one.
        if (command.Action == "route" && command.Stops == stops && command.Station == origin &&
            command.Origin == routeStart && command.Flag == repeat && command.Mode == (int)strategy)
            hasDraft = editingRoute = false;
        if (command.Action is "manual" or "dispatch" or "automatic")
        {
            stops = "";
            clearedPlan = null;
            hasDraft = editingRoute = false;
        }
        if (away || oldTab != tab || dialog != Mask.Children.FirstOrDefault()) { Rebuild(); return; }
        if (command.Action is "cars" or "mount") { pickedSlot = -1; quantity = 1; }
        if (command.Action == "forget") Favorites();
        else HideDialog();
        if (page is int id) Switch(id);
        else if (command.Action == "pause" || focusAfter != null) RefreshWorkspace(preferredFocus: focusAfter);
        else Rebuild();
        if (cue != Cue.None) audio.Play(cue);
        if (Game.OfflineHours > hours) success = $"离线运营已提升至 {Game.OfflineHours} 小时";
        if (success != null) Notify(success);
    }

    private void AccountTime()
    {
        double now = watch.Elapsed.TotalSeconds;
        // Waiting at a platform consumes no operating time. Preserve the
        // remaining projection budget if a later disconnect restarts the train.
        if (Game.AwaitingDispatch) projectionUntil += now - previous;
        var delta = Math.Min(now, projectionUntil) - previous;
        previous = now;
        if (!Active.Paused && !Game.Idle) Game.Advance(Math.Clamp(delta, 0, Game.OfflineHours * 3600));
    }

    private void RefreshWorkspace(string? fallbackFocus = null, string? preferredFocus = null)
    {
        // A scheduled arrival can rebuild the page while the player reads a
        // technology or configures a car. Retain their place across that refresh.
        var focus = FocusManager?.GetFocusedElement() as Button;
        var key = preferredFocus ?? (focus != null && View.IsVisualAncestorOf(focus) ? AutomationProperties.GetName(focus) : null);
        var method = preferredFocus != null || focus?.Classes.Contains(":focus-visible") == true
            ? NavigationMethod.Tab : NavigationMethod.Unspecified;
        if (key is "暂停" or "继续运营") key = Active.Paused ? "继续运营" : "暂停";
        var offsets = View.GetVisualDescendants().OfType<ScrollViewer>().Select(v => v.Offset).ToArray();
        Rebuild();
        if (View.Content is not Control page) return;
        page.Loaded += (_, _) =>
        {
            if (View.Content != page) return;
            if (!Mask.IsVisible && key != null)
            {
                Button? Find(string name) => page.GetVisualDescendants().OfType<Button>()
                    .FirstOrDefault(b => b.IsEffectivelyEnabled && b.IsEffectivelyVisible && AutomationProperties.GetName(b) == name);
                (Find(key) ?? (fallbackFocus == null ? null : Find(fallbackFocus)))?.Focus(method);
            }
            foreach (var (scroll, offset) in page.GetVisualDescendants().OfType<ScrollViewer>().Zip(offsets))
                scroll.Offset = offset;
        };
    }

    internal void Tick()
    {
        if (away || closed || session == null) return;
        var before = (Game.Station, Game.Moving, Game.Idle, Game.Km);
        var coins = Game.Coins;
        var science = Game.Points;
        var stamps = Game.Stamps;
        AccountTime();
        var changed = before != (Game.Station, Game.Moving, Game.Idle, Game.Km);
        if (changed)
        {
            // Finishing loading starts the same leg. Keep the ticket, map, pointer
            // capture and keyboard focus, and resume the map's stationary frame loop.
            if (Game.Km == before.Km && Game.Moving && !before.Moving)
            {
                stationName.Text = StateName;
                if (firstTripHeading != null) firstTripHeading.Text = FirstTripTitle;
                mapSecond = -1;
                DrawNow();
                Schedule();
            }
            else if (mini || cinema)
            {
                // Arrivals replace the consist, not the camera or its hidden controls.
                RefreshTrain();
                RefreshCamera();
                UpdateSound();
                DrawNow();
                Schedule();
            }
            else if (tab is 2 or 3 || tab == 0 && View.IsKeyboardFocusWithin) RefreshWorkspace();
            else Rebuild();
            if (Game.Km > before.Km) audio.Play(Cue.Arrival);
            else if (!before.Moving && Game.Moving) audio.Play(Cue.Whistle);
            if (Game.Km > before.Km && !Mask.IsVisible && tab == 0 && !mini && !cinema)
                Arrival(Game.Coins - coins, Game.Points - science, Game.Stamps & ~stamps);
        }
        if (ShowingTrain && Game.Moving) UpdateSound();
        if (ShowingTrain) UpdateTrip();
        else if (mapTrain != null) UpdateMap();
        if (refreshSoundPanel != null && audio.CurrentSong != lastPanelSong)
        {
            lastPanelSong = audio.CurrentSong;
            refreshSoundPanel();
        }
        if (previous >= saveVolumeAt || saveFailed && previous - lastSave >= 30) Save();
        TickSession();
    }

    private bool Save()
    {
        lastSave = previous;
        saveVolumeAt = double.PositiveInfinity;
        saveFailed = !slot.Write(Profile);
        if (saveFailed) Notify(SaveFailureNotice);
        return !saveFailed;
    }

    private void Resume()
    {
        if (openingSession || session == null) return;
        ResumeSession();
        AccountTime();
        previous = lastFrame = watch.Elapsed.TotalSeconds;
        away = false;
        clock.Start();
        if (mini) Rebuild(); else { HideDialog(); Switch(tab); }
        if (closePending) Dispatcher.UIThread.Post(ShowSaveFailure);
    }

    private void CheckPresence()
    {
        if (closed || !started || !slot.Writable || openingSession || session == null) return;
        bool inactive = !IsVisible || WindowState == WindowState.Minimized || locked || sleeping;
        if (inactive && !away)
        {
            clock.Stop();
            AccountTime();
            Save();
            away = true;
            UpdateSound();
        }
        else if (!inactive && away) Resume();
        UpdatePlay();
    }

    private nint SessionMessage(nint hwnd, uint msg, nint w, nint l, ref bool handled)
    {
        if (msg == 0x02B1 && w is 7 or 8) locked = w == 7; // WTS session lock/unlock
        else if (msg == 0x0218 && w is 4 or 7 or 18) sleeping = w == 4; // suspend/resume
        else return 0;
        Dispatcher.UIThread.Post(CheckPresence);
        return 0;
    }

    [DllImport("wtsapi32.dll")] private static extern bool WTSRegisterSessionNotification(nint hwnd, int flags);
    [DllImport("wtsapi32.dll")] private static extern bool WTSUnRegisterSessionNotification(nint hwnd);

    private bool Animate => !closed && !away && session is { Paused: false } && previous < projectionUntil &&
        !Profile.ReducedMotion && (ShowingTrain || mapTrain != null && Game.Moving);
    private void Schedule()
    {
        if (requested || !Animate) return;
        requested = true;
        RequestAnimationFrame(draw);
    }

    private void Frame(TimeSpan _)
    {
        requested = false;
        if (!Animate) return;
        var now = watch.Elapsed.TotalSeconds;
        int limit = mapTrain != null || mini && Profile.EcoMini ? 30 : Profile.FrameLimit;
        if (limit <= 0 || now >= nextFrame)
        {
            if (limit > 0)
            {
                var step = 1d / limit;
                nextFrame = Math.Max(nextFrame + step, now + step * .45);
            }
            if (mapTrain != null) mapTrain.Update(Game, Math.Max(0, Math.Min(now, projectionUntil) - previous));
            else DrawNow();
        }
        Schedule();
    }

    private void DrawNow()
    {
        if (closed || !started || session == null || !ShowingTrain) return;
        double now = watch.Elapsed.TotalSeconds;
        double dt = Math.Clamp(now - lastFrame, 0, .1);
        lastFrame = now;
        var time = Math.Max(0, Math.Min(now, projectionUntil) - previous);
        double left = Math.Max(0, Game.Remaining - (Animate ? time : 0));
        double gone = Game.Duration - left;
        float speed = Game.Moving ? (float)Math.Clamp(Math.Min(gone, left) / 3, 0, 1) : 0;
        // Short high-speed legs must finish sliding out the old platform before
        // the new one appears. Use the same boundary for scenery and station art.
        double approach = Math.Min(5, Game.Duration / 2);
        bool arriving = Game.Moving && left <= approach;
        double offset = !Game.Moving ? 0 : arriving ? left / approach : -Math.Min(1, gone / approach);
        if (Game.Moving) line?.Update(gone / Game.Duration);
        if (Animate)
        {
            distance += dt * speed * (.8 + Math.Min(1, Game.Speed / 180));
            sceneTime += dt;
        }
        char city = arriving ? Game.Next : Game.Station;
        scenery.Update(new SceneFrame(sceneTime, distance, speed, city - 'A', Game.EngineStage, cars,
            ActualThemeVariant == ThemeVariant.Dark, offset, Game.Idle ? -1 : Game.Next - 'A', CameraPosition(dt), SceneFooter, world));
        Drawn++;
    }
}
