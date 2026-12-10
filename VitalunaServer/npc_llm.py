"""Vitaluna NPC dil modeli köprüsü (yalnızca Mod B kullanır).

Ücretsiz, OpenAI uyumlu sağlayıcılar (Gemini / Groq / ...). Anahtar SADECE sunucu ortam değişkenlerinde durur:
  LLM_BASE_URL, LLM_MODEL, LLM_API_KEY            (1. sağlayıcı)
  LLM2_BASE_URL, LLM2_MODEL, LLM2_API_KEY         (isteğe bağlı 2. sağlayıcı)
  LLM_TIMEOUT (sn, varsayılan 8), LLM_DAILY_CAP (günlük istek tavanı, varsayılan 1500)
Başarısız olursa {"source":"fallback"} döner; oyun kendi hazır metnini kullanır.
"""
import hashlib
import json
import os
import re
import threading
import time
import urllib.request

CACHE = {}
CACHE_MAX = 800
_lock = threading.Lock()
_day = {"d": "", "n": 0}

STYLE = {
    "en": "Write in natural, vivid English.",
    "tr": "Akıcı, doğal ve imla kurallarına uygun TÜRKÇE yaz. İngilizce kelime kullanma.",
}

WORLD = (
    "World: Vitaluna, a gentle dark-fairytale platformer. The player is Luna, a small traveler crossing ten moonlit levels "
    "toward a Prince's palace. Tone: warm, witty, slightly melancholic. Never mention game mechanics, numbers, percentages, "
    "'pM', scores, models or AI. Never break character. Never mention anything the facts mark as 'never met'. Output ONLY the requested text."
)

PERSONA = {
    "letter": "You write a short, mysterious letter that Luna finds on the road, from a previous traveler or a palace servant. "
              "Make it feel hand-written. It may subtly hint at the player's way of travelling (gently, never accusing).",
    "angel": "You are Melek, a kind, slightly stern angel who warns and encourages Luna.",
    "azrail": "You are Azrail, a dry, sarcastic, secretly soft-hearted reaper who tempts and teases Luna.",
    "mage": "You are the old Wizard who has just taught Luna a little real magic. Gruff, funny, fatherly.",
    "nene": "You are Nene, a sweet, slow, chatty grandmother carrying a heavy bag.",
    "dress": "You are the narrator describing Luna's muddy state and a washing line full of dresses. Playful, ironic.",
    "princesay": "You are the Prince: elegant, perceptive, dryly witty, a little lonely. You speak directly to Luna, in first person.",
    "prince": "You are the narrator of the epilogue, speaking to Luna in the second person ('you'). You tell what became of "
              "Luna's future after meeting the Prince. Concrete scenes, consequences, a bittersweet or triumphant ending, "
              "depending strictly on the facts given (outcome, reign, traits). Do not mention the labels literally; show them through events.",
}


def _cfg():
    out = []
    for p in ("LLM", "LLM2"):
        key = os.environ.get(p + "_API_KEY", "")
        base = os.environ.get(p + "_BASE_URL", "").rstrip("/")
        model = os.environ.get(p + "_MODEL", "")
        if key and base and model:
            out.append((base, model, key))
    return out


def _call(base, model, key, system, user, max_tokens, timeout):
    import urllib.error
    payload = {
        "model": model, "temperature": 0.9, "max_tokens": max_tokens,
        "messages": [{"role": "system", "content": system}, {"role": "user", "content": user}],
    }
    eff = os.environ.get("LLM_REASONING_EFFORT", "low" if "generativelanguage" in base else "")
    attempts = [dict(payload, reasoning_effort=eff), payload] if eff else [payload]
    last = None
    for p in attempts:
        req = urllib.request.Request(base + "/chat/completions", data=json.dumps(p).encode(), method="POST",
                                     headers={"Content-Type": "application/json", "Authorization": "Bearer " + key})
        try:
            with urllib.request.urlopen(req, timeout=timeout) as r:
                j = json.loads(r.read().decode("utf-8"))
            return (j["choices"][0]["message"]["content"] or "").strip()
        except urllib.error.HTTPError as e:
            body = ""
            try:
                body = e.read().decode("utf-8", "ignore")[:300]
            except Exception:
                pass
            last = RuntimeError("HTTP %s %s" % (e.code, body))
            if e.code in (500, 502, 503, 504):
                time.sleep(1.2)
                try:
                    with urllib.request.urlopen(req, timeout=timeout) as r:
                        j = json.loads(r.read().decode("utf-8"))
                    return (j["choices"][0]["message"]["content"] or "").strip()
                except Exception as ex2:
                    raise RuntimeError("retry failed: %s" % ex2)
            if e.code != 400:
                raise last
    raise last


