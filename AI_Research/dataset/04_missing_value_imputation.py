
import pandas as pd
from pathlib import Path

BASE_DIR = Path(__file__).resolve().parent
INPUT_FILE = BASE_DIR / "processed_data" / "cleaned_player_data.csv"
OUTPUT_DIR = BASE_DIR / "processed_data"

df = pd.read_csv(INPUT_FILE)

# İşlem öncesi eksik değer sayıları
before = df.isna().sum()

# Örnekleme kayıtlarını ayır
sample_mask = df["record_type"] == "sample"

sample_df = df.loc[sample_mask].copy()

# Zaman alanlarını sırala
sample_df["timestamp_utc"] = pd.to_datetime(
    sample_df["timestamp_utc"],
    utc=True
)

sample_df = sample_df.sort_values(
    ["session_id", "scene_name", "timestamp_utc"]
)

# 1. Zamana bağlı veriler:
# Aynı oturum ve bölüm içerisindeki önceki geçerli değeri kullan.
time_columns = [
    "player_x",
    "player_y",
    "velocity_x",
    "velocity_y"
]

sample_df[time_columns] = (
    sample_df.groupby(
        ["session_id", "scene_name"]
    )[time_columns].ffill()
)

# 2. Diğer sayısal oyun metrikleri:
# Eksik değerleri medyan ile doldur.
median_columns = [
    "deaths",
    "damage_events",
    "total_damage_taken",
    "enemy_kills",
    "shots_fired",
    "shots_hit",
    "total_damage_dealt"
]

for column in median_columns:

    if sample_df[column].isna().any():

        median_value = sample_df[column].median()

        sample_df[column] = sample_df[column].fillna(
            median_value
        )

# İşlenmiş sample kayıtlarını ana veri setine aktar.
df.loc[sample_df.index, time_columns] = sample_df[time_columns]

# İşlem sonrası eksik değerler
after = df.isna().sum()

# Değişiklik raporu
report = pd.DataFrame({
    "column": df.columns,
    "missing_before": before.values,
    "missing_after": after.values,
    "filled_count": (before - after).values
})

# Dosyaları kaydet
df.to_csv(
    OUTPUT_DIR / "imputed_player_data.csv",
    index=False
)

report.to_csv(
    OUTPUT_DIR / "imputation_report.csv",
    index=False
)

print("========== DEĞER ATAMA SONUCU ==========")
print(report.to_string(index=False))

print("\nToplam doldurulan değer:", int((before - after).sum()))
print("\nİşlenmiş veri kaydedildi.")
