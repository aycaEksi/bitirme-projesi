using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Vitaluna
{
    /// <summary>
    /// Mod B yapay zeka katmanı:
    ///  1) NPC metinleri için dil modeli istemcisi (sunucudaki /api/npc/say; başarısızsa oyun hazır metni kullanır),
    ///  2) pM kişiselleştirme (nadir davranışa daha çok ağırlık),
    ///  3) düşman davranışı için Thompson örneklemeli çok kollu bandit.
    /// Mod A'da hiçbiri çalışmaz: On == false iken tüm çarpanlar 1, ağırlıklar 1.
    /// </summary>
    public class Ai
    {
        MonoBehaviour host; Dda dda;
        public bool On { get { return dda != null && dda.On; } }

        public void Init(MonoBehaviour h, Dda d)
        {
            host = h; dda = d; LoadBandit();
        }

        public void ResetRun()
        {
            cache.Clear(); pend.Clear(); queue.Clear(); failedAt.Clear(); inflight = 0; coolUntil = 0f; acts.Clear(); actTotal = 0;
            winT = 0; winStartDmg = 0; winStartDeaths = 0;
            PickArm("run_start", -1f, 0f);
        }

        // ================================================================ 1) NPC dil modeli
        public const float TIMEOUT = 13f;
        Dictionary<string, string[]> cache = new Dictionary<string, string[]>();
        HashSet<string> pend = new HashSet<string>();
        public int LlmOk, LlmFail;

        public static string KeyOf(string[] keys) { return (Loc.Lang == 1 ? "tr|" : "en|") + string.Join(",", keys); }
        public string[] Get(string key) { string[] v; return cache.TryGetValue(key, out v) ? v : null; }
        public bool Asked(string key) { return cache.ContainsKey(key) || pend.Contains(key); }
        public bool Waiting(string key) { return pend.Contains(key); }

        class Job { public string key, npc, facts, hint; public int pages, maxChars; public string[] split; }
        List<Job> queue = new List<Job>();
        int inflight; float coolUntil;
        Dictionary<string, float> failedAt = new Dictionary<string, float>();
        const int MAX_PARALLEL = 2;

        /// <summary>Bir NPC için metin iste (kuyruğa girer; aynı anda en çok 2 istek). split: toplu istekte sonuçların ayrı ayrı yazılacağı anahtarlar.</summary>
        public void Request(string key, string npc, int pages, int maxChars, string factsJson, string hint, bool urgent = false, string[] split = null)
        {
            if (!On || Asked(key)) return;
            float now = Time.realtimeSinceStartup;
            float fa;
            if (!urgent)
            {
                if (now < coolUntil) return;                                                    // kota (429) sonrası kısa süre dinlen
                if (failedAt.TryGetValue(key, out fa) && now - fa < 90f) return;                // yakın zamanda başarısız oldu, tekrar yağdırma
            }
            pend.Add(key);
            var j = new Job { key = key, npc = npc, pages = pages, maxChars = maxChars, facts = factsJson, hint = hint, split = split };
            if (urgent) queue.Insert(0, j); else queue.Add(j);
            Pump();
        }

        public void ForceRetry(string key) { failedAt.Remove(key); }

        void Pump()
        {
            while (inflight < MAX_PARALLEL && queue.Count > 0)
            {
                var j = queue[0]; queue.RemoveAt(0); inflight++;
                host.StartCoroutine(Run(j.key, j.npc, j.pages, j.maxChars, j.facts, j.hint, j.split));
            }
        }

        IEnumerator Run(string key, string npc, int pages, int maxChars, string factsJson, string hint, string[] split)
        {
            float t0 = Time.realtimeSinceStartup;
            string body = "{\"npc\":" + J.S(npc) + ",\"lang\":" + J.S(Loc.Lang == 1 ? "tr" : "en") + ",\"pages\":" + pages + ",\"max_chars\":" + maxChars +
                          ",\"facts\":" + factsJson + ",\"hint\":" + J.S(hint) + "}";
            var req = new UnityWebRequest(dda.Url + "/api/npc/say", "POST");
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = (int)TIMEOUT;
            yield return req.SendWebRequest();
            string src = "fallback", reason = "", model = ""; string[] got = null;
            if (req.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    var r = JsonUtility.FromJson<SayResp>(req.downloadHandler.text);
                    reason = r.reason ?? ""; model = r.model ?? "";
                    if (r.source == "llm")
                    {
                        if (pages == 1 && !string.IsNullOrEmpty(r.text)) got = new[] { r.text };
                        else if (r.pages != null && (r.pages.Length == pages || (npc == "princesay" && r.pages.Length >= 4 && r.pages.Length <= 8))) got = r.pages;
                    }
                }
                catch (Exception) { reason = "parse"; }
            }
            else reason = "net";
            req.Dispose();
            pend.Remove(key); inflight--;
            if (got != null)
            {
                cache[key] = got; src = "llm"; LlmOk++;
                if (split != null && split.Length == got.Length) for (int i = 0; i < split.Length; i++) cache[split[i]] = new[] { got[i] };
            }
            else
            {
                LlmFail++; failedAt[key] = Time.realtimeSinceStartup;
                if (split != null) foreach (var k in split) failedAt[k] = Time.realtimeSinceStartup;
                if (reason.Contains("429")) coolUntil = Time.realtimeSinceStartup + 60f;
            }
            int ms = Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f);
            dda.Log("npc_say", J.Obj("npc", npc, "key", key, "source", src, "ms", ms, "reason", reason, "model", model, "lang", Loc.Lang == 1 ? "tr" : "en",
                "text", got != null ? string.Join(" || ", got) : ""));
            Pump();
        }

        [Serializable] class SayResp { public string text; public string[] pages; public string source; public string reason; public string model; public int ms; }

        // ---- diğer oyuncuların dağılımı (sunucu /api/benchmarks): başarı puanı yüzdelik olarak hesaplanır
        public bool BenchOk; public float[] BenchMinutes = new float[0], BenchDeaths = new float[0];
        [Serializable] class BenchResp { public int n; public float[] minutes; public float[] deaths; }
        public void FetchBench() { if (On) host.StartCoroutine(BenchRun()); }
        IEnumerator BenchRun()
        {
            var req = UnityWebRequest.Get(dda.Url + "/api/benchmarks"); req.timeout = 5;
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
                try
                {
                    var r = JsonUtility.FromJson<BenchResp>(req.downloadHandler.text);
                    if (r != null && r.n >= 15 && r.minutes != null && r.deaths != null) { BenchMinutes = r.minutes; BenchDeaths = r.deaths; BenchOk = true; }
                }
                catch (Exception) { }
            req.Dispose();
        }
        /// <summary>v değerinin sıralı örnek içindeki oranı (0..1): v'den küçük (+ eşitlerin yarısı).</summary>
        public float Percentile(float[] sorted, float v)
        {
            if (sorted == null || sorted.Length == 0) return .5f;
            int lo = 0, eq = 0; foreach (var x in sorted) { if (x < v - 1e-4f) lo++; else if (Mathf.Abs(x - v) <= 1e-4f) eq++; }
            return (lo + .5f * eq) / sorted.Length;
        }

        // ================================================================ 2) pM kişiselleştirme (nadirlik ağırlığı)
        Dictionary<string, int> acts = new Dictionary<string, int>();
        int actTotal;
        const int KINDS = 12;

        /// <summary>Bu oyuncuda sık tekrarlanan eylem az, nadir eylem çok pM değiştirir. w ∈ [0.5, 2].</summary>
        public float Weight(string action)
        {
            if (!On || string.IsNullOrEmpty(action)) return 1f;
            int c; acts.TryGetValue(action, out c);
            float p = (c + 1f) / (actTotal + KINDS);
            float w = Mathf.Clamp((-Mathf.Log(p, 2f)) / Mathf.Log(KINDS, 2f), .75f, 1.25f);
            acts[action] = c + 1; actTotal++;
            return w;
        }

        public string ActsJson()
        {
            var sb = new StringBuilder("{"); bool f = true;
            foreach (var kv in acts) { if (!f) sb.Append(','); f = false; sb.Append(J.S(kv.Key)).Append(':').Append(kv.Value); }
            return sb.Append('}').ToString();
        }

        // ================================================================ 3) Davranış bandit'i (Thompson örneklemesi)
        public static readonly string[] Arms = { "balanced", "rusher", "sniper", "ambusher" };
        float[] al = { 1, 1, 1, 1 }, be = { 1, 1, 1, 1 };
        public int Arm;
        public string Profile { get { return On ? Arms[Arm] : "balanced"; } }
        public const float BAND_MIN = .5f, BAND_MAX = 2f, BAND_WINDOW = 30f;     // 30 sn'de 0.5–2 kalp kaybı = "ne çok kolay ne çok zor"
        float winT, winStartDmg; int winStartDeaths;
        System.Random rnd = new System.Random();

        // düşman çarpanları (balanced = 1, Mod A = 1)
        public float ChaseRange { get { return On ? Pick(1f, 1.4f, .8f, .55f) : 1f; } }
        public float ChaseSpeed { get { return On ? Pick(1f, 1.15f, .9f, 1.25f) : 1f; } }
        public float SpikeSense { get { return On ? Pick(1f, 1.4f, 1f, .65f) : 1f; } }
        public float SpikeSpeed { get { return On ? Pick(1f, 1.2f, 1f, 1.45f) : 1f; } }
        public float ShadeCd { get { return On ? Pick(1f, 1.3f, .7f, 1.1f) : 1f; } }
        public float ShadeRange { get { return On ? Pick(1f, 1f, 1.2f, 1f) : 1f; } }
        float Pick(float a, float b, float c, float d) { return Arm == 0 ? a : Arm == 1 ? b : Arm == 2 ? c : d; }

        public void OnDeath() { if (!On) return; be[Arm] += 1f; SaveBandit(); }

        public void BeginLevel()
        {
            if (!On) return;
            winT = 0; winStartDmg = 0; winStartDeaths = 0;
            PickArm("level_start", -1f, 0f);
        }

        /// <summary>Oyuncu kontrolündeyken her karede. dmg = bu bölümde toplam alınan hasar, deaths = bu bölümdeki ölümler.</summary>
        public void Tick(float dt, float dmg, int deaths)
        {
            if (!On) return;
            winT += dt;
            if (winT < BAND_WINDOW) return;
            float hearts = (dmg - winStartDmg) / K.HEART * (30f / winT);
            int d = deaths - winStartDeaths;
            float reward = (d == 0 && hearts >= BAND_MIN && hearts <= BAND_MAX) ? 1f : 0f;
            winT = 0; winStartDmg = dmg; winStartDeaths = deaths;
            al[Arm] += reward; be[Arm] += 1f - reward;
            SaveBandit();
            PickArm("window", reward, hearts);
        }

        void PickArm(string why, float reward, float hearts)
        {
            int prev = Arm, best = 0; float bv = -1f; var sb = new StringBuilder();
            for (int i = 0; i < 4; i++)
            {
                float s = SampleBeta(al[i], be[i]);
                sb.Append(Arms[i]).Append('=').Append(s.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).Append(' ');
                if (s > bv) { bv = s; best = i; }
            }
            Arm = best;
            if (dda != null && dda.On)
                dda.Log("bandit", J.Obj("why", why, "prev", Arms[prev], "arm", Arms[best], "reward", reward, "hearts", hearts,
                    "a", string.Join(",", Array.ConvertAll(al, x => J.Num(x))), "b", string.Join(",", Array.ConvertAll(be, x => J.Num(x))),
                    "reason", "Thompson: " + sb.ToString().Trim()));
        }

        float SampleBeta(float a, float b) { float x = SampleGamma(a), y = SampleGamma(b); return x / Mathf.Max(x + y, 1e-6f); }
        float Gauss() { double u1 = 1.0 - rnd.NextDouble(), u2 = rnd.NextDouble(); return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2)); }
        float SampleGamma(float k)   // Marsaglia–Tsang
        {
            if (k < 1f) return SampleGamma(k + 1f) * Mathf.Pow((float)rnd.NextDouble() + 1e-6f, 1f / k);
            float d = k - 1f / 3f, c = 1f / Mathf.Sqrt(9f * d);
            for (int i = 0; i < 40; i++)
            {
                float x = Gauss(), v = 1f + c * x; if (v <= 0) continue; v = v * v * v;
                float u = (float)rnd.NextDouble();
                if (Mathf.Log(Mathf.Max(u, 1e-6f)) < .5f * x * x + d - d * v + d * Mathf.Log(v)) return d * v;
            }
            return d;
        }

        void LoadBandit()
        {
            try
            {
                string s = PlayerPrefs.GetString("vt_bandit", "");
                var p = s.Split(';');
                if (p.Length == 4)
                    for (int i = 0; i < 4; i++)
                    {
                        var ab = p[i].Split(',');
                        al[i] = float.Parse(ab[0], System.Globalization.CultureInfo.InvariantCulture); be[i] = float.Parse(ab[1], System.Globalization.CultureInfo.InvariantCulture);
                    }
            }
            catch (Exception) { for (int i = 0; i < 4; i++) { al[i] = 1; be[i] = 1; } }
        }
        void SaveBandit()
        {
            try
            {
                var sb = new StringBuilder();
                for (int i = 0; i < 4; i++) { if (i > 0) sb.Append(';'); sb.Append(J.Num(al[i])).Append(',').Append(J.Num(be[i])); }
                PlayerPrefs.SetString("vt_bandit", sb.ToString());
            }
            catch (Exception) { }
        }
    }
}
