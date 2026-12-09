"""
Vitaluna DDA sunucusu (Flask).

- POST /api/predict : oyuncu özelliklerini alır, KNN ile easy/balanced/hard tahmini döner.
- POST /api/log     : oyundan gelen olayları (event) kaydeder (tekrar gönderilse de çift kayıt olmaz).
- GET  /admin       : şifreli özet panel (Mod A / Mod B karşılaştırması).
- GET  /api/export.csv?key=...&type=level_end : ham veriyi CSV olarak indirir.
- GET  /health      : sunucu ayakta mı.

Özellik şeması projedeki ile aynıdır (07_predict_difficulty.py):
elapsed_seconds, deaths, damage_events, total_damage_taken, enemy_kills,
shots_fired, shots_hit, total_damage_dealt
Fark: süreler farklı olduğundan tüm sayaçlar "30 saniyelik eşdeğere" normalize edilir.

Veritabanı: DATABASE_URL yoksa yerel SQLite (vitaluna.db). DATABASE_URL (postgres://...)
verilirse Postgres (Supabase) kullanılır.
"""
import csv
import io
import json
import os
import sqlite3
import threading
import time
from pathlib import Path

import numpy as np
from flask import Flask, Response, jsonify, request
import npc_llm
from sklearn.neighbors import KNeighborsClassifier
from sklearn.pipeline import Pipeline
from sklearn.preprocessing import StandardScaler

BASE = Path(__file__).resolve().parent
ADMIN_KEY = os.environ.get("ADMIN_KEY", "degistir")
DATABASE_URL = os.environ.get("DATABASE_URL", "")
SQLITE_PATH = os.environ.get("SQLITE_PATH", str(BASE / "vitaluna.db"))
FEATURES = ["elapsed_seconds", "deaths", "damage_events", "total_damage_taken",
            "enemy_kills", "shots_fired", "shots_hit", "total_damage_dealt"]
LABELS = ["easy", "balanced", "hard"]
WINDOW = 30.0
RETRAIN_EVERY = 10  # yeni etiketli satır sayısı

app = Flask(__name__)
_lock = threading.Lock()

# ------------------------------------------------------------------ veritabanı
USE_PG = DATABASE_URL.startswith("postgres")
if USE_PG:
    import psycopg2  # type: ignore


def db():
    if USE_PG:
        return psycopg2.connect(DATABASE_URL)
    c = sqlite3.connect(SQLITE_PATH, timeout=20)
    c.row_factory = sqlite3.Row
    return c


def q(sql):
    return sql.replace("?", "%s") if USE_PG else sql


def init_db():
    con = db()
    cur = con.cursor()
    cur.execute(
        "CREATE TABLE IF NOT EXISTS events ("
        "uid TEXT PRIMARY KEY, ts DOUBLE PRECISION, participant TEXT, mode TEXT, session TEXT,"
        "type TEXT, level INTEGER, payload TEXT, received DOUBLE PRECISION)"
    )
    cur.execute("CREATE INDEX IF NOT EXISTS ev_p ON events(participant, mode, type)")
    con.commit()
    con.close()


def fetch(sql, args=()):
    con = db()
    cur = con.cursor()
    cur.execute(q(sql), args)
    rows = cur.fetchall()
    con.close()
    return rows


# ------------------------------------------------------------------ model
MODEL = {"pipe": None, "n": 0, "labelled_seen": 0, "version": 0}


def normalise(feat):
    e = max(float(feat.get("elapsed_seconds", WINDOW)), 5.0)
    k = WINDOW / e
    out = [WINDOW]
    for name in FEATURES[1:]:
        out.append(float(feat.get(name, 0.0)) * k)
    return out


def load_seed_rows():
    rows = []
    with open(BASE / "data" / "knn_training_candidates.csv", encoding="utf-8") as f:
        for r in csv.DictReader(f):
            lab = (r.get("player_reported_difficulty") or "").strip().lower()
            if lab in LABELS:
                # Eski projede etiket = oyuncunun ALGILADIĞI zorluk (hard = zorlandı).
                # Burada etiket = UYGULANACAK kademe (hard = daha zor yap), bu yüzden ters çevrilir.
                lab = {"easy": "hard", "hard": "easy"}.get(lab, lab)
                rows.append((normalise({k: r[k] for k in FEATURES}), lab))
    return rows


