
import json
import joblib
import pandas as pd
from pathlib import Path

BASE_DIR = Path(__file__).resolve().parent

MODEL_FILE = BASE_DIR / "models" / "difficulty_knn.joblib"
INPUT_FILE = BASE_DIR / "current_player.json"

OUTPUT_FILE = (
    Path(r"C:\Users\PC\vitaluna")
    / "Assets"
    / "StreamingAssets"
    / "difficulty_config.json"
)

OUTPUT_FILE.parent.mkdir(parents=True, exist_ok=True)

# Modeli yükle
model = joblib.load(MODEL_FILE)

# Oyuncu verisini oku
with open(INPUT_FILE, "r", encoding="utf-8") as file:
    player_data = json.load(file)

# KNN özellik sırası eğitimle aynı olmalı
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

# Tahmin
import pandas as pd

input_df = pd.DataFrame(
    [[player_data[column] for column in features]],
    columns=features
)

prediction = model.predict(input_df)[0]
# Eğitim verilerini oku
training_df = pd.read_csv(
    BASE_DIR / "processed_data" / "knn_training_candidates.csv"
)

# Ölçeklendirilmiş verilerle en yakın komşuları bul
scaled_input = model.named_steps["scaler"].transform(input_df)

distances, indices = model.named_steps["knn"].kneighbors(
    scaled_input,
    n_neighbors=3
)

print("\n========== EN YAKIN KOMŞULAR ==========")

for i, index in enumerate(indices[0]):
    neighbor = training_df.iloc[index]

    print(
        f"{i + 1}. Komşu | "
        f"Etiket: {neighbor['player_reported_difficulty']} | "
        f"Mesafe: {distances[0][i]:.4f}"
    )
probabilities = model.predict_proba(input_df)[0]

print("\n========== MODEL ANALİZİ ==========")
print("Modele gönderilen veriler:")
print(input_df.to_string(index=False))

print("\nSınıf olasılıkları:")
for label, probability in zip(model.classes_, probabilities):
    print(f"{label}: %{probability * 100:.2f}")

print("\nTahmin edilen sınıf:", prediction)

# Zorluk seviyesine göre oyun parametreleri
difficulty_settings = {
    "easy": {
        "enemySpeedMultiplier": 0.85,
        "attackCooldownMultiplier": 1.20,
        "enemyDamageMultiplier": 0.85
    },
    "balanced": {
        "enemySpeedMultiplier": 1.0,
        "attackCooldownMultiplier": 1.0,
        "enemyDamageMultiplier": 1.0
    },
    "hard": {
        "enemySpeedMultiplier": 1.15,
        "attackCooldownMultiplier": 0.85,
        "enemyDamageMultiplier": 1.15
    }
}

result = {
    "difficulty": prediction,
    **difficulty_settings[prediction]
}

# Unity için JSON oluştur
with open(OUTPUT_FILE, "w", encoding="utf-8") as file:
    json.dump(result, file, indent=4)

print("========== KNN TAHMİNİ ==========")
print("Tahmin edilen zorluk:", prediction)
print("Oyun parametreleri:", result)
print("JSON kaydedildi:", OUTPUT_FILE)
