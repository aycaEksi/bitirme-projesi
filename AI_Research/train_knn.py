
import pandas as pd

# CSV dosyasını oku
df = pd.read_csv("dataset/player_data_v2.csv")

# İlk 5 satırı göster
print(df.head())

# Sütun bilgilerini göster
print("\nSutunlar:")
print(df.columns.tolist())

# Kayıt türlerini say
print("\nKayit turleri:")
print(df["record_type"].value_counts())

# Sadece bölüm özetlerini al
level_data = df[df["record_type"] == "level_summary"]

print("\nBolum ozetleri:")
print(level_data)
