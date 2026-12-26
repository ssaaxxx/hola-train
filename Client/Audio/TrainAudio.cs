namespace Hola.Train;

internal readonly record struct SoundScene(bool Night, int Music, int Effects, int Speed, int Song = 0)
{
    public bool Continuous => Music > 0 || Effects > 0 && Speed > 0;
}

internal interface ITrainAudio : IDisposable
{
    int CurrentSong { get; }
    void Update(SoundScene scene);
    void Play(Cue cue);
}

// Only the audio thread touches the device, score and sample cursors. A stalled device
// must not stall game time or turn a burst of clicks into a backlog of sounds.
internal sealed class TrainAudio : ITrainAudio
{
    private readonly AutoResetEvent changed = new(false);
    private readonly Lock gate = new();
    private SoundScene scene;
    private Cue pending;
    private bool closed;
    private Thread? worker;
    private int currentSong;
    public int CurrentSong => Volatile.Read(ref currentSong);

    public void Update(SoundScene value)
    {
        lock (gate)
        {
            if (closed || scene == value) return;
            scene = value;
            if (scene.Effects == 0) pending = Cue.None;
            Wake();
        }
    }

    public void Play(Cue cue)
    {
        lock (gate)
        {
            if (closed || scene.Effects == 0 || cue == Cue.None) return;
            pending |= cue;
            Wake();
        }
    }

    private void Wake()
    {
        if (worker != null) changed.Set();
        else if (scene.Continuous || pending != Cue.None)
        {
            worker = new Thread(Run) { Name = "果果号音频", IsBackground = true };
            worker.Start();
        }
    }

    private void Run()
    {
        WaveOutput? device = null;
        try
        {
            var mixer = new RailMixer();
            Action<Memory<short>> fill = buffer =>
            {
                mixer.Render(buffer.Span);
                Volatile.Write(ref currentSong, mixer.CurrentSong);
            };
            long retryAt = 0;
            while (true)
            {
                SoundScene current;
                Cue sounds;
                lock (gate)
                {
                    if (closed) break;
                    current = scene;
                    sounds = pending;
                    pending = Cue.None;
                }
                if (!current.Continuous && sounds == Cue.None && (device == null || !mixer.Active))
                {
                    device?.Dispose();
                    device = null;
                    changed.WaitOne();
                    continue;
                }
                long wait = retryAt - Environment.TickCount64;
                if (wait > 0)
                {
                    changed.WaitOne((int)wait);
                    continue;
                }
                device ??= WaveOutput.TryOpen();
                if (device != null)
                {
                    mixer.Update(current, sounds);
                    if (device.Pump(fill, changed)) continue;
                    device.Dispose();
                    device = null;
                    mixer.Reset();
                }
                // No device or unplugged. Drop transient effects, retry music at a bounded rate.
                retryAt = Environment.TickCount64 + 5000;
            }
        }
        finally
        {
            device?.Dispose();
            changed.Dispose();
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (closed) return;
            closed = true;
            if (worker == null) changed.Dispose();
            else changed.Set();
        }
        worker?.Join(250);
    }
}
