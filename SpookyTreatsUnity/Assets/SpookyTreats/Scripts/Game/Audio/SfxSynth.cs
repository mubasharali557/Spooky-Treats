using System;

namespace SpookyTreats.Game
{
    /// <summary>
    /// Synthesises every sound effect and the background music at startup (no audio files needed).
    /// Pure C# (no UnityEngine) so it can be unit-tested; returns mono float samples in [-1, 1].
    /// </summary>
    public static class SfxSynth
    {
        public const int Rate = 44100;
        public const int MusicRate = 22050;

        enum Wave { Sine, Triangle, Square, Saw }

        static float[] Buffer(float seconds, int rate = Rate) { return new float[(int)(seconds * rate)]; }

        static float Osc(Wave w, double phase)
        {
            double p = phase - Math.Floor(phase);
            switch (w)
            {
                case Wave.Triangle: return (float)(1.0 - 4.0 * Math.Abs(p - 0.5));
                case Wave.Square: return p < 0.5 ? 0.7f : -0.7f;
                case Wave.Saw: return (float)(2.0 * p - 1.0) * 0.7f;
                default: return (float)Math.Sin(p * Math.PI * 2.0);
            }
        }

        /// <summary>Adds a tone with a linear pitch glide and attack/exponential-ish release envelope.</summary>
        static void Tone(float[] buf, float start, float dur, float f0, float f1, float vol, Wave wave,
            float attack = 0.005f, float release = 0.1f, int rate = Rate)
        {
            int s0 = (int)(start * rate), n = (int)(dur * rate);
            double phase = 0;
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                float t = i / (float)rate;
                float k = n <= 1 ? 0 : i / (float)(n - 1);
                float f = f0 + (f1 - f0) * k;
                phase += f / rate;
                float env = Math.Min(1f, t / Math.Max(0.0001f, attack));
                float tail = dur - t;
                if (tail < release) env *= Math.Max(0f, tail / release);
                buf[s0 + i] += Osc(wave, phase) * vol * env;
            }
        }

