using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Vitaluna
{
    public enum St { Boot, Consent, Title, Levels, Controls, Intro, Play, Pause, Clear, Feedback, Dead, End }

    public struct Fx
    {
        public float mor, mer, exp, agg, gre;
        public Fx(float morality = 0, float mercy = 0, float exploration = 0, float aggression = 0, float greed = 0)
        { mor = morality; mer = mercy; exp = exploration; agg = aggression; gre = greed; }
    }

    public class Snap
    {
        public float[] S; public int coins, wi, letters, kills, spared; public float power; public List<string> weapons; public bool dress; public string mage;
        public int critterSparedN, goodC, badC, killsN, sparedN, statuesBroken, critterKills; public string mageAns, neneAns, dressAns;
    }

    public class Gs
    {
        public int lvl, hp = K.MAXHP, coins, wi = 1, kills, spared, letters;
        public float power = 1f, time, clearT, endT;
        public List<string> weapons = new List<string> { "sword", "arrow" };
        public bool dress, nene;
        public HashSet<string> taunts = new HashSet<string>();
        public Snap snap;
        public string mage, knnLabel = "", endKind = "", endTxt = "";
        public int critterSparedN, goodC, badC, killsN, sparedN, statuesBroken; public float learnMul = 1f; public string mageAns = "none", neneAns = "none", dressAns = "none";
        public int knnA, knnD, deaths, critterKills, clears, neneTimes; public float hpSum;
        public bool endWait;
        public float pmShown = -1f;
    }

    /// <summary>Ana oyun: durum makinesi, fizik, düşmanlar, olaylar. Çizim VT_View.cs'de, menüler VT_UI.cs'de.</summary>
    public partial class VitalunaGame : MonoBehaviour
    {
        public static VitalunaGame I;
        public St st = St.Boot;
        public Gs G = new Gs();
        public Lv L;
        public PlayerState P;
        public Dlg dlg;
        public Dda dda = new Dda();
        public float[] S = new float[5];
        static readonly string[] STAT_KEYS = { "morality", "mercy", "exploration", "aggression", "greed" };

        public float CAM, shake, tauntCool, clock;
        public bool showStats, showDebug;
        AudioSource audioSrc;

        // ------------------------------------------------------------ yaşam döngüsü
        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
        }

        void Start()
        {
            Loc.Load();
            Awake2();
            Art.Init();
            Sfx.Init();
            audioSrc = gameObject.AddComponent<AudioSource>();
            audioSrc.playOnAwake = false; audioSrc.volume = .7f;
            dda.Init(this);
            ai.Init(this, dda);
            SetupView();
            NewGameState();
            st = PlayerPrefs.GetInt("vt_consent", 0) == 1 ? St.Title : St.Consent;
        }

        void OnApplicationQuit()
        {
            if (st == St.Play || st == St.Pause || st == St.Clear) dda.LogLevelEnd(false, "quit", null, PmDict());
        }

        void Update()
        {
            float dt = Mathf.Min(.033f, Time.unscaledDeltaTime);
            clock += dt;
            UpdateGame(dt);
            RenderFrame();
            ClearHits();
        }

        // ------------------------------------------------------------ girdi (yeni Input System)
        static bool Down(Key k) { var kb = Keyboard.current; return kb != null && kb[k].isPressed; }
        static bool Hit(Key k) { var kb = Keyboard.current; return kb != null && kb[k].wasPressedThisFrame; }
        void ClearHits() { }

        // ------------------------------------------------------------ ses
        public void Snd(string n) { Sfx.Play(audioSrc, n); }

        // ------------------------------------------------------------ oyun durumu
        public void NewGameState()
        {
            G = new Gs();
            for (int i = 0; i < 5; i++) S[i] = .5f;
        }

        public float PM()
        {
            float a = (S[0] + S[1] + S[2] + (1f - S[3]) + (1f - S[4])) / 5f;
            return Mathf.Clamp(.5f + K.PM_SCALE * (a - .5f), 0f, 1f);
        }

        public void AddStat(Fx f, float x, float y, string labelKey)
        {
            float b = PM();
            float w = ai.Weight(labelKey);   // Mod B: nadir davranış daha çok, sık tekrar daha az pM değiştirir (Mod A'da w = 1)
            S[0] = Mathf.Clamp01(S[0] + f.mor * w); S[1] = Mathf.Clamp01(S[1] + f.mer * w); S[2] = Mathf.Clamp01(S[2] + f.exp * w);
            S[3] = Mathf.Clamp01(S[3] + f.agg * w); S[4] = Mathf.Clamp01(S[4] + f.gre * w);
            float d = PM() - b;
            if (L != null && Mathf.Abs(d) > 1e-4f)
                FloatTxt(x, y, (labelKey != null ? Loc.T(labelKey) + " " : "") + "pM " + (d > 0 ? "+" : "-") + Mathf.Abs(d * 100f).ToString("0.0"), d > 0 ? new Color(.61f, .89f, .48f) : new Color(1f, .48f, .42f));
        }

        public Dictionary<string, float> PmDict()
        {
            var d = new Dictionary<string, float>();
            d["pm"] = PM();
            for (int i = 0; i < 5; i++) d[STAT_KEYS[i]] = S[i];
            d["coins"] = G.coins; d["kills_total"] = G.kills; d["spared"] = G.spared; d["letters"] = G.letters;
            return d;
        }

        void TakeSnapshot()
        {
            G.snap = new Snap { S = (float[])S.Clone(), coins = G.coins, power = G.power, weapons = new List<string>(G.weapons), wi = G.wi, dress = G.dress, letters = G.letters, kills = G.kills, spared = G.spared, mage = G.mage, goodC = G.goodC, badC = G.badC, killsN = G.killsN, sparedN = G.sparedN, statuesBroken = G.statuesBroken, critterKills = G.critterKills, critterSparedN = G.critterSparedN, mageAns = G.mageAns, neneAns = G.neneAns, dressAns = G.dressAns };
        }
        public void RestoreSnapshot()
        {
            var o = G.snap; if (o == null) return;
            S = (float[])o.S.Clone(); G.coins = o.coins; G.power = o.power; G.weapons = new List<string>(o.weapons); G.wi = o.wi; G.dress = o.dress;
            G.letters = o.letters; G.kills = o.kills; G.spared = o.spared; G.mage = o.mage; G.nene = false;
            G.goodC = o.goodC; G.badC = o.badC; G.killsN = o.killsN; G.sparedN = o.sparedN; G.statuesBroken = o.statuesBroken; G.critterKills = o.critterKills; G.critterSparedN = o.critterSparedN; G.mageAns = o.mageAns; G.neneAns = o.neneAns; G.dressAns = o.dressAns;
        }

        // angel/devil sınıflandırması (tasarım belgesindeki KNN taslağı)
        class KP { public float[] v; public string c; }
        static List<KP> knnPts;
        public void Classify(out string label, out int a, out int d)
        {
            if (knnPts == null)
            {
                knnPts = new List<KP>();
                var r = new Rng(99);
                var proto = new Dictionary<string, float[]> { { "angel", new[] { .8f, .7f, .2f, .6f, .3f } }, { "devil", new[] { .4f, .2f, .9f, .4f, .8f } } };
                foreach (var kv in proto)
                {
                    knnPts.Add(new KP { v = (float[])kv.Value.Clone(), c = kv.Key });
                    for (int i = 0; i < 24; i++)
                    {
                        var v = new float[5];
                        for (int j = 0; j < 5; j++) v[j] = Mathf.Clamp01(kv.Value[j] + (r.Next() - .5f) * .3f);
                        knnPts.Add(new KP { v = v, c = kv.Key });
                    }
                }
            }
            // sıra: morality, mercy, aggression, exploration, greed
            float[] q = { S[0], S[1], S[3], S[2], S[4] };
            var ds = new List<KeyValuePair<float, string>>();
            foreach (var p in knnPts)
            {
                float s = 0; for (int i = 0; i < 5; i++) s += (p.v[i] - q[i]) * (p.v[i] - q[i]);
                ds.Add(new KeyValuePair<float, string>(s, p.c));
            }
            ds.Sort((x, y) => x.Key.CompareTo(y.Key));
            a = 0; d = 0;
            for (int i = 0; i < 5; i++) { if (ds[i].Value == "angel") a++; else d++; }
            label = a >= d ? "angel" : "devil";
        }

        // ------------------------------------------------------------ bölüm başlatma
        public void StartRun(char mode, int firstLevel, bool withIntro)
        {
            dda.NewRun(mode);
            NewGameState();
            ai.ResetRun();
            if (withIntro)
            {
                st = St.Intro;
                var d = new Dlg { big = true, btn = Loc.T("btn.begin") };
                d.pages.Add(Loc.T("intro.1")); d.pages.Add(Loc.T("intro.2"));
                d.done = () => StartLevel(firstLevel);
                dlg = d;
            }
            else StartLevel(firstLevel);
        }

        public void StartLevel(int i)
        {
            G.lvl = i; L = LevelGen.Gen(i); G.hp = K.MAXHP; G.nene = false;
            P = new PlayerState();
            P.x = 2 * K.T; P.y = L.g[2] * K.T - 50; P.safeX = 2 * K.T;
            CAM = 0; TakeSnapshot(); st = St.Play; dlg = null; tauntCool = 3.5f; shake = 0;
            dda.BeginLevel(i, G.hp);
            ai.BeginLevel(); PrefetchLevel();
            ResetView();
            StartMeet();
        }

        // Bölüm başında: bu bölümde İLK KEZ görünen düşman/engellerin tanıtımı (solda görsel, yanda yazı + nasıl yenilir).
        // Altın, şişe, Luna Kuşu ve Vita Kaplumbağası için açıklama yok (Melek/Azrail zaten anlatıyor).
        void StartMeet()
        {
            var c = L.cfg; var present = new HashSet<string>();
            if (c.tri > 0) present.Add("sg");
            if (c.cactus > 0) present.Add("cactus");
            if (c.spike > 0) present.Add("spike");
            if (c.star > 0) present.Add("star");
            if (c.ghost > 0) present.Add("ghost");
            if (c.dubjac > 0) present.Add("dubjac");
            if (c.shade > 0) present.Add("shade");
            if (c.letter > 0) present.Add("letter");
            var keys = new List<string>();
            foreach (var k in Data.TAUNT_ORDER) if (present.Contains(k) && !G.taunts.Contains(k)) keys.Add(k);
            if (keys.Count == 0) return;
            Dlg next = null;
            for (int i = keys.Count - 1; i >= 0; i--)
            {
                string k = keys[i]; G.taunts.Add(k);
                var d = new Dlg { name = Loc.T("taunt." + k + ".t"), narr = true, btn = Loc.T("btn.gotit"), icon = TauntIcon(k) };
                d.pages.Add(Loc.T("taunt." + k + ".1") + "\n\n" + Loc.T("taunt." + k + ".2"));
                var nx = next; if (nx != null) d.done = () => { Snd("ui"); Say(nx); };
                next = d;
            }
            Snd("ui"); Say(next);
        }

        // ------------------------------------------------------------ diyalog
        public void Say(Dlg d) { dlg = d; }
        Dlg MkDlg(string name, string[] keys, string btn = null)
        {
            var d = new Dlg { name = name, btn = btn ?? Loc.T("btn.continue") };
            string[] ov = null; string ak = Ai.KeyOf(keys);
            if (ai.On) { ov = ai.Get(ak); if (ov != null && ov.Length != keys.Length) ov = null; if (ai.Asked(ak)) Log("npc_use", J.Obj("key", ak, "used_llm", ov != null)); }
            for (int i = 0; i < keys.Length; i++) d.pages.Add(ov != null ? ov[i] : Loc.T(keys[i]));
            return d;
        }
        static string[] Fr(string kind)
        {
            switch (kind)
            {
                case "mage": return new[] { "mage_idle1", "mage_idle2", "mage_idle3", "mage_idle4" };
                case "nene": return new[] { "nene_idle1", "nene_idle2" };
                case "prince": return new[] { "prince_idle1", "prince_idle2", "prince_idle3", "prince_idle4" };
                case "melek": return new[] { "melek_idle1", "melek_idle2", "melek_idle3", "melek_idle4" };
                case "azrail": return new[] { "azrail_idle1", "azrail_idle2", "azrail_idle3" };
            }
            return new string[0];
        }

        public void AdvanceDlg()
        {
            var d = dlg; if (d == null || d.age < .3f) return;
            string full = d.pages[d.pi];
            if (d.shown < full.Length) { d.shown = full.Length; return; }
            if (d.pi < d.pages.Count - 1) { d.pi++; d.shown = 0; Snd("ui"); return; }
            if (d.choices != null) return;
            Snd("ui");
            var f = d.done; dlg = null; tauntCool = Mathf.Max(tauntCool, 2.5f);
            if (f != null) f();
        }
        public void Choose(int i)
        {
            var d = dlg; if (d == null || d.choices == null) return;
            var c = d.choices[i]; Snd("ui"); dlg = null; tauntCool = 2.5f;
            if (c.go != null) c.go();
        }
        bool Taunt(string key)
        {
            if (G.taunts.Contains(key)) return false;
            G.taunts.Add(key);
            var d = new Dlg { name = Loc.T("taunt." + key + ".t"), narr = true, btn = Loc.T("btn.gotit") };
            d.pages.Add(Loc.T("taunt." + key + ".1")); d.pages.Add(Loc.T("taunt." + key + ".2"));
            d.icon = TauntIcon(key);
            Snd("ui"); Say(d);
            return true;
        }
        static string TauntIcon(string k)
        {
            switch (k)
            {
                case "sg": return "spike"; case "cactus": return "kaktus_idle1"; case "spike": return "spike_angry"; case "star": return "enemy";
                case "coin": return "coin_1"; case "ghost": return "ghost_idle"; case "dubjac": return "dubjac_idle1"; case "bottle": return "pix_bottle";
                case "shade": return "mysterious_idle1"; case "letter": return "pix_letter"; case "turtle": return "turtle_idle"; default: return "luna_fly1";
            }
        }

        // ------------------------------------------------------------ olaylar (NPC)
        void RunEvent(Ev ev)
        {
            ev.done = true;
            float px = P.x + P.w / 2f;
            if (ev.type == "mage")
            {
                var n = ev.npc;
                var d = MkDlg(Loc.T("n.wizard"), new[] { "mage.1", "mage.2", "mage.3" });
                d.portrait = Fr("mage"); d.fps = 5;
                d.choices = new List<DlgChoice>
                {
                    new DlgChoice { label = Loc.T("mage.learn"), go = () =>
                    {
                        var d2 = MkDlg(Loc.T("n.wizard"), new[] { "mage.l1" }); d2.portrait = Fr("mage"); d2.fps = 5;
                        d2.done = () => { P.frozen = 5; P.inv = 6; P.learnT = 5; n.glow = 5; ev.learn = true; G.learnMul = ChoiceMul(true); Choice(true); G.mageAns = "learn"; };
                        Say(d2);
                    } },
                    new DlgChoice { label = Loc.T("mage.steal"), go = () =>
                    {
                        AddStat(Pts(-10f * ChoiceMul(false), true, false, false, true, true), px, P.y, "fx.stolen"); Choice(false); G.mageAns = "steal";
                        G.power = 3; if (!G.weapons.Contains("wand")) G.weapons.Add("wand"); G.wi = G.weapons.Count - 1; G.mage = "steal"; n.poor = true; Snd("bad");
                        var d2 = MkDlg(Loc.T("n.wizard"), new[] { "mage.s1", "mage.s2" }); d2.portrait = new[] { "mage_poor" }; d2.fps = 1;
                        Say(d2);
                    } }
                };
                Say(d);
            }
            else if (ev.type == "angel")
            {
                string label; int a, dd; Classify(out label, out a, out dd);
                G.knnLabel = label; G.knnA = a; G.knnD = dd;
                bool good = label == "angel"; bool late = G.lvl >= 8;
                var npc = new Npc { kind = good ? "melek" : "azrail", x = ev.x + 110, y = RowAt(ev.x + 110) * K.T, floating = true };
                L.events.Add(new Ev { type = "_npc", npc = npc, done = true });
                Burst(npc.x, npc.y - 40, good ? new Color(.75f, .9f, 1f) : new Color(.42f, .29f, .63f), 24);
                Dlg d;
                if (good)
                {
                    d = MkDlg(Loc.T("n.angel"), late ? new[] { "angel.l1", "angel.l2" } : new[] { "angel.1", "angel.2", "angel.3" }, Loc.T("angel.btn"));
                    d.portrait = Fr("melek"); d.fps = 5;
                }
                else
                {
                    d = MkDlg(Loc.T("n.azrail"), late ? new[] { "az.l1", "az.l2" } : new[] { "az.1", "az.2", "az.3" }, Loc.T("az.btn"));
                    d.portrait = Fr("azrail"); d.fps = 4;
                }
                d.done = () => { npc.fade = true; };
                Log("event", J.Obj("kind", "angel_or_azrail", "shown", good ? "angel" : "azrail", "pm", PM(), "a", a, "d", dd));
                Say(d);
            }
            else if (ev.type == "nene")
            {
                var n = ev.npc;
                var d = MkDlg(Loc.T("n.oldwoman"), new[] { "nene.1", "nene.2" });
                d.portrait = Fr("nene"); d.fps = 3;
                d.choices = new List<DlgChoice>
                {
                    new DlgChoice { label = Loc.T("nene.join"), go = () =>
                    {
                        AddStat(Pts(15f * ChoiceMul(true), true, true, false, false, false), px, P.y, "fx.kind"); Choice(true); G.neneAns = "helped";
                        G.nene = true; G.neneTimes++; n.follow = true; Snd("good");
                        var d2 = MkDlg(Loc.T("n.oldwoman"), new[] { "nene.j1", "nene.j2" }); d2.portrait = Fr("nene"); d2.fps = 3; Say(d2);
                    } },
                    new DlgChoice { label = Loc.T("nene.no"), go = () =>
                    {
                        AddStat(Pts(-10f * ChoiceMul(false), true, true, false, false, false), px, P.y, "fx.cold"); Choice(false); G.neneAns = "refused"; Snd("bad");
                        var d2 = MkDlg(Loc.T("n.oldwoman"), new[] { "nene.n1" }); d2.portrait = Fr("nene"); d2.fps = 3;
                        d2.done = () => { n.sad = true; }; Say(d2);
                    } }
                };
                Say(d);
            }
            else if (ev.type == "dress")
            {
                var d = MkDlg(Loc.T("n.road"), new[] { "dress.1", "dress.2" });
                d.narr = true; d.icon = "player_idle1";
                d.choices = new List<DlgChoice>
                {
                    new DlgChoice { label = Loc.T("dress.take"), go = () =>
                    {
                        AddStat(Pts(-12f * ChoiceMul(false), true, false, false, false, true), px, P.y, "fx.borrowed"); Choice(false); G.dressAns = "stole";
                        G.dress = true; ev.taken = true; Snd("bad");
                        var d2 = MkDlg(Loc.T("n.road"), new[] { "dress.t1" }); d2.narr = true; d2.icon = "player_idle1"; d2.iconDress = true; Say(d2);
                    } },
                    new DlgChoice { label = Loc.T("dress.keep"), go = () =>
                    {
                        AddStat(Pts(10f * ChoiceMul(true), true, false, false, false, true), px, P.y, "fx.honest"); Choice(true); G.dressAns = "kept"; Snd("good");
                        var d2 = MkDlg(Loc.T("n.road"), new[] { "dress.k1" }); d2.narr = true; d2.icon = "player_idle1"; Say(d2);
                    } }
                };
                Say(d);
            }
            else if (ev.type == "prince") StartEnding();
        }

        void StartEnding()
        {
            Story story = ai.On ? BuildStory() : null;
            if (story != null)
            {   // Mod B: Prens'in yapay zeka cevabı hazır olana kadar bekle (hazır metne düşmemek için en çok 3 deneme)
                PrefetchPrince(story);
                if (ai.Get(PrinceAiKey(story)) == null)
                {
                    var w = MkDlg(Loc.T("n.prince"), new string[0]); w.pages.Add(Loc.T("pr.think")); w.btn = ""; w.portrait = Fr("prince"); w.fps = 4; w.age = -9999f;
                    dlg = w; StartCoroutine(WaitPrince(story)); return;
                }
            }
            StartEndingNow(story);
        }

        IEnumerator WaitPrince(Story story)
        {
            string key = PrinceAiKey(story);
            for (int attempt = 0; attempt < 3 && ai.Get(key) == null; attempt++)
            {
                if (!ai.Waiting(key)) { ai.ForceRetry(key); PrefetchPrince(story); }
                float t = 0f; while (ai.Waiting(key) && t < Ai.TIMEOUT + 2f) { t += Time.unscaledDeltaTime; yield return null; }
                if (ai.Get(key) == null) yield return new WaitForSecondsRealtime(3f);
            }
            dlg = null; StartEndingNow(story);
        }

        void StartEndingNow(Story story)
        {
            float pm = PM(); bool late = G.time > K.LATE_SECONDS;
            Action<string> finish = kind =>
            {
                st = St.End; dlg = null; G.endKind = kind; G.endT = 0; Snd(kind == "wed" ? "win" : "bad");
                dda.LogLevelEnd(true, "ending_" + kind, null, PmDict());
                if (story != null) { G.endTxt = ""; StartCoroutine(EpilogueRoutine(story)); }
                Log("ending", J.Obj("kind", kind, "profile", story != null ? story.Key() : "-", "deaths", G.deaths, "pm", PM(), "coins", G.coins, "kills", G.kills, "spared", G.spared, "letters", G.letters, "minutes", G.time / 60f, "dress", G.dress));
            };
            Action fate = () =>
            {
                int c = G.coins; string kind, txt;
                if (c < 5) { kind = "beggar"; txt = Loc.T("fate.beggar"); }
                else if (c < 25) { kind = "knight"; txt = Loc.T("fate.knight"); }
                else { kind = "queen"; txt = Loc.T("fate.queen"); }
                G.endTxt = txt; finish(kind);
            };
            if (story != null ? !story.wed : (late || pm < .55f))
            {
                var keys = new List<string>();
                if (story != null) keys.AddRange(PrinceKeys(story));
                else if (late) { keys.Add("pr.late1"); keys.Add("pr.late2"); keys.Add("pr.late3"); }
                else { keys.Add("pr.n1"); keys.Add(pm < .4f ? "pr.n2a" : "pr.n2b"); keys.Add(S[4] > .6f ? "pr.n3a" : "pr.n3b"); }
                var d = story != null ? PrinceDialog(story, keys.ToArray()) : MkDlg(Loc.T("n.prince"), keys.ToArray());
                d.portrait = Fr("prince"); d.fps = 4;
                d.choices = new List<DlgChoice> { new DlgChoice { label = Loc.T("pr.accept"), go = fate } };
                Say(d);
            }
            else
            {
                var keys = new List<string> { "pr.w1", S[1] > .6f ? "pr.w2a" : S[3] > .6f ? "pr.w2b" : "pr.w2c", G.dress ? "pr.w3a" : "pr.w3b", "pr.w4" };
                if (story != null) { keys.Clear(); keys.AddRange(PrinceKeys(story)); }
                var d = story != null ? PrinceDialog(story, keys.ToArray()) : MkDlg(Loc.T("n.prince"), keys.ToArray());
                d.portrait = Fr("prince"); d.fps = 4;
                d.done = () => finish("wed");
                Say(d);
            }
        }

        void Log(string type, string json) { dda.Log(type, json); }

        // ------------------------------------------------------------ fizik
        bool Solid(int tx, int ty)
        {
            if (tx < 0 || tx >= L.N) return true;
            int r = L.g[tx];
            return r >= 0 && ty >= r;
        }
        public int RowAt(float px) { return L.g[Mathf.Clamp(Mathf.FloorToInt(px / K.T), 0, L.N - 1)]; }
        static float Sg(float v) { return v > 0 ? 1f : v < 0 ? -1f : 0f; }
        static bool Ov(Rect a, Rect b) { return a.x < b.x + b.width && a.x + a.width > b.x && a.y < b.y + b.height && a.y + a.height > b.y; }
        static Rect BR(Body b) { return new Rect(b.x, b.y, b.w, b.h); }
        static Rect Hb(Ent e)
        {
            if (e.type == "turtle") return new Rect(e.x - 8, e.y - 14, e.w + 16, e.h + 18);   // kaplumbağa: cömert vuruş alanı
            return new Rect(e.x + 2, e.y + 2, e.w - 4, e.h - 4);
        }

        void Move(Body b, float dt, float dropT)
        {
            int T = K.T;
            b.x += b.vx * dt; b.hitX = false;
            int x0 = Mathf.FloorToInt(b.x / T), x1 = Mathf.FloorToInt((b.x + b.w - .01f) / T), y0 = Mathf.FloorToInt(b.y / T), y1 = Mathf.FloorToInt((b.y + b.h - .01f) / T);
            bool done = false;
            for (int ty = y0; ty <= y1 && !done; ty++)
                for (int tx = x0; tx <= x1 && !done; tx++)
                    if (Solid(tx, ty))
                    {
                        if (b.vx > 0) b.x = tx * T - b.w; else if (b.vx < 0) b.x = (tx + 1) * T; else b.x = tx * T - b.w;
                        b.hitX = true; b.vx = 0; done = true;
                    }
            float pb = b.y + b.h; b.y += b.vy * dt; b.onGround = false;
            x0 = Mathf.FloorToInt(b.x / T); x1 = Mathf.FloorToInt((b.x + b.w - .01f) / T); y0 = Mathf.FloorToInt(b.y / T); y1 = Mathf.FloorToInt((b.y + b.h - .01f) / T);
            done = false;
            for (int ty = y0; ty <= y1 && !done; ty++)
                for (int tx = x0; tx <= x1 && !done; tx++)
                    if (Solid(tx, ty))
                    {
                        if (b.vy > 0) { b.y = ty * T - b.h; b.onGround = true; } else if (b.vy < 0) { b.y = (ty + 1) * T; }
                        b.vy = 0; done = true;
                    }
            if (b.vy >= 0 && !(dropT > 0))
            {
                foreach (var p in L.plats)
                    if (b.x + b.w > p.x && b.x < p.x + p.w && pb <= p.y + 1 && b.y + b.h >= p.y) { b.y = p.y - b.h; b.vy = 0; b.onGround = true; b.plat = p; break; }
            }
        }

        // ------------------------------------------------------------ efekt yardımcıları
        public void FloatTxt(float x, float y, string text, Color c) { L.floats.Add(new Floaty { x = x, y = y, text = text, color = c }); }
        public void Burst(float x, float y, Color col, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a = UnityEngine.Random.value * 6.28f, s = 60f + UnityEngine.Random.value * 160f;
                L.parts.Add(new Part { x = x, y = y, vx = Mathf.Cos(a) * s, vy = Mathf.Sin(a) * s - 60f, life = .5f + UnityEngine.Random.value * .3f, col = col, sz = 2 + UnityEngine.Random.Range(0, 3) });
            }
        }
        static Color HC(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }

        // ------------------------------------------------------------ savaş
        static float WeaponCd(string w) { return w == "sword" ? .38f : w == "arrow" ? .42f : .55f; }
        // pM puanını (ekranda görünen birim) istatistiklere dağıtır: ΔpM = 60 · Σ|δ| / 100 → Σ|δ| = puan/60
        static Fx Pts(float pts, bool mor, bool mer, bool exp, bool agg, bool gre)
        {
            int n = (mor ? 1 : 0) + (mer ? 1 : 0) + (exp ? 1 : 0) + (agg ? 1 : 0) + (gre ? 1 : 0); if (n == 0) return new Fx();
            float m = Mathf.Abs(pts) / 60f / n, sg = pts >= 0 ? 1f : -1f;
            return new Fx(morality: mor ? sg * m : 0, mercy: mer ? sg * m : 0, exploration: exp ? sg * m : 0, aggression: agg ? -sg * m : 0, greed: gre ? -sg * m : 0);
        }
        // Büyücü / Teyze / Kıyafet seçimleri: önceki seçimler iyiyse tekrar iyi seçim daha çok +, kötüyse tekrar kötü seçim daha çok − puan verir
        float ChoiceMul(bool good)
        {
            int net = G.goodC - G.badC;
            if (good && net > 0) return 1f + .25f * Mathf.Min(3, net);
            if (!good && net < 0) return 1f + .25f * Mathf.Min(3, -net);
            return 1f;
        }
        void Choice(bool good) { if (good) G.goodC++; else G.badC++; }
        static Fx KillFx(string t)
        {
            switch (t)
            {
                case "turtle": case "bird": return Pts(-1f, false, true, false, true, false);
            }
            return new Fx();
        }
        static bool HasSpare(string t) { return t == "spike" || t == "dubjac" || t == "ghost" || t == "shade" || t == "turtle" || t == "bird"; }
        Fx SpareFx(string t)
        {
            if (t == "turtle" || t == "bird") return Pts(.3f + .2f * Mathf.Min(1f, G.critterSparedN / 15f), false, true, false, true, false);   // +0.3 → +0.5
            return new Fx();
        }
        static bool Hostile(string t) { return t == "cactus" || t == "spike" || t == "ghost" || t == "dubjac" || t == "shade" || t == "star"; }

        void Fire()
        {
            if (P.cd > 0 || P.frozen > 0) return;
            string w = G.weapons[G.wi]; P.cd = WeaponCd(w); P.atk = .16f; Snd(w);
            dda.OnShot();
            float cx = P.x + P.w / 2f, pw = G.power;
            if (w == "sword")
            {
                var bx = new Rect(P.face > 0 ? P.x + P.w : P.x - 48, P.y + 2, 48, P.h - 4);
                L.slashes.Add(new Slash { x = cx, y = P.y + 26, face = P.face });
                foreach (var e in L.ents)
                    if (e.alive && e.type != "star" && (e.type != "bird" || e.active) && Ov(bx, Hb(e))) Dmg(e, 1.5f * pw, true);
                foreach (var o in L.orbs) if (Ov(bx, new Rect(o.x - 7, o.y - 7, 14, 14))) o.dead = true;
                foreach (var s in L.statues) if (!s.broken && Ov(bx, new Rect(s.x, s.row * K.T - 72, 40, 72))) BreakStatue(s);
            }
            else if (w == "arrow") L.proj.Add(new Proj { k = "arrow", x = cx + P.face * 12, y = P.y + 22, vx = P.face * 620, dmg = 1f * pw, life = 1.1f, pierce = 1 });
            else L.proj.Add(new Proj { k = "orb", x = cx + P.face * 12, y = P.y + 22, vx = P.face * 430, dmg = 2f * pw, life = 1.3f, pierce = 2 });
        }

        void BreakStatue(Statue s) { s.broken = true; AddStat(Pts(-.5f * Mathf.Min(3f, 1f + .25f * G.statuesBroken++), true, false, false, false, false), s.x + 20, s.row * K.T - 80, "fx.statue"); Burst(s.x + 20, s.row * K.T - 30, HC("#e6c690"), 14); Snd("kill"); }

        void Dmg(Ent e, float d, bool count)
        {
            if (e.type == "cactus") { Burst(e.x + e.w / 2, e.y + 14, HC("#7ed957"), 4); return; }
            if (!e.alive) return;
            if (count) dda.OnShotHit(d);
            e.hp -= d; e.flash = .15f; Snd("hit");
            if (e.type != "shade") e.vx += P.face * 60;
            if (e.hp <= 0) Kill(e);
        }

        void Kill(Ent e)
        {
            e.alive = false; G.kills++; dda.OnKill(); Snd("kill");
            Burst(e.x + e.w / 2, e.y + e.h / 2, e.type == "ghost" ? Color.white : e.type == "spike" ? HC("#8aa83a") : HC("#b04a3a"), 16);
            var f = KillFx(e.type);
            if (e.type == "turtle" || e.type == "bird")
            {   // tekrarlayan masum öldürme giderek daha çok puan kaybettirir (1x, 1.6x, 2.2x ... en çok 4x)
                float pts = -1f - 2f * Mathf.Min(1f, G.critterKills / 5f); G.critterKills++;   // −1 → −3
                f = Pts(pts, false, true, false, true, false);
            }
            else if (e.type != "cactus" && e.type != "star")
            {   // sıradan düşman: −1.2 ile başlar, sık öldürdükçe −3'e kadar iner
                float pts = -1.2f - 1.4f * Mathf.Min(1f, G.killsN / 30f); G.killsN++;
                f = Pts(pts, false, true, false, true, false);
            }
            AddStat(f, e.x + e.w / 2, e.y - 6, "fx.slain");
        }

        void Hurt(float srcx)
        {
            if (P.inv > 0 || st != St.Play) return;
            int dmgAmt = Mathf.RoundToInt(K.BASEDMG * dda.DmgMul);
            G.hp -= dmgAmt; P.inv = 1.8f; P.kb = .22f; P.vx = (P.x + P.w / 2f < srcx ? -1 : 1) * 240; P.vy = -320; shake = .25f; Snd("hit");
            Burst(P.x + P.w / 2, P.y + 24, HC("#ff5a5a"), 10);
            dda.OnDamage(dmgAmt, Mathf.Max(0, G.hp));
            if (G.hp <= 0) Die("enemy");
        }

        void Die(string cause)
        {
            if (st == St.Dead) return;
            G.hp = 0; st = St.Dead; dlg = null; Snd("bad"); G.deaths++; ai.OnDeath();
            dda.OnDeath(cause, PmDict());
        }

        // ------------------------------------------------------------ ana güncelleme
        void UpdateGame(float dt)
        {
            if (Hit(Key.F3)) showDebug = !showDebug;
            switch (st)
            {
                case St.Play: UpdatePlay(dt); break;
                case St.Pause: if (Hit(Key.Escape) || Hit(Key.P)) st = St.Play; break;
                case St.Clear: G.clearT += dt; break;
                case St.End: G.endT += dt; break;
                case St.Intro:
                    if (dlg != null) { dlg.age += dt; dlg.shown += dt * 70f; UpdateDialogInput(); }
                    break;
            }
        }

        bool NearView(float x, float pad) { return x > CAM - pad && x < CAM + K.W + pad; }

        void UpdatePlay(float dt)
        {
            if (dlg != null)
            {
                dlg.age += dt; dlg.shown += dt * 70f; UpdateDialogInput();
                foreach (var e in L.ents) { if (e.type == "bird" || e.type == "star") continue; e.t += dt; }
                foreach (var ev in L.events) if (ev.npc != null && ev.npc.glow > 0) ev.npc.glow -= dt;
                UpdFx(dt);
                return;
            }
            G.time += dt; L.time += dt;
            dda.Tick(dt, G.hp);
            ai.Tick(dt, dda.Level.damageTaken, dda.Level.deaths);
            UpdPlayer(dt);
            CommitCandidates();
            foreach (var e in L.ents) UpdEnt(e, dt);
            foreach (var ev in L.events) if (ev.npc != null && ev.npc.kind == "nene" && ev.npc.follow) UpdNene(ev.npc, dt);
            foreach (var ev in L.events)
                if (ev.type == "_npc" && ev.npc != null)
                {
                    var n = ev.npc; n.born += dt;
                    if (n.fade) { n.alpha = (n.alpha < 0 ? 1f : n.alpha) - dt * .9f; if (n.alpha <= 0) n.vis = false; }
                }
            UpdProj(dt); UpdFx(dt);
            float pc = P.x + P.w / 2f;
            foreach (var it in L.items)
            {
                if (it.got) continue;
                var ir = new Rect(it.x, it.y, it.w, it.h);
                if (it.type == "coin" || it.type == "bottle")
                {
                    if (Ov(BR(P), ir))
                    {
                        it.got = true;
                        if (it.type == "coin")
                        {
                            G.coins++; L.coinsHere++; Snd("coin"); Burst(it.x + 10, it.y + 10, HC("#ffd84a"), 6);
                            if (L.coinsHere > 5) AddStat(Pts(-.3f, false, false, false, false, true), it.x, it.y - 8, "fx.greedy");
                        }
                        else { Snd("pick"); Burst(it.x + 10, it.y + 14, HC("#9fd8ff"), 8); AddStat(Pts(.25f, true, false, false, false, false), it.x, it.y - 8, "fx.tidy"); }
                    }
                    else if (it.type == "bottle" && !it.passed && pc > it.x + 60) { it.passed = true; }
                }
                else if (it.type == "letter")
                {
                    if (!it.passed && pc > it.x + 80) { it.passed = true; AddStat(Pts(-.2f, false, false, true, false, false), it.x, it.y - 8, "fx.missed"); }
                    bool near = Mathf.Abs(pc - (it.x + it.w / 2f)) < 46 && Mathf.Abs((P.y + P.h) - (it.y + it.h)) < 80;
                    it.near = near;
                    if (near && Hit(Key.E))
                    {
                        it.got = true; G.letters++; Snd("pick"); AddStat(Pts(.5f, false, false, true, false, false), it.x, it.y - 8, "fx.curious");
                        string lk = "letter." + it.idx, lak = LetterKey(lk);
                        if (ai.On && ai.Get(lak) == null && ai.Waiting(lak))
                        {   // mektup metni hâlâ geliyor: kısa süre bekle
                            var w = new Dlg { name = Loc.T("n.letter"), narr = true, icon = "pix_letter", btn = "" }; w.pages.Add("..."); w.age = -9999f; dlg = w;
                            StartCoroutine(WaitLetter(lk, lak));
                        }
                        else OpenLetter(lk, lak);
                    }
                }
            }
            foreach (var ev in L.events)
                if (!ev.done && ev.type != "_npc" && Mathf.Abs(pc - ev.x) < (ev.type == "prince" ? 170 : 200) && P.onGround) { RunEvent(ev); break; }
            if (P.learnT > 0)
            {
                P.learnT -= dt;
                if (P.learnT <= 0)
                {
                    P.frozen = 0; P.learnT = 0;
                    AddStat(Pts(6f * G.learnMul, true, false, true, false, false), pc, P.y, "fx.wise");
                    G.power = 2; G.mage = "learn"; Snd("good"); Burst(pc, P.y + 20, HC("#c58cff"), 24);
                    var d = MkDlg(Loc.T("n.wizard"), new[] { "mage.d1", "mage.d2" }); d.portrait = Fr("mage"); d.fps = 5; Say(d);
                }
            }
            if (!L.cfg.prince)
            {
                float gx = L.gateX + 64;
                if (Mathf.Abs(pc - gx) < 30 && P.onGround) { st = St.Clear; G.clearT = 0; Snd("win"); G.hpSum += G.hp; G.clears++; }
            }
            tauntCool -= dt;
            if (Hit(Key.Escape) || Hit(Key.P)) st = St.Pause;
            if (Hit(Key.Tab)) showStats = !showStats;
            if (Hit(Key.N) && G.lvl < 9) { dda.LogLevelEnd(false, "skip", null, PmDict()); RestoreSnapshot(); StartLevel(G.lvl + 1); return; }
            if (Hit(Key.B) && G.lvl > 0) { dda.LogLevelEnd(false, "skip", null, PmDict()); RestoreSnapshot(); StartLevel(G.lvl - 1); return; }
            if (Hit(Key.M)) Sfx.Muted = !Sfx.Muted;
            float target = Mathf.Clamp(pc - K.W * .42f + P.face * 40, 0, L.N * K.T - K.W);
            CAM += (target - CAM) * Mathf.Min(1f, dt * 6f); CAM = Mathf.Clamp(CAM, 0, L.N * K.T - K.W);
            if (L.banner > 0) L.banner -= dt;
            if (L.hint > 0 && L.time > 1) L.hint -= dt;
        }

        void OpenLetter(string lk, string lak)
        {
            var d = new Dlg { name = Loc.T("n.letter"), narr = true, icon = "pix_letter", btn = Loc.T("btn.close") };
            var lov = ai.On ? ai.Get(lak) : null;
            if (ai.On && ai.Asked(lak)) Log("npc_use", J.Obj("key", lak, "used_llm", lov != null));
            d.pages.Add(lov != null ? lov[0] : Loc.T(lk)); Say(d);
        }
        IEnumerator WaitLetter(string lk, string lak)
        {
            float t = 0f;
            while (ai.Waiting(lak) && t < 6f) { t += Time.unscaledDeltaTime; yield return null; }
            dlg = null; OpenLetter(lk, lak);
        }

        void UpdateDialogInput()
        {
            var d = dlg; if (d == null) return;
            bool atEnd = d.pi == d.pages.Count - 1 && d.shown >= d.pages[d.pi].Length;
            if (d.choices != null && atEnd)
            {
                int n = d.choices.Count;
                if (Hit(Key.Digit1)) Choose(0);
                else if (Hit(Key.Digit2) && n > 1) Choose(1);
                else if (Hit(Key.UpArrow) || Hit(Key.LeftArrow)) d.sel = d.sel < 0 ? n - 1 : (d.sel + n - 1) % n;
                else if (Hit(Key.DownArrow) || Hit(Key.RightArrow)) d.sel = (d.sel + 1) % n;
                else if ((Hit(Key.Enter) || Hit(Key.Space)) && d.sel >= 0) Choose(d.sel);
            }
            else if (Hit(Key.Space) || Hit(Key.Enter) || Hit(Key.E)) AdvanceDlg();
        }

        void CheckTaunts()
        {
            var need = new HashSet<string>();
            foreach (var s in L.spikes) if (s.active && s.committed && NearView(s.col * K.T, -40)) { need.Add("sg"); break; }
            foreach (var e in L.ents)
            {
                if (!e.alive) continue;
                string k = e.type;
                if (k == "bird") { if (e.active && NearView(e.x, -60)) need.Add("bird"); continue; }
                if (k == "star" || k == "cactus" || k == "spike" || k == "ghost" || k == "dubjac" || k == "shade" || k == "turtle")
                    if (NearView(e.x, -80) && e.x > CAM + 60) need.Add(k);
            }
            foreach (var it in L.items) { if (it.got) continue; if (NearView(it.x, -80) && it.x > CAM + 40) need.Add(it.type); }
            foreach (var k in Data.TAUNT_ORDER)
                if (need.Contains(k) && !G.taunts.Contains(k))
                {
                    if (L.cfg.bird == 0 && k == "bird") continue;
                    Taunt(k); return;
                }
        }

        // DDA: yakındaki adayları (düşman/yıldız/üçgen) oyuncu yaklaşırken açar ya da kapatır
        void CommitCandidates()
        {
            float pc = P.x + P.w / 2f, look = 760f;
            float keep = dda.D / K.MAXD;
            foreach (var s in L.spikes)
                if (s.cand && !s.committed && pc > s.col * K.T - look) { s.committed = true; s.active = s.rank <= keep; }
            foreach (var e in L.ents)
                if (e.cand && !e.committed)
                {
                    float ex = e.type == "star" ? e.tx : e.x;
                    if (pc > ex - look) { e.committed = true; e.alive = e.rank <= keep; }
                }
        }

        void UpdPlayer(float dt)
        {
            bool l = Down(Key.LeftArrow) || Down(Key.A), r = Down(Key.RightArrow) || Down(Key.D), dn = Down(Key.DownArrow) || Down(Key.S);
            bool jump = Hit(Key.Space) || Hit(Key.UpArrow) || Hit(Key.W);
            bool jh = Down(Key.Space) || Down(Key.UpArrow) || Down(Key.W);
            P.t += dt; P.cd -= dt; P.atk -= dt; if (P.inv > 0) P.inv -= dt; if (P.kb > 0) P.kb -= dt; if (P.drop > 0) P.drop -= dt;
            bool sprint = Down(Key.LeftShift) || Down(Key.RightShift);
            float spd = (sprint ? 262f : 205f) * (G.nene ? .6f : 1f);
            if (P.frozen > 0) { P.frozen -= dt; P.vx = 0; }
            else if (P.kb <= 0)
            {
                int dir = (r ? 1 : 0) - (l ? 1 : 0);
                if (dir != 0) { P.face = dir; float a = (P.onGround ? 2800f : 1700f) * dt; P.vx += Mathf.Clamp(dir * spd - P.vx, -a, a); }
                else { float f = (P.onGround ? 3200f : 900f) * dt; P.vx = Mathf.Abs(P.vx) <= f ? 0 : P.vx - Sg(P.vx) * f; }
                if (jump) P.jbuf = .12f;
                if (P.onGround) P.coy = .1f; else P.coy -= dt;
                P.jbuf -= dt;
                if (P.jbuf > 0 && P.coy > 0) { P.vy = -662; P.jbuf = 0; P.coy = 0; Snd("jump"); P.jumpHeld = true; }
                if (!jh && P.vy < -250 && P.jumpHeld) { P.vy *= .55f; P.jumpHeld = false; }
                if (dn && P.onGround && P.plat != null && jump) { P.drop = .25f; P.y += 2; P.vy = 50; P.jbuf = 0; }
                if (Hit(Key.F) || Hit(Key.X) || Hit(Key.J) || (Down(Key.F) && P.cd <= 0)) Fire();
                if (Hit(Key.Q)) { G.wi = (G.wi + 1) % G.weapons.Count; Snd("ui"); }
            }
            P.vy = Mathf.Min(P.vy + K.GRAV * dt, K.MAXFALL);
            P.plat = null; Move(P, dt, P.drop);
            if (P.onGround)
            {
                int col = Mathf.FloorToInt((P.x + P.w / 2f) / K.T); bool ok = col >= 4 && col < L.N - 4;
                for (int d = -3; ok && d <= 3; d++) if (L.g[col + d] < 0 || Mathf.Abs(L.g[col + d] - L.g[col]) > 1) ok = false;
                if (ok)
                {
                    bool nearSp = false;
                    foreach (var s in L.spikes) if (s.active && Mathf.Abs(s.col - col) <= 2) nearSp = true;
                    if (!nearSp) P.safeX = P.x;
                }
            }
            if (P.y > K.H + 60)
            {
                int dm = Mathf.RoundToInt(K.BASEDMG * dda.DmgMul);
                G.hp -= dm; Snd("hit"); shake = .3f; dda.OnDamage(dm, Mathf.Max(0, G.hp));
                if (G.hp <= 0) { Die("pit"); return; }
                int col = Mathf.Clamp(Mathf.FloorToInt(P.safeX / K.T), 0, L.N - 1);
                P.x = col * K.T + 6; P.y = L.g[col] * K.T - P.h - 2; P.vx = 0; P.vy = 0; P.inv = 1.5f;
            }
            P.x = Mathf.Clamp(P.x, 0, L.N * K.T - P.w);
            foreach (var s in L.spikes)
            {
                if (!s.active) continue;
                var rr = new Rect(s.col * K.T + 7, L.g[s.col] * K.T - 16, 18, 16);
                if (Ov(BR(P), rr)) { Hurt(rr.x + 11); if (P.inv > 1.2f) P.vy = -380; }
            }
        }

        void UpdEnt(Ent e, float dt)
        {
            float pc = P.x + P.w / 2f, ec = e.x + e.w / 2f;
            if (e.flash > 0) e.flash -= dt;
            if (!e.alive) return;
            e.t += dt;
            float spm = dda.SpeedMul * (G.nene ? 1.15f : 1f);   // teyze yanındayken düşmanlar da görece hızlı
            switch (e.type)
            {
                case "spike":
                    {
                        bool near = Mathf.Abs(pc - ec) < 180 * ai.SpikeSense; e.angry = near; float sp = (near ? 100f * ai.SpikeSpeed : 56f) * spm;
                        e.x += e.dir * sp * dt;
                        if (e.x < e.minX) { e.x = e.minX; e.dir = 1; }
                        if (e.x + e.w > e.maxX) { e.x = e.maxX - e.w; e.dir = -1; }
                        e.face = e.dir; break;
                    }
                case "ghost":
                    {
                        e.x += e.dir * 46f * spm * dt;
                        if (e.x < e.minX) { e.x = e.minX; e.dir = 1; }
                        if (e.x + e.w > e.maxX) { e.x = e.maxX - e.w; e.dir = -1; }
                        e.y = e.baseY + Mathf.Sin(e.t * 2f) * 8f; e.face = e.dir; break;
                    }
                case "dubjac":
                    {
                        if (!e.aggro && Mathf.Abs(pc - ec) < 340 * ai.ChaseRange)
                        {
                            int cnt = 0; foreach (var o in L.ents) if (o.type == "dubjac" && o.alive && o.aggro) cnt++;
                            if (cnt < 2) e.aggro = true;
                        }
                        if (e.aggro)
                        {
                            float dir = Sg(pc - ec); if (dir == 0) dir = e.face; e.face = (int)dir;
                            float dy = Mathf.Abs((P.y + P.h) - (e.y + e.h));
                            bool near = Mathf.Abs(pc - ec) < 48 && dy < 54; e.near = near;
                            if (near) { e.vx = 0; e.atkT += dt; } else { e.vx = dir * 135f * spm * ai.ChaseSpeed; e.atkT = 0; }
                            if (e.onGround && !near)
                            {
                                int ahead = Mathf.FloorToInt((ec + dir * (e.w / 2f + 10)) / K.T);
                                int ar = L.g[Mathf.Clamp(ahead, 0, L.N - 1)], mr = RowAt(ec);
                                if (e.hitX || ar < 0 || (ar < mr && ar >= 0 && mr - ar >= 1)) e.vy = -610;
                            }
                        }
                        e.vy = Mathf.Min(e.vy + K.GRAV * dt, K.MAXFALL); Move(e, dt, 0);
                        if (e.y > K.H + 80) { int col = Mathf.Clamp(Mathf.FloorToInt(pc / K.T) - 9, 2, L.N - 3); e.x = col * K.T; e.y = L.g[col] * K.T - e.h - 2; e.vy = 0; }
                        break;
                    }
                case "shade":
                    {
                        e.face = pc > ec ? 1 : -1; e.cd -= dt;
                        if (Mathf.Abs(pc - ec) < 430 * ai.ShadeRange && e.cd <= 0 && NearView(ec, 0))
                        {
                            float ox = ec, oy = e.y + 12, tx = pc, ty = P.y + P.h / 2f, dx = tx - ox, dy = ty - oy, ln = Mathf.Sqrt(dx * dx + dy * dy); if (ln < .001f) ln = 1;
                            L.orbs.Add(new Orb { x = ox, y = oy, vx = dx / ln * 150f, vy = dy / ln * 150f, life = 4.5f });
                            e.cd = 3.2f * dda.CdMul * ai.ShadeCd; e.cast = .3f; Snd("wand");
                        }
                        if (e.cast > 0) e.cast -= dt;
                        break;
                    }
                case "star":
                    {
                        if (e.state == "wait") { if (Mathf.Abs(pc - e.tx) < 300) { e.state = "warn"; e.wt = 1.2f; } }
                        else if (e.state == "warn") { e.wt -= dt; if (e.wt <= 0) { e.state = "fall"; e.y = -30; e.vy = 0; e.x = e.tx - e.w / 2f; } }
                        else if (e.state == "fall")
                        {
                            e.vy = Mathf.Min(e.vy + 900f * dt, 620f); e.y += e.vy * dt; e.rot += dt * 8f;
                            float gy = RowAt(e.tx) * K.T;
                            if (gy >= 0 && e.y + e.h >= gy) { e.alive = false; Burst(e.tx, gy - 6, HC("#ff4a4a"), 10); }
                            else if (e.y > K.H) e.alive = false;
                        }
                        break;
                    }
                case "turtle":
                    {
                        e.x += e.dir * 22f * dt;
                        if (e.x < e.minX) { e.x = e.minX; e.dir = 1; }
                        if (e.x + e.w > e.maxX) { e.x = e.maxX - e.w; e.dir = -1; }
                        float tg = RowAt(e.x + e.w / 2f) * K.T; if (tg > 0 && tg < K.H) e.y = tg - e.h;     // zemini takip et
                        e.face = e.dir; break;
                    }
                case "bird":
                    {
                        if (!e.active && !e.spawned && pc > e.trig)
                        {
                            e.active = true; e.spawned = true; e.x = pc + K.W * .62f; e.bx = P.y + 2 + (UnityEngine.Random.value * 16f - 8f); e.y = e.bx; e.vx = -(130f + UnityEngine.Random.value * 40f);
                        }
                        if (e.active) { e.x += e.vx * dt; e.y = e.bx + Mathf.Sin(e.t * 3f) * 10f; if (e.x < pc - 800) e.alive = false; }
                        break;
                    }
            }
            // bağışlama (yanından geçmek)
            if (e.alive && !e.passed && HasSpare(e.type) && (e.type != "bird" || e.active) && pc > ec + 34 && Mathf.Abs(pc - ec) < 600)
            {
                e.passed = true; G.spared++;
                Fx sf;
                if (e.type == "turtle" || e.type == "bird") { sf = SpareFx(e.type); G.critterSparedN++; }
                else { sf = Pts(1f + .8f * Mathf.Min(1f, G.sparedN / 20f), false, true, false, true, false); G.sparedN++; }   // +0.8 → +1.5
                AddStat(sf, ec, e.y - 8, "fx.spared");
            }
            // temas
            if (e.alive && Hostile(e.type) && (e.type != "star" || e.state == "fall"))
            {
                var box = Hb(e);
                if (e.type == "dubjac" && e.near) { box.width += 14; if (e.face < 0) box.x -= 14; }
                if (e.type == "star") { box.x += 2; box.width -= 4; box.y += 2; box.height -= 4; }
                if (Ov(BR(P), box))
                {
                    if ((e.type == "spike" || e.type == "ghost") && P.vy > 40 && P.y + P.h - e.y < 24 + P.vy * .03f)
                    {
                        Dmg(e, 99, false);
                        P.vy = (Down(Key.Space) || Down(Key.UpArrow) || Down(Key.W)) ? -560 : -400; P.jumpHeld = false;
                        if (e.alive) e.alive = false;
                    }
                    else Hurt(e.x + e.w / 2f);
                }
            }
        }

        void UpdProj(float dt)
        {
            foreach (var p in L.proj)
            {
                p.t += dt; p.x += p.vx * dt; p.life -= dt;
                if (p.life <= 0) { p.dead = true; continue; }
                if (Solid(Mathf.FloorToInt(p.x / K.T), Mathf.FloorToInt(p.y / K.T))) { p.dead = true; Burst(p.x, p.y, HC("#e8e0c0"), 3); continue; }
                var r = new Rect(p.x - 6, p.y - 4, 12, 8);
                foreach (var e in L.ents)
                {
                    if (!e.alive || e.type == "star" || (e.type == "bird" && !e.active)) continue;
                    if (e.hitBy == p) continue;
                    if (Ov(r, Hb(e)))
                    {
                        if (e.type == "cactus") { p.dead = true; Burst(p.x, p.y, HC("#7ed957"), 4); break; }
                        e.hitBy = p; Dmg(e, p.dmg, true); p.pierce--;
                        if (p.pierce <= 0) { p.dead = true; break; }
                    }
                }
                foreach (var o in L.orbs)
                    if (!o.dead && Ov(r, new Rect(o.x - 7, o.y - 7, 14, 14))) { o.dead = true; Burst(o.x, o.y, HC("#a070ff"), 6); if (p.k == "arrow") p.dead = true; }
                foreach (var s in L.statues)
                    if (!s.broken && Ov(r, new Rect(s.x, s.row * K.T - 72, 40, 72))) { BreakStatue(s); p.dead = true; }
            }
            L.proj.RemoveAll(p => p.dead);
            foreach (var o in L.orbs)
            {
                o.t += dt; o.x += o.vx * dt; o.y += o.vy * dt; o.life -= dt;
                if (o.life <= 0 || Solid(Mathf.FloorToInt(o.x / K.T), Mathf.FloorToInt(o.y / K.T))) o.dead = true;
                if (!o.dead && Ov(BR(P), new Rect(o.x - 6, o.y - 6, 12, 12))) { o.dead = true; Hurt(o.x); }
            }
            L.orbs.RemoveAll(o => o.dead);
            foreach (var s in L.slashes) s.t += dt;
            L.slashes.RemoveAll(s => s.t >= .15f);
        }

        void UpdFx(float dt)
        {
            foreach (var p in L.parts) { p.t += dt; p.vy += 500f * dt; p.x += p.vx * dt; p.y += p.vy * dt; }
            L.parts.RemoveAll(p => p.t >= p.life);
            foreach (var f in L.floats) { f.t += dt; f.y -= 26f * dt; }
            L.floats.RemoveAll(f => f.t >= 1.6f);
            if (shake > 0) shake -= dt;
        }
    }
}