def _clip(t, n):
    t = re.sub(r"\s+", " ", t).strip().strip('"“”')
    if len(t) <= n:
        return t
    cut = t[:n]
    m = max(cut.rfind(". "), cut.rfind("! "), cut.rfind("? "), cut.rfind("."))
    return (cut[:m + 1] if m > n * 0.5 else cut.rstrip(" ,;") + "…").strip()


def _parse_pages(raw, pages, max_chars, flexible=False):
    if re.search(r'\[\s*\\"', raw):          # model bazen ["..."] yerine [\"...\"] döndürür
        raw = raw.replace('\\"', '"')
    m = re.search(r'\[\s*"', raw)
    if m and raw.rfind("]") > m.start():
        raw = raw[m.start():raw.rfind("]") + 1]
    try:
        arr = json.loads(raw)
        if isinstance(arr, dict):
            arr = arr.get("pages")
        arr = [str(x) for x in arr]
    except Exception:
        return None
    ok_len = (4 <= len(arr) <= 8) if flexible else (len(arr) == pages)
    if not ok_len or any(len(x.strip()) < 8 for x in arr):
        return None
    return [_clip(x, max_chars) for x in arr]


def say(d):
    """d: npc, lang, facts(dict), pages(int), max_chars(int), hint(str). -> dict(text|pages, source, ms, model)"""
    t0 = time.time()
    npc = str(d.get("npc", "letter"))[:12]
    lang = "tr" if d.get("lang") == "tr" else "en"
    pages = max(1, min(int(d.get("pages", 1)), 8))
    max_chars = max(60, min(int(d.get("max_chars", 220)), 700))
    facts = d.get("facts") or {}
    hint = str(d.get("hint", ""))[:400]
    ck = hashlib.sha1(json.dumps([npc, lang, pages, max_chars, facts, hint], sort_keys=True).encode()).hexdigest()
    with _lock:
        if ck in CACHE:
            r = dict(CACHE[ck]); r["source"] = "llm"; r["cached"] = True; r["ms"] = int((time.time() - t0) * 1000)
            return r
        today = time.strftime("%Y-%m-%d")
        if _day["d"] != today:
            _day["d"], _day["n"] = today, 0
        if _day["n"] >= int(os.environ.get("LLM_DAILY_CAP", "1500")):
            return dict(source="fallback", reason="daily_cap", ms=0)
        _day["n"] += 1
    cfg = _cfg()
    if not cfg:
        return dict(source="fallback", reason="no_key", ms=0)
    system = (WORLD + " " + PERSONA.get(npc, PERSONA["letter"]) + " " + STYLE[lang] +
              f" Hard limit: each text at most {max_chars} characters.")
    user = "Facts (JSON): " + json.dumps(facts, ensure_ascii=False) + "\n"
    if hint:
        user += "Direction: " + hint + "\n"
    if pages == 1:
        user += f"Write ONE text of at most {max_chars} characters. Plain text only."
    else:
        user += (f"Write exactly {pages} consecutive short speech pages, each at most {max_chars} characters. "
                 f"Return ONLY a JSON array of {pages} strings.")
    timeout = float(os.environ.get("LLM_TIMEOUT", "11"))
    err = ""
    tries = [c for c in cfg for _ in (0, 1)]       # her sağlayıcıya (bozuk çıktı için) iki deneme
    for base, model, key in tries:
        try:
            raw = _call(base, model, key, system, user, 1200 + pages * 250, timeout)
            if pages == 1:
                out = {"text": _clip(raw, max_chars)}
                ok = len(out["text"]) >= 10
            else:
                pg = _parse_pages(raw, pages, max_chars, flexible=(npc == "princesay"))
                out = {"pages": pg}
                ok = pg is not None
            if not ok:
                err = "bad_output:" + str(raw)[:160]
                continue
            out["model"] = model
            with _lock:
                if len(CACHE) > CACHE_MAX:
                    CACHE.clear()
                CACHE[ck] = out
            out = dict(out); out["source"] = "llm"; out["ms"] = int((time.time() - t0) * 1000)
            return out
        except Exception as ex:  # zaman aşımı, kota (429), ağ...
            err = type(ex).__name__ + ":" + str(ex)[:260]
    return dict(source="fallback", reason=err or "error", ms=int((time.time() - t0) * 1000))
