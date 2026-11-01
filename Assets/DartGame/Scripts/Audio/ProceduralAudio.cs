using System;
using UnityEngine;

namespace DartGame
{
    /// <summary>
    /// Synthesises all game sounds at start-up (no audio files needed): the dull "thock" of a point entering
    /// sisal, the metallic ping of a wire bounce-out, darts clattering on the floor, applause and a room tone.
    /// Returns mono float samples in [-1, 1].
    /// </summary>
    public static class ProceduralAudio
    {
        public const int SampleRate = 44100;

        struct Biquad
        {
            float b0, b1, b2, a1, a2, z1, z2;

            public static Biquad BandPass(float freq, float q)
            {
                float w = 2f * Mathf.PI * freq / SampleRate;
                float alpha = Mathf.Sin(w) / (2f * q);
                float a0 = 1f + alpha;
                return new Biquad
                {
                    b0 = alpha / a0, b1 = 0f, b2 = -alpha / a0,
                    a1 = -2f * Mathf.Cos(w) / a0, a2 = (1f - alpha) / a0
                };
            }

            public static Biquad LowPass(float freq, float q = 0.707f)
            {
                float w = 2f * Mathf.PI * freq / SampleRate;
                float alpha = Mathf.Sin(w) / (2f * q);
                float c = Mathf.Cos(w);
                float a0 = 1f + alpha;
                return new Biquad
                {
                    b0 = (1f - c) * 0.5f / a0, b1 = (1f - c) / a0, b2 = (1f - c) * 0.5f / a0,
                    a1 = -2f * c / a0, a2 = (1f - alpha) / a0
                };
            }

            public static Biquad HighPass(float freq, float q = 0.707f)
            {
                float w = 2f * Mathf.PI * freq / SampleRate;
                float alpha = Mathf.Sin(w) / (2f * q);
                float c = Mathf.Cos(w);
                float a0 = 1f + alpha;
                return new Biquad
                {
                    b0 = (1f + c) * 0.5f / a0, b1 = -(1f + c) / a0, b2 = (1f + c) * 0.5f / a0,
                    a1 = -2f * c / a0, a2 = (1f - alpha) / a0
                };
            }

            public float Process(float x)
            {
                float y = b0 * x + z1;
                z1 = b1 * x - a1 * y + z2;
                z2 = b2 * x - a2 * y;
                return y;
            }
        }

