using System;
using UnityEngine;

public enum Sfx
{
    Shoot, EnemyShoot, EnemyHit, Explosion, BigExplosion, PlayerHit, PowerUp, Bomb, Click, GameOver
}

public class AudioManager : MonoBehaviour
{
    const int SR = 22050;
    static AudioManager inst;

    AudioClip[] clips;
    AudioSource[] pool;
    int next;
    AudioSource music;

    public static void Play(Sfx s, float volume = 1f, float pitch = 1f)
    {
        if (inst == null) return;
        var src = inst.pool[inst.next];
        inst.next = (inst.next + 1) % inst.pool.Length;
        src.pitch = pitch;
        src.PlayOneShot(inst.clips[(int)s], volume);
    }

    public static void SetMusicLevel(float v)
    {
        if (inst != null) inst.music.volume = v;
    }

    void Awake()
    {
        inst = this;

        var names = Enum.GetNames(typeof(Sfx));
        clips = new AudioClip[names.Length];
        clips[(int)Sfx.Shoot] = MakeClip("shoot", Sweep(0.13f, 1100f, 300f, Square, 0.22f));
        clips[(int)Sfx.EnemyShoot] = MakeClip("enemyShoot", Sweep(0.18f, 420f, 180f, Saw, 0.2f));
        clips[(int)Sfx.EnemyHit] = MakeClip("enemyHit", Noise(0.06f, 0.35f, 0.6f, 0.3f));
        clips[(int)Sfx.Explosion] = MakeClip("explosion", Noise(0.5f, 0.6f, 0.45f, 0.02f));
        clips[(int)Sfx.BigExplosion] = MakeClip("bigExplosion", Mix(Noise(1.3f, 0.8f, 0.4f, 0.01f), Sweep(1.3f, 120f, 30f, Sine, 0.6f)));
        clips[(int)Sfx.PlayerHit] = MakeClip("playerHit", Mix(Sweep(0.4f, 260f, 60f, Square, 0.3f), Noise(0.4f, 0.4f, 0.5f, 0.05f)));
        clips[(int)Sfx.PowerUp] = MakeClip("powerUp", Arpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.07f, Square, 0.2f));
        clips[(int)Sfx.Bomb] = MakeClip("bomb", Mix(Noise(1.0f, 0.7f, 0.5f, 0.02f), Sweep(1.0f, 200f, 40f, Sine, 0.6f)));
        clips[(int)Sfx.Click] = MakeClip("click", Sweep(0.06f, 700f, 900f, Tri, 0.35f));
        clips[(int)Sfx.GameOver] = MakeClip("gameOver", Arpeggio(new[] { 392f, 329.63f, 261.63f, 196f }, 0.28f, Tri, 0.4f));

        pool = new AudioSource[10];
        for (int i = 0; i < pool.Length; i++)
        {
            pool[i] = gameObject.AddComponent<AudioSource>();
            pool[i].playOnAwake = false;
        }

