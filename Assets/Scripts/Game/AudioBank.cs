using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fnaz.Game
{
    /// <summary>Procedural sound effects plus the recorded voice lines (Resources/Voice). Horror is half sound.</summary>
    public sealed class AudioBank : MonoBehaviour
    {
        public static AudioBank I;
        public float Master = 0.9f;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource ui, amb, heart, voice;
        const int SR = 44100;

        public static AudioBank Create()
        {
            var g = new GameObject("Audio"); var a = g.AddComponent<AudioBank>(); I = a; a.Init(); return a;
        }

        void Init()
        {
            ui = gameObject.AddComponent<AudioSource>(); ui.spatialBlend = 0f;
            voice = gameObject.AddComponent<AudioSource>(); voice.spatialBlend = 0f;
            amb = gameObject.AddComponent<AudioSource>(); amb.loop = true; amb.volume = 0.35f; amb.spatialBlend = 0f;
            heart = gameObject.AddComponent<AudioSource>(); heart.loop = true; heart.volume = 0f; heart.spatialBlend = 0f;
            clips["hum"] = Make("hum", 4f, (t, i) => 0.25f * Mathf.Sin(2 * Mathf.PI * 50f * t) + 0.12f * Mathf.Sin(2 * Mathf.PI * 100.3f * t) + 0.03f * (Noise(i) - 0.5f), true);
            clips["heart"] = Make("heart", 1f, (t, i) => Beat(t, 0f) + Beat(t, 0.22f) * 0.7f, true);
            clips["step"] = Make("step", 0.22f, (t, i) => (Noise(i) - 0.5f) * Mathf.Exp(-t * 28f) * 0.9f + Mathf.Sin(2 * Mathf.PI * 70f * t) * Mathf.Exp(-t * 22f) * 0.6f, false);
            clips["knock"] = Make("knock", 0.5f, (t, i) => (Mathf.Sin(2 * Mathf.PI * 95f * t) * Mathf.Exp(-t * 14f) + (Noise(i) - 0.5f) * Mathf.Exp(-t * 60f)) * 0.9f + (t > 0.2f ? Mathf.Sin(2 * Mathf.PI * 88f * (t - 0.2f)) * Mathf.Exp(-(t - 0.2f) * 14f) * 0.8f : 0f), false);
            clips["click"] = Make("click", 0.08f, (t, i) => (Noise(i) - 0.5f) * Mathf.Exp(-t * 90f), false);
            clips["slam"] = Make("slam", 0.6f, (t, i) => (Mathf.Sin(2 * Mathf.PI * 55f * t) * Mathf.Exp(-t * 7f) + (Noise(i) - 0.5f) * Mathf.Exp(-t * 25f)) * 1.0f, false);
            clips["swish"] = Make("swish", 0.7f, (t, i) => (Noise(i) - 0.5f) * Mathf.Sin(Mathf.PI * t / 0.7f) * 0.5f, false);
            clips["glass"] = Make("glass", 0.8f, (t, i) => (Noise(i) - 0.5f) * Mathf.Exp(-t * 6f) * Mathf.Sin(2 * Mathf.PI * 3200f * t) * 0.9f + Mathf.Sin(2 * Mathf.PI * 2400f * t) * Mathf.Exp(-t * 9f) * 0.3f, false);
            clips["scream"] = Make("scream", 1.6f, (t, i) => (Noise(i) - 0.5f) * 0.8f + 0.5f * Mathf.Sin(2 * Mathf.PI * (700f + 500f * Mathf.Sin(t * 33f)) * t) + 0.4f * Mathf.Sin(2 * Mathf.PI * 1480f * t), false);
            clips["power"] = Make("power", 1.4f, (t, i) => Mathf.Sin(2 * Mathf.PI * (400f * Mathf.Exp(-t * 2.2f) + 30f) * t) * 0.8f * Mathf.Exp(-t * 1.2f), false);
            clips["beep"] = Make("beep", 0.18f, (t, i) => Mathf.Sin(2 * Mathf.PI * 880f * t) * 0.35f * Mathf.Clamp01(1f - t / 0.18f), false);
            clips["ring"] = Make("ring", 2f, (t, i) => ((t % 1f) < 0.4f ? (Mathf.Sin(2 * Mathf.PI * 1400f * t) + Mathf.Sin(2 * Mathf.PI * 1700f * t)) * 0.2f * (Mathf.Sin(2 * Mathf.PI * 22f * t) > 0 ? 1f : 0.3f) : 0f), true);
            clips["chime"] = Make("chime", 1.4f, (t, i) => Mathf.Sin(2 * Mathf.PI * 523f * t) * 0.3f * Mathf.Exp(-t * 3f) + Mathf.Sin(2 * Mathf.PI * 659f * (t > 0.3f ? t - 0.3f : 0f)) * (t > 0.3f ? 0.3f : 0f) * Mathf.Exp(-(t - 0.3f) * 3f), false);
            clips["ach"] = Make("ach", 1.5f, (t, i) => { float v = 0f; float[] f = { 659.3f, 830.6f, 987.8f, 1318.5f }; for (int k = 0; k < 4; k++) { float tt = t - k * 0.09f; if (tt > 0f) v += Mathf.Sin(2 * Mathf.PI * f[k] * tt) * Mathf.Exp(-tt * 3.2f) * 0.22f + Mathf.Sin(2 * Mathf.PI * f[k] * 2f * tt) * Mathf.Exp(-tt * 6f) * 0.06f; } return v; }, false);
            clips["static"] = Make("static", 1f, (t, i) => (Noise(i) - 0.5f) * 0.5f, true);
            amb.clip = clips["hum"]; amb.Play(); heart.clip = clips["heart"]; heart.Play();
        }

        static float Beat(float t, float at) { float x = t - at; return x < 0f ? 0f : Mathf.Sin(2 * Mathf.PI * 52f * x) * Mathf.Exp(-x * 18f); }
        static float Noise(int i) { uint x = (uint)i * 2654435761u + 0x9E3779B9u; x ^= x >> 15; x *= 2246822519u; x ^= x >> 13; return (x & 0xFFFFFF) / (float)0x1000000; }

        AudioClip Make(string name, float seconds, Func<float, int, float> f, bool loop)
        {
            int n = (int)(SR * seconds); var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)SR, i), -1f, 1f);
            if (loop) { int fade = Mathf.Min(400, n / 4); for (int i = 0; i < fade; i++) { float k = i / (float)fade; data[i] *= k; data[n - 1 - i] *= k; } }
            var c = AudioClip.Create(name, n, 1, SR, false); c.SetData(data, 0); return c;
        }

        // ---- API ------------------------------------------------------------------------------------
        public void Play2D(string name, float vol = 1f, float pitch = 1f)
        {
            AudioClip c; if (!clips.TryGetValue(name, out c)) return;
            ui.pitch = pitch; ui.PlayOneShot(c, vol * Master);
        }

        public void PlayAt(string name, Vector3 pos, float vol = 1f, float pitch = 1f, float maxDist = 25f)
        {
            AudioClip c; if (!clips.TryGetValue(name, out c)) return;
            var g = new GameObject("sfx"); g.transform.position = pos; var s = g.AddComponent<AudioSource>();
            s.clip = c; s.spatialBlend = 1f; s.maxDistance = maxDist; s.rolloffMode = AudioRolloffMode.Linear; s.volume = vol * Master; s.pitch = pitch; s.Play();
            Destroy(g, c.length / Mathf.Max(0.1f, pitch) + 0.2f);
        }

        /// <summary>Plays a recorded line from Resources/Voice. Returns its length (0 if missing).</summary>
        public float Voice(string name, float vol = 1f, Vector3? at = null)
        {
            var c = Resources.Load<AudioClip>("Voice/" + name);
            if (c == null) return 0f;
            if (at.HasValue)
            {
                var g = new GameObject("voice"); g.transform.position = at.Value; var s = g.AddComponent<AudioSource>();
                s.clip = c; s.spatialBlend = 0.85f; s.maxDistance = 30f; s.rolloffMode = AudioRolloffMode.Linear; s.volume = vol * Master; s.Play(); Destroy(g, c.length + 0.3f);
            }
            else { voice.Stop(); voice.clip = c; voice.volume = vol * Master; voice.Play(); }
            return c.length;
        }
        public bool VoiceBusy { get { return voice.isPlaying; } }
        public void StopVoice() { voice.Stop(); }

        /// <summary>Heartbeat rises with fear (0..1); ambience hum fades in the dark.</summary>
        public void SetFear(float fear, float hum)
        {
            heart.volume = Mathf.Lerp(heart.volume, fear * 0.85f * Master, Time.deltaTime * 3f); heart.pitch = 0.9f + fear * 0.9f;
            amb.volume = Mathf.Lerp(amb.volume, hum * 0.35f * Master, Time.deltaTime * 2f);
        }
        public void SilenceAll() { amb.volume = 0f; heart.volume = 0f; voice.Stop(); }
    }
}
