
import pandas as pd
import joblib

from pathlib import Path
from sklearn.pipeline import Pipeline
from sklearn.preprocessing import StandardScaler
from sklearn.neighbors import KNeighborsClassifier

BASE_DIR = Path(__file__).resolve().parent
INPUT_FILE = BASE_DIR / "processed_data" / "knn_training_candidates.csv"
MODEL_DIR = BASE_DIR / "models"

MODEL_DIR.mkdir(exist_ok=True)

# Verileri oku
df = pd.read_csv(INPUT_FILE)

features = [
    "elapsed_seconds",
    "deaths",
    "damage_events",
    "total_damage_taken",
    "enemy_kills",
    "shots_fired",
    "shots_hit",
    "total_damage_dealt"
]

target = "player_reported_difficulty"

X = df[features]
y = df[target]

# Veri kontrolleri
if len(df) < 3:
    raise ValueError("KNN için yeterli kayıt bulunamadı.")

if X.isnull().any().any():
    raise ValueError("Özelliklerde eksik veri var.")

if y.nunique() < 2:
    raise ValueError("En az iki farklı zorluk sınıfı gerekli.")

# KNN modeli
model = Pipeline([
    ("scaler", StandardScaler()),
    ("knn", KNeighborsClassifier(
        n_neighbors=3,
        weights="distance"
    ))
])

# Modeli eğit
model.fit(X, y)

# Modeli kaydet
model_path = MODEL_DIR / "difficulty_knn.joblib"
joblib.dump(model, model_path)

print("========== KNN MODELİ ==========")
print("Eğitim kayıtları:", len(X))
print("Özellik sayısı:", len(features))
print("Sınıflar:", model.classes_)
print("Komşu sayısı: 3")
print("Ölçeklendirme: StandardScaler")
print("Ağırlıklandırma: Distance")

print("\nModel kaydedildi:", model_path)
print("\nSınıf dağılımı:")
print(y.value_counts())
