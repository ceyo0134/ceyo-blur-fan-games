"""Kirvana (Ceyo City) KCR2 araclarini Ceyo Rush'a aktarir: .bytes + .lod.bytes + dokular + meta (boya malzemesi, ortalama doku rengi)."""
import struct, json, os, sys, shutil
from PIL import Image
SRC = sys.argv[1]; OUT = sys.argv[2]; keys = sys.argv[3:]
PaintGood = ["paint","body","carros","kaross","color","colour","clr","metallic","lack","coat","exterior"]
PaintBad = ["black","trim","under","chassis","chrom","rubber","tire","tyre","pneu","plast","interior","seat","cuir","leather","grill","mirror","miror","logo","glass","light","lamp","ligt","rim","wheel","jant","disk","disc","brake","frein","metal","engine","exhaust","int_","dash","badge","plate","window","floor","bottom","ucb"]
GoodVeto = ["black","trim","under","bottom","ucb","interior"]
def has(s, arr): return any(a in s for a in arr)
def gam(c): return 12.92*c if c <= 0.0031308 else 1.055*(c**(1/2.4))-0.055
def texpath(t):
    for e in (".png", ".jpg"):
        p = os.path.join(SRC, t + e)
        if os.path.exists(p): return p
    return None
os.makedirs(OUT, exist_ok=True)
for key in keys:
    d = open(os.path.join(SRC, key + ".bytes"), "rb").read(); o = [4]
    assert d[:4] == b"KCR2"
    def i(): v = struct.unpack_from("<i", d, o[0])[0]; o[0] += 4; return v
    def f(n): v = struct.unpack_from("<%df" % n, d, o[0]); o[0] += 4 * n; return v
    def s(): n = i(); v = d[o[0]:o[0]+n].decode("utf8", "replace"); o[0] += n; return v
    mats = []
    for k in range(i()):
        nm = s(); col = f(4); mt, sm = f(2); em = f(3); al = i(); tx = s()
        mats.append(dict(name=nm, col=col, metal=mt, smooth=sm, em=em, alpha=al, tex=tx))
    n = len(mats); area = [0.0]*n; wheelA = [0.0]*n; cy = [0.0]*n
    ymin, ymax = 1e9, -1e9
    for p in range(i()):
        pname = s(); pv = f(3); wheel = pname.startswith("wheel")
        for q in range(i()):
            mi = i(); nv = i()
            V = struct.unpack_from("<%df" % (nv*3), d, o[0]); o[0] += nv*32
            ni = i(); I = struct.unpack_from("<%di" % ni, d, o[0]); o[0] += ni*4
            if mi < 0 or mi >= n: mi = 0
            for t in range(0, ni - 2, 3):
                a, b, c = I[t]*3, I[t+1]*3, I[t+2]*3
                ax, ay, az = V[a], V[a+1]+pv[1], V[a+2]; bx, by, bz = V[b], V[b+1]+pv[1], V[b+2]; cx, cy_, cz = V[c], V[c+1]+pv[1], V[c+2]
                ux, uy, uz = bx-ax, by-ay, bz-az; wx, wy, wz = cx-ax, cy_-ay, cz-az
                cr = ((uy*wz-uz*wy)**2 + (uz*wx-ux*wz)**2 + (ux*wy-uy*wx)**2) ** 0.5 * 0.5
                area[mi] += cr; cy[mi] += (ay+by+cy_)/3*cr
                if wheel: wheelA[mi] += cr
                ymin = min(ymin, ay); ymax = max(ymax, ay)
    H = ymax - ymin
    used = set()
    out = []
    for k, m in enumerate(mats):
        avg = [1, 1, 1]
        if m["tex"] and texpath(m["tex"]):
            im = Image.open(texpath(m["tex"])).convert("RGB").resize((16, 16))
            px = list(im.getdata()); avg = [sum(p[c] for p in px)/len(px)/255 for c in range(3)]
        col = [gam(c) for c in m["col"][:3]]
        lum = (col[0]*avg[0])*0.3 + (col[1]*avg[1])*0.59 + (col[2]*avg[2])*0.11
        logo = m["name"].endswith("LOGO_BLACK")
        if m["tex"] and not logo and area[k] > 0: used.add(m["tex"])
        out.append(dict(r=col[0], g=col[1], b=col[2], a=m["col"][3], metal=min(m["metal"], 0.9), smooth=min(max(m["smooth"], 0.05), 0.93),
                        er=gam(m["em"][0]), eg=gam(m["em"][1]), eb=gam(m["em"][2]), alpha=m["alpha"], tex=m["tex"] if m["tex"] in used else "",
                        ar=avg[0], ag=avg[1], ab=avg[2], logo=logo, lum=lum))
    # boya: Kirvana'nin PickPaint mantigi
    best, bs = -1, 0
    for k, m in enumerate(mats):
        if m["alpha"] != 0 or area[k] <= 0 or wheelA[k] > area[k]*0.15: continue
        l = m["name"].lower(); sc = area[k]; good = has(l, PaintGood)
        if good and not has(l, GoodVeto): sc *= 3
        elif has(l, PaintBad): sc *= 0.15
        if out[k]["lum"] < 0.06 and not good: sc *= 0.3
        if cy[k]/area[k] < ymin + H*0.3: sc *= 0.3
        if sc > bs: bs, best = sc, k
    if key == "bavaro_m": best = 0
    if key == "corvallo_rosso": best = 10   # Fphong1SG1 (govde boyasi)
    for k in range(n):
        if k != best and out[k]["tex"] == "" and mats[k]["tex"]: pass
    meta = dict(key=key, paint=best, mats=out)
    json.dump(meta, open(os.path.join(OUT, key + "_meta.json"), "w"), indent=0)
    shutil.copy(os.path.join(SRC, key + ".bytes"), os.path.join(OUT, key + ".bytes"))
    shutil.copy(os.path.join(SRC, key + ".lod.bytes"), os.path.join(OUT, key + "_lod.bytes"))
    for t in used:
        p = texpath(t); shutil.copy(p, os.path.join(OUT, os.path.basename(p)))
    print(key, "boya", best, mats[best]["name"] if best >= 0 else "-", [round(c, 2) for c in out[best]["r g b".split()[0:1]]] if False else "", "doku", len(used))
