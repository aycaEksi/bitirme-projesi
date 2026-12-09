using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vitaluna
{
    /// <summary>Menüler, HUD ve diyaloglar (IMGUI, sanal 960x540 koordinatları).</summary>
    public partial class VitalunaGame
    {
        readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();
        readonly List<Action> pending = new List<Action>();
        Texture2D gradTex;
        public char runMode = 'A';

        static readonly Color INK = new Color(.231f, .133f, .063f), RED = new Color(.478f, .122f, .071f), CREAM = new Color(.945f, .902f, .784f);

        GUIStyle Sty(int size, bool bold, TextAnchor al)
        {
            string key = size + "_" + bold + "_" + al;
            GUIStyle s;
            if (styles.TryGetValue(key, out s)) return s;
            s = new GUIStyle(GUI.skin.label);
            s.fontSize = size; s.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; s.alignment = al; s.wordWrap = false; s.clipping = TextClipping.Overflow;
            s.normal.textColor = Color.white; s.padding = new RectOffset(0, 0, 0, 0); s.margin = new RectOffset(0, 0, 0, 0);
            styles[key] = s;
            return s;
        }

        /// <summary>y = yazı tabanı (JS'deki gibi). Hizalama sola/ortaya/sağa.</summary>
        void Tx(string t, float x, float baseY, int size, Color c, TextAnchor al = TextAnchor.UpperLeft, bool bold = false, float alpha = 1f, bool shadow = false, Color? sc = null)
        {
            var st0 = Sty(size, bold, al);
            float top = baseY - size * .82f;
            Rect r;
            if (al == TextAnchor.UpperCenter) r = new Rect(x - 600, top, 1200, size * 2f);
            else if (al == TextAnchor.UpperRight) r = new Rect(x - 1200, top, 1200, size * 2f);
            else r = new Rect(x, top, 1200, size * 2f);
            if (shadow)
            {
                var s2 = sc.HasValue ? sc.Value : new Color(0, 0, 0, .65f); s2.a *= alpha;
                GUI.contentColor = s2; GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, st0);
            }
            c.a *= alpha; GUI.contentColor = c; GUI.Label(r, t, st0); GUI.contentColor = Color.white;
        }

        void Box(float x, float y, float w, float h, Color c)
        {
            GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture); GUI.color = Color.white;
        }

        void Part(string tex, float sx, float sy, float sw, float sh, Rect dest)
        {
            var t = Art.Tex(tex);
            GUI.DrawTextureWithTexCoords(dest, t, new Rect(sx / t.width, 1f - (sy + sh) / t.height, sw / t.width, sh / t.height));
        }

        void Panel(float x, float y, float w, float h)
        {
            string m = "menu_bg";
            Part(m, 60, 56, 130, 88, new Rect(x + 10, y + 10, w - 20, h - 20));
            Part(m, 60, 0, 10, 52, new Rect(x + 56, y, w - 112, 52)); Part(m, 60, 148, 10, 52, new Rect(x + 56, y + h - 52, w - 112, 52));
            Part(m, 0, 56, 12, 88, new Rect(x, y + 52, 12, h - 104)); Part(m, 238, 56, 12, 88, new Rect(x + w - 12, y + 52, 12, h - 104));
            Part(m, 0, 0, 56, 52, new Rect(x, y, 56, 52)); Part(m, 194, 0, 56, 52, new Rect(x + w - 56, y, 56, 52));
            Part(m, 0, 148, 56, 52, new Rect(x, y + h - 52, 56, 52)); Part(m, 194, 148, 56, 52, new Rect(x + w - 56, y + h - 52, 56, 52));
            if (w >= 260) { Part(m, 72, 0, 106, 30, new Rect(x + w / 2 - 53, y + 3, 106, 30)); Part(m, 72, 170, 106, 30, new Rect(x + w / 2 - 53, y + h - 33, 106, 30)); }
        }

        void Nine(string tex, float x, float y, float w, float h, float sb = 10, float db = 14)
        {
            var t = Art.Tex(tex); float iw = t.width, ih = t.height;
            float[] sx = { 0, sb, iw - sb, iw }, sy = { 0, sb, ih - sb, ih }, dx = { x, x + db, x + w - db, x + w }, dy = { y, y + db, y + h - db, y + h };
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                    Part(tex, sx[i], sy[j], sx[i + 1] - sx[i], sy[j + 1] - sy[j], new Rect(dx[i], dy[j], dx[i + 1] - dx[i], dy[j + 1] - dy[j]));
        }

        void Btn(string label, float x, float y, float w, float h, int kind, Action cb, int size = 20, bool sel = false)
        {
            var r = new Rect(x, y, w, h);
            var e = Event.current;
            bool hov = r.Contains(e.mousePosition);
            Nine("btn" + kind + ((hov || sel) ? "_hover" : ""), x, y, w, h);
            Tx(label, x + w / 2, y + h / 2 + size * .33f, size, new Color(1f, .97f, .886f), TextAnchor.UpperCenter, true, 1f, true, new Color(.29f, .165f, .04f, 1f));
            if (hov && e.type == EventType.MouseDown && e.button == 0) { e.Use(); pending.Add(cb); }
        }

        void GSpr(string n, float cx, float by, float scale, bool flip = false, float alpha = 1f)
        {
            var a = Art.Anch(n); var t = Art.Tex(n);
            float w = t.width * scale, h = t.height * scale;
            float x = flip ? cx - (w - a.x * scale) : cx - a.x * scale, y = by - a.y * scale;
            GUI.color = new Color(1, 1, 1, alpha);
            GUI.DrawTextureWithTexCoords(new Rect(x, y, w, h), t, flip ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1));
            GUI.color = Color.white;
        }

        List<string> Wrap(string text, float maxW, int size)
        {
            var st0 = Sty(size, false, TextAnchor.UpperLeft);
            var outl = new List<string>();
            foreach (var para in text.Split('\n'))
            {
                string line = "";
                foreach (var w in para.Split(' '))
                {
                    string t = line.Length > 0 ? line + " " + w : w;
                    if (st0.CalcSize(new GUIContent(t)).x > maxW && line.Length > 0) { outl.Add(line); line = w; } else line = t;
                }
                outl.Add(line);
            }
            return outl;
        }

        // ------------------------------------------------------------ OnGUI
        void OnGUI()
        {
            if (!Art.Ready || cam == null) return;
            GUI.matrix = Matrix4x4.TRS(new Vector3(vOffX, vOffY, 0), Quaternion.identity, new Vector3(vScale, vScale, 1f));
            GUI.depth = 0;
            var e = Event.current;
            bool repaint = e.type == EventType.Repaint;

            if (repaint) foreach (var t in texts) Tx(t.t, t.x, t.y + t.size * .82f, t.size, t.c, t.al, t.bold, t.alpha, true);

            bool world = (st == St.Play || st == St.Pause || st == St.Clear || st == St.Dead || st == St.Feedback) && L != null;
            if (world) DrawHUD();
            if (st == St.Play && L != null) DrawBanner();

            switch (st)
            {
                case St.Consent: DrawConsent(); break;
                case St.Title: DrawTitle(); break;
                case St.Levels: DrawLevels(); break;
                case St.Controls: DrawControls(); break;
                case St.Intro: DrawDialog(); break;
                case St.Play: DrawDialog(); break;
                case St.Pause: DrawPause(); break;
                case St.Clear: DrawClear(); break;
                case St.Feedback: DrawFeedback(); break;
                case St.Dead: DrawDead(); break;
                case St.End: DrawEnd(); break;
            }
            if (showDebug) DrawDebug();

            if (e.type == EventType.MouseDown || e.type == EventType.Used)
            {
                if (dlg != null && (st == St.Play || st == St.Intro) && e.type == EventType.MouseDown && pending.Count == 0 && dlg.choices == null) { e.Use(); AdvanceDlg(); }
                if (pending.Count > 0) { var list = new List<Action>(pending); pending.Clear(); foreach (var a in list) a(); }
            }
        }

        // ------------------------------------------------------------ ekranlar
        void DrawConsent()
        {
            Box(0, 0, 960, 540, new Color(.016f, .016f, .06f, .55f));
            Panel(90, 40, 780, 460);
            Tx(Loc.T("consent.title"), 480, 105, 32, RED, TextAnchor.UpperCenter, true);
            float y = 140; foreach (var ln in Wrap(Loc.T("consent.body"), 660, 17)) { Tx(ln, 150, y + 14, 17, INK); y += 22; }
            Btn(Loc.T("btn.agree"), 480 - 110, 420, 220, 50, 1, () => { PlayerPrefs.SetInt("vt_consent", 1); PlayerPrefs.Save(); st = St.Title; }, 21);
            Btn(Loc.T("btn.lang"), 760, 56, 90, 30, 3, () => { Loc.Set(Loc.Lang == 1 ? 0 : 1); }, 14);
        }

        void DrawTitle()
        {
            Box(0, 0, 960, 540, new Color(0, 0, 0, .12f));
            Tx("VITALUNA", 480, 150, 92, new Color(1f, .914f, .659f), TextAnchor.UpperCenter, true, 1f, true, new Color(.227f, .102f, .039f, 1f));
            Tx(Loc.T("title.sub"), 480, 186, 20, new Color(.79f, .776f, .91f), TextAnchor.UpperCenter);
            // mod seçimi
            Tx(Loc.T("mode.label") + ":", 300, 244, 22, new Color(.94f, .85f, .66f), TextAnchor.UpperRight, true);
            Btn(Loc.T("mode.A"), 312, 214, 150, 42, 2, () => { runMode = 'A'; PlayerPrefs.SetString("vt_mode", "A"); }, 20, runMode == 'A');
            Btn(Loc.T("mode.B"), 472, 214, 150, 42, 4, () => { runMode = 'B'; PlayerPrefs.SetString("vt_mode", "B"); }, 20, runMode == 'B');
            Tx(Loc.T("title.hint"), 480, 280, 14, new Color(.79f, .776f, .91f), TextAnchor.UpperCenter);
            float bx = 480 - 110;
            Btn(Loc.T("btn.new"), bx, 296, 220, 50, 1, () => { StartRun(runMode, 0, true); }, 22);
            Btn(Loc.T("btn.levels"), bx, 352, 220, 50, 2, () => { st = St.Levels; }, 22);
            Btn(Loc.T("btn.controls"), bx, 408, 220, 50, 3, () => { st = St.Controls; }, 22);
            Btn(Loc.T("btn.lang"), 960 - 210, 14, 196, 38, 3, () => { Loc.Set(Loc.Lang == 1 ? 0 : 1); }, 16);
            Tx(Loc.T("code.label") + ": " + dda.Participant, 14, 530, 15, new Color(.9f, .9f, 1f));
            Tx(dda.Online ? Loc.T("net.ok") : Loc.T("net.offline") + (dda.Pending > 0 ? " (" + dda.Pending + ")" : ""), 946, 530, 13, new Color(.6f, .63f, .8f), TextAnchor.UpperRight);
        }

        void DrawLevels()
        {
            Box(0, 0, 960, 540, new Color(.016f, .016f, .06f, .5f));
            Tx(Loc.T("btn.levels") + "  -  " + Loc.T("mode." + runMode), 480, 80, 40, new Color(1f, .914f, .659f), TextAnchor.UpperCenter, true, 1f, true);
            for (int i = 0; i < 10; i++)
            {
                int col = i % 5, row = i / 5; float x = 60 + col * 172, y = 130 + row * 150; int idx = i;
                Btn((i + 1).ToString(), x, y, 150, 60, (i % 4) + 1, () => { StartRun(runMode, idx, false); }, 30);
                Tx(Loc.T("lv." + i), x + 75, y + 86, 15, CREAM, TextAnchor.UpperCenter);
            }
            Btn(Loc.T("btn.back"), 480 - 75, 440, 150, 48, 3, () => { st = St.Title; }, 20);
        }

        void DrawControls()
        {
            Box(0, 0, 960, 540, new Color(.016f, .016f, .06f, .5f));
            Panel(110, 50, 740, 430);
            Tx(Loc.T("controls.title"), 480, 112, 34, RED, TextAnchor.UpperCenter, true);
            for (int i = 1; i <= 8; i++)
            {
                Tx(Loc.T("controls.r" + i + "a"), 170, 160 + (i - 1) * 30 + 6, 19, RED, TextAnchor.UpperLeft, true);
                Tx(Loc.T("controls.r" + i + "b"), 400, 160 + (i - 1) * 30 + 6, 19, INK);
            }
            Tx(Loc.T("controls.tip"), 480, 442, 15, new Color(.353f, .227f, .11f), TextAnchor.UpperCenter);
            Btn(Loc.T("btn.back"), 480 - 75, 420 - 8, 150, 40, 3, () => { st = St.Title; }, 18);
        }

        void DrawPause()
        {
            Box(0, 0, 960, 540, new Color(.016f, .016f, .06f, .6f));
            Panel(300, 110, 360, 320);
            Tx(Loc.T("pause.title"), 480, 170, 34, RED, TextAnchor.UpperCenter, true);
            Btn(Loc.T("btn.resume"), 380, 196, 200, 46, 1, () => { st = St.Play; }, 20);
            Btn(Loc.T("btn.restart"), 380, 252, 200, 46, 2, () => { dda.LogLevelEnd(false, "restart", null, PmDict()); RestoreSnapshot(); StartLevel(G.lvl); }, 17);
            Btn(Sfx.Muted ? Loc.T("btn.soundoff") : Loc.T("btn.soundon"), 380, 308, 200, 46, 4, () => { Sfx.Muted = !Sfx.Muted; }, 20);
            Btn(Loc.T("btn.menu"), 380, 364, 200, 46, 3, () => { dda.LogLevelEnd(false, "quit", null, PmDict()); st = St.Title; }, 20);
        }

        void DrawDead()
        {
            Box(0, 0, 960, 540, new Color(.08f, .016f, .03f, .8f));
            Tx(Loc.T("dead.title"), 480, 330, 56, CREAM, TextAnchor.UpperCenter, true, 1f, true);
            Tx(Loc.T("dead.sub"), 480, 364, 18, new Color(.79f, .72f, .72f), TextAnchor.UpperCenter);
            Btn(Loc.T("btn.again"), 480 - 110, 394, 220, 54, 1, () => { RestoreSnapshot(); StartLevel(G.lvl); }, 22);
            // kırık kalp
            for (int s = -1; s <= 1; s += 2)
                GSpr("pix_heart_full", 480 + s * 22, 200 + (s > 0 ? 6 : 0), 3.2f);
        }

        void DrawClear()
        {
            Box(0, 0, 960, 540, new Color(.016f, .016f, .06f, .55f));
            Panel(240, 90, 480, 340);
            Tx(Loc.F("clear.title", G.lvl + 1), 480, 160, 30, RED, TextAnchor.UpperCenter, true);
            Tx(Loc.T("lv." + G.lvl), 480, 190, 20, new Color(.353f, .227f, .11f), TextAnchor.UpperCenter);
            string[] lab = { Loc.T("clear.coins"), Loc.T("clear.kills"), Loc.T("clear.spared"), Loc.T("clear.letters"), "pM" };
            string[] val = { G.coins.ToString(), G.kills.ToString(), G.spared.ToString(), G.letters.ToString(), Mathf.RoundToInt(PM() * 100).ToString() };
            for (int i = 0; i < 5; i++) { Tx(lab[i], 330, 226 + i * 26 + 14, 20, INK); Tx(val[i], 630, 226 + i * 26 + 14, 20, INK, TextAnchor.UpperRight, true); }
            Btn(Loc.T("btn.continue"), 480 - 100, 360, 200, 46, 1, () => { st = St.Feedback; }, 20);
        }

        void DrawFeedback()
        {
            Box(0, 0, 960, 540, new Color(.016f, .016f, .06f, .6f));
            Panel(230, 100, 500, 330);
            Tx(Loc.T("fb.title"), 480, 160, 26, RED, TextAnchor.UpperCenter, true);
            Tx(Loc.T("fb.sub"), 480, 188, 14, new Color(.353f, .227f, .11f), TextAnchor.UpperCenter);
            Btn(Loc.T("fb.easy"), 380, 208, 200, 48, 2, () => FinishFeedback("easy"), 20);
            Btn(Loc.T("fb.same"), 380, 264, 200, 48, 1, () => FinishFeedback("balanced"), 20);
            Btn(Loc.T("fb.hard"), 380, 320, 200, 48, 3, () => FinishFeedback("hard"), 20);
            Btn(Loc.T("btn.skip"), 410, 376, 140, 34, 4, () => FinishFeedback(null), 15);
        }

        void FinishFeedback(string label)
        {
            if (label != null) dda.Feedback(label);
            dda.LogLevelEnd(true, "clear", label, PmDict());
            if (G.lvl < 9) StartLevel(G.lvl + 1); else st = St.Title;
        }

        void DrawEnd()
        {
            string k = G.endKind;
            if (k == "wed")
            {
                Tx(Loc.T("end.wed"), 480, 100, 50, new Color(1f, .914f, .659f), TextAnchor.UpperCenter, true, 1f, true);
                Tx(Loc.T("end.wedsub"), 480, 138, 20, CREAM, TextAnchor.UpperCenter);
                if (dda.On)   // Mod B: evlilik sonrası hükümdarlık özeti (dil modeli / yedek metin)
                {
                    Box(30, 176, 490, 190, new Color(.024f, .03f, .1f, .62f));
                    float wy = 184; foreach (var l in Wrap(G.endWait ? Loc.T("end.wait") : G.endTxt, 462, 17)) { Tx(l, 44, wy + 14, 17, CREAM); wy += 24; }
                }
            }
            else
            {
                Box(0, 0, 960, 540, new Color(.016f, .016f, .06f, .55f));
                Tx(Loc.T("end." + k), 480, 90, 42, new Color(1f, .914f, .659f), TextAnchor.UpperCenter, true, 1f, true);
                if (dda.On) { float y2 = 136; foreach (var l in Wrap(G.endWait ? Loc.T("end.wait") : G.endTxt, 780, 19)) { Tx(l, 480, y2 + 14, 19, CREAM, TextAnchor.UpperCenter); y2 += 25; } }
                else { float yy = 140; foreach (var l in Wrap(G.endTxt, 700, 21)) { Tx(l, 480, yy + 14, 21, CREAM, TextAnchor.UpperCenter); yy += 28; } }
            }
            float y = k == "wed" ? 190 : 290, cx = k == "wed" ? 710 : 480;
            Box(cx - 190, y, 380, 150, new Color(.024f, .03f, .1f, .7f));
            string[] lab = { "pM", Loc.T("clear.coins"), Loc.T("end.kills"), Loc.T("clear.letters"), Loc.T("end.time") };
            string[] val = { Mathf.RoundToInt(PM() * 100).ToString(), G.coins.ToString(), G.kills + " / " + G.spared, G.letters.ToString(), Mathf.FloorToInt(G.time / 60f) + " " + Loc.T("end.min") };
            for (int i = 0; i < 5; i++) { Tx(lab[i], cx - 160, y + 34 + i * 26, 18, new Color(.81f, .83f, .94f)); Tx(val[i], cx + 160, y + 34 + i * 26, 18, Color.white, TextAnchor.UpperRight, true); }
            Btn(Loc.T("btn.playagain"), cx - 100, y + 166, 200, 48, 1, () => { st = St.Title; }, 20);
        }

        void DrawBanner()
        {
            if (L.banner > 0)
            {
                float a = Mathf.Min(1f, L.banner) * Mathf.Min(1f, (3.2f - L.banner) * 3f);
                Tx(Loc.F("hud.banner", G.lvl + 1), 480, 200, 52, new Color(1f, .914f, .659f), TextAnchor.UpperCenter, true, a, true);
                Tx(Loc.T("lv." + G.lvl), 480, 244, 28, CREAM, TextAnchor.UpperCenter, false, a, true);
            }
        }

        // ------------------------------------------------------------ HUD
        void DrawHUD()
        {
            Box(0, 0, 960, 54, new Color(.024f, .03f, .1f, .72f)); Box(0, 54, 960, 2, new Color(.91f, .7f, .29f, .33f));
            Tx(Loc.T("hud.hp"), 14, 32, 16, new Color(.94f, .85f, .66f), TextAnchor.UpperLeft, true);
            float xo = Loc.Lang == 1 ? 8f : 0f;
            for (int i = 0; i < 5; i++)
            {
                string h = G.hp >= (i + 1) * K.HEART - 1 ? "pix_heart_full" : G.hp >= i * K.HEART + K.HEART / 2 ? "pix_heart_half" : "pix_heart_empty";
                var t = Art.Tex(h); GUI.DrawTexture(new Rect(46 + xo + i * 26, 16, 21, 18), t);
            }
            float bx = 212 + xo, by = 18, bw = 250, bh = 16;
            Tx("pM", bx - 30, 32, 16, new Color(.94f, .85f, .66f), TextAnchor.UpperLeft, true);
            if (gradTex == null)
            {
                gradTex = new Texture2D(250, 1, TextureFormat.RGBA32, false);
                Color[] cs = { HC("#5a0e0e"), HC("#b0401f"), HC("#e8d03a"), HC("#5fbf3f"), HC("#2a8a2a") }; float[] st5 = { 0, .3f, .5f, .75f, 1f };
                for (int i = 0; i < 250; i++)
                {
                    float f = i / 249f; int s = 0; while (s < 3 && f > st5[s + 1]) s++;
                    gradTex.SetPixel(i, 0, Color.Lerp(cs[s], cs[s + 1], (f - st5[s]) / (st5[s + 1] - st5[s])));
                }
                gradTex.Apply();
            }
            Box(bx - 2, by - 2, bw + 4, bh + 4, Color.black);
            GUI.DrawTexture(new Rect(bx, by, bw, bh), gradTex);
            Box(bx, by + bh - 4, bw, 4, new Color(0, 0, 0, .25f));
            if (G.pmShown < 0) G.pmShown = PM(); else G.pmShown = Mathf.Lerp(G.pmShown, PM(), .08f);
            float mx = bx + G.pmShown * bw;
            Box(Mathf.Round(mx) - 2, by - 6, 4, bh + 12, Color.white); Box(Mathf.Round(mx) - 1, by - 5, 2, bh + 10, new Color(.13f, .13f, .13f));
            Tx(Mathf.RoundToInt(PM() * 100).ToString(), bx + bw + 12, 32, 16, CREAM, TextAnchor.UpperLeft, true);
            GUI.DrawTexture(new Rect(520, 11, 26, 26), Art.Tex("coin_1"));
            Tx("x " + G.coins, 552, 32, 18, new Color(1f, .9f, .54f), TextAnchor.UpperLeft, true);
            if (L.cfg.letter > 0 || G.letters > 0)
            {
                GUI.DrawTexture(new Rect(610, 16, 24, 18), Art.Tex("pix_letter"));
                Tx("x " + G.letters, 640, 32, 18, new Color(.96f, .9f, .74f), TextAnchor.UpperLeft, true);
            }
            string w = G.weapons[G.wi];
            Tx(Loc.T("weapon." + w) + (G.power > 1 ? "  x" + G.power : ""), 700, 24, 15, new Color(.81f, .89f, 1f), TextAnchor.UpperLeft, true);
            Tx(Loc.F("hud.level", G.lvl + 1), 946, 32, 18, new Color(.94f, .85f, .66f), TextAnchor.UpperRight, true);
            if (Sfx.Muted) Tx(Loc.T("hud.muted"), 946, 48, 12, new Color(.55f, .56f, .72f), TextAnchor.UpperRight);
            if (showStats)
            {
                Box(10, 64, 250, 170, new Color(.024f, .03f, .1f, .85f));
                Tx(Loc.T("hud.stats"), 20, 84, 15, new Color(.94f, .85f, .66f), TextAnchor.UpperLeft, true);
                for (int i = 0; i < 5; i++)
                {
                    float y = 100 + i * 22;
                    Tx(Loc.T("stat." + STAT_KEYS[i]), 20, y + 12, 13, new Color(.81f, .83f, .94f));
                    Box(110, y, 140, 12, new Color(.13f, .13f, .13f));
                    Box(110, y, 140 * S[i], 12, (i == 3 || i == 4) ? HC("#c25a3a") : HC("#5fbf3f"));
                    Tx(S[i].ToString("0.00"), 256, y + 11, 11, Color.white, TextAnchor.UpperRight);
                }
                if (G.knnLabel != "") Tx("Classifier: " + G.knnLabel.ToUpper() + " (" + G.knnA + "/" + G.knnD + ")", 20, 226, 12, new Color(.6f, .63f, .8f));
            }
        }

        // ------------------------------------------------------------ diyalog
        void DrawDialog()
        {
            var d = dlg; if (d == null) return;
            Box(0, 0, 960, 540, new Color(.016f, .016f, .06f, .5f));
            bool big = d.big;
            string full = d.pages[d.pi]; int shown = Mathf.Min(full.Length, Mathf.FloorToInt(d.shown));
            float px = big ? 70 : 40, py = big ? 60 : 236, pw = big ? 820 : 880, ph = big ? 420 : 290;
            Panel(px, py, pw, ph);
            if (big) GSpr("turtle_idle", px + pw - 140, py + 26 + 40, 1.9f, true);
            float tx = px + 44, ty = py + 76, tw = pw - 88;
            if (d.portrait != null && d.portrait.Length > 0)
            {
                string im = d.portrait[Mathf.FloorToInt(clock * (d.fps > 0 ? d.fps : 4f)) % d.portrait.Length];
                Box(px + 34, py + 40, 150, ph - 84, new Color(.29f, .17f, .08f, .12f));
                GSpr(im, px + 109, py + ph - 48, 2.2f);
                tx = px + 206; tw = pw - 206 - 44;
            }
            else if (!string.IsNullOrEmpty(d.icon))
            {
                string n = d.iconDress ? Art.Dress(d.icon) : d.icon;
                var sz = Art.Size(n); float s = Mathf.Min(2.6f, 110f / Mathf.Max(sz.x, sz.y));
                Box(px + 34, py + 40, 150, ph - 84, new Color(.29f, .17f, .08f, .12f));
                GSpr(n, px + 109, py + ph - 62 - (sz.y * s < 80 ? 10 : 0), s);
                tx = px + 206; tw = pw - 206 - 44;
            }
            if (!string.IsNullOrEmpty(d.name)) Tx(d.name, tx, py + 68, 24, RED, TextAnchor.UpperLeft, true);
            var lines = Wrap(full, tw, 20); int n2 = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                string ln = lines[i]; int take = Mathf.Max(0, Mathf.Min(ln.Length, shown - n2)); n2 += ln.Length + 1;
                if (take > 0) Tx(ln.Substring(0, take), tx, ty + 16 + i * 26, 20, INK);
            }
            bool atEnd = d.pi == d.pages.Count - 1 && shown >= full.Length;
            if (d.choices != null && atEnd)
            {
                int n = d.choices.Count; float bw = (tw - 10 * (n - 1)) / n, by2 = py + ph - 106;
                Tx(Loc.T("dlg.choose"), tx, py + ph - 30, 13, new Color(.48f, .35f, .23f));
                for (int i = 0; i < n; i++) { int ci = i; Btn((i + 1) + ". " + d.choices[i].label, tx + i * (bw + 10), by2, bw, 56, i % 2 == 1 ? 3 : 1, () => Choose(ci), 15, d.sel == i); }
            }
            else if (shown >= full.Length)
            {
                bool last = d.pi == d.pages.Count - 1;
                string lab = last ? (string.IsNullOrEmpty(d.btn) ? Loc.T("btn.continue") : d.btn) : Loc.T("btn.next");
                Btn(lab, px + pw - 190, py + ph - 70, 150, 44, last ? 4 : 2, () => AdvanceDlg(), 18);
                Tx(Loc.T("dlg.space"), px + pw - 206, py + ph - 42, 12, new Color(.48f, .35f, .23f), TextAnchor.UpperRight);
            }
            if (d.pages.Count > 1) Tx((d.pi + 1) + "/" + d.pages.Count, px + 40, py + ph - 34, 13, new Color(.48f, .35f, .23f));
        }

        void DrawDebug()
        {
            Box(10, 330, 430, 190, new Color(0, 0, 0, .7f));
            float y = 350;
            string[] rows = {
                Loc.T("dbg.title"),
                "mode " + dda.Mode + (dda.On ? " (DDA ON)" : " (DDA OFF)") + "   lvl " + (G.lvl + 1) + "  attempt " + dda.Attempt,
                "lvlValue " + dda.Lvl.ToString("0.00") + "   D " + dda.D.ToString("0.00") + "   speed " + dda.SpeedMul.ToString("0.00") + "   dmg " + dda.DmgMul.ToString("0.00"),
                "window " + (dda.Level.time % Dda.WINDOW).ToString("0") + "/" + Dda.WINDOW + "s   deaths " + dda.Level.deaths + "  dmgEv " + dda.Level.damageEvents,
                "kills " + dda.Level.kills + "  shots " + dda.Level.shotsHit + "/" + dda.Level.shotsFired,
                "server: " + dda.LastServer + "   queue " + dda.Pending + (dda.Online ? "  online" : "  offline"),
                "why: " + dda.LastReason
            };
            foreach (var r in rows)
            {
                foreach (var l in Wrap(r, 410, 12)) { Tx(l, 18, y, 12, Color.white); y += 15; }
            }
        }

        void Awake2() { runMode = PlayerPrefs.GetString("vt_mode", "A") == "B" ? 'B' : 'A'; }
    }
}
