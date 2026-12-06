using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vitaluna
{
    /// <summary>
    /// Çizimleri (Resources/VitalunaArt altına kopyalanan proje çizimleri) Sprite'a çevirir.
    /// Koordinatlar JS prototipindeki gibi piksel cinsinden, y aşağı doğru; 32 piksel = 1 Unity birimi.
    /// </summary>
    public static class Art
    {
        const float PPU = 32f;
        static Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
        static Dictionary<string, Sprite> anch = new Dictionary<string, Sprite>();
        static Dictionary<string, Sprite> tl = new Dictionary<string, Sprite>();
        static Dictionary<string, Sprite> cuts = new Dictionary<string, Sprite>();
        static Dictionary<string, Vector4> anchInfo = new Dictionary<string, Vector4>();
        static HashSet<string> warned = new HashSet<string>();
        public static bool Ready;

        public static void Init()
        {
            if (Ready) return;
            tex.Clear(); anch.Clear(); tl.Clear(); cuts.Clear(); ctr.Clear();
            foreach (var t in Resources.LoadAll<Texture2D>("VitalunaArt")) { t.filterMode = FilterMode.Point; tex[t.name] = t; }
            if (tex.Count == 0) Debug.LogError("[Vitaluna] Resources/VitalunaArt bos. Menu: Vitaluna > Kurulum yapin.");
            MakeProcedural();
            Ready = true;
        }

        public static Texture2D Tex(string n)
        {
            Texture2D t;
            if (tex.TryGetValue(n, out t)) return t;
            if (warned.Add(n)) Debug.LogWarning("[Vitaluna] eksik cizim: " + n);
            return tex["__missing"];
        }

        public static bool Has(string n) { return tex.ContainsKey(n); }

        /// <summary>Alt-orta çıpalı (şeffaf olmayan alanın alt orta noktası) sprite.</summary>
        public static Sprite A(string n)
        {
            Sprite s;
            if (anch.TryGetValue(n, out s)) return s;
            var t = Tex(n);
            int w = t.width, h = t.height;
            float cx = w / 2f, bot = h; int top = 0, bw = w, bh = h;
            try
            {
                var px = t.GetPixels32();
                int x0 = w, x1 = -1, y0 = h, y1 = -1;
                for (int ry = 0; ry < h; ry++)
                {
                    int jy = h - 1 - ry;
                    for (int ix = 0; ix < w; ix++)
                        if (px[ry * w + ix].a > 20)
                        {
                            if (ix < x0) x0 = ix; if (ix > x1) x1 = ix;
                            if (jy < y0) y0 = jy; if (jy > y1) y1 = jy;
                        }
                }
                if (x1 >= x0) { cx = (x0 + x1 + 1) / 2f; bot = y1 + 1; top = y0; bw = x1 - x0 + 1; bh = y1 - y0 + 1; }
            }
            catch (Exception) { /* okunamaz doku: tam kutu */ }
            s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(cx / w, (h - bot) / h), PPU, 0, SpriteMeshType.FullRect);
            s.name = n;
            anch[n] = s;
            anchInfo[n] = new Vector4(cx, bot, bw, bh);
            return s;
        }

        /// <summary>Çıpalı sprite'ın görünen boyutu (piksel).</summary>
        public static Vector2 Size(string n) { A(n); Vector4 v; return anchInfo.TryGetValue(n, out v) ? new Vector2(v.z, v.w) : Vector2.one * 32; }
        /// <summary>(cx, bot, w, h): görünen alanın orta x'i, alt y'si (üstten), genişlik, yükseklik.</summary>
        public static Vector4 Anch(string n) { A(n); Vector4 v; anchInfo.TryGetValue(n, out v); return v; }

        static Dictionary<string, Sprite> ctr = new Dictionary<string, Sprite>();
        /// <summary>Merkez çıpalı tam doku (döndürme için).</summary>
        public static Sprite Center(string n)
        {
            Sprite s;
            if (ctr.TryGetValue(n, out s)) return s;
            var t = Tex(n);
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), PPU, 0, SpriteMeshType.FullRect);
            ctr[n] = s;
            return s;
        }

        /// <summary>Sol-üst köşe çıpalı tam doku.</summary>
        public static Sprite TL(string n)
        {
            Sprite s;
            if (tl.TryGetValue(n, out s)) return s;
            var t = Tex(n);
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0, 1), PPU, 0, SpriteMeshType.FullRect);
            s.name = n + "_tl";
            tl[n] = s;
            return s;
        }

        /// <summary>Dokudan parça (x,y sol-üstten, piksel). Sol-üst çıpalı.</summary>
        public static Sprite Cut(string texName, int x, int y, int w, int h)
        {
            string key = texName + ":" + x + "," + y + "," + w + "," + h;
            Sprite s;
            if (cuts.TryGetValue(key, out s)) return s;
            var t = Tex(texName);
            s = Sprite.Create(t, new Rect(x, t.height - y - h, w, h), new Vector2(0, 1), PPU, 0, SpriteMeshType.FullRect);
            cuts[key] = s;
            return s;
        }

        // ------------------------------------------------------------ elbise rengi (prototipteki recolorDress)
        public static string Dress(string n)
        {
            string key = n + "__dress";
            if (tex.ContainsKey(key)) return key;
            var src = Tex(n);
            var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            try
            {
                var px = src.GetPixels32();
                for (int i = 0; i < px.Length; i++)
                {
                    var p = px[i];
                    if (p.a < 20) continue;
                    int r = p.r, g = p.g, b = p.b;
                    if (g > r + 8 && g > b + 8) { p.r = (byte)Mathf.Min(255, g * 1.55f + 20); p.g = (byte)(g * .28f); p.b = (byte)(g * .55f); }
                    else if (b > r + 10 && b > g) { p.r = (byte)Mathf.Min(255, b * 1.5f + 25); p.g = (byte)(b * .30f); p.b = (byte)(b * .62f); }
                    px[i] = p;
                }
                t.SetPixels32(px);
            }
            catch (Exception) { return n; }
            t.Apply();
            t.name = key;
            tex[key] = t;
            return key;
        }

        // ------------------------------------------------------------ prosedürel çizimler
        static Texture2D NewTex(string name, int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp; t.name = name;
            var clear = new Color32[w * h];
            t.SetPixels32(clear);
            tex[name] = t;
            return t;
        }
        static void Px(Texture2D t, int x, int jy, Color c) { if (x < 0 || x >= t.width || jy < 0 || jy >= t.height) return; t.SetPixel(x, t.height - 1 - jy, c); }
        static void Fill(Texture2D t, int x, int y, int w, int h, Color c) { for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Px(t, x + i, y + j, c); }
        static Color H(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }

        static void MakeProcedural()
        {
            // eksik doku
            var m = NewTex("__missing", 16, 16);
            for (int j = 0; j < 16; j++) for (int i = 0; i < 16; i++) Px(m, i, j, ((i / 4 + j / 4) % 2 == 0) ? Color.magenta : Color.black);
            m.Apply();

            // 1x1 beyaz
            var w1 = NewTex("__px", 1, 1); w1.SetPixel(0, 0, Color.white); w1.Apply();

            // şişe (24x40)
            var b = NewTex("pix_bottle", 24, 40);
            Fill(b, 8, 0, 8, 6, H("#1d4f78")); Fill(b, 4, 6, 16, 4, H("#1d4f78")); Fill(b, 2, 10, 20, 28, H("#1d4f78")); Fill(b, 4, 38, 16, 2, H("#1d4f78"));
            Fill(b, 9, 1, 6, 4, H("#e9f3ff")); Fill(b, 5, 7, 14, 3, H("#7bc3f2")); Fill(b, 4, 11, 16, 26, H("#7bc3f2")); Fill(b, 6, 12, 4, 22, H("#bfe6ff"));
            Fill(b, 15, 14, 3, 22, H("#4a9ad0")); Fill(b, 4, 20, 16, 6, Color.white); Fill(b, 4, 22, 16, 2, H("#d94a4a"));
            b.Apply();

            // mektup (32x24)
            var e = NewTex("pix_letter", 32, 24);
            Fill(e, 0, 2, 32, 22, H("#3b2a14")); Fill(e, 2, 4, 28, 18, H("#f4e6bd"));
            for (int i = 0; i < 28; i++)
            {
                float f = i < 14 ? i / 14f : (27 - i) / 13f;
                int ey = 4 + Mathf.RoundToInt(f * 11f);
                for (int j = 4; j <= ey; j++) Px(e, 2 + i, j, H("#d9c48e"));
            }
            for (int j = -5; j <= 5; j++) for (int i = -5; i <= 5; i++) if (i * i + j * j <= 25) Px(e, 16 + i, 15 + j, H("#c4323a"));
            Fill(e, 14, 13, 2, 2, H("#e8737a"));
            e.Apply();

            // kalp (21x18)
            for (int full = 0; full < 3; full++)
            {
                var ht = NewTex(full == 0 ? "pix_heart_empty" : full == 1 ? "pix_heart_full" : "pix_heart_half", 21, 18);
                string[] mp = { ".xx.xx.", "xxxxxxx", "xxxxxxx", ".xxxxx.", "..xxx..", "...x..." };
                for (int j = 0; j < mp.Length; j++)
                    for (int i = 0; i < 7; i++)
                    {
                        if (mp[j][i] != 'x') continue;
                        Color c;
                        if (full == 0) c = H("#3a2230");
                        else if (full == 1) c = (j < 2 && i < 2) ? H("#ff9a9a") : H("#e0303a");
                        else c = (i <= 3) ? ((j < 2 && i < 2) ? H("#ff9a9a") : H("#e0303a")) : H("#3a2230");
                        Fill(ht, i * 3, j * 3, 3, 3, c);
                    }
                ht.Apply();
            }

            // ok (20x6)
            var ar = NewTex("pix_arrow", 20, 6);
            Fill(ar, 1, 2, 16, 2, H("#d8c18a")); Fill(ar, 14, 0, 4, 6, H("#e8e8ee")); Fill(ar, 1, 0, 4, 6, H("#aa3333"));
            ar.Apply();

            // parıltı küreleri (radyal)
            Radial("pix_orb_player", 28, H("#ffffff"), H("#c58cff"), new Color(.6f, .3f, 1f, 0f));
            Radial("pix_orb_enemy", 24, H("#fff0ff"), H("#9a4adf"), new Color(.24f, .04f, .43f, 0f));
            Radial("pix_glow", 160, new Color(1f, .93f, .67f, .35f), new Color(1f, .93f, .67f, .12f), new Color(1f, .93f, .67f, 0f));
            Radial("pix_gate", 128, new Color(1f, .94f, .67f, .85f), new Color(.8f, .75f, 1f, .35f), new Color(.63f, .55f, 1f, 0f));
            Radial("pix_shadow", 32, new Color(1f, .27f, .27f, .7f), new Color(1f, .27f, .27f, .35f), new Color(1f, .27f, .27f, 0f));

            // ay (120x120)
            var mn = NewTex("pix_moon", 120, 120);
            for (int j = 0; j < 120; j++) for (int i = 0; i < 120; i++)
                {
                    float d1 = Mathf.Sqrt((i - 60) * (i - 60) + (j - 60) * (j - 60));
                    float d2 = Mathf.Sqrt((i - 86) * (i - 86) + (j - 46) * (j - 46));
                    if (d1 <= 54 && d2 > 48) Px(mn, i, j, H("#f6e2a0"));
                }
            mn.Apply();

            // gökyüzü gradyanı (1x64)
            var sky = NewTex("pix_sky", 1, 64);
            for (int j = 0; j < 64; j++)
            {
                float f = j / 63f; Color c;
                if (f < .55f) c = Color.Lerp(H("#090b23"), H("#1a1c4a"), f / .55f); else c = Color.Lerp(H("#1a1c4a"), H("#33336b"), (f - .55f) / .45f);
                Px(sky, 0, j, c);
            }
            sky.filterMode = FilterMode.Bilinear; sky.Apply();

            // tepeler (periyodik, 1024x540)
            MakeHills("pix_hill1", H("#171a47"), 330, 50, 3, 7);
            MakeHills("pix_hill2", H("#12143a"), 380, 42, 5, 11);

            // yarım daire (kırmızı dilek işareti) için gölge zaten pix_shadow
            // vuruş yayı (slash)
            var sl = NewTex("pix_slash", 48, 76);
            for (int ang = -60; ang <= 60; ang++)
            {
                float a = ang * Mathf.Deg2Rad;
                for (int rr = 0; rr < 3; rr++)
                {
                    int px = 10 + Mathf.RoundToInt(Mathf.Cos(a) * (34 + rr)); int py = 38 + Mathf.RoundToInt(Mathf.Sin(a) * (34 + rr));
                    Px(sl, px, py, rr < 2 ? Color.white : new Color(.7f, .86f, 1f, 1f));
                }
            }
            sl.Apply();
        }

        static void Radial(string name, int size, Color c0, Color c1, Color c2)
        {
            var t = NewTex(name, size, size);
            float r = size / 2f;
            for (int j = 0; j < size; j++) for (int i = 0; i < size; i++)
                {
                    float d = Mathf.Sqrt((i + .5f - r) * (i + .5f - r) + (j + .5f - r) * (j + .5f - r)) / r;
                    if (d >= 1f) continue;
                    Color c = d < .4f ? Color.Lerp(c0, c1, d / .4f) : Color.Lerp(c1, c2, (d - .4f) / .6f);
                    t.SetPixel(i, j, c);
                }
            t.filterMode = FilterMode.Bilinear; t.Apply();
        }

        static void MakeHills(string name, Color col, int baseY, int amp, int f1, int f2)
        {
            int W = 1024, Hh = K.H;
            var t = NewTex(name, W, Hh);
            for (int x = 0; x < W; x++)
            {
                float a = 2f * Mathf.PI * x / W;
                float y = baseY - Mathf.Sin(a * f1) * amp - Mathf.Sin(a * f2 + 1f) * amp * .4f;
                for (int j = Mathf.Max(0, (int)y); j < Hh; j++) Px(t, x, j, col);
            }
            t.wrapMode = TextureWrapMode.Repeat; t.Apply();
        }

        /// <summary>Piksel boyutlu sprite (beyaz 1x1 doku, sol-üst çıpa).</summary>
        static Sprite pxSprite;
        public static Sprite PixelSprite()
        {
            if (pxSprite == null) pxSprite = Sprite.Create(Tex("__px"), new Rect(0, 0, 1, 1), new Vector2(0, 1), PPU, 0, SpriteMeshType.FullRect);
            return pxSprite;
        }
    }

    // ---------------------------------------------------------------- ses (prototipteki WebAudio sesleri)
    public static class Sfx
    {
        static Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        public static bool Muted;
        const int SR = 22050;

        struct Tn { public float f0, f1, d, v, delay; public int type; public Tn(float a, float b, float c, int ty, float vol, float del = 0f) { f0 = a; f1 = b; d = c; type = ty; v = vol; delay = del; } }

        public static void Init()
        {
            if (clips.Count > 0) return;
            Add("jump", new Tn(300, 620, .13f, 0, .04f));
            Add("coin", new Tn(880, 1320, .08f, 0, .04f), new Tn(1320, 1760, .1f, 0, .04f, .07f));
            Add("hit", new Tn(260, 70, .25f, 1, .07f));
            Add("sword", new Tn(500, 180, .1f, 1, .03f));
            Add("arrow", new Tn(700, 350, .09f, 2, .05f));
            Add("wand", new Tn(400, 1200, .18f, 3, .06f));
            Add("kill", new Tn(220, 60, .2f, 0, .05f));
            Add("ui", new Tn(520, 780, .07f, 0, .03f));
            Add("good", new Tn(520, 780, .1f, 2, .06f), new Tn(780, 1040, .12f, 2, .06f, .09f));
            Add("bad", new Tn(300, 150, .2f, 2, .06f));
            Add("pick", new Tn(660, 990, .1f, 2, .05f));
            Add("win", new Tn(523, 528, .18f, 0, .04f, 0f), new Tn(659, 665, .18f, 0, .04f, .12f), new Tn(784, 792, .18f, 0, .04f, .24f), new Tn(1046, 1056, .18f, 0, .04f, .36f));
        }

        static void Add(string name, params Tn[] tones)
        {
            float total = 0f;
            foreach (var t in tones) total = Mathf.Max(total, t.delay + t.d);
            int n = Mathf.CeilToInt(total * SR) + 1;
            var data = new float[n];
            foreach (var t in tones)
            {
                int start = Mathf.RoundToInt(t.delay * SR), len = Mathf.RoundToInt(t.d * SR);
                double phase = 0;
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float p = i / (float)len;
                    float f = t.f0 * Mathf.Pow(Mathf.Max(20f, t.f1) / t.f0, p);
                    phase += f / SR;
                    float ph = (float)(phase - Math.Floor(phase));
                    float s;
                    switch (t.type)
                    {
                        case 0: s = ph < .5f ? 1f : -1f; break;                 // kare
                        case 1: s = 2f * ph - 1f; break;                        // testere
                        case 2: s = 4f * Mathf.Abs(ph - .5f) - 1f; break;       // üçgen
                        default: s = Mathf.Sin(ph * 2f * Mathf.PI); break;      // sinüs
                    }
                    float g = t.v * Mathf.Pow(.0001f / t.v, p);
                    data[start + i] += s * g * 2.2f;
                }
            }
            var clip = AudioClip.Create("vt_" + name, n, 1, SR, false);
            clip.SetData(data, 0);
            clips[name] = clip;
        }

        public static void Play(AudioSource src, string name)
        {
            if (Muted || src == null) return;
            AudioClip c;
            if (clips.TryGetValue(name, out c)) src.PlayOneShot(c, 1f);
        }
    }
}
