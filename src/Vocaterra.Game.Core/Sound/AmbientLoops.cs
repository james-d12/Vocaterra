using Vocaterra.Game.Core.Mathematics;

namespace Vocaterra.Game.Core.Sound;

/// <summary>
/// The looping ambient beds of S25 (wind, the river, the waterfall, the village, the evening insects, the rain, the sea's surf and the cave's drip), made in code at load: no file, no licence, the same
/// samples every time. Each loop is <see cref="LoopSeconds"/> long and seamless: the sound is generated for <see cref="CrossfadeSeconds"/> more than the loop, and
/// that tail is faded into the head with an equal-power curve, so the last sample of the loop is followed by the very next sample the process would make.
/// </summary>
public static class AmbientLoops
{
    /// <summary>The length of a loop in seconds.</summary>
    public const double LoopSeconds = 10;

    /// <summary>How much extra sound is made past the loop and faded into its head.</summary>
    public const double CrossfadeSeconds = 1.0;

    /// <summary>The peak of a rendered loop, as a fraction of full scale (the mixer's bed gains set the level).</summary>
    public const double Peak = 0.7;

    private const int Rate = SoundSynth.SampleRate;

    /// <summary>The beds that loop (the others are scheduled one-shots over a weight).</summary>
    public static IReadOnlyList<string> Looping { get; } = [AmbientBeds.Wind, AmbientBeds.River, AmbientBeds.Waterfall, AmbientBeds.Village, AmbientBeds.Insects, AmbientBeds.Rain, AmbientBeds.Surf, AmbientBeds.Cave];

    /// <summary>Renders the loop of a bed as 16-bit mono samples of <see cref="LoopSeconds"/> at <see cref="SoundSynth.SampleRate"/>.</summary>
    /// <param name="bed">The bed's id.</param>
    /// <exception cref="ArgumentException">The bed does not loop.</exception>
    public static short[] Render(string bed)
    {
        var length = (int)Math.Round(LoopSeconds * Rate);
        var tail = (int)Math.Round(CrossfadeSeconds * Rate);
        var raw = bed switch
        {
            AmbientBeds.Wind => Wind(length + tail),
            AmbientBeds.River => River(length + tail),
            AmbientBeds.Waterfall => Waterfall(length + tail),
            AmbientBeds.Village => Village(length + tail),
            AmbientBeds.Insects => Insects(length + tail),
            AmbientBeds.Rain => Rain(length + tail),
            AmbientBeds.Surf => Surf(length + tail),
            AmbientBeds.Cave => Cave(length + tail),
            _ => throw new ArgumentException($"The bed '{bed}' does not loop.", nameof(bed)),
        };
        return Seamless(raw, length, tail);
    }

    /// <summary>
    /// Cuts a loop of <paramref name="length"/> samples from <paramref name="raw"/> (which holds <paramref name="tail"/> extra samples): the head fades from the
    /// tail with an equal-power curve, so the loop's end meets its start on the sound's own continuation.
    /// </summary>
    public static short[] Seamless(float[] raw, int length, int tail)
    {
        var loop = new float[length];
        Array.Copy(raw, tail, loop, tail, length - tail); // the rest of the loop, unchanged: loop[i] is raw[i] from the tail on
        for (var i = 0; i < tail; i++)
        {
            var fade = i / (double)tail;
            var toHead = Math.Sin(Math.PI / 2 * fade);
            var toTail = Math.Cos(Math.PI / 2 * fade);
            loop[i] = (float)((raw[i] * toHead) + (raw[length + i] * toTail));
        }

        var peak = 0f;
        foreach (var sample in loop)
        {
            peak = Math.Max(peak, Math.Abs(sample));
        }

        var scale = peak <= 0 ? 0 : (float)(Peak / peak);
        var result = new short[length];
        for (var i = 0; i < length; i++)
        {
            result[i] = (short)Math.Round(loop[i] * scale * short.MaxValue);
        }

        return result;
    }

