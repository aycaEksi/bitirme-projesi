
import pandas as pd
from pathlib import Path

BASE_DIR = Path(__file__).resolve().parent
INPUT_FILE = BASE_DIR / "processed_data" / "imputed_player_data.csv"

df = pd.read_csv(INPUT_FILE)

# Bölüm özetlerini al
level_df = df[df["record_type"] == "level_summary"].copy()

# KNN için aday özellikler
feature_columns = [
    "elapsed_seconds",
    "deaths",
    "damage_events",
    "total_damage_taken",
    "enemy_kills",
    "shots_fired",
    "shots_hit",
    "total_damage_dealt"
]

target_column = "player_reported_difficulty"

# İnceleme tablosu
knn_df = level_df[
    feature_columns + [target_column]
].copy()

print("========== KNN VERİ İNCELEMESİ ==========")

print("\nBölüm özeti sayısı:", len(knn_df))

print("\nEtiket dağılımı:")
print(knn_df[target_column].value_counts(dropna=False))

print("\nKNN aday veri seti:")
print(knn_df.to_string(index=False))

print("\nEksik değerler:")
print(knn_df.isnull().sum())

print("\nTekrarlanan özellik vektörleri:")
print(knn_df.duplicated(subset=feature_columns).sum())

# Geçerli zorluk etiketleriyle kullanılabilecek kayıtlar
trainable_df = knn_df[
    knn_df[target_column].isin(
        ["easy", "balanced", "hard"]
    )
].copy()

print("\nEğitim için kullanılabilir kayıt:", len(trainable_df))

# İnceleme dosyasını kaydet
OUTPUT_DIR = BASE_DIR / "processed_data"
trainable_df.to_csv(
    OUTPUT_DIR / "knn_training_candidates.csv",
    index=False
)

print("\nKNN adayları kaydedildi.")