def load_db_rows():
    rows = []
    for r in fetch("SELECT payload FROM events WHERE type='level_end'"):
        try:
            p = json.loads(r[0])
        except Exception:
            continue
        lab = (p.get("feedback") or "").lower()
        feat = p.get("features")
        if lab in LABELS and feat:
            rows.append((normalise(feat), lab))
    return rows


def train(force=False):
    with _lock:
        rows = load_seed_rows() + synthetic_rows() + load_db_rows()
        if len(rows) < 3 or len({l for _, l in rows}) < 2:
            MODEL["pipe"] = None
            MODEL["n"] = len(rows)
            return
        if not force and len(rows) - MODEL["n"] < RETRAIN_EVERY and MODEL["pipe"] is not None:
            return
        X = np.array([r[0] for r in rows])
        y = np.array([r[1] for r in rows])
        k = 3 if len(rows) < 30 else 5
        pipe = Pipeline([("scaler", StandardScaler()),
                         ("knn", KNeighborsClassifier(n_neighbors=min(k, len(rows)), weights="distance"))])
        pipe.fit(X, y)
        MODEL.update(pipe=pipe, n=len(rows), version=MODEL["version"] + 1)


def rule_label(feat):
    """Açıklanabilir kural (istemcideki yerel denetleyiciyle aynı mantık).
    Etiket = bir sonraki aşamada UYGULANACAK zorluk kademesi (projedeki difficulty_config ile aynı anlam).
    HP birimi: 100 üzerinden, bir kalp = 20."""
    f = dict(zip(FEATURES, normalise(feat)))
    hearts_lost = f["total_damage_taken"] / 20.0
    if f["deaths"] >= 1 or hearts_lost >= 2:
        return "easy"
    if hearts_lost < 0.01 or (hearts_lost < 0.5 and (f["enemy_kills"] >= 1 or f["shots_hit"] >= 2)):
        return "hard"
    return "balanced"


def synthetic_rows(n=90):
    """Soğuk başlangıç: kuralla etiketlenmiş yapay satırlar. Gerçek veri geldikçe ağırlığı azalır."""
    rng = np.random.RandomState(7)
    rows = []
    for _ in range(n):
        deaths = int(rng.choice([0, 0, 0, 1, 2]))
        dmg_events = int(rng.randint(0, 6))
        feat = {"elapsed_seconds": WINDOW, "deaths": deaths, "damage_events": dmg_events,
                "total_damage_taken": dmg_events * 20.0, "enemy_kills": int(rng.randint(0, 6)),
                "shots_fired": int(rng.randint(0, 14))}
        feat["shots_hit"] = int(rng.randint(0, feat["shots_fired"] + 1))
        feat["total_damage_dealt"] = feat["shots_hit"] * 10.0
        rows.append((normalise(feat), rule_label(feat)))
    return rows


# ------------------------------------------------------------------ api
@app.get("/health")
def health():
    return jsonify(ok=True, llm=len(npc_llm._cfg()), model_rows=MODEL["n"], model_version=MODEL["version"], t=time.time())


@app.post("/api/predict")
def predict():
    d = request.get_json(force=True, silent=True) or {}
    feat = d.get("features") or d
    x = normalise(feat)
    train()
    pipe = MODEL["pipe"]
    if pipe is None:
        return jsonify(label=rule_label(feat), source="rule", probs={}, conf=0.0, model_rows=MODEL["n"])
    xs = np.array([x])
    label = str(pipe.predict(xs)[0])
    probs = {str(c): float(p) for c, p in zip(pipe.classes_, pipe.predict_proba(xs)[0])}
    dist, _ = pipe.named_steps["knn"].kneighbors(pipe.named_steps["scaler"].transform(xs))
    return jsonify(label=label, source="knn", probs=probs, conf=max(probs.values()), nearest=float(dist[0][0]),
                   model_rows=MODEL["n"], model_version=MODEL["version"])


