namespace Hola.Train;

// Written in G major / E minor, then transposed for each train. One cell is an eighth note,
// F is F sharp, capitals start at middle C, lowercase is an octave up. '-' holds, '.' rests.
internal sealed class RailScore
{
    private readonly record struct Chord(int Root, int BassStep, int Low, int Middle, int High);
    private readonly record struct Bar(Chord Harmony, string Melody);

    private static readonly Chord
        G = new(43, 38, 47, 50, 55), GMaj7 = new(43, 38, 47, 50, 54),
        GOverB = new(35, 38, 50, 55, 59), C = new(36, 43, 48, 52, 55),
        CMaj7 = new(36, 43, 47, 52, 55), D = new(38, 45, 45, 50, 54),
        DOverFSharp = new(42, 45, 45, 50, 54), Dsus4 = new(38, 45, 45, 50, 55),
        Em = new(40, 47, 47, 52, 55), Em7 = new(40, 47, 50, 55, 59),
        Am = new(33, 40, 48, 52, 57), Am7 = new(33, 40, 48, 52, 55),
        Bm = new(35, 42, 47, 50, 54), B7 = new(35, 42, 45, 51, 54),
        COverE = new(40, 43, 48, 52, 55), D7 = new(38, 45, 48, 50, 54),
        G6 = new(43, 38, 47, 52, 55), AmOverC = new(36, 40, 48, 52, 57);

    // 麦田慢车 · swing, 105 bpm
    private static readonly Bar[] Day =
    [
        new(G, "....D-G-"), new(DOverFSharp, "A--.F-.."), new(CMaj7, "....E-GA"), new(D, "F---..DE"),
        new(G, "G--AB-D-"), new(DOverFSharp, "A--.F-DE"), new(Em7, "G-B-d--B"), new(C, "c--BG-.."),
        new(GOverB, "B--AB-GD"), new(Am7, "E--.G-E-"), new(Dsus4, "D-G-A-GA"), new(D, "F---..AB"),

        new(CMaj7, "c--.B-G-"), new(GOverB, "d--.B-GA"), new(Am, "c-E-A--G"), new(D, "F---..D-"),
        new(Em, "E-G-B--e"), new(Bm, "d--BA-F-"), new(CMaj7, "G--.E-.."), new(D, "....D-EF"),

        new(Em7, "G---..D-"), new(Bm, "F---...."), new(CMaj7, "E-G-B---"), new(G, "A-G-...."),
        new(Am7, "..E-G-A-"), new(GOverB, "B---D---"), new(C, "E--D..EC"), new(D, "D---..DE"),

        new(G, "G--AB-D-"), new(DOverFSharp, "A--.F-DE"), new(Em7, "G-B-d--B"), new(C, "c--BG-.."),
        new(GOverB, "B--AG-DB"), new(Am7, "c--.B-AG"), new(D, "A-F-DEFA"), new(G, "G---...."),
        new(CMaj7, "..G-..E-"), new(GOverB, "D---...."), new(Am, "..C-E--G"), new(D, "F-D-....")
    ];

    // 松林月台 · 6/8, two dotted quarters at 50 bpm
    private static readonly Bar[] Night =
    [
        new(Em, "......"), new(CMaj7, "...G-B"), new(GMaj7, "A---G-"), new(D, "F-----"),
        new(Em7, "B--G-D"), new(CMaj7, "E---GB"), new(G, "d--B-A"), new(DOverFSharp, "A---.."),
        new(Am7, "G--E-C"), new(GOverB, "D---EG"), new(CMaj7, "B---AG"), new(D, "A---.."),

        new(CMaj7, "e---d-"), new(GOverB, "B--A-G"), new(Am, "c---B-"), new(D, "A--F-D"),
        new(Em, "E---G-"), new(Bm, "F---.."), new(CMaj7, "...E-G"), new(Dsus4, "A---.."),

        new(GMaj7, "D--B--"), new(DOverFSharp, "A---F-"), new(Em7, "G---.."), new(CMaj7, "...D-E"),
        new(Am7, "C--E--"), new(Em, "B---G-"), new(C, "E---.."), new(D, "....DF"),

        new(Em7, "B--G-D"), new(CMaj7, "E---GB"), new(G, "d--B-A"), new(DOverFSharp, "A---.."),
        new(Am7, "G--E-C"), new(GOverB, "D---EA"), new(CMaj7, "G---ED"), new(D, "F----."),
        new(Em7, "G--B--"), new(Bm, "F--D--"), new(CMaj7, "E-----"), new(Dsus4, "......")
    ];