    // The wind: low-passed noise that gusts (three slow swells) with a thinner, brighter whistle above it.
    private static float[] Wind(int n)
    {
        var rng = new PresentationRng(SoundSynth.Seed ^ 0x57_1D_0001UL);
        var body = new float[n];
        var low = 0.0;
        var high = 0.0;
        var lowAlpha = 1 - Math.Exp(-2 * Math.PI * 160 / Rate);
        var highAlpha = 1 - Math.Exp(-2 * Math.PI * 900 / Rate);
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var noise = (rng.NextDouble() * 2) - 1;
            low += lowAlpha * (noise - low);
            high += highAlpha * (noise - high);
            var gust = 0.55 + (0.3 * Math.Sin((2 * Math.PI * 0.061 * t) + 0.7)) + (0.15 * Math.Sin((2 * Math.PI * 0.173 * t) + 2.1));
            var whistle = 0.5 + (0.5 * Math.Sin((2 * Math.PI * 0.11 * t) + 0.3));
            body[i] = (float)((low * 2.2 * gust) + ((high - low) * 0.25 * whistle));
        }

        return body;
    }

    // The river: a broad, low-passed rush, with a slow change in its flow and a little hiss on top.
    private static float[] River(int n)
    {
        var rng = new PresentationRng(SoundSynth.Seed ^ 0x51_7E_0002UL);
        var body = new float[n];
        var low = 0.0;
        var hiss = 0.0;
        var lowAlpha = 1 - Math.Exp(-2 * Math.PI * 1100 / Rate);
        var hissAlpha = 1 - Math.Exp(-2 * Math.PI * 3200 / Rate);
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var noise = (rng.NextDouble() * 2) - 1;
            low += lowAlpha * (noise - low);
            hiss += hissAlpha * (noise - hiss);
            var flow = 0.75 + (0.25 * Math.Sin((2 * Math.PI * 0.37 * t) + 0.4)) + (0.1 * Math.Sin((2 * Math.PI * 1.3 * t) + 1.0));
            body[i] = (float)((low * 1.4 * flow) + ((noise - hiss) * 0.12));
        }

        return body;
    }

    // The waterfall: a heavier rumble under a band of falling water, louder than the river, with a slow pulse in its fall.
    private static float[] Waterfall(int n)
    {
        var rng = new PresentationRng(SoundSynth.Seed ^ 0x3A_11_0003UL);
        var body = new float[n];
        var rumble = 0.0;
        var band = 0.0;
        var rumbleAlpha = 1 - Math.Exp(-2 * Math.PI * 260 / Rate);
        var bandAlpha = 1 - Math.Exp(-2 * Math.PI * 2600 / Rate);
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var noise = (rng.NextDouble() * 2) - 1;
            rumble += rumbleAlpha * (noise - rumble);
            band += bandAlpha * (noise - band);
            var fall = 0.85 + (0.15 * Math.Sin((2 * Math.PI * 0.9 * t) + 0.2));
            body[i] = (float)(((rumble * 2.4) + (band * 0.5)) * fall);
        }

        return body;
    }

    // The village: a murmur of voices (a band of low-passed noise between about 250 and 800 hertz), swelling and easing in slow turns.
    private static float[] Village(int n)
    {
        var rng = new PresentationRng(SoundSynth.Seed ^ 0x71_11_0004UL);
        var body = new float[n];
        var low = 0.0;
        var mid = 0.0;
        var lowAlpha = 1 - Math.Exp(-2 * Math.PI * 800 / Rate);
        var midAlpha = 1 - Math.Exp(-2 * Math.PI * 250 / Rate);
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var noise = (rng.NextDouble() * 2) - 1;
            low += lowAlpha * (noise - low);
            mid += midAlpha * (noise - mid);
            var swell = 0.5 + (0.3 * Math.Sin((2 * Math.PI * 0.19 * t) + 1.1)) + (0.2 * Math.Sin((2 * Math.PI * 0.047 * t) + 0.5));
            body[i] = (float)((low - mid) * 2.5 * swell);
        }

        return body;
    }

    // The evening insects (E10): crickets in a field. Six voices at their own carriers (about 2.8 to 4.2 kilohertz) and their own level (their apparent distance), each chirping less
    // than once per second on average at a jittered rhythm: a chirp is three or four short soft pulses (10 to 25 ms) at the voice's carrier, which wanders a few hertz from chirp to chirp.
    // Between chirps there is real silence, so the bed never holds one pitch; under them a very quiet low-passed noise of the night air. (The first version was two steady pulsed
    // sines, which the owner heard as a constant ringing.)
    private static float[] Insects(int n)
    {
        var rng = new PresentationRng(SoundSynth.Seed ^ 0x1E_C7_0005UL);
        var body = new float[n];
        double[] carriers = [3650, 2850, 4150, 3250, 3900, 3050];
        double[] levels = [1.0, 0.85, 0.75, 0.65, 0.55, 0.45];
        double[] rates = [0.55, 0.85, 0.48, 0.65, 0.9, 0.6]; // chirps a second, on average
        for (var voice = 0; voice < carriers.Length; voice++)
        {
            var mean = Rate / rates[voice];
            var at = (int)(rng.NextDouble() * mean); // the first chirp's start, in samples
            while (at < n)
            {
                var carrier = carriers[voice] + ((rng.NextDouble() * 2 - 1) * 6);
                var level = levels[voice] * (0.65 + (0.35 * rng.NextDouble()));
                var pulses = rng.NextDouble() < 0.65 ? 3 : 4;
                var pulseStart = at;
                var phase = rng.NextDouble() * 2 * Math.PI;
                for (var pulse = 0; pulse < pulses; pulse++)
                {
                    var length = (int)(Rate * (0.010 + (0.015 * rng.NextDouble())));
                    for (var i = 0; i < length && pulseStart + i < n; i++)
                    {
                        var envelope = Math.Sin(Math.PI * i / length); // a soft attack and decay: no click
                        body[pulseStart + i] += (float)(Math.Sin((2 * Math.PI * carrier * (pulseStart + i) / Rate) + phase) * envelope * envelope * level);
                    }

                    pulseStart += length + (int)(Rate * (0.012 + (0.010 * rng.NextDouble())));
                }

                at += (int)(mean * (0.6 + (0.8 * rng.NextDouble()))); // the next chirp, from this chirp's start: a jittered rhythm
            }
        }

        var air = 0.0;
        var airAlpha = 1 - Math.Exp(-2 * Math.PI * 700 / Rate);
        for (var i = 0; i < n; i++)
        {
            air += airAlpha * (((rng.NextDouble() * 2) - 1) - air);
            body[i] += (float)(air * 0.03);
        }

        return body;
    }

    // The rain (E06): a hiss of noise between about 900 and 6500 hertz (the sheet of falling water), with a patter of single drops on top (a sparse run of clicks, each a short bright
    // ring, ten to eighty a second as the sheet thickens and thins) and a slow swell in the whole. No tone: the rain has no pitch, and it must not stand out against the wind.
    private static float[] Rain(int n)
    {
        var rng = new PresentationRng(SoundSynth.Seed ^ 0x2A_17_0006UL);
        var body = new float[n];
        var low = 0.0;
        var high = 0.0;
        var ring = 0.0;
        var ringPrevious = 0.0;
        var lowAlpha = 1 - Math.Exp(-2 * Math.PI * 900 / Rate);
        var highAlpha = 1 - Math.Exp(-2 * Math.PI * 6500 / Rate);
        var ringFrequency = 3200.0;
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var noise = (rng.NextDouble() * 2) - 1;
            low += lowAlpha * (noise - low);
            high += highAlpha * (noise - high);
            var swell = 0.8 + (0.12 * Math.Sin((2 * Math.PI * 0.13 * t) + 0.9)) + (0.08 * Math.Sin((2 * Math.PI * 0.41 * t) + 2.3));
            var density = 45 + (35 * Math.Sin((2 * Math.PI * 0.29 * t) + 1.7)); // drops a second, from ten to eighty
            if (rng.NextDouble() < density / Rate)
            {
                ringFrequency = 2200 + (2600 * rng.NextDouble());
                ring += 0.5 + (0.5 * rng.NextDouble());
            }

            // A two-pole ring at the last drop's pitch, dying in about two milliseconds.
            var w = 2 * Math.PI * ringFrequency / Rate;
            var next = (2 * 0.9 * Math.Cos(w) * ring) - (0.81 * ringPrevious);
            ringPrevious = ring;
            ring = next;
            body[i] = (float)(((high - low) * 1.6 * swell) + (ring * 0.55));
        }

        return body;
    }

    // The surf (B14): waves on a shore. A broad low-passed rush that swells and falls on a slow, uneven rhythm (a wave about every seven to nine seconds: a rising rush, a brighter crest and a long
    // hiss as the water draws back), so it breathes where the river's rush is steady.
    private static float[] Surf(int n)
    {
        var rng = new PresentationRng(SoundSynth.Seed ^ 0x5E_AF_0007UL);
        var body = new float[n];
        var low = 0.0;
        var foam = 0.0;
        var lowAlpha = 1 - Math.Exp(-2 * Math.PI * 520 / Rate);
        var foamAlpha = 1 - Math.Exp(-2 * Math.PI * 2400 / Rate);
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var noise = (rng.NextDouble() * 2) - 1;
            low += lowAlpha * (noise - low);
            foam += foamAlpha * (noise - foam);
            var swell = Math.Pow(0.5 + (0.5 * Math.Sin((2 * Math.PI * 0.125 * t) + 0.4)), 2) + (0.25 * Math.Pow(0.5 + (0.5 * Math.Sin((2 * Math.PI * 0.093 * t) + 2.0)), 2)); // two waves of unequal period
            var crest = Math.Pow(Math.Max(0, Math.Sin((2 * Math.PI * 0.125 * t) + 0.9)), 3); // the brighter hiss as it breaks, a little after the swell's top
            body[i] = (float)((low * 2.0 * (0.18 + swell)) + ((noise - foam) * 0.22 * crest));
        }

        return body;
    }

    // The cave (B14): a hollow, nearly still air and a slow drip. Under a very quiet band of low-passed noise (the draught in the rock, about 70 to 260 hertz, drifting a little) a drop falls every
    // two to five seconds: a short falling blip (about 1.9 kilohertz down to 1.1) with two soft echoes, so the dripping has a room round it. It never repeats a rhythm.
    private static float[] Cave(int n)
    {
        var rng = new PresentationRng(SoundSynth.Seed ^ 0xCA_7E_0008UL);
        var body = new float[n];
        var low = 0.0;
        var slow = 0.0;
        var lowAlpha = 1 - Math.Exp(-2 * Math.PI * 260 / Rate);
        var slowAlpha = 1 - Math.Exp(-2 * Math.PI * 70 / Rate);
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)Rate;
            var noise = (rng.NextDouble() * 2) - 1;
            low += lowAlpha * (noise - low);
            slow += slowAlpha * (noise - slow);
            var drift = 0.6 + (0.4 * Math.Sin((2 * Math.PI * 0.07 * t) + 1.3));
            body[i] = (float)((low - slow) * 0.9 * drift);
        }

        var at = (int)(Rate * (0.4 + (1.4 * rng.NextDouble())));
        while (at < n)
        {
            var level = 0.5 + (0.5 * rng.NextDouble());
            var start = 1900 + (rng.NextDouble() * 400);
            foreach (var (delay, echo) in new[] { (0.0, 1.0), (0.17, 0.32), (0.41, 0.12) })
            {
                var begin = at + (int)(delay * Rate);
                var length = (int)(Rate * 0.07);
                var phase = 0.0;
                for (var i = 0; i < length && begin + i < n; i++)
                {
                    var x = i / (double)length;
                    var frequency = start - ((start - 1100) * Math.Min(1, x * 3)); // falls in the first third
                    phase += 2 * Math.PI * frequency / Rate;
                    body[begin + i] += (float)(Math.Sin(phase) * Math.Exp(-5 * x) * Math.Min(1, i / (Rate * 0.002)) * level * echo * 1.6);
                }
            }

            at += (int)(Rate * (2.0 + (3.0 * rng.NextDouble())));
        }

        return body;
    }
}
