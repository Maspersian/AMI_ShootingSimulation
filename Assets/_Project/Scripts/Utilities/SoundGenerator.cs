using System;
using UnityEngine;

namespace AMI.Utilities
{
    /// <summary>Creates all game sounds from math at runtime. No audio files are needed.</summary>
    public static class SoundGenerator
    {
        public const int SampleRate = 44100;

        public static AudioClip Gunshot()
        {
            int length = (int)(0.45f * SampleRate);
            float[] data = new float[length];
            System.Random rng = new System.Random(1234);
            float lowPass = 0f;
            float phase = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lowPass += (noise - lowPass) * 0.08f;

                float crack = noise * Mathf.Exp(-t * 28f);
                float boom = lowPass * Mathf.Exp(-t * 9f) * 3f;
                phase += 2f * Mathf.PI * (45f + 120f * Mathf.Exp(-t * 8f)) / SampleRate;
                float thump = Mathf.Sin(phase) * Mathf.Exp(-t * 14f);

                data[i] = crack + boom + thump;
            }

            Finish(data, 0.9f, 1.5f);
            return ToClip("Gunshot", data);
        }

        /// <summary>A bell-like ping. Higher points give a higher note, and the bullseye rings longer.</summary>
        public static AudioClip HitPing(int points)
        {
            float frequency = 440f * Mathf.Pow(2f, Mathf.Clamp(points, 0, 24) / 12f);
            bool bullseye = points >= 10;
            float duration = bullseye ? 0.7f : 0.35f;
            float decay = bullseye ? 6f : 12f;

            int length = (int)(duration * SampleRate);
            float[] data = new float[length];
            System.Random rng = new System.Random(77 + points);

            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);

                float tone = Mathf.Sin(2f * Mathf.PI * frequency * t)
                           + 0.4f * Mathf.Sin(2f * Mathf.PI * frequency * 2.01f * t) * Mathf.Exp(-t * 8f)
                           + 0.2f * Mathf.Sin(2f * Mathf.PI * frequency * 3.02f * t) * Mathf.Exp(-t * 16f);

                data[i] = tone * Mathf.Exp(-t * decay) + noise * Mathf.Exp(-t * 300f) * 0.3f;
            }

            Finish(data, 0.55f, 1f);
            return ToClip("HitPing" + points, data);
        }

        public static AudioClip MissThud()
        {
            int length = (int)(0.2f * SampleRate);
            float[] data = new float[length];
            System.Random rng = new System.Random(99);
            float lowPass = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lowPass += (noise - lowPass) * 0.06f;
                data[i] = lowPass * Mathf.Exp(-t * 22f) * 3f + Mathf.Sin(2f * Mathf.PI * 80f * t) * Mathf.Exp(-t * 30f) * 0.5f;
            }

            Finish(data, 0.5f, 1f);
            return ToClip("MissThud", data);
        }

        public static AudioClip ButtonClick()
        {
            int length = (int)(0.06f * SampleRate);
            float[] data = new float[length];
            System.Random rng = new System.Random(5);

            for (int i = 0; i < length; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = Mathf.Sin(2f * Mathf.PI * 1800f * t) * Mathf.Exp(-t * 90f) * 0.6f
                          + noise * Mathf.Exp(-t * 400f) * 0.2f;
            }

            Finish(data, 0.5f, 1f);
            return ToClip("ButtonClick", data);
        }

        public static AudioClip SessionStart()
        {
            float[] data = new float[(int)(0.4f * SampleRate)];
            AddTone(data, 0f, 660f, 0.12f, 0.8f, 10f);
            AddTone(data, 0.12f, 880f, 0.25f, 0.8f, 10f);
            Finish(data, 0.5f, 1f);
            return ToClip("SessionStart", data);
        }

        public static AudioClip SessionEnd()
        {
            float[] data = new float[(int)(1.0f * SampleRate)];
            AddTone(data, 0f, 784f, 0.5f, 0.8f, 5f);
            AddTone(data, 0.18f, 659f, 0.5f, 0.8f, 5f);
            AddTone(data, 0.36f, 523f, 0.6f, 0.8f, 5f);
            Finish(data, 0.55f, 1f);
            return ToClip("SessionEnd", data);
        }

        public static AudioClip TimeTick()
        {
            float[] data = new float[(int)(0.1f * SampleRate)];
            AddTone(data, 0f, 1000f, 0.1f, 0.8f, 40f);
            Finish(data, 0.4f, 1f);
            return ToClip("TimeTick", data);
        }

        private static void AddTone(float[] buffer, float startSeconds, float frequency, float duration,
                                    float amplitude, float decay)
        {
            int start = (int)(startSeconds * SampleRate);
            int count = (int)(duration * SampleRate);

            for (int i = 0; i < count && start + i < buffer.Length; i++)
            {
                float t = i / (float)SampleRate;
                float attack = Mathf.Clamp01(t / 0.004f);
                buffer[start + i] += Mathf.Sin(2f * Mathf.PI * frequency * t) * Mathf.Exp(-t * decay) * attack * amplitude;
            }
        }

        /// <summary>Soft-limits, normalizes to the wanted peak, and fades the edges to avoid clicks.</summary>
        private static void Finish(float[] data, float peak, float drive)
        {
            float max = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = (float)Math.Tanh(data[i] * drive);
                max = Mathf.Max(max, Mathf.Abs(data[i]));
            }

            float scale = max > 0.0001f ? peak / max : 1f;
            for (int i = 0; i < data.Length; i++) data[i] *= scale;

            int fadeIn = Mathf.Min(data.Length, (int)(0.001f * SampleRate));
            for (int i = 0; i < fadeIn; i++) data[i] *= i / (float)fadeIn;

            int fadeOut = Mathf.Min(data.Length, (int)(0.02f * SampleRate));
            for (int i = 0; i < fadeOut; i++) data[data.Length - 1 - i] *= i / (float)fadeOut;
        }

        private static AudioClip ToClip(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}