    // 海风邮差 · C major, 120 bpm. Offbeat ukulele with a reedy call, a quiet pier and a reply.
    private static readonly Bar[] Sea =
    [
        new(COverE, "E.G.A-.."), new(D7, "..A.F-D-"), new(G6, "G--.B--."), new(Dsus4, "A-...D-E"),
        new(G, "G.B.d--B"), new(Bm, "A--.F-.."), new(C, "G.E.c--B"), new(Am7, "A--.G-E-"),
        new(GOverB, "D.G.B--d"), new(CMaj7, "e--d..BG"), new(Am7, "A-G.E-D-"), new(D7, "F--...DE"),

        new(Em7, "B--.G..B"), new(Bm, "d--.B-.."), new(CMaj7, "..c-B-G-"), new(GOverB, "D---..GD"),
        new(AmOverC, "E--.A--c"), new(Em, "B--G.E.."), new(Am7, "C.D.E--G"), new(Dsus4, "A---..AB"),

        new(C, "c---.G.."), new(GOverB, "..B.d--."), new(Am7, "c--.A.G."), new(Em7, "B----..."),
        new(COverE, "..G--.E."), new(G, "D----..."), new(Dsus4, "G-A-..G-"), new(D, "F-...D-E"),

        new(G, "G.B.d--B"), new(Bm, "A--.F-.."), new(CMaj7, "G.E.c--B"), new(Am7, "A--.G-E-"),
        new(GOverB, "D.G.B--d"), new(C, "e--d..BG"), new(D7, "A-F.D-EF"), new(G6, "G---...."),
        new(C, "E.G.c-.."), new(D7, "..A.F-D-"), new(G6, "G--.D--."), new(G, "G---....")
    ];

    // 山谷圆舞曲 · D major, 108 bpm. Two light upbeats after every low downbeat.
    private static readonly Bar[] Waltz =
    [
        new(G, "D--GB-"), new(GMaj7, "d---B-"), new(COverE, "c--GE-"), new(D, "A---.."),
        new(Bm, "F--AB-"), new(Em7, "G---E-"), new(Am7, "C-E-G-"), new(D7, "F---D-"),

        new(G, "B---AG"), new(GOverB, "D--GB-"), new(C, "c---BA"), new(Am7, "E--GA-"),
        new(D, "F-A-d-"), new(G, "B----G"), new(CMaj7, "E---GB"), new(Dsus4, "A---.."),
        new(Em, "G---AB"), new(Bm, "F--AB-"), new(COverE, "c---BG"), new(GOverB, "D--GB-"),
        new(AmOverC, "A--Ec-"), new(G, "B-A-G-"), new(D7, "A---DF"), new(G, "G---.."),

        new(C, "e---dc"), new(Bm, "d---BA"), new(Am7, "c---AG"), new(Em7, "B----."),
        new(CMaj7, "G--BE-"), new(GOverB, "D--GB-"), new(Am, "c-B-A-"), new(D, "F---.."),

        new(G, "B---AG"), new(GOverB, "D--GB-"), new(C, "c---BA"), new(Am7, "E--GA-"),
        new(D, "F-A-d-"), new(Em7, "B---d-"), new(D7, "c--AF-"), new(G6, "G---.."),
        new(COverE, "E--Gc-"), new(GOverB, "B---G-"), new(Am7, "C-E-A-"), new(D, "D---.."),
        new(G, "..D-GB"), new(C, "c---E-"), new(D7, "F---A-"), new(G6, "G---..")
    ];