        music = gameObject.AddComponent<AudioSource>();
        music.clip = MakeClip("music", BuildMusic());
        music.loop = true;
        music.volume = 0.4f;
        music.Play();
    }


    static float Sine(float p) { return Mathf.Sin(p * 2f * Mathf.PI); }
    static float Square(float p) { return (p - Mathf.Floor(p)) < 0.5f ? 1f : -1f; }
    static float Saw(float p) { return 2f * (p - Mathf.Floor(p)) - 1f; }
    static float Tri(float p) { return 4f * Mathf.Abs(p - Mathf.Floor(p) - 0.5f) - 1f; }

    static AudioClip MakeClip(string name, float[] data)
    {
        var c = AudioClip.Create(name, data.Length, 1, SR, false);
        c.SetData(data, 0);
        return c;
    }

    static float[] Sweep(float dur, float f0, float f1, Func<float, float> osc, float vol)
    {
        int n = (int)(dur * SR);
        var d = new float[n];
        float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)n;
            float f = f0 * Mathf.Pow(f1 / f0, k);
            ph += f / SR;
            float env = (1f - k) * (1f - k);
            d[i] = osc(ph) * vol * env;
        }
        return d;
    }

    static float[] Noise(float dur, float vol, float cutStart, float cutEnd)
    {
        int n = (int)(dur * SR);
        var d = new float[n];
        var rng = new System.Random(1234);
        float y = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)n;
            float a = Mathf.Lerp(cutStart, cutEnd, k);
            float x = (float)(rng.NextDouble() * 2.0 - 1.0);
            y += a * (x - y);
            float env = (1f - k) * (1f - k);
            d[i] = y * vol * env * 2f;
        }
        return d;
    }

    static float[] Arpeggio(float[] notes, float noteDur, Func<float, float> osc, float vol)
    {
        int per = (int)(noteDur * SR);
        var d = new float[per * notes.Length];
        for (int n = 0; n < notes.Length; n++)
            for (int i = 0; i < per; i++)
            {
                float t = i / (float)SR;
                float env = Mathf.Exp(-6f * i / per);
                d[n * per + i] = osc(notes[n] * t) * vol * env;
            }
        return d;
    }

    static float[] Mix(float[] a, float[] b)
    {
        var d = new float[Mathf.Max(a.Length, b.Length)];
        for (int i = 0; i < a.Length; i++) d[i] += a[i];
        for (int i = 0; i < b.Length; i++) d[i] += b[i];
        for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
        return d;
    }

    static float Midi(int n) { return 440f * Mathf.Pow(2f, (n - 69) / 12f); }

    static float[] BuildMusic()
    {
        const float bpm = 128f;
        float step = 60f / bpm / 4f;
        int bars = 8;
        int stepSamples = (int)(step * SR);
        int total = bars * 16 * stepSamples;
        var buf = new float[total];

        int[] roots = { 45, 41, 48, 43 };
        int[][] chords =
        {
            new[] { 57, 60, 64 },
            new[] { 53, 57, 60 },
            new[] { 60, 64, 67 },
            new[] { 55, 59, 62 },
        };
        int[] arpPattern = { 0, 1, 2, 3, 2, 1, 2, 1 };

        for (int s = 0; s < bars * 16; s++)
        {
            int bar = s / 16, st = s % 16;
            int chord = bar % 4;
            int start = s * stepSamples;

            if (st % 2 == 0)
            {
                int note = roots[chord] + ((st % 8 == 6) ? 12 : 0);
                Voice(buf, start, step * 2f, Midi(note), Tri, 0.32f, 3f);
            }

            int idx = arpPattern[st % 8];
            int arpNote = chords[chord][idx % 3] + 12 * (idx / 3);
            Voice(buf, start, step * 1.5f, Midi(arpNote), Square, 0.05f, 9f);

            if (st % 4 == 0) Kick(buf, start, 0.14f, 0.45f);

            if (st % 4 == 2) Hat(buf, start, 0.05f, 0.1f);
        }

        for (int i = 0; i < buf.Length; i++) buf[i] = Mathf.Clamp(buf[i], -0.95f, 0.95f);
        return buf;
    }

    static void Voice(float[] buf, int start, float dur, float freq, Func<float, float> osc, float amp, float decay)
    {
        int n = (int)(dur * SR);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            buf[(start + i) % buf.Length] += osc(freq * t) * amp * Mathf.Exp(-decay * t);
        }
    }

    static void Kick(float[] buf, int start, float dur, float amp)
    {
        int n = (int)(dur * SR);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float ph = 40f * t + 80f / 30f * (1f - Mathf.Exp(-30f * t));   
            buf[(start + i) % buf.Length] += Sine(ph) * amp * Mathf.Exp(-18f * t);
        }
    }

    static void Hat(float[] buf, int start, float dur, float amp)
    {
        int n = (int)(dur * SR);
        var rng = new System.Random(start);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float x = (float)(rng.NextDouble() * 2.0 - 1.0);
            buf[(start + i) % buf.Length] += x * amp * Mathf.Exp(-60f * t);
        }
    }
}
