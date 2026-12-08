#!/usr/bin/env python3
"""Eski/pilot verileri ortak sunucuya yukler (yalnizca Python standart kutuphanesi, kurulum gerekmez).

Kullanim (Windows PowerShell):
  python import_pilot.py --url https://vitaluna-server.onrender.com ^
         --queue vt_queue.txt --csv player_data_v4.csv

* vt_queue.txt  : oyunun kuyruk dosyasi (Mod\\tOturum\\tJSON satirlari). Olaylar oldugu gibi yuklenir.
* player_data_v4.csv : eski projenin 'level_summary' satirlari yuklenir (egitim icin).
  Etiketler TERS cevrilir: eski etiket "algiladigi zorluk" (hard = zorlandi) idi, yeni etiket
  "uygulanacak kademe" (easy = kolaylastir). Projedeki 13 tohum satiri zaten modelde oldugu icin atlanir.
* Tum bu veriler mod = P (pilot) ile isaretlenir, boylece A/B karsilastirmasi temiz kalir.
  Ayni dosyayi iki kez yuklemek cift kayit olusturmaz (olay kimlikleri sabittir).
"""
import argparse, csv, json, os, sys, time, uuid, urllib.request
from datetime import datetime

FEATS = ["elapsed_seconds", "deaths", "damage_events", "total_damage_taken", "enemy_kills",
         "shots_fired", "shots_hit", "total_damage_dealt"]
FLIP = {"easy": "hard", "hard": "easy", "balanced": "balanced"}


def post(url, body):
    req = urllib.request.Request(url.rstrip("/") + "/api/log", data=json.dumps(body).encode("utf-8"),
                                 headers={"Content-Type": "application/json"}, method="POST")
    with urllib.request.urlopen(req, timeout=120) as r:
        return json.loads(r.read().decode("utf-8"))


def send_groups(url, groups, dry):
    total = 0
    for (participant, mode, session), evs in groups.items():
        for i in range(0, len(evs), 40):
            chunk = evs[i:i + 40]
            if dry:
                total += len(chunk)
                continue
            r = post(url, {"participant": participant, "mode": mode, "session": session, "events": chunk})
            total += int(r.get("stored", 0))
    return total


def load_queue(path, mode, participant):
    groups = {}
    n = 0
    with open(path, encoding="utf-8") as f:
        for line in f:
            line = line.rstrip("\n")
            if not line.strip():
                continue
            p = line.split("\t", 2)
            if len(p) != 3:
                continue
            try:
                ev = json.loads(p[2])
            except Exception:
                continue
            groups.setdefault((participant, mode, p[1]), []).append(ev)
            n += 1
    return groups, n


def seed_keys(path):
    keys = set()
    if path and os.path.exists(path):
        with open(path, encoding="utf-8") as f:
            for r in csv.DictReader(f):
                keys.add((round(float(r["elapsed_seconds"]), 1), round(float(r["total_damage_taken"]), 1),
                          (r["player_reported_difficulty"] or "").strip().lower()))
    return keys


def load_csv(path, mode, seed_path):
    skip = seed_keys(seed_path)
    groups = {}
    used = dup = bad = 0
    with open(path, encoding="utf-8-sig") as f:
        for r in csv.DictReader(f):
            if r["record_type"] != "level_summary":
                continue
            lab = (r["player_reported_difficulty"] or "").strip().lower()
            if lab not in FLIP:
                bad += 1
                continue
            key = (round(float(r["elapsed_seconds"]), 1), round(float(r["total_damage_taken"]), 1), lab)
            if key in skip:
                dup += 1
                continue
            ts = datetime.fromisoformat(r["timestamp_utc"].replace("Z", "")[:26]).timestamp() if r["timestamp_utc"] else time.time()
            sid = r["session_id"]
            feats = {k: float(r[k]) for k in FEATS}
            ev = {"id": uuid.uuid5(uuid.NAMESPACE_URL, "csv:%s:%s:%s" % (sid, r["timestamp_utc"], r["scene_name"])).hex,
                  "t": ts, "type": "level_end", "level": -1,
                  "data": {"completed": True, "cause": "csv_import", "level_time": feats["elapsed_seconds"],
                           "features": feats, "feedback": FLIP[lab], "orig_label": lab, "scene": r["scene_name"],
                           "source": "player_data_v4"}}
            groups.setdefault(("OLD-" + sid[:6], mode, sid[:12]), []).append(ev)
            used += 1
    return groups, used, dup, bad


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--url", required=True)
    ap.add_argument("--queue", action="append", default=[], help="vt_queue.txt (birden fazla verilebilir)")
    ap.add_argument("--csv", action="append", default=[], help="player_data_v4.csv")
    ap.add_argument("--mode", default="P", help="yuklenen verinin mod etiketi (varsayilan P = pilot)")
    ap.add_argument("--queue-participant", default="PILOT-Q", help="kuyruk dosyasi sahibi icin kod")
    ap.add_argument("--seed", default=os.path.join(os.path.dirname(os.path.abspath(__file__)), "data", "knn_training_candidates.csv"))
    ap.add_argument("--dry", action="store_true", help="yuklemeden sadece say")
    a = ap.parse_args()
    if not a.queue and not a.csv:
        sys.exit("En az bir --queue veya --csv ver.")
    if not a.dry:
        print("Sunucu uyandiriliyor (ilk istek 1 dk surebilir)...")
        urllib.request.urlopen(a.url.rstrip("/") + "/health", timeout=120).read()
    for q in a.queue:
        g, n = load_queue(q, a.mode, a.queue_participant)
        stored = send_groups(a.url, g, a.dry)
        print("%s: %d olay okundu, %d gonderildi (tekrar olanlar sunucuda zaten atlanir)" % (q, n, stored))
    for c in a.csv:
        g, used, dup, bad = load_csv(c, a.mode, a.seed)
        stored = send_groups(a.url, g, a.dry)
        print("%s: %d level_summary kullanildi, %d tohumla ayni (atlandi), %d etiketsiz/skipped (atlandi), %d gonderildi" % (c, used, dup, bad, stored))
    print("Bitti. Panelde mod P olarak gorunur.")


if __name__ == "__main__":
    main()