        /// <summary>Plucked bell: fundamental plus decaying overtones.</summary>
        static void Pluck(float[] buf, float start, float freq, float dur, float vol, int rate = Rate)
        {
            int s0 = (int)(start * rate), n = (int)(dur * rate);
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                double t = i / (double)rate;
                double env = Math.Exp(-t * 5.5 / dur) * Math.Min(1.0, t / 0.004);
                double v = Math.Sin(2 * Math.PI * freq * t)
                         + 0.45 * Math.Sin(2 * Math.PI * freq * 2 * t) * Math.Exp(-t * 9)
                         + 0.2 * Math.Sin(2 * Math.PI * freq * 3.01 * t) * Math.Exp(-t * 14);
                buf[s0 + i] += (float)(v * env * vol * 0.6);
            }
        }

        static void Noise(float[] buf, float start, float dur, float vol, float smooth, float attack, float release, int seed, int rate = Rate)
        {
            Random r = new Random(seed);
            int s0 = (int)(start * rate), n = (int)(dur * rate);
            float last = 0;
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                float t = i / (float)rate;
                float raw = (float)(r.NextDouble() * 2 - 1);
                last += (raw - last) * smooth;
                float env = Math.Min(1f, t / Math.Max(0.0001f, attack));
                float tail = dur - t;
                if (tail < release) env *= Math.Max(0f, tail / release);
                buf[s0 + i] += last * vol * env;
            }
        }

        static float[] Finish(float[] buf, float gain = 0.9f)
        {
            float peak = 0.0001f;
            for (int i = 0; i < buf.Length; i++) peak = Math.Max(peak, Math.Abs(buf[i]));
            float k = gain / peak;
            for (int i = 0; i < buf.Length; i++)
            {
                float v = buf[i] * k;
                buf[i] = (float)Math.Tanh(v * 1.2) / (float)Math.Tanh(1.2);
            }
            int fade = Math.Min(200, buf.Length / 4);
            for (int i = 0; i < fade; i++) buf[buf.Length - 1 - i] *= i / (float)fade;
            return buf;
        }

        // ------------------------------------------------------------------ effects

        public static float[] Swap()
        {
            float[] b = Buffer(0.18f);
            Noise(b, 0, 0.18f, 0.5f, 0.18f, 0.03f, 0.12f, 1);
            Tone(b, 0, 0.16f, 520, 880, 0.35f, Wave.Sine, 0.01f, 0.1f);
            return Finish(b, 0.55f);
        }

        public static float[] Invalid()
        {
            float[] b = Buffer(0.32f);
            Tone(b, 0, 0.14f, 260, 220, 0.6f, Wave.Triangle, 0.005f, 0.06f);
            Tone(b, 0.14f, 0.18f, 200, 150, 0.6f, Wave.Triangle, 0.005f, 0.12f);
            return Finish(b, 0.6f);
        }

        public static float[] Match()
        {
            float[] b = Buffer(0.5f);
            Pluck(b, 0, 784, 0.45f, 0.7f);
            Pluck(b, 0.04f, 988, 0.42f, 0.5f);
            Pluck(b, 0.08f, 1175, 0.4f, 0.4f);
            Noise(b, 0, 0.06f, 0.15f, 0.6f, 0.001f, 0.05f, 2);
            return Finish(b, 0.75f);
        }

        public static float[] Special()
        {
            float[] b = Buffer(0.7f);
            float[] notes = { 659, 784, 988, 1319, 1568 };
            for (int i = 0; i < notes.Length; i++) Pluck(b, i * 0.06f, notes[i], 0.4f, 0.6f);
            Tone(b, 0, 0.6f, 1800, 2600, 0.08f, Wave.Sine, 0.1f, 0.3f);
            return Finish(b, 0.8f);
        }

        public static float[] Line()
        {
            float[] b = Buffer(0.45f);
            Tone(b, 0, 0.4f, 1400, 180, 0.5f, Wave.Saw, 0.005f, 0.2f);
            Noise(b, 0, 0.42f, 0.45f, 0.35f, 0.005f, 0.3f, 3);
            return Finish(b, 0.8f);
        }

        public static float[] Bomb()
        {
            float[] b = Buffer(0.9f);
            Noise(b, 0, 0.85f, 1f, 0.08f, 0.002f, 0.7f, 4);
            Tone(b, 0, 0.6f, 140, 40, 0.9f, Wave.Sine, 0.003f, 0.45f);
            Noise(b, 0, 0.12f, 0.5f, 0.7f, 0.001f, 0.1f, 5);
            return Finish(b, 0.95f);
        }

        public static float[] Orb()
        {
            float[] b = Buffer(1.1f);
            for (int i = 0; i < 10; i++) Pluck(b, i * 0.05f, 523.25f * (float)Math.Pow(2, i / 6.0), 0.5f, 0.45f);
            Tone(b, 0, 1.0f, 200, 1600, 0.2f, Wave.Triangle, 0.05f, 0.5f);
            Noise(b, 0.2f, 0.8f, 0.25f, 0.2f, 0.1f, 0.5f, 6);
            return Finish(b, 0.85f);
        }

        public static float[] Tick()
        {
            float[] b = Buffer(0.06f);
            Tone(b, 0, 0.05f, 1900, 2200, 0.5f, Wave.Sine, 0.002f, 0.04f);
            return Finish(b, 0.35f);
        }

        public static float[] Land()
        {
            float[] b = Buffer(0.12f);
            Noise(b, 0, 0.1f, 0.6f, 0.25f, 0.002f, 0.08f, 7);
            Tone(b, 0, 0.1f, 300, 180, 0.3f, Wave.Sine, 0.002f, 0.08f);
            return Finish(b, 0.35f);
        }

        public static float[] Button()
        {
            float[] b = Buffer(0.12f);
            Tone(b, 0, 0.1f, 660, 990, 0.6f, Wave.Sine, 0.002f, 0.07f);
            Noise(b, 0, 0.03f, 0.25f, 0.8f, 0.001f, 0.02f, 8);
            return Finish(b, 0.5f);
        }

        public static float[] Pop()
        {
            float[] b = Buffer(0.16f);
            Tone(b, 0, 0.14f, 300, 900, 0.7f, Wave.Sine, 0.002f, 0.1f);
            return Finish(b, 0.5f);
        }

        public static float[] Star()
        {
            float[] b = Buffer(0.8f);
            Pluck(b, 0, 1319, 0.7f, 0.6f);
            Pluck(b, 0.02f, 1976, 0.6f, 0.4f);
            Pluck(b, 0.05f, 2637, 0.5f, 0.25f);
            return Finish(b, 0.65f);
        }

        public static float[] Booster()
        {
            float[] b = Buffer(0.7f);
            Tone(b, 0, 0.6f, 300, 1200, 0.4f, Wave.Triangle, 0.02f, 0.3f);
            Noise(b, 0, 0.6f, 0.35f, 0.25f, 0.05f, 0.4f, 9);
            for (int i = 0; i < 4; i++) Pluck(b, 0.25f + i * 0.07f, 988 * (float)Math.Pow(2, i / 4.0), 0.3f, 0.35f);
            return Finish(b, 0.8f);
        }

        public static float[] Win()
        {
            float[] b = Buffer(2.2f);
            float[] arp = { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f, 1318.5f };
            for (int i = 0; i < arp.Length; i++) Pluck(b, i * 0.11f, arp[i], 0.6f, 0.6f);
            float[] chord = { 523.25f, 659.25f, 783.99f, 1046.5f };
            foreach (float f in chord) Tone(b, 0.8f, 1.3f, f, f, 0.16f, Wave.Triangle, 0.05f, 0.9f);
            foreach (float f in chord) Pluck(b, 0.8f, f * 2, 1.2f, 0.25f);
            return Finish(b, 0.85f);
        }

        public static float[] Lose()
        {
            float[] b = Buffer(1.8f);
            float[] notes = { 392f, 370f, 349.2f, 329.6f };
            for (int i = 0; i < notes.Length; i++)
            {
                float d = i == notes.Length - 1 ? 0.9f : 0.32f;
                Tone(b, i * 0.34f, d, notes[i], i == notes.Length - 1 ? notes[i] * 0.94f : notes[i], 0.5f, Wave.Triangle, 0.02f, 0.2f);
                Tone(b, i * 0.34f, d, notes[i] / 2, notes[i] / 2, 0.25f, Wave.Sine, 0.02f, 0.2f);
            }
            return Finish(b, 0.75f);
        }

        // ------------------------------------------------------------------ music

        /// <summary>16-second seamless spooky music-box loop in D minor (22.05 kHz).</summary>
        public static float[] Music()
        {
            const float bar = 2f;
            float[] b = Buffer(bar * 8, MusicRate);
            // D minor, Bb, G minor, A — twice; second pass adds a counter-melody.
            float[][] chords =
            {
                new[] { 146.83f, 174.61f, 220.00f }, new[] { 116.54f, 146.83f, 174.61f },
                new[] { 98.00f, 116.54f, 146.83f }, new[] { 110.00f, 138.59f, 164.81f },
            };
            int[] pattern = { 0, 1, 2, 1, 0, 2, 1, 2 };
            float[] melody = { 587.33f, 523.25f, 466.16f, 440f, 466.16f, 392f, 440f, 554.37f };
            for (int barIndex = 0; barIndex < 8; barIndex++)
            {
                float[] c = chords[barIndex % 4];
                float t0 = barIndex * bar;
                Tone(b, t0, bar, c[0] / 2f, c[0] / 2f, 0.22f, Wave.Sine, 0.2f, 0.4f, MusicRate);
                Tone(b, t0, bar, c[0], c[0], 0.05f, Wave.Triangle, 0.6f, 0.6f, MusicRate);
                for (int step = 0; step < 8; step++)
                {
                    float f = c[pattern[step] % 3] * 4f;
                    Pluck(b, t0 + step * 0.25f, f, 0.6f, step % 4 == 0 ? 0.26f : 0.18f, MusicRate);
                }
                if (barIndex >= 4)
                {
                    float m = melody[(barIndex - 4) * 2];
                    float m2 = melody[(barIndex - 4) * 2 + 1];
                    Pluck(b, t0 + 0.0f, m, 0.9f, 0.22f, MusicRate);
                    Pluck(b, t0 + 1.0f, m2, 0.9f, 0.2f, MusicRate);
                }
            }
            // soft wind
            Noise(b, 0, bar * 8, 0.05f, 0.015f, 1f, 1f, 11, MusicRate);
            float[] outBuf = Finish(b, 0.5f);
            // cross-fade loop seam
            int seam = MusicRate / 20;
            for (int i = 0; i < seam; i++) outBuf[i] *= i / (float)seam;
            return outBuf;
        }
    }
}
