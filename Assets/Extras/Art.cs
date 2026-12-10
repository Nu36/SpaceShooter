using System.Collections.Generic;
using UnityEngine;

public static class Art
{
    static Sprite white, dot, orb, ring, heart, bomb;
    static readonly Dictionary<PowerUpType, Sprite> power = new Dictionary<PowerUpType, Sprite>();

    static Texture2D NewTex(int w, int h, FilterMode filter)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = filter,
            wrapMode = TextureWrapMode.Clamp
        };
    }

    static Sprite ToSprite(Texture2D t, float ppu)
    {
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), ppu);
    }

    static Color32 Scale(Color32 c, float k)
    {
        return new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);
    }

    public static Sprite White
    {
        get
        {
            if (white == null)
            {
                var t = NewTex(4, 4, FilterMode.Point);
                var px = new Color32[16];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                t.SetPixels32(px);
                white = ToSprite(t, 4f);
            }
            return white;
        }
    }

    public static Sprite Dot
    {
        get
        {
            if (dot == null)
            {
                const int S = 32;
                var t = NewTex(S, S, FilterMode.Bilinear);
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = (x + 0.5f - S / 2f) / (S / 2f);
                        float dy = (y + 0.5f - S / 2f) / (S / 2f);
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        byte a = (byte)(255 * Mathf.SmoothStep(0f, 1f, 1f - d));
                        px[y * S + x] = new Color32(255, 255, 255, a);
                    }
                t.SetPixels32(px);
                dot = ToSprite(t, S);
            }
            return dot;
        }
    }

    public static Sprite Orb
    {
        get
        {
            if (orb == null)
            {
                const int S = 24;
                var t = NewTex(S, S, FilterMode.Bilinear);
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = (x + 0.5f - S / 2f) / (S / 2f);
                        float dy = (y + 0.5f - S / 2f) / (S / 2f);
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        Color c = Color.Lerp(new Color(1f, 0.95f, 0.7f), new Color(1f, 0.2f, 0.15f), Mathf.Clamp01((d - 0.25f) / 0.45f));
                        c.a = Mathf.Clamp01((1f - d) / 0.25f);
                        px[y * S + x] = c;
                    }
                t.SetPixels32(px);
                orb = ToSprite(t, 40f);
            }
            return orb;
        }
    }

    public static Sprite Ring
    {
        get
        {
            if (ring == null)
            {
                const int S = 64;
                var t = NewTex(S, S, FilterMode.Bilinear);
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = (x + 0.5f - S / 2f) / (S / 2f);
                        float dy = (y + 0.5f - S / 2f) / (S / 2f);
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) / 0.08f);
                        if (d < 0.9f) a = Mathf.Max(a, 0.12f);
                        if (d > 1f) a = 0f;
                        px[y * S + x] = new Color32(255, 255, 255, (byte)(255 * a));
                    }
                t.SetPixels32(px);
                ring = ToSprite(t, S);
            }
            return ring;
        }
    }


    static Sprite FromMask(string[] rows, Dictionary<char, Color32> pal, float ppu)
    {
        int w = rows[0].Length + 2, h = rows.Length + 2;
        var t = NewTex(w, h, FilterMode.Point);
        var px = new Color32[w * h];
        for (int r = 0; r < rows.Length; r++)
            for (int c = 0; c < rows[r].Length; c++)
                if (pal.TryGetValue(rows[r][c], out var col))
                    px[(h - 2 - r) * w + (c + 1)] = col;

        var copy = (Color32[])px.Clone();
        var outline = new Color32(20, 10, 35, 255);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (copy[y * w + x].a != 0) continue;
                bool near = (x > 0 && copy[y * w + x - 1].a > 0) || (x < w - 1 && copy[y * w + x + 1].a > 0)
                         || (y > 0 && copy[(y - 1) * w + x].a > 0) || (y < h - 1 && copy[(y + 1) * w + x].a > 0);
                if (near) px[y * w + x] = outline;
            }
        t.SetPixels32(px);
        return ToSprite(t, ppu);
    }

    public static Sprite Heart
    {
        get
        {
            if (heart == null)
            {
                var rows = new[]
                {
                    "..ccc.ccc..",
                    ".ccwccccccc",
                    "ccwcccccccc",
                    "ccccccccccc",
                    "ccccccccccc",
                    ".ccccccccc.",
                    "..ccccccc..",
                    "...ccccc...",
                    "....ccc....",
                    ".....c.....",
                };
                var pal = new Dictionary<char, Color32>
                {
                    ['c'] = new Color32(235, 55, 75, 255),
                    ['w'] = new Color32(255, 170, 180, 255),
                };
                heart = FromMask(rows, pal, 16f);
            }
            return heart;
        }
    }

    public static Sprite Bomb
    {
        get
        {
            if (bomb == null)
            {
                var rows = new[]
                {
                    ".....yy..",
                    "....y....",
                    "...ddd...",
                    "..dddhd..",
                    ".dddhdddd",
                    ".ddddddd.",
                    ".ddddddd.",
                    "..ddddd..",
                    "...ddd...",
                };
                var pal = new Dictionary<char, Color32>
                {
                    ['y'] = new Color32(255, 230, 80, 255),
                    ['d'] = new Color32(255, 140, 30, 255),
                    ['h'] = new Color32(255, 210, 140, 255),
                };
                bomb = FromMask(rows, pal, 16f);
            }
            return bomb;
        }
    }

    static string[] Glyph(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.Triple:
                return new[] { "w..w..w", ".w.w.w.", "..www..", "...w...", "...w...", "...w...", "...w..." };
            case PowerUpType.Shield:
                return new[] { "wwwwwww", "w.....w", "w.....w", "w.....w", ".w...w.", "..w.w..", "...w..." };
            case PowerUpType.Speed:
                return new[] { "...ww..", "..ww...", ".ww....", "wwwwww.", "...ww..", "..ww...", ".w....." };
            default:
                return new[] { ".ww.ww.", "wwwwwww", "wwwwwww", ".wwwww.", "..www..", "...w..." };
        }
    }

    public static Sprite PowerIcon(PowerUpType type)
    {
        if (power.TryGetValue(type, out var cached) && cached != null) return cached;

        Color32 main;
        switch (type)
        {
            case PowerUpType.Triple: main = new Color32(255, 170, 40, 255); break;
            case PowerUpType.Shield: main = new Color32(60, 180, 255, 255); break;
            case PowerUpType.Speed: main = new Color32(90, 230, 110, 255); break;
            default: main = new Color32(240, 70, 100, 255); break;
        }

        const int S = 18;
        var t = NewTex(S, S, FilterMode.Point);
        var px = new Color32[S * S];
        float c0 = (S - 1) / 2f;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Mathf.Sqrt((x - c0) * (x - c0) + (y - c0) * (y - c0));
                if (d <= 8.6f)
                    px[y * S + x] = d > 7f ? Scale(main, 1.15f) : Scale(main, y < S / 2 ? 0.45f : 0.6f);
            }

        var glyph = Glyph(type);
        int gw = glyph[0].Length, gh = glyph.Length;
        int ox = (S - gw) / 2, oy = (S - gh) / 2;
        for (int r = 0; r < gh; r++)
            for (int c = 0; c < gw; c++)
                if (glyph[r][c] == 'w')
                    px[(oy + (gh - 1 - r)) * S + ox + c] = new Color32(255, 255, 255, 255);

        t.SetPixels32(px);
        var s = ToSprite(t, 26f);
        power[type] = s;
        return s;
    }
}
