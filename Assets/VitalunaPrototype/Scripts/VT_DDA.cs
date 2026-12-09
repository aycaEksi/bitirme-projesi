using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Vitaluna
{
    // ------------------------------------------------------------------ küçük JSON yardımcıları
    public static class J
    {
        public static string Esc(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder();
            foreach (char c in s)
            {
                if (c == '"') sb.Append("\\\""); else if (c == '\\') sb.Append("\\\\");
                else if (c == '\n') sb.Append("\\n"); else if (c == '\r') { }
                else if (c < 32) sb.Append(' '); else sb.Append(c);
            }
            return sb.ToString();
        }
        public static string Num(float f) { return f.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }
        public static string S(string s) { return "\"" + Esc(s) + "\""; }
        public static string B(bool b) { return b ? "true" : "false"; }
        /// <summary>("a",1f,"b",2f) -> {"a":1,"b":2}</summary>
        public static string Obj(params object[] kv)
        {
            var sb = new StringBuilder("{");
            for (int i = 0; i + 1 < kv.Length; i += 2)
            {
                if (i > 0) sb.Append(',');
                sb.Append(S((string)kv[i])).Append(':');
                object v = kv[i + 1];
                if (v is string) sb.Append(v.ToString().StartsWith("{") || v.ToString().StartsWith("[") ? v.ToString() : S((string)v));
                else if (v is bool) sb.Append(B((bool)v));
                else if (v is int) sb.Append(((int)v).ToString());
                else if (v is float) sb.Append(Num((float)v));
                else if (v is double) sb.Append(Num((float)(double)v));
                else sb.Append("null");
            }
            return sb.Append('}').ToString();
        }
    }

    // ------------------------------------------------------------------ sayaçlar (projedeki PlayerDataCollector ile aynı alanlar)
    public class Counters
    {
        public float time, damageTaken, damageDealt;
        public int deaths, damageEvents, kills, shotsFired, shotsHit;
        public Counters Clone() { return (Counters)MemberwiseClone(); }
        public string Json()
        {
            return J.Obj("elapsed_seconds", time, "deaths", deaths, "damage_events", damageEvents, "total_damage_taken", damageTaken,
                         "enemy_kills", kills, "shots_fired", shotsFired, "shots_hit", shotsHit, "total_damage_dealt", damageDealt);
        }
    }

    [Serializable] class PredictResp { public string label; public string source; public float conf; }

    /// <summary>
    /// Zorluk denetleyicisi + veri kaydı. Mod A: çarpanlar sabit (1.0). Mod B: bölüm içinde 30 sn'lik pencerelerle
    /// ve ani olaylarla (ölüm, can azalması) yoğunluk çarpanı D, hız ve hasar çarpanları değişir.
    /// </summary>
    public class Dda
    {
        public const float WINDOW = 15f;
        public char Mode = 'A';
        public bool On { get { return Mode == 'B'; } }

        // -1 (en kolay) .. +1 (en zor)
        public float Lvl;
        public float D { get { return On ? 1f + .5f * Lvl : 1f; } }               // spawn yoğunluğu 0.5 .. 1.5
        public float SpeedMul { get { return On ? 1f + .25f * Lvl : 1f; } }       // 0.85 .. 1.15 (projedeki tablo)
        public float DmgMul { get { return On ? 1f + .25f * Lvl : 1f; } }         // 0.85 .. 1.15
        public float CdMul { get { return On ? 1f - .25f * Lvl : 1f; } }          // saldırı bekleme: 1.15 .. 0.85

        public Counters Level = new Counters();
        Counters winStart = new Counters();
        public string LastReason = "-";
        public string LastServer = "-";
        public string Participant, Session;
        public int CurLevel;
        public int Attempt;
        bool lowHpFlagged;
        MonoBehaviour host;
        public int Pending { get { return queue.Count; } }
        public bool Online;
        public string Url { get { return url; } }

        // ---------------------------------------------------------------- kuyruk / ağ
        class Item { public string mode, session, json; }
        List<Item> queue = new List<Item>();
        string queuePath;
        string url = "http://127.0.0.1:8000";
        bool flushing;

        public void Init(MonoBehaviour h)
        {
            host = h;
            Participant = PlayerPrefs.GetString("vt_pid", "");
            if (string.IsNullOrEmpty(Participant))
            {
                const string ch = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
                var sb = new StringBuilder();
                var r = new System.Random();
                for (int i = 0; i < 4; i++) sb.Append(ch[r.Next(ch.Length)]);
                Participant = "P" + sb;
                PlayerPrefs.SetString("vt_pid", Participant);
                PlayerPrefs.Save();
            }
            Session = Guid.NewGuid().ToString("N").Substring(0, 12);
            try
            {
                string f = Path.Combine(Application.streamingAssetsPath, "vitaluna_server.txt");
                if (File.Exists(f)) { string u = File.ReadAllText(f).Trim(); if (u.StartsWith("http")) url = u.TrimEnd('/'); }
                else if (PlayerPrefs.HasKey("vt_url")) url = PlayerPrefs.GetString("vt_url");
            }
            catch (Exception) { }
            queuePath = Path.Combine(Application.persistentDataPath, "vt_queue.txt");
            try
            {
                if (File.Exists(queuePath))
                    foreach (var line in File.ReadAllLines(queuePath))
                    {
                        var p = line.Split(new[] { '\t' }, 3);
                        if (p.Length == 3) queue.Add(new Item { mode = p[0], session = p[1], json = p[2] });
                    }
            }
            catch (Exception) { }
            host.StartCoroutine(FlushLoop());
        }

        public static double Now() { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0; }

        public void Log(string type, string dataJson)
        {
            string ev = "{\"id\":\"" + Guid.NewGuid().ToString("N") + "\",\"t\":" + Now().ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)
                        + ",\"type\":\"" + type + "\",\"level\":" + CurLevel + ",\"data\":" + dataJson + "}";
            queue.Add(new Item { mode = Mode.ToString(), session = Session, json = ev });
            SaveQueue();
        }

        void SaveQueue()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var q in queue) sb.Append(q.mode).Append('\t').Append(q.session).Append('\t').Append(q.json).Append('\n');
                File.WriteAllText(queuePath, sb.ToString());
            }
            catch (Exception) { }
        }

        IEnumerator FlushLoop()
        {
            var wait = new WaitForSecondsRealtime(4f);
            while (true)
            {
                yield return wait;
                if (queue.Count == 0 || flushing) continue;
                flushing = true;
                var first = queue[0];
                var batch = new List<Item>();
                foreach (var q in queue) { if (q.mode != first.mode || q.session != first.session || batch.Count >= 40) break; batch.Add(q); }
                var sb = new StringBuilder();
                sb.Append("{\"participant\":\"").Append(Participant).Append("\",\"mode\":\"").Append(first.mode).Append("\",\"session\":\"").Append(first.session).Append("\",\"events\":[");
                for (int i = 0; i < batch.Count; i++) { if (i > 0) sb.Append(','); sb.Append(batch[i].json); }
                sb.Append("]}");
                var req = new UnityWebRequest(url + "/api/log", "POST");
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(sb.ToString()));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 20;
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    Online = true;
                    queue.RemoveRange(0, batch.Count);
                    SaveQueue();
                }
                else Online = false;
                req.Dispose();
                flushing = false;
            }
        }

        // ---------------------------------------------------------------- bölüm / pencere yaşam döngüsü
        public void NewRun(char mode)
        {
            Mode = mode; Lvl = 0f; Attempt = 0;
            Log("session_start", J.Obj("mode", mode.ToString(), "lang", Loc.Lang == 1 ? "tr" : "en", "build", "2.0", "pending", queue.Count));
        }

        public void BeginLevel(int lvl, float hp)
        {
            CurLevel = lvl; Attempt++;
            Level = new Counters(); winStart = new Counters(); lowHpFlagged = false;
            Log("level_start", J.Obj("attempt", Attempt, "lvl_value", Lvl, "D", D, "speed", SpeedMul, "damage", DmgMul, "hp", hp));
        }

        /// <summary>Sadece oyuncu kontrolündeyken (diyalog yokken) çağrılır.</summary>
        public void Tick(float dt, float hp)
        {
            Level.time += dt;
            if (Level.time - winStart.time >= WINDOW) EndWindow(hp);
        }

        Counters Delta()
        {
            var d = new Counters();
            d.time = Level.time - winStart.time; d.deaths = Level.deaths - winStart.deaths; d.damageEvents = Level.damageEvents - winStart.damageEvents;
            d.damageTaken = Level.damageTaken - winStart.damageTaken; d.kills = Level.kills - winStart.kills; d.shotsFired = Level.shotsFired - winStart.shotsFired;
            d.shotsHit = Level.shotsHit - winStart.shotsHit; d.damageDealt = Level.damageDealt - winStart.damageDealt;
            return d;
        }

        // 30 sn eşdeğerine normalleştirilmiş özelliklerle kural etiketi (sunucudaki rule_label ile aynı)
        public static string RuleLabel(Counters c)
        {
            float k = 30f / Mathf.Max(c.time, 5f);
            float heartsLost = c.damageTaken * k / K.HEART;
            float deaths = c.deaths * k;
            float kills = c.kills * k, hits = c.shotsHit * k;
            if (deaths >= 1f || heartsLost >= 2f) return "easy";
            if (heartsLost < .01f || (heartsLost < .5f && (kills >= 1f || hits >= 2f))) return "hard";
            return "balanced";
        }

        void EndWindow(float hp)
        {
            var d = Delta();
            winStart = Level.Clone();
            lowHpFlagged = false;
            string local = RuleLabel(d);
            Log("window", J.Obj("features", d.Json(), "local", local, "D", D, "lvl_value", Lvl, "hp", hp, "on", On));
            if (On) host.StartCoroutine(Predict(d, local));
        }

        IEnumerator Predict(Counters d, string local)
        {
            string body = "{\"features\":" + d.Json() + "}";
            var req = new UnityWebRequest(url + "/api/predict", "POST");
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 3;
            yield return req.SendWebRequest();
            string label = null; float conf = 0f; string src = "none";
            if (req.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    var r = JsonUtility.FromJson<PredictResp>(req.downloadHandler.text);
                    label = r.label; conf = r.conf; src = r.source;
                    Online = true;
                }
                catch (Exception) { }
            }
            else Online = false;
            req.Dispose();
            LastServer = label == null ? "offline" : label + " (" + src + " " + conf.ToString("0.00") + ")";
            Apply(local, label, conf, d);
        }

        void Apply(string local, string server, float conf, Counters d)
        {
            float step = 0f; string why;
            float k = 30f / Mathf.Max(d.time, 5f);
            string stat = string.Format(System.Globalization.CultureInfo.InvariantCulture, "30s: {0:0.0} hearts lost, {1} deaths, {2:0.0} kills, hit {3}/{4}",
                                        d.damageTaken * k / K.HEART, d.deaths, d.kills * k, d.shotsHit, d.shotsFired);
            if (local == "easy") { step = -.45f; why = "struggling (" + stat + ") -> easier"; }
            else if (local == "hard") { step = .35f; why = "playing cleanly (" + stat + ") -> harder"; }
            else { step = Lvl > .05f ? -.08f : Lvl < -.05f ? .08f : 0f; why = "balanced (" + stat + ") -> drift to normal"; }

            if (server != null && conf >= .55f)
            {
                if (server == local) { step *= 1.25f; why += "; KNN agrees (" + server + ")"; }
                else if (local == "balanced" && server == "easy") { step -= .10f; why += "; KNN says easier"; }
                else if (local == "balanced" && server == "hard") { step += .10f; why += "; KNN says harder"; }
                else why += "; KNN disagrees (" + server + ") - ignored";
            }
            else if (server == null) why += "; server offline - local rule only";
            Change(step, why, local, server);
        }

        void Change(float step, string why, string local, string server)
        {
            float oldD = D, oldL = Lvl;
            Lvl = Mathf.Clamp(Lvl + step, -1f, 1f);
            LastReason = why;
            if (Mathf.Abs(D - oldD) > .0005f || On)
                Log("dda_change", J.Obj("old", oldD, "new", D, "step", step, "reason", why, "local", local, "server", server ?? "none", "applied", On));
        }

        // ---------------------------------------------------------------- ani olaylar
        public void OnDamage(float amount, float hpAfter)
        {
            Level.damageEvents++; Level.damageTaken += amount;
            if (On && hpAfter <= 2 * K.HEART && hpAfter > 0 && !lowHpFlagged)
            {
                lowHpFlagged = true;
                Change(-.25f, "HP low (" + Mathf.RoundToInt(hpAfter / K.HEART) + " hearts left) -> easier", "easy", null);
            }
        }
        public void OnDeath(string cause, Dictionary<string, float> pm)
        {
            Level.deaths++;
            if (On) Change(-.50f, "player died (" + cause + ") -> much easier", "easy", null);
            LogLevelEnd(false, cause, null, pm);
        }
        public void Feedback(string label)
        {
            if (!On) return;
            float st = label == "easy" ? -.2f : label == "hard" ? .2f : 0f;
            if (st != 0f) Change(st, "player feedback: " + label, label, null);
        }
        public void OnKill() { Level.kills++; }
        public void OnShot() { Level.shotsFired++; }
        public void OnShotHit(float dmg) { Level.shotsHit++; Level.damageDealt += dmg * 10f; }

        public void LogLevelEnd(bool completed, string cause, string feedback, Dictionary<string, float> pm)
        {
            var sb = new StringBuilder();
            sb.Append("{\"completed\":").Append(J.B(completed)).Append(",\"cause\":").Append(J.S(cause)).Append(",\"attempt\":").Append(Attempt)
              .Append(",\"level_time\":").Append(J.Num(Level.time)).Append(",\"features\":").Append(Level.Json())
              .Append(",\"D\":").Append(J.Num(D)).Append(",\"lvl_value\":").Append(J.Num(Lvl));
            if (feedback != null) sb.Append(",\"feedback\":").Append(J.S(feedback));
            if (pm != null) foreach (var kv in pm) sb.Append(',').Append(J.S(kv.Key)).Append(':').Append(J.Num(kv.Value));
            sb.Append('}');
            Log("level_end", sb.ToString());
        }
    }
}
