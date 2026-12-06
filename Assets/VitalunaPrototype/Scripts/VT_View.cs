using System.Collections.Generic;
using UnityEngine;

namespace Vitaluna
{
    public class TxtCmd { public float x, y; public string t; public int size; public Color c; public TextAnchor al; public bool bold; public float alpha = 1f; }

    /// <summary>Dünya çizimi: SpriteRenderer havuzu. Koordinatlar JS prototipindeki gibi piksel (y aşağı).</summary>
    public partial class VitalunaGame
    {
        Camera cam;
        Transform viewRoot;
        readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
        int used;
        public List<TxtCmd> texts = new List<TxtCmd>();
        public float camX, shakeX, shakeY;
        public float vScale = 1f, vOffX, vOffY;   // IMGUI sanal 960x540 -> ekran
        List<Vector3> stars;

        const int O_SKY = 0, O_STAR = 1, O_MOON = 2, O_HILL = 3, O_TREEFAR = 10, O_TREE = 12, O_TERR = 20, O_BUSH = 24, O_DECOR = 26,
                  O_ITEM = 30, O_NPC = 34, O_ENT = 40, O_PLAYER = 50, O_PROJ = 60, O_FX = 70;

        void SetupView()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera"); go.tag = "MainCamera";
                cam = go.AddComponent<Camera>(); go.AddComponent<AudioListener>();
            }
            cam.orthographic = true; cam.orthographicSize = K.H / 2f / K.T;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            cam.nearClipPlane = -20f; cam.farClipPlane = 20f;
            viewRoot = new GameObject("VitalunaView").transform;
            // letterbox cubuklari icin tam ekran siyah arka kamera
            var bgGo = new GameObject("VT_BG_Camera"); var bg = bgGo.AddComponent<Camera>();
            bg.clearFlags = CameraClearFlags.SolidColor; bg.backgroundColor = Color.black; bg.cullingMask = 0; bg.depth = cam.depth - 10; bg.orthographic = true;
            cam.depth = Mathf.Max(cam.depth, 0);
            var r = new Rng(5); stars = new List<Vector3>();
            for (int i = 0; i < 110; i++) stars.Add(new Vector3(r.Next() * K.W * 1.5f, r.Next() * 300f, r.Next() * 6f + (r.Next() < .2f ? 100f : 0f)));
        }

        readonly Dictionary<int, Sprite> tsCache = new Dictionary<int, Sprite>();
        Sprite Ts(int x, int y)
        {
            int key = x * 10000 + y; Sprite s;
            if (!tsCache.TryGetValue(key, out s)) { s = Art.Cut("tileset", x, y, 32, 32); tsCache[key] = s; }
            return s;
        }

        void ResetView() { }

        SpriteRenderer Put(Sprite s, float x, float y, int order, float sx = 1f, float sy = 1f, bool flip = false, float alpha = 1f, Color? tint = null, float rot = 0f)
        {
            SpriteRenderer sr;
            if (used < pool.Count) sr = pool[used];
            else
            {
                var go = new GameObject("s"); go.transform.SetParent(viewRoot, false);
                sr = go.AddComponent<SpriteRenderer>(); pool.Add(sr);
            }
            used++;
            sr.gameObject.SetActive(true);
            sr.sprite = s; sr.sortingOrder = order;
            sr.transform.position = new Vector3(Mathf.Round(x) / K.T, -Mathf.Round(y) / K.T, 0f);
            sr.transform.localScale = new Vector3(flip ? -sx : sx, sy, 1f);
            sr.transform.rotation = Quaternion.Euler(0, 0, rot);
            var c = tint.HasValue ? tint.Value : Color.white; c.a *= alpha;
            sr.color = c;
            return sr;
        }
        /// <summary>Çıpalı (alt-orta) çizim.</summary>
        SpriteRenderer PutA(string n, float cx, float by, int order, float scale = 1f, bool flip = false, float alpha = 1f, Color? tint = null)
        { return Put(Art.A(n), cx, by, order, scale, scale, flip, alpha, tint); }
        /// <summary>Sol-üst köşe çizim, ölçek piksel cinsinden (w,h verilirse).</summary>
        SpriteRenderer PutTL(string n, float x, float y, int order, float w = -1, float h = -1, bool flip = false, float alpha = 1f, Color? tint = null)
        {
            var s = Art.TL(n); var t = Art.Tex(n);
            return Put(s, x, y, order, w < 0 ? 1f : w / t.width, h < 0 ? 1f : h / t.height, flip, alpha, tint);
        }
        SpriteRenderer PutRect(float x, float y, float w, float h, Color c, int order)
        { return Put(Art.PixelSprite(), x, y, order, w, h, false, 1f, c); }

        public void Txt(float x, float y, string t, int size, Color c, TextAnchor al = TextAnchor.UpperLeft, bool bold = false, float alpha = 1f)
        { texts.Add(new TxtCmd { x = x, y = y, t = t, size = size, c = c, al = al, bold = bold, alpha = alpha }); }

        void FinishPool() { for (int i = used; i < pool.Count; i++) if (pool[i].gameObject.activeSelf) pool[i].gameObject.SetActive(false); }

        // ------------------------------------------------------------ kare
        void RenderFrame()
        {
            used = 0; texts.Clear();
            // 16:9 letterbox
            float sw = Screen.width, sh = Screen.height, target = 960f / 540f, asp = sw / sh;
            Rect rc;
            if (asp > target) { float w = target / asp; rc = new Rect((1 - w) / 2f, 0, w, 1); }
            else { float h = asp / target; rc = new Rect(0, (1 - h) / 2f, 1, h); }
            cam.rect = rc;
            vScale = rc.width * sw / 960f; vOffX = rc.x * sw; vOffY = rc.y * sh;

            bool world = (st == St.Play || st == St.Pause || st == St.Clear || st == St.Dead || st == St.Feedback) && L != null && P != null;
            camX = world ? CAM : 0f;
            shakeX = world && shake > 0 ? (UnityEngine.Random.value - .5f) * 8f : 0f;
            shakeY = world && shake > 0 ? (UnityEngine.Random.value - .5f) * 6f : 0f;
            cam.transform.position = new Vector3((camX + shakeX + K.W / 2f) / K.T, -(K.H / 2f + shakeY) / K.T, -10f);

            DrawSky();
            if (world) DrawWorld(); else DrawExtras();
            FinishPool();
        }

        // ------------------------------------------------------------ gökyüzü
        void DrawSky()
        {
            float cx = camX;
            Put(Art.TL("pix_sky"), cx, 0, O_SKY, K.W, K.H / 64f);
            foreach (var s in stars)
            {
                float sx = Mathf.Repeat(s.x - camX * .04f, K.W * 1.5f);
                if (sx > K.W) continue;
                float tw = .5f + .5f * Mathf.Sin(clock * 1.5f + s.z % 6f);
                int sz = s.z >= 100f ? 2 : 1;
                PutRect(cx + sx, s.y, sz, sz, new Color(1f, .96f, .85f, .4f + .6f * tw), O_STAR);
            }
            float mx = 760 - camX * .03f, my = 118;
            Put(Art.TL("pix_glow"), cx + mx - 160, my - 160, O_MOON, 2f, 2f);
            Put(Art.TL("pix_moon"), cx + mx - 60, my - 60, O_MOON + 1);
            for (int l = 0; l < 2; l++)
            {
                float par = l == 0 ? .15f : .3f;
                float off = -Mathf.Repeat(camX * par, 1024f);
                string n = l == 0 ? "pix_hill1" : "pix_hill2";
                Put(Art.TL(n), cx + off, 0, O_HILL + l);
                Put(Art.TL(n), cx + off + 1024, 0, O_HILL + l);
            }
        }

        // ------------------------------------------------------------ dünya
        void DrawWorld()
        {
            DrawTrees(); DrawTerrain(); DrawBushes(); DrawDecor(); DrawItems(); DrawNPCs(); DrawEntities(); DrawPlayer(); DrawProj(); DrawFx();
        }

        void DrawTrees()
        {
            foreach (bool far in new[] { true, false })
            {
                float par = far ? .5f : .8f;
                foreach (var t in L.tree)
                {
                    if (t.far != far) continue;
                    float px = t.x - CAM * par;                         // ekran x
                    if (px < -220 || px > K.W + 220) continue;
                    float x = CAM + px;
                    float bse = (far ? K.BASE + 1.35f : K.BASE + 1.15f) * K.T;
                    string tn = t.dead ? "agac_govde2" : "agac_govde1";
                    float sc = far ? .75f : 1f;
                    float a = far ? (t.dead ? .2f : .3f) : (t.dead ? .4f : .5f);
                    var tint = Color.Lerp(Color.white, new Color(.063f, .094f, .25f), a);
                    PutA(tn, x, bse, far ? O_TREEFAR : O_TREE, sc, false, 1f, tint);
                    if (!t.dead)
                    {
                        string cn = "agac1_" + (t.k % 3 + 1);
                        var csz = Art.Size(cn); var tsz = Art.Size(tn);
                        float ca = far ? .28f : .5f;
                        float cby = bse - sc * (tsz.y - .55f * csz.y);
                        PutA(cn, x, cby, (far ? O_TREEFAR : O_TREE) + 1, sc, false, 1f, Color.Lerp(Color.white, new Color(.063f, .094f, .25f), ca));
                    }
                }
            }
        }

        void DrawTerrain()
        {
            int T = K.T;
            int c0 = Mathf.Max(0, Mathf.FloorToInt(CAM / T) - 1), c1 = Mathf.Min(L.N - 1, Mathf.FloorToInt((CAM + K.W) / T) + 1);
            var dirtTint = new Color(.82f, .82f, .9f);
            for (int c = c0; c <= c1; c++)
            {
                int r = L.g[c]; if (r < 0) continue;
                float x = c * T;
                bool useL = c == 0 || L.g[c - 1] < 0 || L.g[c - 1] > r, useR = c == L.N - 1 || L.g[c + 1] < 0 || L.g[c + 1] > r;
                PutTL(useL ? "platform1" : useR ? "platform3" : "platform2", x, r * T - 2, O_TERR + 1);
                int k = 0;
                for (float y = r * T + 30; y < K.H + 32; y += 32, k++)
                    Put(((c + k) & 1) != 0 ? Ts(224, 0) : Ts(256, 0), x, y, O_TERR, 1f, 1f, false, 1f, dirtTint);
            }
            foreach (var p in L.plats)
            {
                if (p.x + p.w < CAM - 10 || p.x > CAM + K.W + 10) continue;
                int n = Mathf.RoundToInt(p.w / T);
                for (int i = 0; i < n; i++)
                    Put(i == 0 ? Ts(224, 64) : i == n - 1 ? Ts(288, 64) : Ts(256, 64), p.x + i * T, p.y, O_TERR + 2);
            }
            foreach (var s in L.spikes)
            {
                if (!s.active) continue;
                float x = s.col * T;
                if (x < CAM - 40 || x > CAM + K.W + 40) continue;
                PutTL("spike", x, L.g[s.col] * T - T + 1, O_TERR + 3);
            }
        }

        void DrawBushes()
        {
            foreach (var b in L.bush)
            {
                if (b.x < CAM - 120 || b.x > CAM + K.W + 120) continue;
                PutA("agac2_" + (b.k + 1), b.x, b.row * K.T + 4, O_BUSH, 1f, false, 1f, Color.Lerp(Color.white, new Color(.063f, .094f, .25f), .12f));
            }
        }

        void DrawDecor()
        {
            foreach (var s in L.statues)
            {
                if (s.x < CAM - 80 || s.x > CAM + K.W + 80) continue;
                PutA(s.broken ? "statue_broken" : "statue" + s.k, s.x + 20, s.row * K.T + 2, O_DECOR);
            }
            foreach (var ev in L.events)
            {
                if (!ev.hasPole) continue;
                float px = ev.poleX, py = ev.poleY, x2 = px + K.T * 5;
                if (x2 < CAM - 40 || px > CAM + K.W + 40) continue;
                for (int i = 0; i < 3; i++)
                {
                    Put(Ts(64, 32 + i * 32), px, py - 96 + i * K.T, O_DECOR);
                    Put(Ts(96, 32 + i * 32), x2, py - 96 + i * K.T, O_DECOR);
                }
                PutRect(px + 14, py - 80, x2 - px, 2, HC("#d8c9a0"), O_DECOR + 1);
                Color[] cols = { HC("#c43a6a"), HC("#3a7ad0"), HC("#e0a838"), HC("#8b4fc0") };
                for (int i = 0; i < 4; i++)
                {
                    if (ev.taken && i == 1) continue;
                    float dx = px + 30 + i * 30, dy = py - 72 + Mathf.Sin(clock * 1.6f + i) * 1.5f;
                    PutRect(dx - 2, dy, 20, 38, cols[i], O_DECOR + 1);
                    PutRect(dx - 1, dy - 2, 18, 3, new Color(1, 1, 1, .2f), O_DECOR + 2);
                }
            }
            if (!L.cfg.prince)
            {
                float gx = L.gateX, gy = L.endRow * K.T;
                if (gx > CAM - 200 && gx < CAM + K.W + 100)
                {
                    float pulse = .65f + .35f * Mathf.Sin(clock * 2.5f);
                    Put(Art.TL("pix_gate"), gx, gy - 98, O_DECOR, 1f, 1f, false, pulse);
                    Put(Ts(192, 96), gx, gy - 64, O_DECOR + 1, 2f, 2f);
                    Put(Ts(224, 96), gx + 64, gy - 64, O_DECOR + 1, 2f, 2f);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = clock * 1.2f + i, rx = gx + 64 + Mathf.Cos(a * 1.3f) * 22, ry = gy - 30 + Mathf.Sin(a) * 24;
                        PutRect(rx, ry, 2, 2, new Color(1f, .94f, .67f, .8f), O_DECOR + 2);
                    }
                }
            }
        }

        public void UpdNene(Npc n, float dt)
        {
            float pc = P.x + P.w / 2f, tx = pc - P.face * 52, dx = tx - n.x;
            n.dirx = Sg(dx) == 0 ? 1 : Sg(dx);
            float stp = 3.2f * 60f * dt;
            if (Mathf.Abs(dx) > 400) n.x = tx; else n.x += Mathf.Clamp(dx, -stp, stp);
            int r = RowAt(n.x); if (r >= 0) n.y = r * K.T;
        }

        void Bubble(float x, float y, string t)
        {
            float w = t.Length * 8 + 16;
            PutRect(x - w / 2, y - 18, w, 24, HC("#f4e6bd"), O_FX + 5);
            PutRect(x - w / 2, y - 18, w, 2, HC("#4a2c14"), O_FX + 6);
            PutRect(x - w / 2, y + 4, w, 2, HC("#4a2c14"), O_FX + 6);
            Txt(x - CAM, y - 17, t, 15, HC("#4a2c14"), TextAnchor.UpperCenter);
        }

        void DrawNPCs()
        {
            float pc = P.x + P.w / 2f;
            foreach (var ev in L.events)
            {
                var n = ev.npc; if (n == null || !n.vis) continue;
                if (n.x < CAM - 100 || n.x > CAM + K.W + 100) continue;
                string[] fr = Fr(n.kind == "mage" && n.poor ? "mage" : n.kind);
                string img; float t = clock * (n.kind == "nene" ? 3f : 4f);
                if (n.kind == "mage" && n.poor) img = "mage_poor"; else img = fr[Mathf.FloorToInt(t) % fr.Length];
                bool flip = false; float y = n.y, x = n.x, alpha = 1f;
                if (n.kind == "melek" || n.kind == "azrail")
                {
                    y = n.y - 34 + Mathf.Sin(clock * 2f) * 5f;
                    if (n.born < .5f) alpha = n.born * 2f;
                    if (n.alpha >= 0f) alpha = Mathf.Max(0f, n.alpha);
                }
                if (n.kind == "prince") flip = pc > n.x;
                if (n.kind == "nene") flip = n.follow ? n.dirx < 0 : pc < n.x;
                if (n.glow > 0)
                    PutRect(P.x + P.w / 2 - 36, P.y + 24 - 36, 72, 72, new Color(.75f, .47f, 1f, .25f + .15f * Mathf.Sin(clock * 9f)), O_NPC - 1);
                PutA(img, x, y, O_NPC, n.kind == "prince" ? 1.1f : 1.05f, flip, alpha);
                if (n.kind == "nene" && n.follow && Mathf.FloorToInt(clock / 9f) % 2 == 0 && (clock % 9f) < 2.5f) Bubble(x, y - 70, Loc.T("hud.slowly"));
                if (n.kind == "prince") Bubble(x, y - 84, Loc.T("pr.bubble"));
            }
        }

        void DrawEntities()
        {
            foreach (var e in L.ents)
            {
                if (!e.alive) continue;
                if (e.type == "bird" && !e.active) continue;
                if (e.x < CAM - 200 || e.x > CAM + K.W + 200) continue;
                float cx = e.x + e.w / 2f, by = e.y + e.h;
                Color? tint = e.flash > 0 ? new Color(1f, .45f, .45f) : (Color?)null;
                switch (e.type)
                {
                    case "cactus": PutA("kaktus_idle" + (1 + Mathf.FloorToInt(e.t * 1.6f) % 2), cx, by + 1, O_ENT, .85f, false, 1f, tint); break;
                    case "spike":
                        {
                            float bob = 1f + Mathf.Sin(e.t * 8f) * .04f;
                            var sr = PutA(e.angry ? "spike_angry" : "spike_idle", cx, by + 2, O_ENT, .72f, e.face > 0, 1f, tint);
                            sr.transform.localScale = new Vector3(sr.transform.localScale.x, .72f * bob, 1f);
                            break;
                        }
                    case "ghost": PutA("ghost_idle", cx, by + 4, O_ENT, .95f, e.face > 0, .92f, tint); break;
                    case "dubjac":
                        {
                            string im;
                            if (!e.aggro) im = "dubjac_idle" + (1 + Mathf.FloorToInt(e.t * 2f) % 2);
                            else if (e.near) im = "dubjac_hit" + (1 + Mathf.FloorToInt(e.atkT * 6f) % 3);
                            else im = "dubjac_run" + (2 + Mathf.FloorToInt(e.t * 7f) % 2);
                            PutA(im, cx, by + 1, O_ENT, .95f, e.face < 0, 1f, tint); break;
                        }
                    case "shade": PutA("mysterious_idle" + (1 + Mathf.FloorToInt(e.t * 3f) % 4), cx, by + 2, O_ENT, 1f, e.face < 0, 1f, tint); break;
                    case "turtle": PutA(Mathf.FloorToInt(e.t * 2f) % 2 != 0 ? "turtle_walk1" : "turtle_walk2", cx, by + 3, O_ENT, .55f, e.face > 0, 1f, tint); break;
                    case "bird": PutA("luna_fly" + (1 + Mathf.FloorToInt(e.t * 7f) % 3), cx, by + 8, O_ENT, .8f, e.vx > 0, 1f, tint); break;
                    case "star":
                        {
                            if (e.state == "warn")
                            {
                                float gy = RowAt(e.tx) * K.T; float a = .4f + .4f * Mathf.Sin(clock * 24f);
                                Put(Art.TL("pix_shadow"), e.tx - 16, gy - 8, O_ENT, 1f, .35f, false, a);
                                Txt(e.tx - CAM, gy - 34, "!", 20, HC("#ff6a6a"), TextAnchor.UpperCenter, true);
                            }
                            else if (e.state == "fall")
                            {
                                Put(Art.Center("enemy"), cx, e.y + e.h / 2f, O_ENT, .8f, .8f, false, 1f, null, -e.rot * Mathf.Rad2Deg);
                                PutRect(cx - 3, e.y - 44, 6, 40, new Color(1f, .35f, .35f, .25f), O_ENT - 1);
                            }
                            break;
                        }
                }
            }
        }

        void DrawItems()
        {
            foreach (var it in L.items)
            {
                if (it.got || it.x < CAM - 60 || it.x > CAM + K.W + 60) continue;
                if (it.type == "coin") { int f = Mathf.FloorToInt(clock * 9f + it.ph) % 5; PutA("coin_" + (f + 1), it.x + 10, it.y + 22, O_ITEM, .8f); }
                else if (it.type == "bottle") { float b = Mathf.Sin(clock * 3f + it.x) * 2f; PutTL("pix_bottle", it.x, it.y + b, O_ITEM, 20, 34); }
                else if (it.type == "letter")
                {
                    float b = Mathf.Sin(clock * 3f + it.x) * 2f; PutTL("pix_letter", it.x, it.y + b, O_ITEM, 28, 21);
                    if (it.near) Bubble(it.x + 14, it.y - 10, Loc.T("hud.press_e"));
                }
            }
        }

        void DrawPlayer()
        {
            if (P.inv > 0 && P.inv < 2 && Mathf.FloorToInt(clock * 16f) % 2 == 1 && st == St.Play) return;
            string[] nm = { "idle1", "idle2", "blink", "run1", "run2", "jump", "fall" };
            Func_Name f = k => { string b = "player_" + k; return G.dress ? Art.Dress(b) : b; };
            string im;
            if (!P.onGround) im = f(P.vy < 0 ? "jump" : "fall");
            else if (Mathf.Abs(P.vx) > 20)
            {
                int fr = Mathf.FloorToInt(P.t * ((Down(UnityEngine.InputSystem.Key.LeftShift) || Down(UnityEngine.InputSystem.Key.RightShift)) ? 14f : 9f)) % 2;
                im = f(fr != 0 ? "run2" : "run1");
            }
            else
            {
                P.blink -= Time.deltaTime;
                if (P.blink < 0 && P.blink > -.14f) im = f("blink");
                else { if (P.blink < -.14f) P.blink = 1.5f + UnityEngine.Random.value * 3f; im = f(Mathf.FloorToInt(P.t * 1.6f) % 2 != 0 ? "idle2" : "idle1"); }
            }
            PutA(im, P.x + P.w / 2f, P.y + P.h + 2, O_PLAYER, .95f, P.face < 0);
        }
        delegate string Func_Name(string k);

        void DrawProj()
        {
            foreach (var p in L.proj)
            {
                if (p.k == "arrow") PutTL("pix_arrow", p.vx > 0 ? p.x - 9 : p.x + 9, p.y - 3, O_PROJ, -1, -1, p.vx < 0);
                else PutTL("pix_orb_player", p.x - 14, p.y - 14, O_PROJ);
            }
            foreach (var o in L.orbs) PutTL("pix_orb_enemy", o.x - 12, o.y - 12, O_PROJ);
            foreach (var s in L.slashes)
            {
                float a = 1f - s.t / .15f;
                PutTL("pix_slash", s.face > 0 ? s.x + 8 : s.x - 8, s.y - 38, O_PROJ + 1, -1, -1, s.face < 0, a);
            }
        }

        void DrawFx()
        {
            foreach (var p in L.parts)
            {
                var c = p.col; c.a = 1f - p.t / p.life;
                PutRect(p.x, p.y, p.sz, p.sz, c, O_FX);
            }
            foreach (var f in L.floats)
                Txt(f.x - CAM, f.y - 12, f.text, 15, f.color, TextAnchor.UpperCenter, true, Mathf.Min(1f, (1.6f - f.t) * 2f));
        }

        // ------------------------------------------------------------ dünya dışı ekranlar için ek çizimler
        void DrawExtras()
        {
            if (st == St.Title)
            {
                for (int x = 0; x < K.W; x += 32)
                {
                    PutTL("platform2", x, 468, O_TERR);
                    Put((x / 32 & 1) != 0 ? Ts(224, 0) : Ts(256, 0), x, 498, O_TERR - 1);
                }
                PutA("player_idle" + (1 + Mathf.FloorToInt(clock * 1.6f) % 2), 170, 478, O_PLAYER, 1.5f);
                PutA("prince_idle" + (1 + Mathf.FloorToInt(clock * 4f) % 4), 790, 478, O_PLAYER, 1.6f, true);
                PutA("kaktus_idle" + (1 + Mathf.FloorToInt(clock * 1.6f) % 2), 480, 478, O_PLAYER, 1.1f);
                PutA("turtle_idle", K.W - 120, 110, O_PLAYER, 1f, true);
            }
            else if (st == St.End)
            {
                string k = G.endKind;
                if (k == "wed")
                {
                    for (int x = 0; x < K.W; x += 32) PutTL("platform2", x, 438, O_TERR);
                    PutRect(0, 440, K.W, 100, HC("#1a1f3f"), O_TERR - 1);
                    PutA(G.dress ? Art.Dress("player_idle1") : "player_idle1", 200, 470, O_PLAYER, 2.6f);
                    PutA("prince_idle1", 330, 470, O_PLAYER, 2.6f, true);
                    for (int i = 0; i < 14; i++)
                    {
                        float a = clock * .8f + i * .9f, hx = 480 + Mathf.Sin(a * 1.3f + i) * 180, hy = 380 - ((clock * 40 + i * 50) % 260);
                        PutTL("pix_heart_full", hx, hy, O_FX, -1, -1, false, .8f);
                    }
                }
            }
        }
    }
}