@app.post("/api/log")
def log():
    d = request.get_json(force=True, silent=True) or {}
    part = str(d.get("participant", "?"))[:40]
    mode = str(d.get("mode", "?"))[:4]
    sess = str(d.get("session", ""))[:60]
    now = time.time()
    con = db()
    cur = con.cursor()
    n = 0
    for e in d.get("events", []):
        uid = str(e.get("id") or f"{sess}-{e.get('t')}-{n}")
        try:
            if USE_PG:
                cur.execute(q("INSERT INTO events VALUES (?,?,?,?,?,?,?,?,?) ON CONFLICT (uid) DO NOTHING"),
                            (uid, e.get("t", now), part, mode, sess, str(e.get("type", "?")),
                             int(e.get("level", -1)), json.dumps(e.get("data", {})), now))
            else:
                cur.execute("INSERT OR IGNORE INTO events VALUES (?,?,?,?,?,?,?,?,?)",
                            (uid, e.get("t", now), part, mode, sess, str(e.get("type", "?")),
                             int(e.get("level", -1)), json.dumps(e.get("data", {})), now))
            n += 1
        except Exception as ex:  # tek bir bozuk olay hepsini düşürmesin
            print("log error", ex)
            if USE_PG:
                con.rollback()
    con.commit()
    con.close()
    return jsonify(ok=True, stored=n)


@app.get("/api/benchmarks")
def benchmarks():
    """Diğer oyuncuların bitiş dakikası ve ölüm sayısı dağılımı (Prens'in başarı puanı için)."""
    mins, deaths = [], []
    for e in all_events("ending"):
        d = e["data"]
        if "deaths" in d and "minutes" in d:
            try:
                mins.append(round(float(d["minutes"]), 1)); deaths.append(int(d["deaths"]))
            except Exception:
                pass
    return jsonify(n=len(mins), minutes=sorted(mins), deaths=sorted(deaths))


@app.post("/api/npc/say")
def npc_say():
    d = request.get_json(force=True, silent=True) or {}
    try:
        return jsonify(npc_llm.say(d))
    except Exception as ex:
        return jsonify(source="fallback", reason=type(ex).__name__, ms=0)


@app.get("/api/npc/test")
def npc_test():
    if request.args.get("key", "") != ADMIN_KEY:
        return Response("key gerekli", 401)
    cfg = npc_llm._cfg()
    r = npc_llm.say({"npc": "prince", "lang": request.args.get("lang", "en"), "facts": {"t": time.time()}, "max_chars": 200,
                     "hint": "Write 2 sentences: a short test epilogue about Luna and the Prince."})
    return jsonify(providers=[(b, m) for b, m, _ in cfg], result=r)


# ------------------------------------------------------------------ admin
def need_key():
    return request.args.get("key", "") == ADMIN_KEY


def all_events(kind=None):
    sql = "SELECT ts, participant, mode, session, type, level, payload FROM events"
    args = ()
    if kind:
        sql += " WHERE type=?"
        args = (kind,)
    sql += " ORDER BY ts"
    out = []
    for r in fetch(sql, args):
        try:
            p = json.loads(r[6])
        except Exception:
            p = {}
        out.append(dict(ts=r[0], participant=r[1], mode=r[2], session=r[3], type=r[4], level=r[5], data=p))
    return out


def summary():
    ends = all_events("level_end")
    agg = {}
    for e in ends:
        d = e["data"]
        a = agg.setdefault(e["mode"], dict(n=0, done=0, time=0.0, deaths=0, dmg=0.0, kills=0, hit=0, shots=0, pm=[], fb=[]))
        a["n"] += 1
        a["done"] += 1 if d.get("completed") else 0
        f = d.get("features", {})
        a["time"] += float(d.get("level_time", f.get("elapsed_seconds", 0)))
        a["deaths"] += float(f.get("deaths", 0))
        a["dmg"] += float(f.get("total_damage_taken", 0))
        a["kills"] += float(f.get("enemy_kills", 0))
        a["hit"] += float(f.get("shots_hit", 0))
        a["shots"] += float(f.get("shots_fired", 0))
        if "pm" in d:
            a["pm"].append(float(d["pm"]))
        fb = {"easy": 1, "balanced": 2, "hard": 3}.get((d.get("feedback") or "").lower())
        if fb:
            a["fb"].append(fb)
    return agg