    // 雨窗来信 · A minor, 76 bpm. Close piano, brushed backbeat and glassy raindrops.
    private static readonly Bar[] Drizzle =
    [
        new(Am7, "C---..E-"), new(D, "F--.A-.."), new(GMaj7, "B---.A-F"), new(Em, "G----..."),
        new(Am7, "..G-E-C-"), new(Bm, "D--.F--A"), new(Em7, "B---G--D"), new(Em, "E-----.."),
        new(CMaj7, "E--.G-B-"), new(D, "A---..F-"), new(Bm, "D---F--B"), new(Em7, "G----..."),
        new(Am7, "C--.E-G-"), new(COverE, "c---B-G-"), new(B7, "F--.B-.."), new(Em, "E-----.."),

        new(G6, "...D--B-"), new(DOverFSharp, "A-----.."), new(Em7, "..B---d-"), new(CMaj7, "G-----.."),
        new(Am7, "E---C---"), new(Bm, "D--.B-.."), new(CMaj7, "c--B..G-"), new(B7, "F---...."),
        new(Am7, "C---..E-"), new(D7, "F--.A-.."), new(GMaj7, "B---.A-F"), new(Em, "G----..."),
        new(CMaj7, "E---..G-"), new(AmOverC, "A--.E-.."), new(B7, "F---..B-"), new(Em, "E-----..")
    ];

    // 极光远行 · B minor, 96 bpm. Slowly rising celesta over a pulsing synth ostinato.
    private static readonly Bar[] Polar =
    [
        new(Em, "E---...."), new(DOverFSharp, "..F---.."), new(GMaj7, "G-----.."), new(Am7, "A---..G-"),
        new(CMaj7, "B---G---"), new(D, "A-----F-"), new(Em7, "G---..D-"), new(Em, "E-------"),
        new(Em7, "B--G..E-"), new(G, "D---G--B"), new(C, "c-----.."), new(Am7, "A---..E-"),
        new(CMaj7, "G-B---d-"), new(D, "A-----F-"), new(Bm, "D--F..B-"), new(Em, "E-----.."),

        new(Am7, "A---...."), new(C, "..G---E-"), new(GMaj7, "D-------"), new(D, "....F-A-"),
        new(Em7, "B-----.."), new(CMaj7, "..c---G-"), new(Dsus4, "A--G..D-"), new(D, "F---...."),
        new(Em, "E---..B-"), new(DOverFSharp, "F----.D-"), new(G6, "G---B---"), new(Am7, "A---..G-"),
        new(CMaj7, "B---G---"), new(D, "A-----F-"), new(Em7, "G---..D-"), new(Em, "E-------"),
        new(Am7, "A-----.."), new(GOverB, "G-----.."), new(B7, "F-----.."), new(Em, "E-----..")
    ];

    private const int Rate = RailMixer.Rate;
    private Bar[] score = [];
    private readonly Voice[] voices = new Voice[16];
    private readonly float[] echo = new float[Rate * 3 / 5];
    private int first, second, shift, delay;
    private int bar, step, left, echoHead;
    private float tail, wet, level;
    public int Song { get; private set; }
    public int Remaining { get; private set; }

    public void Start(int song)
    {
        Song = song;
        // First/second eighth lengths allow swing or a 6/8 dotted-quarter pulse.
        var (bars, bpm, transpose, echoMix) = song switch
        {
            RailPlaylist.Fields => (Day, 105, 0, .17f),
            RailPlaylist.Harbor => (Sea, 120, 5, .13f),
            RailPlaylist.Valley => (Waltz, 108, 2, .19f),
            RailPlaylist.Pines => (Night, 50, 0, .25f),
            RailPlaylist.Rain => (Drizzle, 76, 5, .22f),
            RailPlaylist.Aurora => (Polar, 96, -5, .26f),
            _ => throw new ArgumentOutOfRangeException(nameof(song))
        };
        int beat = Rate * 60 / bpm;
        (first, second) = song switch
        {
            RailPlaylist.Fields => (beat * 13 / 24, beat * 11 / 24),
            RailPlaylist.Pines => (beat / 3, beat / 3),
            _ => (beat / 2, beat / 2)
        };
        score = bars;
        shift = transpose;
        wet = echoMix;
        // Match the sustained waltz and the sparse rain arrangement to the rest of the set.
        level = song switch { RailPlaylist.Valley => 1.25f, RailPlaylist.Rain => 1.58f, _ => 1.42f };
        delay = song == RailPlaylist.Pines ? beat / 2 : beat * 3 / 4;
        echoHead = 0;
        tail = 0;
        Array.Clear(voices);
        Array.Clear(echo, 0, delay);
        Repeat();
    }

