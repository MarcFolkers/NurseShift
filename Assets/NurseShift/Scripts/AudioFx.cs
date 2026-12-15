using System.Collections.Generic;
using UnityEngine;

namespace NurseShift
{
    /// <summary>Music, ambience and procedurally synthesised ward sounds (no imported SFX needed).</summary>
    public class AudioFx : MonoBehaviour
    {
        AudioSource music, ambience, sfx;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        float musicTarget = 0.35f, musicLevel;
        const int Rate = 44100;

        public void Init(AudioClip musicClip, AudioClip ambienceClip)
        {
            music = gameObject.AddComponent<AudioSource>();
            music.clip = musicClip;
            music.loop = true;
            music.volume = 0f;
            music.playOnAwake = false;
            if (musicClip) music.Play();

            ambience = gameObject.AddComponent<AudioSource>();
            ambience.clip = ambienceClip;
            ambience.loop = true;
            ambience.volume = 0.18f;
            if (ambienceClip) ambience.Play();

            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;

            clips["click"] = Tone("click", new[] { 1400f }, 0.035f, 0.25f, 0.002f);
            clips["ping"] = Tone("ping", new[] { 880f, 1320f }, 0.5f, 0.22f, 0.004f, true);
            clips["bell"] = Chime("bell", new[] { 988f, 784f }, 0.32f, 0.3f);
            clips["alert"] = Chime("alert", new[] { 660f, 880f, 1100f }, 0.14f, 0.28f);
            clips["alarm"] = Chime("alarm", new[] { 960f, 960f, 960f, 0f, 960f, 960f }, 0.11f, 0.35f);
            clips["deny"] = Tone("deny", new[] { 220f }, 0.12f, 0.25f, 0.005f);
            clips["open"] = Chime("open", new[] { 392f, 523f, 659f }, 0.09f, 0.2f);
            clips["choose"] = Chime("choose", new[] { 523f, 784f }, 0.1f, 0.22f);
        }

        public void SetMusic(float v) => musicTarget = v;

        public void Play(string name)
        {
            if (sfx && clips.TryGetValue(name, out var c)) sfx.PlayOneShot(c);
        }

        void Update()
        {
            musicLevel = Mathf.MoveTowards(musicLevel, musicTarget, Time.unscaledDeltaTime * 0.2f);
            if (music) music.volume = musicLevel * GameSettings.Curve(GameSettings.Music);
            if (ambience) ambience.volume = 0.18f * GameSettings.Curve(GameSettings.Ambience) * 1.4f;
            if (sfx) sfx.volume = GameSettings.Curve(GameSettings.Sounds) * 1.15f;
        }

        static AudioClip Tone(string name, float[] freqs, float dur, float vol, float attack, bool bell = false)
        {
            int n = Mathf.CeilToInt(dur * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / attack) * (bell ? Mathf.Exp(-t * 6f) : Mathf.Clamp01((dur - t) / (dur * 0.6f)));
                float s = 0;
                foreach (var f in freqs) s += Mathf.Sin(2 * Mathf.PI * f * t);
                data[i] = s / freqs.Length * env * vol;
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Chime(string name, float[] notes, float step, float vol)
        {
            float dur = step * notes.Length + 0.4f;
            int n = Mathf.CeilToInt(dur * Rate);
            var data = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                if (notes[k] <= 0) continue;
                int start = Mathf.FloorToInt(k * step * Rate);
                for (int i = start; i < n; i++)
                {
                    float t = (i - start) / (float)Rate;
                    float env = Mathf.Clamp01(t / 0.005f) * Mathf.Exp(-t * 9f);
                    data[i] += (Mathf.Sin(2 * Mathf.PI * notes[k] * t) + 0.3f * Mathf.Sin(4 * Mathf.PI * notes[k] * t)) * env * vol * 0.7f;
                }
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