        static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * SampleRate)];

        static void Normalize(float[] s, float peak)
        {
            float max = 1e-6f;
            foreach (var v in s) max = Mathf.Max(max, Mathf.Abs(v));
            float k = peak / max;
            for (int i = 0; i < s.Length; i++) s[i] *= k;
        }

        static void FadeOut(float[] s, float seconds)
        {
            int n = Mathf.Min(s.Length, Mathf.CeilToInt(seconds * SampleRate));
            for (int i = 0; i < n; i++) s[s.Length - 1 - i] *= i / (float)n;
        }

        /// <summary>Point entering the bristle board.</summary>
        public static float[] BoardThud(int seed)
        {
            var rng = new Rng(seed);
            var s = Buffer(0.22f);
            float f0 = rng.Range(105f, 150f);
            float mid = rng.Range(850f, 1300f);
            var bpMid = Biquad.BandPass(mid, 2.2f);
            var bpHigh = Biquad.BandPass(rng.Range(3200f, 5200f), 1.5f);
            var lp = Biquad.LowPass(6500f);
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float noise = rng.Value() * 2f - 1f;
                float freq = f0 * (1f + 0.6f * Mathf.Exp(-t / 0.01f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float thump = Mathf.Sin(phase) * Mathf.Exp(-t / 0.028f) * 0.9f;
                float tock = bpMid.Process(noise) * Mathf.Exp(-t / 0.012f) * 3.2f;
                float crunch = bpHigh.Process(noise) * Mathf.Exp(-t / 0.006f) * 1.6f;
                float click = t < 0.0015f ? noise * (1f - t / 0.0015f) : 0f;
                s[i] = lp.Process(thump + tock + crunch + click * 0.8f);
            }
            Normalize(s, 0.9f);
            FadeOut(s, 0.02f);
            return s;
        }

        /// <summary>Bar-like metallic ring (wire hit, dart on dart).</summary>
        public static float[] Metallic(int seed, float baseFreq, float decay, float length, float brightness)
        {
            var rng = new Rng(seed);
            var s = Buffer(length);
            // Free-free bar mode ratios give the characteristic metallic "ping".
            float[] ratios = { 1f, 2.756f, 5.404f, 8.933f, 13.34f };
            float[] amps = { 1f, 0.55f * brightness, 0.35f * brightness, 0.2f * brightness, 0.1f * brightness };
            float[] phases = new float[ratios.Length];
            float detune = rng.Range(0.97f, 1.03f);
            var hp = Biquad.HighPass(400f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float v = 0f;
                for (int k = 0; k < ratios.Length; k++)
                {
                    float f = baseFreq * ratios[k] * detune;
                    if (f > SampleRate * 0.45f) continue;
                    phases[k] += 2f * Mathf.PI * f / SampleRate;
                    v += Mathf.Sin(phases[k]) * amps[k] * Mathf.Exp(-t * (1f + k * 0.9f) / decay);
                }
                float click = t < 0.001f ? (rng.Value() * 2f - 1f) * (1f - t / 0.001f) * 1.5f : 0f;
                s[i] = hp.Process(v + click);
            }
            Normalize(s, 0.8f);
            FadeOut(s, 0.03f);
            return s;
        }

        public static float[] WireClink(int seed) => Metallic(seed, new Rng(seed).Range(2300f, 3100f), 0.09f, 0.55f, 0.9f);

        public static float[] DartClack(int seed) => Metallic(seed, new Rng(seed).Range(3600f, 4600f), 0.035f, 0.3f, 0.6f);

        /// <summary>A dart falling on the wooden floor: several bounces, each a knock plus a small ring.</summary>
        public static float[] FloorClatter(int seed)
        {
            var rng = new Rng(seed);
            var s = Buffer(1.1f);
            float t0 = 0f, gap = rng.Range(0.16f, 0.22f), amp = 1f;
            for (int b = 0; b < 6 && t0 < 0.95f; b++)
            {
                var ring = Metallic(seed + b * 13, rng.Range(3800f, 5200f), 0.03f, 0.12f, 0.8f);
                var knock = Biquad.BandPass(rng.Range(350f, 600f), 3f);
                int start = Mathf.FloorToInt(t0 * SampleRate);
                for (int i = 0; i < ring.Length && start + i < s.Length; i++)
                {
                    float t = i / (float)SampleRate;
                    float noise = rng.Value() * 2f - 1f;
                    float k = knock.Process(noise) * Mathf.Exp(-t / 0.01f) * 4f;
                    s[start + i] += (ring[i] * 0.6f + k) * amp;
                }
                t0 += gap;
                gap *= rng.Range(0.55f, 0.7f);
                amp *= rng.Range(0.45f, 0.6f);
            }
            Normalize(s, 0.75f);
            FadeOut(s, 0.05f);
            return s;
        }

        /// <summary>Soft air noise of a flying dart.</summary>
        public static float[] Whoosh(int seed)
        {
            var rng = new Rng(seed);
            var s = Buffer(0.32f);
            var bp = Biquad.BandPass(900f, 1.2f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)s.Length;
                float env = Mathf.Sin(t * Mathf.PI) * Mathf.Sin(t * Mathf.PI);
                s[i] = bp.Process(rng.Value() * 2f - 1f) * env;
            }
            Normalize(s, 0.35f);
            return s;
        }

        /// <summary>Pulling a dart out of the board: short fibrous scratch.</summary>
        public static float[] PullOut(int seed)
        {
            var rng = new Rng(seed);
            var s = Buffer(0.16f);
            var bp = Biquad.BandPass(rng.Range(1600f, 2600f), 1.4f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Min(1f, t / 0.02f) * Mathf.Exp(-t / 0.05f);
                float grit = rng.Value() < 0.25f ? 1f : 0.3f;
                s[i] = bp.Process((rng.Value() * 2f - 1f) * grit) * env;
            }
            Normalize(s, 0.6f);
            return s;
        }

        public static float[] UiClick(int seed)
        {
            var s = Buffer(0.035f);
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                phase += 2f * Mathf.PI * 1850f / SampleRate;
                s[i] = Mathf.Sin(phase) * Mathf.Exp(-t / 0.006f);
            }
            Normalize(s, 0.35f);
            return s;
        }

        /// <summary>Short rising fanfare (C5 E5 G5 C6) for a 180, like on the DARTFORGE website.</summary>
        public static float[] Fanfare(int seed)
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            var s = Buffer(1.05f);
            for (int n = 0; n < notes.Length; n++)
            {
                int start = Mathf.FloorToInt(n * 0.09f * SampleRate);
                float phase = 0f;
                for (int i = start; i < s.Length; i++)
                {
                    float t = (i - start) / (float)SampleRate;
                    if (t > 0.62f) break;
                    phase += notes[n] / SampleRate;
                    float tri = 4f * Mathf.Abs(phase - Mathf.Floor(phase + 0.5f)) - 1f; // triangle wave
                    float env = Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-t / 0.16f);
                    s[i] += tri * env * 0.25f;
                }
            }
            Normalize(s, 0.5f);
            return s;
        }

        /// <summary>Applause of a small crowd: many clappers with random rate and timbre.</summary>
        public static float[] Applause(int seed, float seconds = 3.2f, int clappers = 36)
        {
            var rng = new Rng(seed);
            var s = Buffer(seconds);
            for (int c = 0; c < clappers; c++)
            {
                float rate = rng.Range(3.2f, 5.5f);
                float t = rng.Range(0f, 0.25f);
                float amp = rng.Range(0.4f, 1f);
                var bp = Biquad.BandPass(rng.Range(900f, 2600f), rng.Range(0.8f, 1.6f));
                float end = seconds * rng.Range(0.75f, 1f);
                while (t < end)
                {
                    int start = Mathf.FloorToInt(t * SampleRate);
                    int len = Mathf.FloorToInt(0.012f * SampleRate);
                    float fade = 1f - Mathf.Clamp01((t - end * 0.6f) / (end * 0.4f));
                    for (int i = 0; i < len && start + i < s.Length; i++)
                    {
                        float e = Mathf.Exp(-i / (0.0025f * SampleRate));
                        s[start + i] += bp.Process(rng.Value() * 2f - 1f) * e * amp * fade;
                    }
                    t += 1f / rate * rng.Range(0.85f, 1.15f);
                }
            }
            Normalize(s, 0.7f);
            FadeOut(s, 0.4f);
            return s;
        }

        /// <summary>Seamlessly looping, very quiet room tone (distant murmur and air).</summary>
        public static float[] RoomTone(int seed, float seconds = 8f)
        {
            var rng = new Rng(seed);
            var s = Buffer(seconds);
            var lp = Biquad.LowPass(420f);
            var murmur = Biquad.BandPass(310f, 0.9f);
            float brown = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float w = rng.Value() * 2f - 1f;
                brown = Mathf.Clamp(brown + w * 0.02f, -1f, 1f) * 0.998f;
                // Slow amplitude modulation makes the band noise sound like distant voices.
                float mod = 0.55f + 0.45f * Mathf.Sin(t * 2f * Mathf.PI * 0.37f) * Mathf.Sin(t * 2f * Mathf.PI * 1.13f + 1f);
                s[i] = lp.Process(brown) * 0.8f + murmur.Process(w) * 0.25f * mod;
            }
            // Crossfade the end into the start for a click free loop.
            int xf = SampleRate;
            for (int i = 0; i < xf; i++)
            {
                float k = i / (float)xf;
                s[i] = s[i] * k + s[s.Length - xf + i] * (1f - k);
            }
            Array.Resize(ref s, s.Length - xf);
            Normalize(s, 0.5f);
            return s;
        }
    }
}
