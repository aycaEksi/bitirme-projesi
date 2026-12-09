
## Sürüm 2.0 – Mod B yapay zeka özellikleri
- `POST /api/npc/say`: NPC metinleri için dil modeli köprüsü (`npc_llm.py`). Çalışması için Render → Environment:
  `LLM_BASE_URL`, `LLM_MODEL`, `LLM_API_KEY` (isteğe bağlı 2. sağlayıcı: `LLM2_*`). Anahtar yoksa/limit dolarsa oyun hazır metne düşer.
- Yeni kayıt türleri: `npc_say` (kaynak llm/fallback, gecikme, metin), `npc_use`, `bandit` (seçilen davranış + gerekçe).
- `analyze_archetypes.py`: oyuncu arketipi k-means analizi.
