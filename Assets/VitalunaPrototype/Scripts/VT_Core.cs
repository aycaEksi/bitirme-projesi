using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vitaluna
{
    // ------------------------------------------------------------------ sabitler
    public static class K
    {
        public const int W = 960, H = 540, T = 32;
        public const int BASE = 13, MINR = 10, MAXR = 14;
        public const float GRAV = 1900f, MAXFALL = 900f;
        public const int MAXHP = 100;      // projedeki Player.health gibi 100 üzerinden
        public const int HEART = 20;       // 1 kalp = 20 HP -> 5 kalp
        public const int BASEDMG = 20;     // bir temas = 1 kalp (DDA ile 17..23 arası değişir)
        public const float PM_SCALE = 3f;
        public const float LATE_SECONDS = 90f * 60f;
        public const float MAXD = 1.5f;    // DDA yoğunluk çarpanı üst sınırı
        public const float MIND = 0.5f;
    }

    // ------------------------------------------------------------------ rastgele (mulberry32)
    public class Rng
    {
        uint s;
        public Rng(uint seed) { s = seed; }
        public float Next()
        {
            unchecked
            {
                s += 0x6D2B79F5u;
                uint t = (s ^ (s >> 15)) * (1u | s);
                t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
                return (float)((t ^ (t >> 14)) / 4294967296.0);
            }
        }
        public int R(int a, int b) { return a + (int)Mathf.Floor(Next() * (b - a + 1)); }
    }

    // ------------------------------------------------------------------ bölüm ayarları
    public class EvCfg { public string type; public float frac; public EvCfg(string t, float f) { type = t; frac = f; } }

    public class LevelCfg
    {
        public int len;
        public int cactus, spike, star, ghost, dubjac, bottle, shade, letter, turtle, bird, tri;
        public bool prince;
        public List<EvCfg> events = new List<EvCfg>();
    }

    public static class Data
    {
        public static readonly LevelCfg[] CFG = Build();

        static LevelCfg C(int len, int cactus, int spike, int star, int tri, int ghost = 0, int dubjac = 0, int bottle = 0,
                          int shade = 0, int letter = 0, int turtle = 0, int bird = 0, bool prince = false, EvCfg ev = null)
        {
            var c = new LevelCfg { len = len, cactus = cactus, spike = spike, star = star, tri = tri, ghost = ghost, dubjac = dubjac,
                bottle = bottle, shade = shade, letter = letter, turtle = turtle, bird = bird, prince = prince };
            if (ev != null) c.events.Add(ev);
            return c;
        }

        static LevelCfg[] Build()
        {
            return new[]
            {
                C(280, 5, 3, 3, 3),
                C(320, 4, 3, 3, 3, 3, 2, 10),
                C(340, 4, 3, 3, 3, 3, 2, 8, 3, 12),
                C(380, 5, 4, 4, 4, 4, 3, 10, 4, 10),
                C(360, 4, 4, 3, 4, 3, 2, 10, 3, 8, 0, 0, false, new EvCfg("mage", .5f)),
                C(360, 4, 4, 3, 4, 3, 2, 10, 3, 8, 0, 0, false, new EvCfg("angel", .5f)),
                C(380, 3, 3, 2, 3, 2, 1, 8, 2, 6, 10, 10),
                C(380, 4, 3, 3, 3, 3, 2, 8, 3, 8, 4, 4, false, new EvCfg("nene", .18f)),
                C(400, 3, 3, 3, 3, 2, 2, 8, 2, 6, 8, 12, false, new EvCfg("angel", .45f)),
                C(420, 5, 4, 4, 4, 4, 3, 8, 4, 8, 4, 5, true, new EvCfg("dress", .45f)),
            };
        }

        public static readonly string[] TAUNT_ORDER = { "sg", "cactus", "spike", "star", "coin", "ghost", "dubjac", "bottle", "shade", "letter", "turtle", "bird" };
        public const int LETTER_COUNT = 16;
    }

    // ------------------------------------------------------------------ dünya nesneleri
    public class Body
    {
        public float x, y, w, h, vx, vy;
        public bool onGround, hitX;
        public Plat plat;
    }

    public class Ent : Body
    {
        public string type;
        public float hp, t, flash, atkT, cd = 1.2f, cast, wt, tx, rot, trig, bx, rank;
        public bool alive = true, angry, aggro, near, active, spawned, passed, cand, committed;
        public int face = -1, dir = 1;
        public float minX, maxX, baseY;
        public string state = "wait";
        public object hitBy;
    }

    public class Item { public string type; public float x, y, w, h, ph; public bool got, passed, near; public int idx; }
    public class Plat { public float x, y, w; }
    public class Spk { public int col; public float rank; public bool cand, committed, active = true; }
    public class Seg { public int a, b, row; public string kind; public bool plat; public int sp0 = -1, sp1 = -1; }
    public class Statue { public float x; public int k, row; public bool broken; }
    public class Tree { public float x; public int k; public bool far, dead; }
    public class Bush { public float x; public int k, row; }
    public class Proj { public string k; public float x, y, vx, dmg, life, t; public int pierce; public bool dead; }
    public class Orb { public float x, y, vx, vy, life, t; public bool dead; }
    public class Part { public float x, y, vx, vy, t, life; public Color col; public int sz; }
    public class Floaty { public float x, y, t; public string text; public Color color; }
    public class Slash { public float x, y, t; public int face; }

    public class Npc
    {
        public string kind;
        public float x, y, glow, born, alpha = -1f, dirx = 1f;
        public bool vis = true, poor, follow, sad, fade, floating;
    }

    public class Ev
    {
        public string type;
        public float x;
        public bool done, learn, taken;
        public Npc npc;
        public bool hasPole;
        public float poleX, poleY;
    }

    public class Lv
    {
        public int n, N, endRow;
        public LevelCfg cfg;
        public int[] g;
        public List<Plat> plats = new List<Plat>();
        public List<Spk> spikes = new List<Spk>();
        public List<Item> items = new List<Item>();
        public List<Ent> ents = new List<Ent>();
        public List<Tree> tree = new List<Tree>();
        public List<Bush> bush = new List<Bush>();
        public List<Statue> statues = new List<Statue>();
        public List<Ev> events = new List<Ev>();
        public List<Seg> segs = new List<Seg>();
        public List<Orb> orbs = new List<Orb>();
        public List<Proj> proj = new List<Proj>();
        public List<Part> parts = new List<Part>();
        public List<Floaty> floats = new List<Floaty>();
        public List<Slash> slashes = new List<Slash>();
        public float time, banner = 3.2f, hint = 9f, gateX;
        public int coinsHere;
    }

    public class PlayerState : Body
    {
        public float coy, jbuf, inv, kb, cd, atk, t, frozen, drop, safeX, learnT, blink = 2f;
        public int face = 1;
        public bool jumpHeld;
        public PlayerState() { w = 20; h = 50; onGround = true; }
    }

    public class Dlg
    {
        public string name = "";
        public List<string> pages = new List<string>();
        public int pi;
        public float shown, age;
        public int sel = -1;
        public string btn;
        public List<DlgChoice> choices;
        public Action done;
        public bool big, narr;
        public string[] portrait;     // sprite adları
        public float fps = 4f;
        public string icon;           // narr için
        public bool iconDress;
    }

    public class DlgChoice { public string label; public Action go; }

    // ------------------------------------------------------------------ bölüm üretimi
    public static class LevelGen
    {
        public static Lv Gen(int n)
        {
            var cfg = Data.CFG[n];
            var rnd = new Rng((uint)(1337 + n * 977));
            int N = cfg.len;
            var Lv0 = new Lv { n = n, cfg = cfg, N = N, g = new int[N], gateX = (N - 8) * K.T };
            var g = Lv0.g;
            for (int i = 0; i < N; i++) g[i] = K.BASE;
            int c = 0, cur = K.BASE;

            Action<int, int> flat = (len, row) => { for (int i = 0; i < len && c < N; i++) g[c++] = row; };
            Func<int, string, Seg> seg = (a, kind) => { var s = new Seg { a = a, b = c, row = cur, kind = kind }; Lv0.segs.Add(s); return s; };

            var evq = new List<KeyValuePair<string, int>>();
            foreach (var e in cfg.events) evq.Add(new KeyValuePair<string, int>(e.type, Mathf.FloorToInt(N * e.frac)));

            int a0 = c;
            flat(14, cur); seg(a0, "start");
            const int END = 22;
            while (c < N - END)
            {
                if (evq.Count > 0 && c >= evq[0].Value)
                {
                    var e = evq[0]; evq.RemoveAt(0);
                    a0 = c; flat(20, cur); seg(a0, "event");
                    Lv0.events.Add(new Ev { type = e.Key, x = (a0 + 11) * K.T });
                    continue;
                }
                float r = rnd.Next();
                if (r < .34f) { a0 = c; flat(rnd.R(10, 16), cur); seg(a0, "flat"); }
                else if (r < .46f)
                {
                    int d = (rnd.Next() < .5f ? -1 : 1) * rnd.R(1, 2);
                    int nr = Mathf.Clamp(cur + d, K.MINR, K.MAXR);
                    if (nr == cur) nr = cur > K.MINR + 1 ? cur - 1 : cur + 1;
                    cur = nr; a0 = c; flat(rnd.R(9, 13), cur); seg(a0, "flat");
                }
                else if (r < .58f)
                {
                    int len = (n < 2 || rnd.Next() < .6f) ? 2 : 3;
                    for (int i = 0; i < len; i++) g[c++] = -1;
                    a0 = c; flat(rnd.R(9, 13), cur); seg(a0, "flat");
                }
                else if (r < .84f)
                {
                    int len = rnd.R(13, 18);
                    a0 = c; flat(len, cur);
                    var s = seg(a0, "flat");
                    int pw = rnd.R(4, 6), px = a0 + rnd.R(3, len - pw - 3), high = rnd.Next() < .45f ? 3 : 2;
                    Lv0.plats.Add(new Plat { x = px * K.T, y = (cur - high) * K.T, w = pw * K.T });
                    s.plat = true;
                    if (rnd.Next() < .6f)
                    {
                        int qx = px + pw + rnd.R(1, 2);
                        if (qx + 4 < c - 1)
                        {
                            Lv0.plats.Add(new Plat { x = qx * K.T, y = (cur - high - 1) * K.T, w = 4 * K.T });
                            if (rnd.Next() < .5f && qx + 9 < c - 1) Lv0.plats.Add(new Plat { x = (qx + 5) * K.T, y = (cur - high - 2) * K.T, w = 3 * K.T });
                        }
                    }
                }
                else { a0 = c; flat(rnd.R(10, 14), cur); seg(a0, "flat"); }
            }
            a0 = c; flat(N - c, cur); seg(a0, "end");
            Lv0.endRow = cur;

            // ---- üçgen (sivri zemin) adayları: DDA ile açılıp kapanır
            int triTotal = Mathf.CeilToInt(cfg.tri * K.MAXD);
            var flatSegs = new List<Seg>();
            foreach (var s in Lv0.segs) if (s.kind == "flat" && s.b - s.a >= 11) flatSegs.Add(s);
            Shuffle(flatSegs, rnd);
            int tj = 0;
            foreach (var s in flatSegs)
            {
                if (tj >= triTotal) break;
                int sw = rnd.R(1, 2), sp = s.a + rnd.R(4, s.b - s.a - sw - 4);
                float rk = (tj + .5f) / triTotal;
                for (int i = 0; i < sw; i++) Lv0.spikes.Add(new Spk { col = sp + i, rank = rk, cand = true, active = false });
                s.sp0 = sp; s.sp1 = sp + sw;
                tj++;
            }

            // ---- yer düşmanları ve eşyalar için slotlar
            var slots = new List<KeyValuePair<int, Seg>>();
            foreach (var s in Lv0.segs)
            {
                if (s.kind == "start" || s.kind == "event" || s.kind == "end") continue;
                for (int col = s.a + 3; col < s.b - 3; col += 5)
                {
                    if (s.sp0 >= 0 && col >= s.sp0 - 3 && col <= s.sp1 + 3) continue;
                    slots.Add(new KeyValuePair<int, Seg>(col, s));
                }
            }
            for (int i = slots.Count - 1; i > 0; i--) { int j = (int)Mathf.Floor(rnd.Next() * (i + 1)); var tmp = slots[i]; slots[i] = slots[j]; slots[j] = tmp; }

            var want = new List<string>();
            AddN(want, "dubjac", Scaled(cfg.dubjac)); AddN(want, "shade", Scaled(cfg.shade)); AddN(want, "turtle", cfg.turtle);
            AddN(want, "ghost", Scaled(cfg.ghost)); AddN(want, "cactus", Scaled(cfg.cactus)); AddN(want, "spike", Scaled(cfg.spike));
            AddN(want, "bottle", cfg.bottle);
            var total = new Dictionary<string, int> { { "dubjac", Scaled(cfg.dubjac) }, { "shade", Scaled(cfg.shade) }, { "ghost", Scaled(cfg.ghost) }, { "cactus", Scaled(cfg.cactus) }, { "spike", Scaled(cfg.spike) } };
            var used = new HashSet<int>();
            var picked = new List<int>();
            var made = new Dictionary<string, int>();

            foreach (var k in want)
            {
                int si = -1;
                for (int i = 0; i < slots.Count; i++)
                {
                    if (used.Contains(i)) continue;
                    if (k != "bottle" && picked.Exists(c2 => Mathf.Abs(c2 - slots[i].Key) < 8)) continue;
                    si = i; break;
                }
                if (si < 0) continue;
                used.Add(si);
                var sl = slots[si];
                if (k != "bottle") picked.Add(sl.Key);
                int col = sl.Key, row = g[col];
                if (k == "bottle")
                {
                    Lv0.items.Add(new Item { type = "bottle", x = col * K.T + 16, y = row * K.T - 24, w = 20, h = 30 });
                    continue;
                }
                var d = Def(k);
                var e = Mk(k, col * K.T + (K.T - d.x) / 2f, row * K.T - d.y);
                e.minX = sl.Value.a * K.T + 8; e.maxX = sl.Value.b * K.T - 8; e.dir = rnd.Next() < .5f ? -1 : 1;
                e.baseY = row * K.T - d.y - (k == "ghost" ? 34 : 0);
                if (k == "ghost") e.y = e.baseY;
                if (k == "turtle") { e.minX = (col - 3) * K.T; e.maxX = (col + 4) * K.T; }
                if (total.ContainsKey(k))
                {
                    int j; made.TryGetValue(k, out j);
                    e.cand = true; e.rank = (j + .5f) / total[k]; e.alive = false; made[k] = j + 1;
                }
                Lv0.ents.Add(e);
            }

            // ---- düşen yıldızlar (aday)
            var flats = new List<Seg>();
            foreach (var s in Lv0.segs) if (s.kind == "flat" || s.kind == "end") flats.Add(s);
            int starTotal = Mathf.CeilToInt(cfg.star * K.MAXD);
            int sj = 0, guard = 0;
            while (sj < starTotal && guard++ < 400)
            {
                var s = flats[(int)Mathf.Floor(rnd.Next() * flats.Count)];
                if (s.kind == "end") continue;
                int col = rnd.R(s.a + 3, s.b - 3);
                if (s.sp0 >= 0 && col >= s.sp0 - 1 && col <= s.sp1) continue;
                var e = Mk("star", col * K.T + 5, -60);
                e.tx = col * K.T + K.T / 2f; e.cand = true; e.rank = (sj + .5f) / starTotal; e.alive = false; e.state = "wait";
                Lv0.ents.Add(e); sj++;
            }
            // ---- kuşlar
            for (int i = 0; i < cfg.bird; i++)
            {
                int col = Mathf.FloorToInt(20 + ((i + .5f) / cfg.bird) * (N - 60) + (rnd.Next() - .5f) * 8);
                var e = Mk("bird", -500, 0); e.trig = col * K.T; e.active = false;
                Lv0.ents.Add(e);
            }

            // ---- altınlar (sadece platformlarda: isteğe bağlı)
            foreach (var p in Lv0.plats)
            {
                int k = Mathf.Max(3, Mathf.FloorToInt(p.w / K.T) - 1);
                for (int i = 0; i < k; i++) Lv0.items.Add(new Item { type = "coin", x = p.x + (i + 1) * K.T - 10, y = p.y - 30, w = 20, h = 20, ph = rnd.Next() * 6f });
            }
            // ---- mektuplar
            int lc = cfg.letter, li = 0;
            var lpl = new List<Plat>(Lv0.plats);
            Shuffle(lpl, rnd);
            foreach (var p in lpl)
            {
                if (lc <= 0) break;
                Lv0.items.Add(new Item { type = "letter", x = p.x + p.w / 2 - 14, y = p.y - 26, w = 28, h = 22, idx = li++ % Data.LETTER_COUNT });
                lc--;
            }
            for (int i = 0; lc > 0 && i < slots.Count; i++)
            {
                int si = slots.Count - 1 - i;
                if (used.Contains(si)) continue;
                int col = slots[si].Key + 2;
                Lv0.items.Add(new Item { type = "letter", x = col * K.T + 2, y = g[col] * K.T - 24, w = 28, h = 22, idx = li++ % Data.LETTER_COUNT });
                lc--;
            }
            Func<string, int> have = kk => { int cnt = 0; foreach (var it in Lv0.items) if (it.type == kk) cnt++; return cnt; };
            var fl2 = Lv0.segs.FindAll(s => s.kind == "flat");
            foreach (var pair in new[] { new KeyValuePair<string, int>("letter", cfg.letter), new KeyValuePair<string, int>("bottle", cfg.bottle) })
            {
                int tries = 0;
                while (have(pair.Key) < pair.Value && tries++ < 300)
                {
                    var s = fl2[(int)Mathf.Floor(rnd.Next() * fl2.Count)];
                    int col = rnd.R(s.a + 2, s.b - 3);
                    if (s.sp0 >= 0 && col >= s.sp0 - 2 && col <= s.sp1 + 1) continue;
                    int row = g[col];
                    if (pair.Key == "letter") Lv0.items.Add(new Item { type = "letter", x = col * K.T + 2, y = row * K.T - 24, w = 28, h = 22, idx = have("letter") % Data.LETTER_COUNT });
                    else Lv0.items.Add(new Item { type = "bottle", x = col * K.T + 16, y = row * K.T - 24, w = 20, h = 30 });
                }
            }

            // ---- dekor
            for (int x = 2; x < N; x += rnd.R(5, 9))
            {
                var t = new Tree(); t.x = x * K.T + rnd.R(0, 20); t.k = rnd.R(0, 2); t.far = rnd.Next() < .5f; t.dead = rnd.Next() < .12f;
                Lv0.tree.Add(t);
            }
            for (int x = 3; x < N; x += rnd.R(6, 12))
            {
                int col = Mathf.Min(x, N - 1);
                if (g[col] >= 0) Lv0.bush.Add(new Bush { x = col * K.T, k = rnd.R(0, 2), row = g[col] });
            }
            for (int i = 1; i < N / 42; i++)
            {
                var s = flats[(int)Mathf.Floor(rnd.Next() * flats.Count)];
                if (s.kind != "flat") continue;
                int col = rnd.R(s.a + 1, s.b - 2);
                if (s.sp0 >= 0 && Mathf.Abs(col - s.sp0) < 3) continue;
                Lv0.statues.Add(new Statue { x = col * K.T + 4, k = rnd.R(1, 5), row = g[col] });
            }

            // ---- NPC / olaylar
            foreach (var ev in Lv0.events)
            {
                int col = Mathf.FloorToInt(ev.x / K.T), row = g[col];
                if (ev.type == "mage") ev.npc = new Npc { kind = "mage", x = ev.x + 90, y = row * K.T };
                if (ev.type == "nene") ev.npc = new Npc { kind = "nene", x = ev.x + 90, y = row * K.T };
                if (ev.type == "dress") { ev.hasPole = true; ev.poleX = ev.x + 60; ev.poleY = row * K.T; }
            }
            if (cfg.prince)
            {
                int col = N - 6;
                Lv0.events.Add(new Ev { type = "prince", x = col * K.T, npc = new Npc { kind = "prince", x = col * K.T, y = g[col] * K.T } });
            }
            return Lv0;
        }

        static int Scaled(int n) { return Mathf.CeilToInt(n * K.MAXD); }
        static void AddN(List<string> l, string k, int n) { for (int i = 0; i < n; i++) l.Add(k); }
        static void Shuffle<T>(List<T> l, Rng r)
        {
            for (int i = l.Count - 1; i > 0; i--) { int j = (int)Mathf.Floor(r.Next() * (i + 1)); var t = l[i]; l[i] = l[j]; l[j] = t; }
        }

        // boyut tablosu (w,h)
        public static Vector2 Def(string k)
        {
            switch (k)
            {
                case "cactus": return new Vector2(24, 42);
                case "spike": return new Vector2(34, 34);
                case "ghost": return new Vector2(34, 44);
                case "dubjac": return new Vector2(28, 54);
                case "shade": return new Vector2(32, 46);
                case "turtle": return new Vector2(60, 26);
                case "bird": return new Vector2(36, 26);
                default: return new Vector2(22, 22); // star
            }
        }
        public static float Hp(string k)
        {
            switch (k)
            {
                case "cactus": return 99; case "spike": return 2; case "ghost": return 2; case "dubjac": return 4;
                case "shade": return 3; case "turtle": return 1; case "bird": return 1; default: return 1;
            }
        }
        public static Ent Mk(string type, float x, float y)
        {
            var d = Def(type);
            return new Ent { type = type, x = x, y = y, w = d.x, h = d.y, hp = Hp(type), t = UnityEngine.Random.value * 5f };
        }
    }
}