    public void Repeat()
    {
        bar = step = left = 0;
        Remaining = score.Length * (score[0].Melody.Length / 2) * (first + second);
    }

    public void Render(Span<float> mono)
    {
        while (!mono.IsEmpty)
        {
            // A finishing track can still release its voices and echo during the handoff.
            if (left == 0 && bar < score.Length) BeginStep();
            if (left == 0) left = mono.Length;
            var block = mono[..Math.Min(mono.Length, left)];
            block.Clear();
            foreach (ref var voice in voices.AsSpan())
                if (voice.Left > 0) voice.Mix(block);
            foreach (ref float sample in block)
            {
                // A muted dotted echo. Let its tail and held notes ring across the loop.
                tail += .25f * (echo[echoHead] - tail);
                echo[echoHead] = sample + .28f * tail;
                sample = (sample + wet * tail) * level;
                if (++echoHead == delay) echoHead = 0;
            }
            mono = mono[block.Length..];
            left -= block.Length;
            Remaining = Math.Max(0, Remaining - block.Length);
        }
    }

    private int Length(int index) => (index & 1) == 0 ? first : second;

    private void BeginStep()
    {
        var (chord, tune) = score[bar];
        left = Length(step);
        char note = tune[step];
        if (note is not ('.' or '-'))
        {
            int pitch = char.ToUpperInvariant(note) switch
            {
                'C' => 60, 'D' => 62, 'E' => 64, 'F' => 66, 'G' => 67, 'A' => 69, 'B' => 71,
                _ => throw new InvalidOperationException()
            };
            if (char.IsLower(note)) pitch += 12;
            int duration = left;
            for (int j = step + 1; j < tune.Length && tune[j] == '-'; j++) duration += Length(j);
            float gain = (step % 2 == 0 ? .125f : .105f) * (pitch >= 72 ? .8f : 1);
            Lead(pitch, duration, gain);
        }

        Accompany(chord);
        if (++step < tune.Length) return;
        step = 0;
        bar++;
    }

    private void Lead(int pitch, int duration, float gain)
    {
        switch (Song)
        {
            case RailPlaylist.Harbor:
                Play(bar is >= 12 and < 20 ? Tone.Keys : Tone.Reed, pitch, duration, gain * .91f);
                break;
            case RailPlaylist.Valley:
                Play(bar is < 8 or >= 40 ? Tone.Harp : Tone.Flute, pitch, duration + Rate / 9, gain);
                break;
            case RailPlaylist.Rain:
                Play(Tone.Keys, pitch, duration + Rate / 2, gain * 1.12f);
                break;
            case RailPlaylist.Aurora:
                Play(Tone.Celesta, pitch + 12, duration + Rate / 2, gain * .91f);
                break;
            default:
                bool night = Song == RailPlaylist.Pines;
                bool bell = night ? bar is < 12 or >= 28 : bar is < 4 or >= 12 and < 20 or >= 36;
                if (bell) Play(Tone.Keys, pitch, duration + Rate / 3, gain * 1.16f);
                else Play(Tone.Flute, pitch, duration, gain * (night ? .9f : 1));
                break;
        }
    }

