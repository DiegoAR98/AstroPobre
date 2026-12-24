using UnityEngine;

namespace TinkerTrek
{
    /// <summary>Short sound effects synthesised at start-up, so the game needs no audio files.</summary>
    public static class Sfx
    {
        public static AudioClip Jump, Land, Hover, Spin, Stomp, Gear, Cell, Hurt, Win, Checkpoint;
        static AudioSource source;
        const int Rate = 44100;

        public static void Init(GameObject host)
        {
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            Jump = Sweep("jump", 0.16f, 320f, 760f, 0.35f);
            Land = Noise("land", 0.12f, 0.5f);
            Hover = Sweep("hover", 0.5f, 180f, 260f, 0.22f, tremolo: 38f);
            Spin = Sweep("spin", 0.25f, 900f, 300f, 0.3f, tremolo: 24f);
            Stomp = Sweep("stomp", 0.14f, 200f, 620f, 0.45f);
            Gear = Chime("gear", 0.18f, 1320f, 1980f, 0.3f);
            Cell = Chime("cell", 0.6f, 660f, 990f, 0.4f);
            Hurt = Sweep("hurt", 0.3f, 420f, 110f, 0.4f);
            Checkpoint = Chime("checkpoint", 0.35f, 520f, 780f, 0.35f);
            Win = Chime("win", 1.2f, 523f, 784f, 0.45f);
        }

        public static void Play(AudioClip clip, float volume = 1f)
        {
            if (source != null && clip != null) source.PlayOneShot(clip, volume);
        }

        static AudioClip Make(string name, float seconds, System.Func<float, float, float> sample)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float k = i / (float)n;
                float env = Mathf.Min(1f, k * 40f) * (1f - k) * (1f - k);
                data[i] = sample(t, k) * env;
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Sweep(string name, float seconds, float from, float to, float gain, float tremolo = 0f)
        {
            float phase = 0f;
            return Make(name, seconds, (t, k) =>
            {
                phase += Mathf.Lerp(from, to, k) / Rate;
                float s = Mathf.Sin(phase * Mathf.PI * 2f) + 0.3f * Mathf.Sin(phase * Mathf.PI * 4f);
                if (tremolo > 0f) s *= 0.6f + 0.4f * Mathf.Sin(t * tremolo * Mathf.PI * 2f);
                return s * gain;
            });
        }

        static AudioClip Chime(string name, float seconds, float a, float b, float gain)
        {
            return Make(name, seconds, (t, k) =>
            {
                float f = k < 0.35f ? a : b;
                return (Mathf.Sin(t * f * Mathf.PI * 2f) + 0.4f * Mathf.Sin(t * f * 2f * Mathf.PI * 2f)) * gain;
            });
        }

        static AudioClip Noise(string name, float seconds, float gain)
        {
            var rng = new System.Random(7);
            float low = 0f;
            return Make(name, seconds, (t, k) =>
            {
                low = Mathf.Lerp(low, (float)rng.NextDouble() * 2f - 1f, 0.12f);
                return (low * 2.5f + Mathf.Sin(t * 90f * Mathf.PI * 2f) * 0.6f) * gain;
            });
        }
    }
}