@app.get("/admin")
def admin():
    if not need_key():
        return Response("key gerekli: /admin?key=...", 401)
    agg = summary()
    parts = fetch("SELECT participant, mode, COUNT(*), MAX(level), MIN(ts), MAX(ts) FROM events GROUP BY participant, mode ORDER BY participant, mode")
    changes = [e for e in all_events("dda_change")][-40:]
    key = request.args.get("key")
    h = ["<meta charset=utf-8><title>Vitaluna Yönetici</title>",
         "<style>body{font:14px system-ui;margin:24px;background:#12142b;color:#eee}table{border-collapse:collapse;margin:12px 0}"
         "td,th{border:1px solid #445;padding:5px 9px;text-align:right}th{background:#222648}h2{color:#e8b34a}a{color:#9cf}</style>",
         "<h1>Vitaluna – Test Verileri</h1>",
         f"<p>Model: {MODEL['n']} eğitim satırı (sürüm {MODEL['version']}). "
         f"İndir: " + " · ".join(f"<a href='/api/export.csv?key={key}&type={t}'>{t}</a>" for t in
                                  ["level_end", "window", "dda_change", "death", "level_start", "session_start", "ending", "npc_say", "bandit"]) + "</p>",
         "<h2>Mod A (DDA kapalı) – Mod B (DDA açık)</h2>",
         "<table><tr><th>Mod</th><th>Bölüm kaydı</th><th>Tamamlanan</th><th>Ort. süre (sn)</th><th>Ölüm/bölüm</th>"
         "<th>Hasar/bölüm</th><th>İsabet %</th><th>Ort. pM</th><th>Ort. zorluk puanı (1-3)</th></tr>"]
    for m in sorted(agg):
        a = agg[m]
        n = max(a["n"], 1)
        h.append(f"<tr><td>{m}</td><td>{a['n']}</td><td>{a['done']}</td><td>{a['time']/n:.0f}</td><td>{a['deaths']/n:.2f}</td>"
                 f"<td>{a['dmg']/n:.2f}</td><td>{100*a['hit']/max(a['shots'],1):.0f}</td>"
                 f"<td>{(sum(a['pm'])/len(a['pm'])) if a['pm'] else 0:.2f}</td>"
                 f"<td>{(sum(a['fb'])/len(a['fb'])) if a['fb'] else 0:.2f}</td></tr>")
    h.append("</table><h2>Katılımcılar</h2><table><tr><th>Kod</th><th>Mod</th><th>Olay</th><th>En yüksek bölüm</th><th>İlk</th><th>Son</th></tr>")
    for r in parts:
        fmt = lambda t: time.strftime("%d.%m %H:%M", time.localtime(t)) if t else "-"
        h.append(f"<tr><td>{r[0]}</td><td>{r[1]}</td><td>{r[2]}</td><td>{int(r[3])+1}</td><td>{fmt(r[4])}</td><td>{fmt(r[5])}</td></tr>")
    h.append("</table><h2>Son zorluk değişimleri (Mod B)</h2><table><tr><th>Kod</th><th>Bölüm</th><th>Eski→Yeni çarpan</th><th>Gerekçe</th></tr>")
    for e in reversed(changes):
        d = e["data"]
        h.append(f"<tr><td>{e['participant']}</td><td>{e['level']+1}</td><td>{d.get('old')}→{d.get('new')}</td><td style='text-align:left'>{d.get('reason','')}</td></tr>")
    h.append("</table>")
    return Response("".join(h), mimetype="text/html")


@app.get("/api/export.csv")
def export_csv():
    if not need_key():
        return Response("key gerekli", 401)
    kind = request.args.get("type", "level_end")
    rows = all_events(kind)
    keys = []
    flat = []
    for e in rows:
        r = dict(time=e["ts"], participant=e["participant"], mode=e["mode"], session=e["session"], level=e["level"])
        for k, v in e["data"].items():
            if isinstance(v, dict):
                for k2, v2 in v.items():
                    r[f"{k}.{k2}"] = v2
            else:
                r[k] = v
        flat.append(r)
        for k in r:
            if k not in keys:
                keys.append(k)
    buf = io.StringIO()
    w = csv.DictWriter(buf, fieldnames=keys)
    w.writeheader()
    w.writerows(flat)
    return Response(buf.getvalue(), mimetype="text/csv",
                    headers={"Content-Disposition": f"attachment; filename={kind}.csv"})


init_db()
train(force=True)

if __name__ == "__main__":
    app.run(host="0.0.0.0", port=int(os.environ.get("PORT", 8000)))