    private void Accompany(Chord chord)
    {
        switch (Song)
        {
            case RailPlaylist.Harbor: Coast(chord); return;
            case RailPlaylist.Valley: Dance(chord); return;
            case RailPlaylist.Rain: Window(chord); return;
            case RailPlaylist.Aurora: Lights(chord); return;
        }
        if (Song == RailPlaylist.Pines)
        {
            if (step == 0)
            {
                Play(Tone.Bass, chord.Root, left * 6, .1f);
                Play(Tone.Pad, chord.Middle, left * 7, .048f);
                Play(Tone.Pad, chord.High, left * 7, .039f);
            }
            int pitch = step switch
            {
                0 => chord.Low, 1 => chord.Middle, 2 => chord.High,
                3 => chord.Low + 12, 4 => chord.High, _ => chord.Middle
            };
            if (step != 5 || bar % 2 == 0)
                Play(Tone.Keys, pitch, left * 4, step == 3 ? .072f : .057f);
        }
        else
        {
            bool full = bar is >= 4 and < 20 or >= 28 and < 36;
            if (step is 0 or 4)
                Play(Tone.Bass, step == 0 ? chord.Root : chord.BassStep, left * 3, step == 0 ? .128f : .095f);
            if (full && step is 2 or 6)
            {
                Play(Tone.Brush, 0, Rate / 8, .053f);
                Play(Tone.Pluck, chord.Low, left, .068f);
                Play(Tone.Pluck, chord.Middle, left, .064f);
                Play(Tone.Pluck, chord.High, left, .062f);
            }
            else if (step is 1 or 3 or 5 || !full && step == 7)
            {
                int pitch = step switch { 1 => chord.Middle, 3 => chord.High, 5 => chord.Low + 12, _ => chord.High };
                Play(Tone.Keys, pitch, left * 3, full ? .059f : .079f);
                if (full) Play(Tone.Brush, 0, Rate / 16, .021f);
            }
        }
    }

    private void Coast(Chord c)
    {
        bool soft = bar is >= 20 and < 28 or >= 36;
        if (step is 0 or 4)
            Play(Tone.Bass, step == 0 ? c.Root : c.BassStep, left * 3, step == 0 ? .129f : .106f);
        if (step is 1 or 3 or 5 or 7)
        {
            if (!soft && step != 7)
            {
                Play(Tone.Pluck, c.Low, left, .074f);
                Play(Tone.Pluck, c.Middle, left, .068f);
                Play(Tone.Pluck, c.High, left, .065f);
            }
            else Play(Tone.Harp, step is 3 or 7 ? c.High : c.Middle, left * 3, .093f);
        }
        if (!soft && step is 2 or 6) Play(Tone.Brush, 0, Rate / 8, .05f);
    }

    private void Dance(Chord c)
    {
        if (step == 0)
        {
            Play(Tone.Bass, c.Root, left * 4, .132f);
            Play(Tone.Pad, c.Middle, left * 6, .057f);
        }
        if (step is 2 or 4)
        {
            Play(Tone.Keys, c.Low, left * 2, .067f);
            Play(Tone.Harp, c.Middle, left * 2, .082f);
            Play(Tone.Harp, c.High, left * 2, .079f);
        }
        if (bar is >= 8 and < 40 && step == 5)
            Play(Tone.Pluck, c.BassStep, left, .061f);
    }

    private void Window(Chord c)
    {
        if (step == 0)
        {
            Play(Tone.Bass, c.Root, left * 7, .118f);
            Play(Tone.Pad, c.Middle, left * 9, .057f);
            Play(Tone.Pad, c.High, left * 9, .045f);
        }
        if (step is 2 or 6) Play(Tone.Brush, 0, Rate / 7, .036f);
        if (step is 0 or 3 or 4 or 6)
        {
            var pitch = step switch { 0 => c.Low, 3 => c.High, 4 => c.Middle, _ => c.Low + 12 };
            Play(Tone.Harp, pitch, left * 3, .075f);
        }
        if (step == (bar % 2 == 0 ? 5 : 1)) Play(Tone.Celesta, c.High + 24, left * 3, .025f);
    }

    private void Lights(Chord c)
    {
        if (step == 0)
        {
            Play(Tone.Pad, c.Low + 12, left * 9, .041f);
            Play(Tone.Pad, c.Middle, left * 9, .061f);
            Play(Tone.Pad, c.High, left * 9, .048f);
        }
        if (step is 0 or 4)
            Play(Tone.Bass, step == 0 ? c.Root : c.BassStep, left * 4, .101f);
        if (bar is >= 16 and < 24 or >= 32 && (step & 1) != 0) return;
        var pitch = step switch
        {
            0 or 6 => c.Low, 1 or 5 => c.Middle, 2 or 4 => c.High,
            3 => c.Low + 12, _ => c.Middle + 12
        };
        Play(Tone.Keys, pitch + 12, left * 2, step % 2 == 0 ? .069f : .052f);
    }

