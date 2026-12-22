#!/usr/bin/env python3
"""Sketchfab: resmi API ile arama ve indirme (sadece CC0 / CC BY, indirilebilir modeller).
Girdi: Tools/sketchfab/istek.json. Jeton (SKETCHFAB_TOKEN) sadece ortam degiskeninden okunur, hicbir yere yazilmaz."""
import json, os, sys, time, urllib.parse, urllib.request, urllib.error, subprocess

API = "https://api.sketchfab.com/v3"
IZIN = {"cc0": "CC0", "by": "CC BY 4.0"}
UA = {"User-Agent": "bclur-model-fetch/1.0"}

def get(url, token=None, retries=4):
    h = dict(UA)
    if token: h["Authorization"] = "Token " + token
    for k in range(retries):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=h), timeout=60) as r:
                return json.loads(r.read().decode("utf-8"))
        except urllib.error.HTTPError as e:
            if e.code == 429 and k < retries - 1: time.sleep(5 * (k + 1)); continue
            body = ""
            try: body = e.read().decode("utf-8")[:300]
            except Exception: pass
            raise RuntimeError("HTTP %s %s %s" % (e.code, url.split("?")[0], body))

def _thumb(m):
    try:
        imgs = sorted(m["thumbnails"]["images"], key=lambda i: i["width"])
        for i in imgs:
            if i["width"] >= 200: return i["url"]
        return imgs[-1]["url"]
    except Exception:
        return None

def ara(istek):
    sonuc = []
    for q in istek.get("queries", []):
        for lic in ("cc0", "by"):
            p = {"type": "models", "q": q, "downloadable": "true", "license": lic, "sort_by": "-likeCount",
                 "count": str(istek.get("per_query", 8))}
            if istek.get("max_faces"): p["max_face_count"] = str(istek["max_faces"])
            if istek.get("min_faces"): p["min_face_count"] = str(istek["min_faces"])
            try: j = get(API + "/search?" + urllib.parse.urlencode(p))
            except Exception as e:
                print("ARAMA HATASI", q, lic, e); continue
            for m in j.get("results", []):
                sonuc.append({"sorgu": q, "lisans": IZIN[lic], "uid": m["uid"], "ad": m.get("name"),
                              "yapimci": (m.get("user") or {}).get("displayName") or (m.get("user") or {}).get("username"),
                              "yuz": m.get("faceCount"), "begeni": m.get("likeCount"), "url": m.get("viewerUrl"),
                              "kucuk": _thumb(m)})
    seen, out = set(), []
    for r in sonuc:
        if r["uid"] in seen: continue
        seen.add(r["uid"]); out.append(r)
    return out

def indir(istek):
    token = os.environ.get("SKETCHFAB_TOKEN", "").strip()
    if not token: raise SystemExit("SKETCHFAB_TOKEN yok (GitHub > Settings > Secrets > Actions)")
    os.makedirs("indirilen", exist_ok=True)
    kayit = []
    for uid in istek.get("uids", []):
        m = get(API + "/models/" + uid)
        slug = ((m.get("license") or {}).get("slug") or "").lower()
        if slug not in IZIN:
            print("ATLANDI (lisans uygun degil: %s): %s" % (slug, m.get("name"))); continue
        if not m.get("isDownloadable"):
            print("ATLANDI (indirilemez):", m.get("name")); continue
        d = get(API + "/models/" + uid + "/download", token)
        fmt = d.get("glb") or d.get("gltf")
        if not fmt: print("ATLANDI (glb/gltf yok):", m.get("name"), list(d.keys())); continue
        ext = "glb" if d.get("glb") else "gltf.zip"
        dosya = "indirilen/%s.%s" % (uid, ext)
        with urllib.request.urlopen(urllib.request.Request(fmt["url"], headers=UA), timeout=600) as r, open(dosya, "wb") as f:
            while True:
                b = r.read(1 << 20)
                if not b: break
                f.write(b)
        print("INDIRILDI", dosya, os.path.getsize(dosya) // 1024, "KB", m.get("name"))
        kayit.append({"uid": uid, "dosya": os.path.basename(dosya), "ad": m.get("name"), "lisans": IZIN[slug],
                      "yapimci": (m.get("user") or {}).get("displayName"), "profil": (m.get("user") or {}).get("profileUrl"),
                      "url": m.get("viewerUrl"), "yuz": m.get("faceCount")})
    json.dump(kayit, open("indirilen/kayit.json", "w"), ensure_ascii=False, indent=1)
    return kayit

if __name__ == "__main__":
    istek = json.load(open("Tools/sketchfab/istek.json"))
    if istek.get("mode") == "search":
        out = ara(istek)
        os.makedirs("Tools/sketchfab/thumbs", exist_ok=True)
        for r in out:
            if r.get("kucuk"):
                try:
                    with urllib.request.urlopen(urllib.request.Request(r["kucuk"], headers=UA), timeout=60) as rr:
                        open("Tools/sketchfab/thumbs/%s.jpg" % r["uid"][:8], "wb").write(rr.read())
                except Exception as e:
                    print("KUCUK RESIM HATASI", r["uid"][:8], e)
        json.dump(out, open("Tools/sketchfab/adaylar.json", "w"), ensure_ascii=False, indent=1)
        for r in out: print("%-8s %-9s %8s yuz  %s  |  %s  |  %s" % (r["lisans"], r["uid"][:8], r["yuz"], r["ad"], r["yapimci"], r["url"]))
        print("TOPLAM", len(out))
    else:
        kayit = indir(istek)
        if kayit:
            tag = "sketchfab-indirilenler"
            subprocess.call(["gh", "release", "create", tag, "--draft", "--title", "Sketchfab indirilenler", "--notes", "CC0 / CC BY modeller (kayit.json)"])
            files = ["indirilen/" + k["dosya"] for k in kayit] + ["indirilen/kayit.json"]
            subprocess.check_call(["gh", "release", "upload", tag, "--clobber"] + files)
