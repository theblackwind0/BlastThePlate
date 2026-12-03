using UnityEngine;

/// <summary>All sounds are synthesised at startup, so the game ships with no audio assets.</summary>
public class Sfx : MonoBehaviour
{
    AudioSource src, beamSrc, musicSrc;
    public AudioClip click, pop, perfect, blast, morph, win, lose, zap, weld;
    const int SR = 44100;

    /// <summary>Volume settings (0..1), saved in PlayerPrefs.</summary>
    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat("vol_music", 0.8f);
        set { PlayerPrefs.SetFloat("vol_music", Mathf.Clamp01(value)); }
    }

    public static float FxVolume
    {
        get => PlayerPrefs.GetFloat("vol_fx", 1f);
        set { PlayerPrefs.SetFloat("vol_fx", Mathf.Clamp01(value)); }
    }

    public void ApplyVolumes()
    {
        if (musicSrc != null) musicSrc.volume = 0.7f * MusicVolume;
    }

    void Awake()
    {
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        var rnd = new System.Random(3);
        beamSrc = gameObject.AddComponent<AudioSource>();
        beamSrc.playOnAwake = false;
        beamSrc.loop = true;
        var brnd = new System.Random(11);
        float blp = 0;
        beamSrc.clip = Make("beam", 0.5f, t =>
        {
            float saw = 2f * Mathf.Repeat(t * 110f, 1f) - 1f;
            float saw2 = 2f * Mathf.Repeat(t * 220f * 1.0f, 1f) - 1f;
            float n = (float)brnd.NextDouble() * 2 - 1;
            blp += (n - blp) * 0.4f;
            float wob = 0.75f + 0.25f * Mathf.Sin(2 * Mathf.PI * 16f * t);
            return (saw * 0.35f + saw2 * 0.2f + blp * 0.5f) * wob * 1.6f;
        }, false);

        click = Make("click", 0.06f, t => Mathf.Sin(2 * Mathf.PI * 880 * t) * Mathf.Exp(-t * 60));
        morph = Make("morph", 0.12f, t =>
            Mathf.Sign(Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(500, 1000, t / 0.12f) * t)) * 0.35f * Mathf.Exp(-t * 25));
        pop = Make("pop", 0.25f, t =>
        {
            float f = Mathf.Lerp(380, 1250, Mathf.Sqrt(t / 0.25f));
            return Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 12);
        });
        perfect = Make("perfect", 0.45f, t =>
        {
            float f = t < 0.15f ? 784 : (t < 0.3f ? 1046 : 1318);
            return (Mathf.Sin(2 * Mathf.PI * f * t) + 0.3f * Mathf.Sin(4 * Mathf.PI * f * t)) * 0.6f * Mathf.Exp(-(t % 0.15f) * 10);
        });
        float lp = 0;
        blast = Make("blast", 0.5f, t =>
        {
            float n = (float)rnd.NextDouble() * 2 - 1;
            lp += (n - lp) * 0.25f;
            return (lp * 1.6f + Mathf.Sin(2 * Mathf.PI * 70 * t) * 0.6f) * Mathf.Exp(-t * 7);
        });
        win = Make("win", 0.7f, t =>
        {
            int idx = Mathf.Min(3, (int)(t / 0.14f));
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            float lt = t - idx * 0.14f;
            return Mathf.Sin(2 * Mathf.PI * notes[idx] * t) * 0.6f * Mathf.Exp(-lt * (idx == 3 ? 4 : 9));
        });
        // fighter bot shot: a short falling laser 'pew'
        zap = Make("zap", 0.22f, t =>
        {
            float f = Mathf.Lerp(1400, 300, t / 0.22f);
            return (Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * t)) * 0.35f + Mathf.Sin(2 * Mathf.PI * f * 0.5f * t) * 0.4f) * Mathf.Exp(-t * 9);
        });
        // worker welding: a crackly little tick
        var wr = new System.Random(9);
        weld = Make("weld", 0.08f, t => ((float)wr.NextDouble() * 2 - 1) * Mathf.Exp(-t * 50) * 0.7f + Mathf.Sin(2 * Mathf.PI * 2200 * t) * Mathf.Exp(-t * 80) * 0.3f);
        musicSrc = gameObject.AddComponent<AudioSource>();
        musicSrc.clip = MakeMusic();
        musicSrc.loop = true;
        musicSrc.volume = 0.7f * MusicVolume;
        musicSrc.priority = 0;
        musicSrc.Play();

        lose = Make("lose", 0.8f, t =>
        {
            float f = Mathf.Lerp(420, 140, t / 0.8f);
            return Mathf.Sin(2 * Mathf.PI * f * t) * 0.5f * Mathf.Exp(-t * 3);
        });
    }

    static AudioClip Make(string name, float dur, System.Func<float, float> fn, bool fadeOut = true)
    {
        int n = Mathf.CeilToInt(dur * SR);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            float fade = fadeOut ? Mathf.Clamp01((dur - t) / 0.01f) : 1f;
            data[i] = Mathf.Clamp(fn(t) * 0.5f * fade, -1f, 1f);
        }
        var c = AudioClip.Create(name, n, 1, SR, false);
        c.SetData(data, 0);
        return c;
    }

    public void Beam(int power)
    {
        if (beamSrc == null) return;
        if (power <= 0)
        {
            if (beamSrc.isPlaying) beamSrc.Stop();
            return;
        }
        beamSrc.pitch = power >= 2 ? 1.25f : 1f;
        beamSrc.volume = (power >= 2 ? 0.09f : 0.06f) * FxVolume;
        if (!beamSrc.isPlaying) beamSrc.Play();
    }

    public void Play(AudioClip c, float vol = 1f)
    {
        if (c != null && src != null) src.PlayOneShot(c, vol * FxVolume);
    }

    // ---------------------------------------------------------------- music

    static float Midi(int n) => 440f * Mathf.Pow(2f, (n - 69) / 12f);

    /// <summary>Synthesises an 8-bar looping track (A minor: Am-F-C-G) with bass, arpeggio,
    /// pad and drums. Everything is generated here, no audio files are used.</summary>
    static AudioClip MakeMusic()
    {
        const int sr = 22050;
        const float bpm = 112f;
        float beat = 60f / bpm, step = beat / 4f;
        const int bars = 8;
        int n = Mathf.CeilToInt(bars * 4 * beat * sr);
        var d = new float[n];
        int[][] chords = { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 55, 60, 64 }, new[] { 55, 59, 62 } };
        int[] roots = { 45, 41, 48, 43 };
        var rnd = new System.Random(5);

        for (int bar = 0; bar < bars; bar++)
        {
            int ch = bar % 4;
            float barT = bar * 4 * beat;
            // pad: soft detuned triad for the whole bar
            foreach (int note in chords[ch])
                Tone(d, sr, barT, 4 * beat, Midi(note), 0.05f, 2);
            for (int s = 0; s < 16; s++)
            {
                float t0 = barT + s * step;
                // arpeggio
                int[] c = chords[ch];
                int arpNote = c[(s + (s / 4)) % 3] + 12 + (bar >= 4 && s % 8 == 7 ? 12 : 0);
                Tone(d, sr, t0, step * 1.8f, Midi(arpNote), bar >= 2 ? 0.12f : 0.08f, 0);
                // bass on eighths
                if (s % 2 == 0)
                    Tone(d, sr, t0, step * 1.8f, Midi(roots[ch] + (s % 8 == 6 ? 12 : 0)), 0.32f, 1);
                // drums
                if (s % 8 == 0 || (bar % 2 == 1 && s == 14)) Kick(d, sr, t0, 0.55f);
                if (s % 8 == 4) Snare(d, sr, t0, 0.22f, rnd);
                if (s % 2 == 1) Hat(d, sr, t0, s % 4 == 2 ? 0.07f : 0.04f, rnd);
                if (s % 4 == 2) Hat(d, sr, t0, 0.08f, rnd);
            }
        }

        float peak = 0.0001f;
        for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(d[i]));
        float g = 0.85f / peak;
        for (int i = 0; i < n; i++) d[i] *= g;
        var clip = AudioClip.Create("music", n, 1, sr, false);
        clip.SetData(d, 0);
        return clip;
    }

    static void Tone(float[] d, int sr, float t0, float dur, float f, float amp, int kind)
    {
        int i0 = (int)(t0 * sr), len = (int)(dur * sr);
        for (int k = 0; k < len; k++)
        {
            int i = (i0 + k) % d.Length;
            float t = (float)k / sr;
            float ph = 2 * Mathf.PI * f * t;
            float v, env;
            switch (kind)
            {
                case 0: // pluck
                    v = Mathf.Sin(ph) + 0.3f * Mathf.Sin(3 * ph) + 0.15f * Mathf.Sin(5 * ph);
                    env = Mathf.Exp(-t * 14f);
                    break;
                case 1: // bass
                    v = Mathf.Sin(ph) + 0.35f * Mathf.Sin(2 * ph);
                    env = Mathf.Min(1f, t * 200f) * Mathf.Exp(-t * 5f);
                    break;
                default: // pad
                    v = Mathf.Sin(ph) + Mathf.Sin(ph * 1.006f) + 0.4f * Mathf.Sin(2 * ph * 0.997f);
                    env = Mathf.Min(1f, t / 0.35f) * Mathf.Min(1f, (dur - t) / 0.4f);
                    break;
            }
            d[i] += v * env * amp;
        }
    }

    static void Kick(float[] d, int sr, float t0, float amp)
    {
        int i0 = (int)(t0 * sr), len = (int)(0.3f * sr);
        float ph = 0;
        for (int k = 0; k < len; k++)
        {
            float t = (float)k / sr;
            float f = Mathf.Lerp(45f, 130f, Mathf.Exp(-t * 30f));
            ph += 2 * Mathf.PI * f / sr;
            d[(i0 + k) % d.Length] += Mathf.Sin(ph) * Mathf.Exp(-t * 9f) * amp;
        }
    }

    static void Snare(float[] d, int sr, float t0, float amp, System.Random rnd)
    {
        int i0 = (int)(t0 * sr), len = (int)(0.2f * sr);
        for (int k = 0; k < len; k++)
        {
            float t = (float)k / sr;
            float nz = (float)rnd.NextDouble() * 2 - 1;
            d[(i0 + k) % d.Length] += (nz * 0.8f + Mathf.Sin(2 * Mathf.PI * 190 * t) * 0.4f) * Mathf.Exp(-t * 18f) * amp;
        }
    }

    static void Hat(float[] d, int sr, float t0, float amp, System.Random rnd)
    {
        int i0 = (int)(t0 * sr), len = (int)(0.05f * sr);
        float prev = 0;
        for (int k = 0; k < len; k++)
        {
            float t = (float)k / sr;
            float nz = (float)rnd.NextDouble() * 2 - 1;
            float hp = nz - prev;
            prev = nz;
            d[(i0 + k) % d.Length] += hp * Mathf.Exp(-t * 70f) * amp;
        }
    }
}