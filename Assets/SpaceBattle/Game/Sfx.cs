using UnityEngine;

namespace SpaceBattle.Game
{
    /// <summary>
    /// Procedural sound effects generated at runtime (no audio asset files): UI
    /// click, explosion, and win/lose stings, and the background music. Works on Android, iOS and WebGL.
    /// </summary>
    public static class Sfx
    {
        const int Rate = 44100;

        static AudioSource src;
        static AudioSource music;
        static AudioClip click, shot, boom, win, lose, found;
        static float lastBoom, lastShot;
        static bool musicOn = true;

        public static bool SoundOn = true;

        public static bool MusicOn
        {
            get => musicOn;
            set
            {
                musicOn = value;
                if (music == null || music.isPlaying == value) return;
                if (value) music.Play();
                else music.Stop();
            }
        }

        public static void Init(GameObject host)
        {
            if (src != null) return;
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;

            click = Blip(880f, 0.05f, 0.25f);
            shot = Slide(1240f, 150f, 0.115f, 0.28f);
            boom = Rumble(0.32f, 0.5f);
            win = Arpeggio(new[] { 523f, 659f, 784f, 1047f }, 0.5f);
            lose = Slide(440f, 150f, 0.5f, 0.4f);
            found = Arpeggio(new[] { 659f, 988f }, 0.4f);

            music = host.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            music.volume = 0.22f;
            music.clip = Ambient(12f);
            if (musicOn) music.Play();
        }

        public static void Click() => Play(click, 0.5f);
        public static void Win() => Play(win, 0.6f);
        public static void Lose() => Play(lose, 0.6f);
        public static void Found() => Play(found, 0.6f);

        public static void Shot()
        {
            // A volley should sound like a single pulse even with a full fleet.
            if (src == null || Time.unscaledTime - lastShot < 0.075f) return;
            lastShot = Time.unscaledTime;
            Play(shot, 0.26f);
        }

        public static void Explosion()
        {
            if (src == null || Time.unscaledTime - lastBoom < 0.04f) return;
            lastBoom = Time.unscaledTime;
            Play(boom, 0.4f);
        }

        static void Play(AudioClip clip, float volume)
        {
            if (SoundOn && src != null && clip != null) src.PlayOneShot(clip, volume);
        }

        static AudioClip Blip(float freq, float dur, float volume)
        {
            int n = (int)(Rate * dur);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 18f) * volume;
            }
            return Make("sfx_click", data);
        }

        static AudioClip Rumble(float dur, float volume)
        {
            int n = (int)(Rate * dur);
            var data = new float[n];
            var rng = new System.Random(7);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.6f + white * 0.4f;              // low-passed noise = rumble
                data[i] = lp * Mathf.Exp(-t * 9f) * volume;
            }
            return Make("sfx_boom", data);
        }

        static AudioClip Arpeggio(float[] notes, float volume)
        {
            const float per = 0.12f;
            int n = (int)(Rate * per * notes.Length);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                int idx = Mathf.Min(notes.Length - 1, (int)(t / per));
                float local = t - idx * per;
                data[i] = Mathf.Sin(2f * Mathf.PI * notes[idx] * t) * Mathf.Exp(-local * 6f) * volume;
            }
            return Make("sfx_win", data);
        }

        static AudioClip Slide(float from, float to, float dur, float volume)
        {
            int n = (int)(Rate * dur);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(from, to, t / dur);
                phase += 2f * Mathf.PI * f / Rate;
                data[i] = Mathf.Sin(phase) * Mathf.Exp(-t * 3f) * volume;
            }
            return Make("sfx_lose", data);
        }

        // A seamless ambient pad loop: a minor chord of detuned sines with slow
        // tremolo. Frequencies are snapped to whole cycles over the loop so it
        // repeats without a click.
        static AudioClip Ambient(float dur)
        {
            int n = (int)(Rate * dur);
            var data = new float[n];
            float basef = 1f / dur;
            float[] notes = { Snap(55f, basef), Snap(110f, basef), Snap(130.8f, basef), Snap(164.8f, basef), Snap(220f, basef) };
            float[] amps = { 0.55f, 0.5f, 0.42f, 0.38f, 0.3f };
            float[] lfo = { Snap(0.08f, basef), Snap(0.12f, basef), Snap(0.17f, basef), Snap(0.1f, basef), Snap(0.21f, basef) };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float s = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float trem = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * lfo[k] * t);
                    s += Mathf.Sin(2f * Mathf.PI * notes[k] * t) * amps[k] * trem;
                }
                data[i] = s * 0.17f;
            }
            return Make("sfx_music", data);
        }

        static float Snap(float f, float basef) => Mathf.Max(basef, Mathf.Round(f / basef) * basef);

        static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
