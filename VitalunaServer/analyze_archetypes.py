"""Çevrimdışı oyuncu arketipi analizi (k-means).
Kullanım:
  python analyze_archetypes.py --url https://SUNUCU.onrender.com --key ADMIN_KEY [--k 4]
  python analyze_archetypes.py --csv level_end.csv
Her oyuncu-oturumunun SON level_end satırındaki pM bileşenlerini (morality, mercy, exploration, aggression, greed)
kümeler ve her kümeyi okunur bir etiketle adlandırır. Çıktı: archetypes.csv + ekrana özet.
"""
import argparse, io, urllib.request
import numpy as np, pandas as pd
from sklearn.cluster import KMeans
from sklearn.preprocessing import StandardScaler

COLS = ["pm.morality", "pm.mercy", "pm.exploration", "pm.aggression", "pm.greed"]

def name(c):
    m, me, ex, ag, gr = c
    if ag > .6 and me < .5: return "aggressive"
    if gr > .6: return "greedy"
    if ag < .4 and me >= .5: return "peaceful"
    if ex < .4 and ag < .5: return "passive"
    if ex > .6: return "curious"
    return "balanced"

ap = argparse.ArgumentParser()
ap.add_argument("--url"); ap.add_argument("--key"); ap.add_argument("--csv"); ap.add_argument("--k", type=int, default=4)
a = ap.parse_args()
if a.csv: df = pd.read_csv(a.csv)
else:
    raw = urllib.request.urlopen(f"{a.url.rstrip('/')}/api/export.csv?key={a.key}&type=level_end", timeout=60).read().decode()
    df = pd.read_csv(io.StringIO(raw))
df = df.dropna(subset=COLS)
last = df.sort_values("time").groupby(["participant", "session"], as_index=False).tail(1).copy()
k = min(a.k, len(last))
if k < 2: raise SystemExit(f"Yeterli oturum yok ({len(last)}).")
X = last[COLS].values
km = KMeans(n_clusters=k, n_init=10, random_state=0).fit(StandardScaler().fit_transform(X))
last["cluster"] = km.labels_
names = {}
for c in range(k):
    cen = X[km.labels_ == c].mean(axis=0); names[c] = name(cen)
    print(f"küme {c}: {names[c]:10s} n={int((km.labels_==c).sum()):3d}  " + " ".join(f"{n.split('.')[1][:4]}={v:.2f}" for n, v in zip(COLS, cen)))
last["archetype"] = last["cluster"].map(names)
last[["participant", "session", "mode", "archetype", "cluster"] + COLS].to_csv("archetypes.csv", index=False)
print("archetypes.csv yazıldı")
