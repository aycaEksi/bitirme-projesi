# Vitaluna – Kurulum (Mod A / Mod B, DDA, sunucu)

## 0) Önce
- Git kullanıyorsanız yeni bir dal açın: `git checkout -b vitaluna-prototip` (mevcut dosyalar değiştirilmedi; sadece yeni klasörler eklendi).

## 1) Unity
1. Projeyi açın, derlenmesini bekleyin. `Assets/VitalunaPrototype` otomatik kurulum yapar (çizimleri Resources'a kopyalar, `VitalunaMain.unity` sahnesini oluşturur, Build Settings'in başına koyar).
2. Olmazsa üst menü: **Vitaluna > 1) Kurulum**, sonra **Vitaluna > 2) Oyunu Baslat**.
3. Console'da KIRMIZI hata çıkarsa bana yapıştırın (derleyici olmadan yazıldı).

## 2) Sunucu (yerel test)
```
cd VitalunaServer
pip install -r requirements.txt
set ADMIN_KEY=gizli-sifre      (Linux/Mac: export ADMIN_KEY=...)
python app.py
```
- Adres: http://127.0.0.1:8000 (oyun varsayılanı bu; `Assets/StreamingAssets/vitaluna_server.txt` içinde).
- Veri paneli: `http://127.0.0.1:8000/admin?key=gizli-sifre`  | CSV: `/api/export.csv?key=...`

## 3) 30 kişiye dağıtım
- Sunucuyu Render (veya benzeri) üzerinde çalıştırın: Start = `gunicorn app:app`, ortam değişkenleri `ADMIN_KEY` ve kalıcı veri için `DATABASE_URL` (Supabase Postgres).
- `vitaluna_server.txt` içine herkese açık adresi yazıp Build alın (File > Build Settings).
- Ücretsiz katman ilk istekte uyanır; Mod B'de sunucu cevap vermezse oyun yerel kurala döner, veriler çevrimdışı kuyrukta tutulup sonra gönderilir.

## 4) Deney
- Yarısına önce Mod A, yarısına önce Mod B söyleyin. Kayıtlar mod, bölüm, DDA değişim nedenleri, bölüm süre/başarı, pM verisiyle tutulur; yarım bırakılan oyunlar da kaydedilir.
