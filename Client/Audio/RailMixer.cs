namespace Hola.Train;

internal sealed class RailMixer
{
    internal const int Rate = 44100;
    // Warm the effects before the device is opened, not during the first live click.
    private readonly (Cue Cue, float[] Clip)[] clips = RailEffects.Clips;
    private RailScore current = new(), outgoing = new();
    private readonly float[] lead = new float[1024], release = new float[1024], sounds = new float[1024];
    private readonly (float[]? Clip, int Index)[] playing = new (float[]?, int)[12];
    private SoundScene scene;
    private float music, effects, wheels, air, rumble, thump;
    private int requested;
    private bool repeat;
    private float blend = 1;
    private double axle;
    private uint seed = 79;
    private int tail, tapDelay;

    // Keep the device alive long enough to drain its final PCM buffers.
    public bool Active => tail > 0;
    public int CurrentSong => current.Song;

    public void Reset()
    {
        Array.Clear(playing);
        music = effects = wheels = thump = 0;
        blend = 1;
        tapDelay = tail = 0;
    }

    public void Update(SoundScene next, Cue cues)
    {
        scene = next;
        if (next.Music > 0)
        {
            repeat = next.Song is >= 1 and <= RailPlaylist.Count;
            requested = repeat ? next.Song : RailPlaylist.ForTheme(next.Night, requested);
        }
        if (scene.Effects == 0 || cues == Cue.None) return;
        if (tapDelay > 0 || cues != Cue.Tap) cues &= ~Cue.Tap;
        foreach (var (cue, clip) in clips)
        {
            if ((cues & cue) == 0) continue;
            foreach (ref var voice in playing.AsSpan())
            {
                if (voice.Clip != null) continue;
                voice = (clip, 0);
                if (cue == Cue.Tap) tapDelay = Rate / 10;
                tail = Math.Max(tail, clip.Length + Rate / 8);
                break;
            }
        }
    }

    public void Render(Span<short> buffer)
    {
        while (!buffer.IsEmpty)
        {
            int n = Math.Min(sounds.Length, buffer.Length);
            if (music > 0 || scene.Music > 0)
            {
                PrepareScore();
                n = Math.Min(n, current.Remaining);
            }
            var block = buffer[..n];
            Mix(block);
            buffer = buffer[block.Length..];
        }
    }

    private void PrepareScore()
    {
        if (requested == current.Song && current.Remaining == 0)
        {
            if (repeat) current.Repeat();
            else requested = RailPlaylist.Next(current.Song);
        }
        if (requested == current.Song) return;
        // Use only two synths, even when the player skips through the whole playlist.
        // A third request first finishes the existing fade at an accelerated rate.
        if (blend < 1 && music > 0 && current.Remaining > 0) return;
        (outgoing, current) = (current, outgoing);
        current.Start(requested);
        blend = music > 0 ? 0 : 1;
    }

    private void Mix(Span<short> buffer)
    {
        int n = buffer.Length;
        float bgm = scene.Music * .01f, sfx = scene.Effects * .01f;
        bool melodic = music > 0 || bgm > 0;
        if (melodic)
        {
            current.Render(lead.AsSpan(0, n));
            if (blend < 1)
            {
                outgoing.Render(release.AsSpan(0, n));
                float rate = requested != current.Song ? 20f : outgoing.Remaining == 0 ? 4f : 1.5f;
                for (int i = 0; i < n && blend < 1; i++)
                {
                    blend = Math.Min(1, blend + rate / Rate);
                    lead[i] = release[i] * (1 - blend) + lead[i] * blend;
                }
            }
        }
        Array.Clear(sounds, 0, n);
        foreach (ref var voice in playing.AsSpan())
        {
            if (voice.Clip is not { } clip) continue;
            int count = Math.Min(n, clip.Length - voice.Index);
            for (int i = 0; i < count; i++) sounds[i] += clip[voice.Index + i];
            voice.Index += count;
            if (voice.Index == clip.Length) voice = default;
        }
        for (int i = 0; i < n; ++i)
        {
            // Gains ramp on the sample clock, including when the user reverses a transition.
            music = Towards(music, bgm, music > bgm ? 12f / Rate : 2.8f / Rate);
            effects = Towards(effects, sfx, 50f / Rate);
            wheels = sfx == 0 || scene.Speed == 0
                ? Towards(wheels, 0, 3200f / Rate)
                : Towards(wheels, scene.Speed, 145f / Rate);
            float fx = sounds[i] + (wheels > 0 ? TrackSound() : 0);
            float value = music * lead[i] + effects * fx;
            buffer[i] = (short)(Math.Clamp(value, -1, 1) * short.MaxValue);
        }
        if (effects == 0 && sfx == 0)
        {
            Array.Clear(playing);
            wheels = 0;
            tail = Math.Min(tail, Rate / 8);
        }
        tapDelay = Math.Max(0, tapDelay - n);
        tail = scene.Continuous || music > 0 || wheels > 0 ? Math.Max(tail, Rate / 8) : Math.Max(0, tail - n);
    }

    private static float Towards(float value, float goal, float step) =>
        value < goal ? Math.Min(value + step, goal) : Math.Max(value - step, goal);

    // A soft bed of filtered air with two staggered wheel hits at each rail joint.
    private float TrackSound()
    {
        seed = unchecked(1664525 * seed + 1013904223);
        float noise = (int)seed / 2147483648f;
        air += .18f * (noise - air);
        rumble += .028f * (noise - rumble);
        double previous = axle;
        axle += (.65 + Math.Min(wheels, 320) * .007) / Rate;
        if (axle >= 1) { axle -= 1; thump = 1; }
        else if (previous < .19 && axle >= .19) thump = .75f;
        thump *= .9991f;
        return Math.Min(1, wheels / 32) * (.063f * rumble + (.006f + .085f * thump) * (air - rumble));
    }
}
