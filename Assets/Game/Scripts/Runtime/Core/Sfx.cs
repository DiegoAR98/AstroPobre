using UnityEngine;

namespace TinkerTrek
{
    /// <summary>Sound effects and music from Resources/Audio; an effect whose file is missing is synthesised instead.</summary>
    public static class Sfx
    {
        public static AudioClip Jump, Land, Hover, Spin, Stomp, Gear, Cell, Hurt, Win, Checkpoint, Solve, Skid;
        /// <summary>
        /// For a bell lock with a board: the note of each bell, and what the board answers a round with, by the
        /// lamps it lights: that many quick notes, or one low note for none.
        /// </summary>
        public static AudioClip[] Bells, Counts;
        static AudioSource source, hoverSource, music;
        static float musicVolume = 1f, sfxVolume = 1f;

        /// <summary>0 to 1, kept between sessions.</summary>
        public static float MusicVolume
        {
            get => musicVolume;
            set
            {
                musicVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat("musicVolume", musicVolume);
                if (music != null) music.volume = 0.3f * musicVolume;
            }
        }

        public static float SfxVolume
        {
            get => sfxVolume;
            set
            {
                sfxVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat("sfxVolume", sfxVolume);
                if (hoverSource != null) hoverSource.volume = 0.6f * sfxVolume;
            }
        }

        const int Rate = 44100;

        public static void Init(GameObject host)
        {
            musicVolume = PlayerPrefs.GetFloat("musicVolume", 1f);
            sfxVolume = PlayerPrefs.GetFloat("sfxVolume", 1f);
            music = null;
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            Jump = Load("sfx_jump") ?? Sweep("jump", 0.16f, 320f, 760f, 0.35f);
            Land = Load("sfx_land") ?? Noise("land", 0.12f, 0.5f);
            Hover = Load("sfx_hover") ?? Sweep("hover", 0.5f, 180f, 260f, 0.22f, tremolo: 38f);
            Spin = Load("sfx_spin") ?? Sweep("spin", 0.25f, 900f, 300f, 0.3f, tremolo: 24f);
            Stomp = Load("sfx_stomp") ?? Sweep("stomp", 0.14f, 200f, 620f, 0.45f);
            Gear = Load("sfx_gear") ?? Chime("gear", 0.18f, 1320f, 1980f, 0.3f);
            Cell = Load("sfx_cell") ?? Chime("cell", 0.6f, 660f, 990f, 0.4f);
            Hurt = Load("sfx_hurt") ?? Sweep("hurt", 0.3f, 420f, 110f, 0.4f);
            Checkpoint = Load("sfx_checkpoint") ?? Chime("checkpoint", 0.35f, 520f, 780f, 0.35f);
            Win = Load("sfx_win") ?? Chime("win", 1.2f, 523f, 784f, 0.45f);
            Solve = Load("sfx_solve") ?? Notes("solve", 0.11f, 0.7f, 0.125f, 784f, 1046.5f, 1318.5f, 1568f);
            Skid = Load("sfx_skid") ?? Noise("skid", 0.3f, 0.15f, 0.5f, 0f);
            float[] bellNotes = { 523.25f, 659.25f, 784f, 1046.5f, 1318.5f }, countNotes = { 880f, 987.8f, 1108.7f, 1174.7f };
            Bells = new AudioClip[bellNotes.Length];
            Counts = new AudioClip[countNotes.Length + 1];
            for (int i = 0; i < Bells.Length; i++) Bells[i] = Notes("bell" + i, 0f, 0.9f, 0.2f, bellNotes[i]);
            Counts[0] = Notes("count0", 0f, 0.45f, 0.25f, 196f);
            for (int i = 1; i < Counts.Length; i++)
            {
                var some = new float[i];
                System.Array.Copy(countNotes, some, i);
                Counts[i] = Notes("count" + i, 0.1f, 0.3f, 0.14f, some);
            }

            hoverSource = host.AddComponent<AudioSource>();
            hoverSource.playOnAwake = false;
            hoverSource.clip = Hover;
            hoverSource.loop = Load("sfx_hover") != null; // the synthesised hover is a single burst
            hoverSource.volume = 0.6f * sfxVolume;

            var track = Load("music_level");
            if (track != null)
            {
                music = host.AddComponent<AudioSource>();
                music.clip = track;
                music.loop = true;
                music.volume = 0.3f * musicVolume;
                music.Play();
            }
        }

        static AudioClip Load(string name) => Resources.Load<AudioClip>("Audio/" + name);

        /// <summary>The propeller whirr, held for as long as the hero hovers.</summary>
        public static void SetHover(bool on)
        {
            if (hoverSource == null) return;
            if (on) hoverSource.Play(); else hoverSource.Stop();
        }

        public static void Play(AudioClip clip, float volume = 1f)
        {
            if (source != null && clip != null) source.PlayOneShot(clip, volume * sfxVolume);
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

        /// <summary>Notes struck one after another, each ringing on under the next: a puzzle coming right.</summary>
        static AudioClip Notes(string name, float step, float tail, float gain, params float[] notes)
        {
            int n = Mathf.CeilToInt((step * (notes.Length - 1) + tail) * Rate);
            var data = new float[n];
            for (int k = 0; k < notes.Length; k++)
                for (int i = Mathf.RoundToInt(k * step * Rate); i < n; i++)
                {
                    float t = i / (float)Rate - k * step;
                    float ring = Mathf.Min(1f, t * 300f) * Mathf.Exp(-t * 6f) * Mathf.Min(1f, (n - i) / (0.05f * Rate));
                    data[i] += (Mathf.Sin(t * notes[k] * Mathf.PI * 2f) + 0.3f * Mathf.Sin(t * notes[k] * 2f * Mathf.PI * 2f)) * ring * gain;
                }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>A burst of noise: dull with a low thump under it for a landing, bright and bare for a scrape.</summary>
        static AudioClip Noise(string name, float seconds, float gain, float bright = 0.12f, float thump = 0.6f)
        {
            var rng = new System.Random(7);
            float low = 0f;
            return Make(name, seconds, (t, k) =>
            {
                low = Mathf.Lerp(low, (float)rng.NextDouble() * 2f - 1f, bright);
                return (low * 2.5f + Mathf.Sin(t * 90f * Mathf.PI * 2f) * thump) * gain;
            });
        }
    }
}