    private void Play(Tone instrument, int pitch, int samples, float gain)
    {
        foreach (ref var voice in voices.AsSpan())
        {
            if (voice.Left != 0) continue;
            voice = new Voice(instrument, pitch + shift, samples, gain);
            return;
        }
    }

    private enum Tone { Bass, Flute, Pluck, Keys, Pad, Brush, Reed, Harp, Celesta }
    private const int Bits = 13;
    private static readonly float[][] Waves = Enum.GetValues<Tone>().Select(Wave).ToArray();
    private static float[] Wave(Tone tone)
    {
        var wave = new float[1 << Bits];
        if (tone == Tone.Brush)
        {
            var noise = new Random(440);
            float low = 0, high = 0;
            for (int i = 0; i < wave.Length; i++)
            {
                high += .65f * (noise.NextSingle() * 2 - 1 - high);
                low += .27f * (high - low);
                wave[i] = high - low;
            }
            return wave;
        }
        for (int i = 0; i < wave.Length; i++)
        {
            float x = i * MathF.Tau / wave.Length;
            wave[i] = MathF.Sin(x) + (tone switch
            {
                Tone.Bass => .41f * MathF.Sin(2 * x) + .16f * MathF.Sin(3 * x),
                Tone.Flute => .075f * MathF.Sin(3 * x) + .135f * MathF.Sin(2 * x) + .03f * MathF.Sin(5 * x),
                Tone.Pluck => .32f * MathF.Sin(2 * x) + .14f * MathF.Sin(3 * x) + .08f * MathF.Sin(4 * x),
                Tone.Keys => .16f * MathF.Sin(2 * x) + .07f * MathF.Sin(4 * x) + .04f * MathF.Sin(7 * x),
                Tone.Reed => .25f * MathF.Sin(3 * x) + .10f * MathF.Sin(5 * x) + .05f * MathF.Sin(7 * x),
                Tone.Harp => .36f * MathF.Sin(2 * x) + .17f * MathF.Sin(3 * x) + .08f * MathF.Sin(6 * x),
                Tone.Celesta => .12f * MathF.Sin(3 * x) + .21f * MathF.Sin(4 * x) + .09f * MathF.Sin(7 * x),
                _ => .22f * MathF.Sin(2 * x) + .09f * MathF.Sin(3 * x)
            });
        }
        return wave;
    }

    private struct Voice
    {
        private readonly float[] wave;
        private readonly uint stride, second;
        private readonly float rise, release, decay;
        private float gain, envelope;
        private uint phase, detuned;
        public int Left;

        public Voice(Tone tone, int pitch, int samples, float gain)
        {
            Left = samples;
            this.gain = gain;
            wave = Waves[(int)tone];
            stride = tone == Tone.Brush ? 1u << (32 - Bits) :
                (uint)(440 * Math.Pow(2, (pitch - 69) / 12d) * 4294967296 / Rate);
            second = (uint)(stride * 1.002);
            var (attack, fade, falloff) = tone switch
            {
                Tone.Bass => (12, 115, 1.15),
                Tone.Flute => (33, 94, .74),
                Tone.Pluck => (4, 70, 9.5),
                Tone.Keys => (7, 180, 3.25),
                Tone.Reed => (17, 80, 1.25),
                Tone.Harp => (5, 140, 4.5),
                Tone.Celesta => (12, 290, 2.3),
                Tone.Brush => (4, 45, 36),
                _ => (380, 610, .18)
            };
            rise = 1000f / (Rate * attack);
            release = 1000f / (Rate * fade);
            decay = (float)Math.Exp(-falloff / Rate);
        }

        public void Mix(Span<float> samples)
        {
            foreach (ref float sample in samples[..Math.Min(samples.Length, Left)])
            {
                envelope = Math.Min(1, envelope + rise);
                float value = .79f * wave[phase >> (32 - Bits)] + .21f * wave[detuned >> (32 - Bits)];
                sample += value * gain * Math.Min(envelope, Left * release);
                gain *= decay;
                phase = unchecked(phase + stride);
                detuned = unchecked(detuned + second);
                Left--;
            }
        }
    }
}
