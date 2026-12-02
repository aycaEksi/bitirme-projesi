
import pandas as pd
from pathlib import Path

BASE_DIR = Path(__file__).resolve().parent
INPUT_FILE = BASE_DIR / "raw_data" / "player_data_v4.csv"
OUTPUT_DIR = BASE_DIR / "processed_data"

OUTPUT_DIR.mkdir(exist_ok=True)

df = pd.read_csv(INPUT_FILE)

# Orijinal veri setinin sütunlarını koru
original_columns = df.columns.tolist()

# Her kayıt için hata nedenlerini tut
reasons = [[] for _ in range(len(df))]

def add_error(mask, message):
    for index in df.index[mask]:
        reasons[index].append(message)

# 1. Kayıt türü kontrolü
valid_types = [
    "sample",
    "level_summary",
    "session_summary"
]

add_error(
    ~df["record_type"].isin(valid_types),
    "Geçersiz kayıt türü"
)

# 2. Yinelenen kayıt kontrolü
duplicates = df.duplicated(keep="first")

add_error(
    duplicates,
    "Yinelenen kayıt"
)

# 3. Negatif sayaç kontrolü
counter_columns = [
    "deaths",
    "damage_events",
    "enemy_kills",
    "shots_fired",
    "shots_hit"
]

for column in counter_columns:
    add_error(
        df[column] < 0,
        f"Negatif değer: {column}"
    )

# 4. Negatif hasar kontrolü
damage_columns = [
    "total_damage_taken",
    "total_damage_dealt"
]

for column in damage_columns:
    add_error(
        df[column] < 0,
        f"Negatif değer: {column}"
    )

# 5. Atış ve isabet tutarlılığı
add_error(
    df["shots_hit"] > df["shots_fired"],
    "İsabet sayısı atış sayısından fazla"
)

# 6. Zaman değerleri kontrolü
time_columns = [
    "elapsed_seconds",
    "session_elapsed_seconds"
]

for column in time_columns:
    add_error(
        df[column] < 0,
        f"Negatif zaman değeri: {column}"
    )

# 7. Sample kayıtlarında oyuncu verisi kontrolü
player_columns = [
    "player_x",
    "player_y",
    "velocity_x",
    "velocity_y"
]

sample_mask = df["record_type"] == "sample"

for column in player_columns:
    add_error(
        sample_mask & df[column].isna(),
        f"Sample kaydında eksik: {column}"
    )

# 8. Zorluk etiketi kontrolü
valid_difficulties = [
    "easy",
    "balanced",
    "hard",
    "skipped"
]

difficulty_mask = df["player_reported_difficulty"].notna()

add_error(
    difficulty_mask &
    ~df["player_reported_difficulty"].isin(valid_difficulties),
    "Geçersiz zorluk etiketi"
)

# 9. Tarih formatı kontrolü
parsed_dates = pd.to_datetime(
    df["timestamp_utc"],
    utc=True,
    errors="coerce"
)

add_error(
    parsed_dates.isna(),
    "Geçersiz zaman damgası"
)

# Sonuçları ayır
invalid_mask = pd.Series(
    [len(reason) > 0 for reason in reasons],
    index=df.index
)

clean_df = df.loc[~invalid_mask, original_columns].copy()
invalid_df = df.loc[invalid_mask, original_columns].copy()

# Geçersiz kayıtların nedenlerini ekle
invalid_df["error_reason"] = [
    "; ".join(reasons[i])
    for i in invalid_df.index
]

# Dosyaları kaydet
clean_df.to_csv(
    OUTPUT_DIR / "cleaned_player_data.csv",
    index=False
)

invalid_df.to_csv(
    OUTPUT_DIR / "rejected_records.csv",
    index=False
)

# Temizlik raporu
report = pd.DataFrame({
    "metric": [
        "Original records",
        "Valid records",
        "Rejected records",
        "Duplicate records"
    ],
    "count": [
        len(df),
        len(clean_df),
        len(invalid_df),
        int(duplicates.sum())
    ]
})

report.to_csv(
    OUTPUT_DIR / "cleaning_report.csv",
    index=False
)

print("========== VERİ TEMİZLEME SONUCU ==========")
print(report.to_string(index=False))

print("\nTemiz veri kaydedildi.")
print("Geçersiz kayıtlar ayrı dosyaya aktarıldı.")
