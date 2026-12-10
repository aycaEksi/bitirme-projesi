using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Vitaluna
{
    /// <summary>Mod B: oyuncu etiketleri, başarı puanı, Prens sonu senaryosu ve NPC metinlerinin önceden istenmesi.</summary>
    public partial class VitalunaGame
    {
        public Ai ai = new Ai();

        class Story
        {
            public bool wed, late; public string tier, fate, main; public List<string> labels; public bool disapprove; public float pm, success, reign, choices;
            public string Key() { return (wed ? (disapprove ? "wedx" : "wed") : "fate") + "." + tier + "." + fate + "." + main + "." + (late ? "late" : "ok"); }
        }

        // ------------------------------------------------------------ etiketler ve başarı
        List<string> Labels()
        {
            var l = new List<string>(); float mins = G.time / 60f;
            if (S[3] > .6f && S[1] < .5f) l.Add("aggressive"); else if (S[3] < .4f && S[1] >= .5f) l.Add("peaceful");
            if (S[4] > .6f) l.Add("greedy"); else if (S[4] < .35f) l.Add("generous");
            if (S[2] > .6f) l.Add("curious"); else if (S[2] < .4f && S[3] < .5f) l.Add("passive");
            if (S[0] > .6f) l.Add("kind"); else if (S[0] < .4f) l.Add("careless");
            if (mins > 50f) l.Add("slow"); else if (mins < 20f) l.Add("swift");
            if (G.deaths >= 8) l.Add("reckless"); else if (G.deaths <= 1) l.Add("steady");
            if (l.Count == 0) l.Add("balanced");
            return l;
        }
        static string MainLabel(List<string> l)
        {
            foreach (var k in new[] { "aggressive", "greedy", "peaceful", "passive" }) if (l.Contains(k)) return k;
            return "other";
        }
        /// <summary>0..1 başarı: ölüm sayısı, bölümleri kalan canla bitirme, hız ve (varsa) Nene ile kaybedilen zaman.
        /// Yeterli oyuncu verisi varsa (sunucu /api/benchmarks) ölüm ve hız, diğer oyuncuların dağılımına göre yüzdelik olarak puanlanır.</summary>
        float Success()
        {
            float mins = G.time / 60f;
            float deathFixed = 1f - Mathf.Min(G.deaths, 10) / 10f;
            float speedFixed = Mathf.Clamp01((60f - mins) / 45f);
            float deathS = ai.BenchOk ? 1f - ai.Percentile(ai.BenchDeaths, G.deaths) : deathFixed;
            float speedS = ai.BenchOk ? 1f - ai.Percentile(ai.BenchMinutes, mins) : speedFixed;
            float hpS = G.clears > 0 ? Mathf.Clamp01(G.hpSum / G.clears / K.MAXHP) : .5f;
            float v = .4f * deathS + .3f * hpS + .3f * speedS - .06f * G.neneTimes;
            return Mathf.Clamp01(v);
        }
        static string Tier3(float v) { return v >= .66f ? "high" : v >= .4f ? "medium" : "low"; }

        Story BuildStory()
        {
            var s = new Story { pm = PM(), success = Success(), late = G.time > K.LATE_SECONDS, labels = Labels() };
            s.main = MainLabel(s.labels);
            float ch = Mathf.Clamp(.04f * (G.goodC - G.badC), -.12f, .12f);   // Büyücü / Teyze / Kıyafet seçimleri
            s.choices = ch;
            s.wed = !s.late && s.pm >= .40f && s.success >= .35f && (.3f * s.pm + .7f * s.success + ch) >= .55f;
            s.disapprove = s.wed && s.pm < .55f;   // evlenir ama ahlaki kararlarından memnun değildir
            s.reign = .3f * s.pm + .2f * s.success + .3f * (1f - S[3]) + .2f * (1f - S[4]) + s.choices * .5f;
            s.tier = s.reign >= .70f ? "golden" : s.reign >= .58f ? "steady" : s.reign >= .45f ? "troubled" : "ruinous";
            s.fate = G.coins < 5 ? "beggar" : G.coins < 25 ? "knight" : "queen";
            return s;
        }

        string TraitsJson(List<string> l)
        {
            var sb = new StringBuilder("["); for (int i = 0; i < l.Count; i++) { if (i > 0) sb.Append(','); sb.Append(J.S(l[i])); }
            return sb.Append(']').ToString();
        }

        // Dil modelinin yanlış anlamaması için seçimler açık cümlelerle verilir ("kept" gibi belirsiz kelimeler yok)
        static string ChoiceText(string kind, string a)
        {
            if (kind == "dress") return a == "stole" ? "STOLE a dress from the washing line" : a == "kept" ? "did NOT steal; kept her own muddy clothes (she is NOT wearing a stolen dress)" : "never met the dress choice";
            if (kind == "mage") return a == "learn" ? "asked the wizard to teach her magic honestly" : a == "steal" ? "STOLE the wizard's wand" : "never met the wizard";
            return a == "helped" ? "agreed to walk with the slow old woman" : a == "refused" ? "refused to help the old woman" : "never met the old woman";
        }

        string[] PrinceKeys(Story s)
        {
            if (!s.wed)
            {
                if (s.late) return new[] { "pr.late1", "pr.late2", "pr.late3" };
                return new[] { "pr.n1", s.pm < .4f ? "pr.n2a" : "pr.n2b", S[4] > .6f ? "pr.n3a" : "pr.n3b" };
            }
            if (s.disapprove) return new[] { "pr.w1", S[1] > .6f ? "pr.w2a" : S[3] > .6f ? "pr.w2b" : "pr.w2c", G.dress ? "pr.w3a" : "pr.w3b", "pr.wdis", "pr.w4" };
            return new[] { "pr.w1", S[1] > .6f ? "pr.w2a" : S[3] > .6f ? "pr.w2b" : "pr.w2c", G.dress ? "pr.w3a" : "pr.w3b", "pr.w4" };
        }

        static string TierMeaning(string t)
        {
            switch (t)
            {
                case "golden": return "a golden age: the realm prospers, people love the queen";
                case "steady": return "a steady, decent reign with small worries";
                case "troubled": return "a troubled reign: unrest, mistrust at court, hard choices that backfire";
                default: return "a ruinous reign: the marriage was won but ruling it goes badly wrong";
            }
        }
        static string TraitMeaning(string t)
        {
            switch (t)
            {
                case "aggressive": return "she solves problems by force; ministers fear her, neighbours arm themselves";
                case "peaceful": return "she settles disputes by listening and mercy; alliances grow";
                case "greedy": return "she hoards and taxes heavily; coffers are full but hearts are empty";
                case "passive": return "she hesitates and delegates; others fill the power vacuum";
                default: return "her mixed temperament makes her unpredictable but human";
            }
        }
        static string FateMeaning(string f)
        {
            return f == "beggar" ? "she has almost no coins and ends up poor, begging by the palace gates"
                 : f == "knight" ? "she becomes a modest, respected knight of the realm"
                 : "she becomes a wealthy, independent queen of her own fortune without the Prince";
        }

        // ------------------------------------------------------------ NPC metinleri (LLM) – önceden iste
        string CommonFacts(int pagesNote = 0)
        {
            var lb = Labels();
            return J.Obj("level", (G.lvl + 1) + " of 10", "traits", TraitsJson(lb), "kindness", Tier3(PM()), "style", Tier3(Success()), "wearing_stolen_dress", G.dress);
        }

        string BasePages(string[] keys)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < keys.Length; i++) { if (i > 0) sb.Append(" || "); sb.Append(Loc.T(keys[i])); }
            return sb.ToString();
        }

        void PrefetchDialog(string npc, string[] keys, string kindHint)
        {
            if (!ai.On) return;
            ai.Request(Ai.KeyOf(keys), npc, keys.Length, npc == "letter" ? 230 : 190, CommonFacts(),
                kindHint + " Keep every practical piece of information of the base text (what to do, how threats behave) and the character's voice. Base text (" + keys.Length + " page(s), separated by ||): " + BasePages(keys), npc != "letter");
        }

        void PrefetchLevel()
        {
            if (!ai.On) return;
            foreach (var ev in L.events)
            {
                if (ev.type == "mage") PrefetchDialog("mage", new[] { "mage.1", "mage.2", "mage.3" }, "Wizard offering Luna a choice: learn magic or steal it.");
                else if (ev.type == "nene") PrefetchDialog("nene", new[] { "nene.1", "nene.2" }, "Nene asks Luna to walk with her.");
                else if (ev.type == "dress") PrefetchDialog("dress", new[] { "dress.1", "dress.2" }, "Narration: Luna is muddy and a washing line of dresses hangs nearby.");
                else if (ev.type == "angel")
                {
                    string label; int a, d; Classify(out label, out a, out d);
                    bool good = label == "angel", late = G.lvl >= 8;
                    var keys = good ? (late ? new[] { "angel.l1", "angel.l2" } : new[] { "angel.1", "angel.2", "angel.3" })
                                    : (late ? new[] { "az.l1", "az.l2" } : new[] { "az.1", "az.2", "az.3" });
                    PrefetchDialog(good ? "angel" : "azrail", keys, good ? "Melek warns and encourages Luna about the road ahead." : "Azrail teases and tempts Luna about the road ahead.");
                }
            }
            if (L.cfg.prince) { ai.FetchBench(); PrefetchPrince(BuildStory()); }
            // mektuplar en son (NPC olayları ve Prens önce sıraya girer)
            // Mektuplar: bölümdeki tüm mektuplar (en çok 8), 4'erli toplu isteklerle; anahtar bölüme özel
            var lk = new List<string>();
            foreach (var it in L.items) if (it.type == "letter" && lk.Count < 8) lk.Add("letter." + it.idx);
            for (int b0 = 0; b0 < lk.Count; b0 += 4)
            {
                var grp = lk.GetRange(b0, Mathf.Min(4, lk.Count - b0)); var single = new string[grp.Count];
                for (int i = 0; i < grp.Count; i++) single[i] = LetterKey(grp[i]);
                ai.Request("batch|" + string.Join(",", single), "letter", grp.Count, 230, CommonFacts(),
                    "Short hand-written letters Luna finds on the road, one per page, in the same order. Rewrite each freshly keeping its core idea; subtly echo how the player has been travelling. Base letters (separated by ||): " + BasePages(grp.ToArray()), false, single);
            }
        }

        public string LetterKey(string letterKey) { return Ai.KeyOf(new[] { letterKey }) + "@" + G.lvl; }

        string PrinceAiKey(Story s) { return Ai.KeyOf(PrinceKeys(s)) + "#ai6"; }

        // Prens konuşması: yapay zeka sayfaları varsa onlar (4–8 sayfa), yoksa hazır metin
        Dlg PrinceDialog(Story s, string[] keys)
        {
            var ov = ai.Get(PrinceAiKey(s));
            Log("npc_use", J.Obj("key", PrinceAiKey(s), "used_llm", ov != null));
            if (ov == null) return MkDlg(Loc.T("n.prince"), keys);
            var d = new Dlg { name = Loc.T("n.prince"), btn = Loc.T("btn.continue") };
            foreach (var pg in ov) d.pages.Add(pg);
            return d;
        }

        string EpKey(Story s) { return (Loc.Lang == 1 ? "tr|ep|" : "en|ep|") + s.Key(); }

        void PrefetchPrince(Story s)
        {
            if (!ai.On) return;
            var keys = PrinceKeys(s);
            string facts = J.Obj("outcome", s.wed ? "will marry Luna" : "will not marry Luna", "traits", TraitsJson(s.labels), "kindness", Tier3(s.pm), "style", Tier3(s.success),
                                 "wearing_stolen_dress", G.dress, "arrived_very_late", s.late, "walked_with_slow_old_woman", G.neneTimes > 0, "wizard_choice", ChoiceText("mage", G.mageAns), "old_woman_choice", ChoiceText("nene", G.neneAns), "dress_choice", ChoiceText("dress", G.dressAns),
                                 "killed_innocent_creatures", G.critterKills);
            ai.Request(PrinceAiKey(s), "princesay", 6, 200, facts,
                "The Prince speaks to Luna in his own voice over exactly 6 consecutive pages (each at most 200 characters), like a real conversation: he greets her, comments on how she travelled (her traits, kills and mercy, speed and deaths), comments on her three moral choices (wizard / old woman / dress) exactly as stated in the facts (never invent a choice, never mention a choice marked 'never met'), then " +
                (s.wed ? (s.disapprove ? "reluctantly accepts, openly stating that he is NOT satisfied with her moral choices (be specific)" : "proposes marriage warmly") : "gently but clearly declines to marry her") +
                " on the last pages. Keep the spirit of these base beats: " + BasePages(keys), true);
            PrefetchEpilogue(s);
        }

        void PrefetchEpilogue(Story s)
        {
            if (!ai.On) return;
            string facts = J.Obj("outcome", s.wed ? "married the Prince" : "did not marry the Prince", "reign", s.wed ? s.tier : "none", "fate_if_alone", s.wed ? "none" : s.fate,
                                 "traits", TraitsJson(s.labels), "kindness", Tier3(s.pm), "skill_and_speed", Tier3(s.success), "wore_stolen_dress", G.dress, "wasted_time_with_old_woman", G.neneTimes > 0, "killed_innocent_creatures", G.critterKills, "wizard_choice", ChoiceText("mage", G.mageAns), "old_woman_choice", ChoiceText("nene", G.neneAns), "dress_choice", ChoiceText("dress", G.dressAns), "arrived_very_late", s.late);
            string hint = s.wed
                ? "Epilogue (3-4 sentences) of Luna's marriage: " + TierMeaning(s.tier) + (s.disapprove ? " The Prince married her despite being dissatisfied with her morals, which colours their marriage." : "") + ". Her dominant trait: " + TraitMeaning(s.main) + ". Weave in her three moral choices (wizard / old woman / dress) exactly as stated in the facts; never invent a choice that is not stated, and never say she stole a dress unless the facts say she STOLE one. Show it through concrete events; end with one memorable closing line."
                : "Epilogue (3-4 sentences) of Luna's future after the Prince did not marry her" + (s.late ? " (she arrived far too late)" : "") + ": " + FateMeaning(s.fate) +
                  ". Her dominant trait: " + TraitMeaning(s.main) + ". Show it through concrete events; end with one memorable closing line.";
            ai.Request(EpKey(s), "prince", 1, 330, facts, hint, true);
        }

        // ------------------------------------------------------------ hazır (yedek) final metni
        string CannedEpilogue(Story s)
        {
            string a = s.wed ? Loc.T("ep.wed." + s.tier) : Loc.T("fate." + s.fate);
            return a + " " + Loc.T("ep.tag." + s.main);
        }

        IEnumerator EpilogueRoutine(Story s)
        {
            string key = EpKey(s);
            G.endWait = true;
            for (int attempt = 0; attempt < 3 && ai.Get(key) == null; attempt++)
            {
                if (!ai.Waiting(key)) { ai.ForceRetry(key); PrefetchEpilogue(s); }
                float t = 0f; while (ai.Waiting(key) && t < Ai.TIMEOUT + 2f) { t += Time.unscaledDeltaTime; yield return null; }
                if (ai.Get(key) == null) yield return new WaitForSecondsRealtime(3f);
            }
            var got = ai.Get(key);
            G.endTxt = got != null ? got[0] : CannedEpilogue(s);
            G.endWait = false;
            Log("npc_use", J.Obj("key", key, "used_llm", got != null, "scenario", s.Key(), "reign", s.reign, "success", s.success, "pm", s.pm, "deaths", G.deaths, "minutes", G.time / 60f,
                                 "traits", TraitsJson(s.labels), "acts", ai.ActsJson()));
        }
    }
}
