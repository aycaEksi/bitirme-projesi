
import pandas as pd
from pathlib import Path

# Dosya yolları
BASE_DIR = Path(__file__).resolve().parent
INPUT_FILE = BASE_DIR / "raw_data" / "player_data_v4.csv"

# CSV dosyasını oku
df = pd.read_csv(INPUT_FILE)

print("========== VERİ SETİ ANALİZİ ==========")

# Genel bilgiler
print("\nVeri seti boyutu:", df.shape)
print("\nSütun bilgileri:")
print(df.dtypes)

# Kayıt türleri
print("\nKayıt türleri:")
print(df["record_type"].value_counts())

# Eksik veri analizi
print("\nGenel eksik veri sayıları:")
print(df.isnull().sum())

# Kayıt türüne göre eksik veriler
print("\nKayıt türüne göre eksik veriler:")
print(
    df.groupby("record_type")
      .apply(lambda group: group.isnull().sum(),
             include_groups=False)
)

# Yinelenen kayıt kontrolü
print("\nYinelenen kayıt sayısı:", df.duplicated().sum())

# Mantıksal tutarlılık kontrolleri
print("\n========== TUTARLILIK KONTROLLERİ ==========")

print(
    "Negatif sayaç:",
    (df[["deaths", "damage_events", "enemy_kills",
         "shots_fired", "shots_hit"]] < 0).any(axis=1).sum()
)

print(
    "Negatif hasar:",
    (df[["total_damage_taken", "total_damage_dealt"]] < 0)
    .any(axis=1).sum()
)

print(
    "Atılan oktan fazla isabet:",
    (df["shots_hit"] > df["shots_fired"]).sum()
)

print("\nAnaliz tamamlandı.")
