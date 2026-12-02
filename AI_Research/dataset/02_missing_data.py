
import pandas as pd
from pathlib import Path

# Dosya yolları
BASE_DIR = Path(__file__).resolve().parent
INPUT_FILE = BASE_DIR / "raw_data" / "player_data_v4.csv"
OUTPUT_DIR = BASE_DIR / "processed_data"

OUTPUT_DIR.mkdir(exist_ok=True)

df = pd.read_csv(INPUT_FILE)

# Kayıt türlerine göre beklenen boşluklar
expected_missing = {
    "sample": [
        "player_reported_difficulty"
    ],

    "level_summary": [
        "player_x",
        "player_y",
        "velocity_x",
        "velocity_y"
    ],

    "session_summary": [
        "player_x",
        "player_y",
        "velocity_x",
        "velocity_y",
        "player_reported_difficulty"
    ]
}

print("========== EKSİK VERİ SINIFLANDIRMASI ==========")

unexpected_missing = []

for record_type, group in df.groupby("record_type"):

    print(f"\nKayıt türü: {record_type}")

    expected_columns = expected_missing.get(
        record_type, []
    )

    for column in df.columns:

        missing_count = group[column].isna().sum()

        if missing_count == 0:
            continue

        if column in expected_columns:
            status = "BEKLENEN"
        else:
            status = "BEKLENMEYEN"
            unexpected_missing.append(
                (record_type, column, missing_count)
            )

        print(
            f"{column}: {missing_count} "
            f"({status})"
        )

# Beklenmeyen eksiklikleri raporla
print("\n========== SONUÇ ==========")

if unexpected_missing:
    print("Beklenmeyen eksik veriler bulundu:")

    for item in unexpected_missing:
        print(item)
else:
    print("Beklenmeyen eksik veri bulunamadı.")

# Eksiklik raporunu kaydet
report = []

for record_type, group in df.groupby("record_type"):

    for column in df.columns:

        count = group[column].isna().sum()

        if count > 0:
            report.append({
                "record_type": record_type,
                "column": column,
                "missing_count": count,
                "status": (
                    "expected"
                    if column in expected_missing.get(
                        record_type, []
                    )
                    else "unexpected"
                )
            })

report_df = pd.DataFrame(report)

report_df.to_csv(
    OUTPUT_DIR / "missing_data_report.csv",
    index=False
)

print("\nEksiklik raporu kaydedildi.")
