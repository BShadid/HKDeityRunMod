using System;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// The shaman's chord (0.11.4, user: all the notes at once, and able to sit over the City of Tears' own music), since 0.11.6
    /// made of the game's own sounds (user): <c>tuning_fork_option_2</c>, the hum of Godhome's pantheon doors, for the notes, and
    /// <c>dreamshield_loop</c> for a shimmer over them. This is the part that needs no game, so that it can be measured outside it.
    ///
    /// The notes come from the City's two loops (S23-11), measured: of every set of five with no two a half step apart, G, B flat,
    /// C, D and F fit the whole of it best. They're laid out wide, from the lowest up, so that any first few of them sound whole.
    /// </summary>
    internal static class MindTones
    {
        /// <summary>G3, D4, B flat 4, C5, F5: the order the orbs fill in.</summary>
        public static readonly int[] Chord = { 55, 62, 70, 72, 77 };
        /// <summary>How loud each is beside the lowest: the ear hears the higher ones louder.</summary>
        public static readonly float[] Share = { 1f, 0.9f, 0.75f, 0.7f, 0.55f };
        /// <summary>The shimmer, twice over. Its two tones are a sixth apart: on B flat they're B flat and G, on F they're F and D.</summary>
        public static readonly int[] Shimmer = { 82, 77 };
        /// <summary>The last room's chimes climb through the same notes: G4, B flat 4, C5, D5, F5, G5.</summary>
        private static readonly int[] Climb = { 67, 70, 72, 74, 77, 79 };
        private const float ChimeNote = 64.04f;     // the chime at its own pitch (dream_essence_corpse_collect, 330 Hz)
        private const float ForkNote = 62.04f;      // the fork at its own (294.4 Hz: a D)
        private const float ShimmerNote = 88.02f;   // the dreamshield's lower tone (1320 Hz)

        private static float Pitch(float note, float own) => (float)Math.Pow(2.0, (note - own) / 12.0);

        public static float ChimePitch(int step) => Pitch(Climb[step < 0 ? 0 : step >= Climb.Length ? Climb.Length - 1 : step], ChimeNote);
        public static float ForkPitch(int i) => Pitch(Chord[i], ForkNote);
        public static float ShimmerPitch(int i) => Pitch(Shimmer[i], ShimmerNote);

        /// <summary>
        /// The fork's loop, ready to be held: the rumble under its note taken out, and its slow swell evened (user: an
        /// oscillation under the chord distracts). Every step goes round the loop, so it still has no seam.
        /// </summary>
        public static float[] Fork(float[] samples, int channels, int rate)
        {
            float[] d = Mono(samples, channels);
            d = Filter(Filter(d, rate, 200.0, true), rate, 200.0, true);
            return Loud(Level(d, rate / 12), ForkLevel);
        }

        /// <summary>The dreamshield's loop with only its two main tones left.</summary>
        public static float[] Glass(float[] samples, int channels, int rate)
        {
            float[] d = Mono(samples, channels);
            for (int i = 0; i < 2; i++) d = Filter(Filter(d, rate, 900.0, true), rate, 2500.0, false);
            return Loud(d, GlassLevel);
        }

        private static float[] Mono(float[] samples, int channels)
        {
            var d = new float[samples.Length / channels];
            for (int i = 0; i < d.Length; i++)
                for (int c = 0; c < channels; c++) d[i] += samples[i * channels + c] / channels;
            return d;
        }

        /// <summary>A plain second-order filter, run round the loop once before it's listened to.</summary>
        private static float[] Filter(float[] x, int rate, double hz, bool high)
        {
            double w = 2.0 * Math.PI * hz / rate, c = Math.Cos(w), al = Math.Sin(w) / Math.Sqrt(2.0), a0 = 1 + al;
            double b1 = high ? -(1 + c) : 1 - c, b0 = Math.Abs(b1) / 2, a1 = -2 * c, a2 = 1 - al;
            var y = new float[x.Length];
            double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < x.Length; i++)
                {
                    double v = (b0 * x[i] + b1 * x1 + b0 * x2 - a1 * y1 - a2 * y2) / a0;
                    x2 = x1; x1 = x[i]; y2 = y1; y1 = v;
                    y[i] = (float)v;
                }
            return y;
        }

        /// <summary>The same loudness all the way round: each moment divided by how loud it is about then.</summary>
        private static float[] Level(float[] x, int window)
        {
            int n = x.Length;
            var e = new double[n];
            for (int i = 0; i < n; i++) e[i] = x[i] * (double)x[i];
            for (int pass = 0; pass < 2; pass++)
            {
                var f = new double[n];
                double sum = 0;
                for (int k = -window / 2; k < window - window / 2; k++) sum += e[(k + n) % n];
                for (int i = 0; i < n; i++)
                {
                    f[i] = Math.Max(0.0, sum / window);
                    sum += e[(i + window - window / 2) % n] - e[(i - window / 2 + n) % n];
                }
                e = f;
            }
            double mean = 0;
            foreach (double v in e) mean += v / n;
            var y = new float[n];
            for (int i = 0; i < n; i++) y[i] = (float)(x[i] * Math.Sqrt(mean / Math.Max(e[i], mean * 0.05)));
            return y;
        }

        private const double ForkLevel = 0.35, GlassLevel = 0.2;

        /// <summary>Brought up to one mean level: the game's loops are very quiet.</summary>
        private static float[] Loud(float[] x, double level)
        {
            double sum = 0;
            foreach (float v in x) sum += v * (double)v;
            float g = (float)(level / Math.Sqrt(Math.Max(1e-12, sum / x.Length)));
            for (int i = 0; i < x.Length; i++) x[i] = Math.Max(-1f, Math.Min(1f, x[i] * g));
            return x;
        }

        /// <summary>A round part of a picture made black, its edge soft: an eye, to be drawn apart from the blur. Rows from the foot up.</summary>
        public static void Blacken(byte[] rgba, int w, int h, float cx, float cy, float radius)
        {
            for (int y = Math.Max(0, (int)(cy - radius)); y <= Math.Min(h - 1, (int)(cy + radius)); y++)
                for (int x = Math.Max(0, (int)(cx - radius)); x <= Math.Min(w - 1, (int)(cx + radius)); x++)
                {
                    double off = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / radius;
                    double keep = Math.Min(1.0, Math.Max(0.0, off * 4.0 - 3.0));
                    for (int k = 0; k < 3; k++) rgba[(y * w + x) * 4 + k] = (byte)(rgba[(y * w + x) * 4 + k] * keep);
                }
        }

        /// <summary>A soft white light in the shape of a picture, reaching past its edges (0.11.9): RGBA, wider and taller by <paramref name="pad"/> on every side.</summary>
        public static byte[] Halo(byte[] rgba, int w, int h, int pad, int soft)
        {
            int wide = w + pad * 2, tall = h + pad * 2;
            var a = new float[wide * tall];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) a[(y + pad) * wide + x + pad] = rgba[(y * w + x) * 4 + 3] / 255f;
            for (int pass = 0; pass < 3; pass++) { a = Smear(a, wide, tall, 1, wide, soft); a = Smear(a, tall, wide, wide, 1, soft); }
            var d = new byte[a.Length * 4];
            for (int i = 0; i < a.Length; i++)
            {
                d[i * 4] = d[i * 4 + 1] = d[i * 4 + 2] = 255;
                d[i * 4 + 3] = (byte)(Math.Min(1f, a[i] * 1.7f) * 255f);
            }
            return d;
        }

        /// <summary>Each point made the mean of those up to <paramref name="soft"/> away along its line.</summary>
        private static float[] Smear(float[] a, int length, int lines, int step, int next, int soft)
        {
            var d = new float[a.Length];
            for (int l = 0; l < lines; l++)
            {
                float sum = 0f;
                for (int i = 0; i < soft && i < length; i++) sum += a[l * next + i * step];
                for (int i = 0; i < length; i++)
                {
                    if (i + soft < length) sum += a[l * next + (i + soft) * step];
                    d[l * next + i * step] = Math.Max(0f, sum / (soft * 2 + 1));
                    if (i - soft >= 0) sum -= a[l * next + (i - soft) * step];
                }
            }
            return d;
        }

        /// <summary>
        /// A picture as it looks shaking from side to side too fast to follow (0.11.4, user: like a tuning fork): the mean of it
        /// at every moment of a swing of <paramref name="reach"/> pixels. It dwells at the ends of the swing, so its edges show
        /// twice. In and out: RGBA bytes, rows of <paramref name="w"/>; out is wider by <paramref name="pad"/> on each side.
        /// </summary>
        public static byte[] Blur(byte[] rgba, int w, int h, int pad, double reach)
        {
            int wide = w + pad * 2, taps = Math.Max(1, (int)Math.Ceiling(reach * 2.0) + 1);
            if (taps % 2 == 0) taps++;
            var sum = new float[wide * h * 4];
            for (int t = 0; t < taps; t++)
            {
                double at = reach * Math.Sin(Math.PI * ((t + 0.5) / taps - 0.5));
                int whole = (int)Math.Floor(at);
                float part = (float)(at - whole);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int from = (y * w + x) * 4;
                        float a = rgba[from + 3] / 255f;
                        if (a <= 0f) continue;
                        int to = (y * wide + x + pad + whole) * 4;
                        for (int k = 0; k < 4; k++)
                        {
                            float v = k == 3 ? a : rgba[from + k] / 255f * a;
                            sum[to + k] += v * (1f - part);
                            sum[to + 4 + k] += v * part;
                        }
                    }
            }
            var d = new byte[sum.Length];
            for (int i = 0; i < d.Length; i += 4)
            {
                float a = sum[i + 3];
                if (a <= 0f) continue;
                for (int k = 0; k < 3; k++) d[i + k] = (byte)Math.Min(255f, sum[i + k] / a * 255f + 0.5f);
                d[i + 3] = (byte)Math.Min(255f, a / taps * 255f + 0.5f);
            }
            return d;
        }
    }
}
