namespace Hola.Train;

[Flags]
internal enum Cue
{
    None = 0, Tap = 1, Boarding = 2, Whistle = 4, Arrival = 8, Coupler = 16, Upgrade = 32, Research = 64
}

// Short, original Foley and station calls. Build once on the audio thread, never on a frame or a click.
internal static class RailEffects
{
    private const int Rate = RailMixer.Rate;
    private const double Tau = Math.Tau;
    internal static readonly (Cue Cue, float[] Clip)[] Clips =
    [
        (Cue.Tap, Build(.07, (s, t) =>
            Wood(s, t, 465, .115))),
        (Cue.Boarding, Build(.85, (s, t) =>
            Bell(t, 784, .22) + Bell(t - .18, 988, .19))),
        (Cue.Whistle, Build(1.65, (s, t) =>
            Pipe(s, t, .24) + Pipe(s, t - .37, .79) + .13 * Pipe(s, t - .64, .79))),
        (Cue.Arrival, Build(1.24, (s, t) =>
            Bell(t, 587.33, .22) + Bell(t - .18, 493.88, .21) + Bell(t - .38, 392, .26))),
        (Cue.Coupler, Build(.39, (s, t) =>
            Wood(s, t, 149, .29) + Wood(s, t - .087, 221, .26) + Bell(t - .09, 760, .065))),
        (Cue.Upgrade, Build(.86, (s, t) =>
            Wood(s, t, 172, .26) + Bell(t - .06, 392, .23) + Bell(t - .15, 493.88, .2)
            + Bell(t - .26, 587.33, .23))),
        (Cue.Research, Build(1.05, (s, t) =>
            Bell(t, 329.63, .2) + Bell(t - .085, 493.88, .19) + Bell(t - .17, 587.33, .17)
            + Bell(t - .255, 739.99, .15) + Bell(t - .39, 987.77, .16)))
    ];

    private static float[] Build(double duration, Func<double, double, double> synth)
    {
        var wave = new float[(int)(duration * Rate)];
        var noise = new Random(1876);
        double air = 0;
        for (int i = 0; i < wave.Length; i++)
        {
            air += .32 * (noise.NextDouble() * 2 - 1 - air);
            wave[i] = (float)(synth(air, (double)i / Rate) * Math.Min(1, (wave.Length - 1 - i) / 800d));
        }
        return wave;
    }

    private static double Bell(double t, double frequency, double gain)
    {
        if (t < 0) return 0;
        double p = Tau * frequency * t;
        return gain * Math.Min(1, 230 * t) * Math.Exp(-6.7 * t)
            * (Math.Sin(p) + .24 * Math.Sin(2.003 * p) + .14 * Math.Exp(-18 * t) * Math.Sin(3.96 * p));
    }

    private static double Wood(double noise, double t, double frequency, double gain)
    {
        if (t < 0) return 0;
        double p = Tau * frequency * t;
        return gain * Math.Min(1, 800 * t) * Math.Exp(-70 * t)
            * (Math.Sin(p) + .32 * Math.Sin(2.69 * p) + noise);
    }

    private static double Pipe(double air, double t, double length)
    {
        if (t < 0 || t > length) return 0;
        double wind = Math.Min(1, t / .07) * Math.Min(1, (length - t) / .14);
        double pitch = t + .0028 * Math.Exp(-25 * t) - .4 * Math.Pow(Math.Max(0, t - length + .1), 2);
        double p = Tau * pitch + .0007 * Math.Sin(Tau * 4.7 * t);
        return wind * (.124 * Math.Sin(392 * p) + .079 * Math.Sin(493.88 * p)
            + .062 * Math.Sin(588 * p) + .026 * Math.Sin(787 * p) + .052 * air);
    }
}
