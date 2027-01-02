#!/usr/bin/env python3
"""A room as it looks (0.11.1): its still pictures, drawn back to front. Read-only, like scout.py, which it leans on.
  look.py DIR levelN X0,Y0,X1,Y1 OUT.png [K] [HIDE,HIDE...]
K is pixels a unit (36). HIDE: beginnings of object paths to leave out. What's switched off isn't drawn, nor are characters
(tk2d), lights, fog or anything whose file isn't staged; those are counted. A room's pictures come from many sharedassetsN.assets:
the names of the ones that are missing are printed. resources.assets.resS is too big to stage, so pictures from it never show."""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import scout
from PIL import Image

def whole(s, im):
    """The library gives a trimmed picture without its empty edge, and says nothing: put it back, from the picture's own mesh."""
    w, h = int(s.m_Rect.width), int(s.m_Rect.height)
    if abs(im.width - w) < 2 and abs(im.height - h) < 2: return im
    from UnityPy.helpers.MeshHelper import MeshHandler
    m = MeshHandler(s.m_RD, s.object_reader.version); m.process(); k = s.m_PixelsToUnits
    left, top = min(v[0] for v in m.m_Vertices) * k + s.m_Pivot.x * w, h - (max(v[1] for v in m.m_Vertices) * k + s.m_Pivot.y * h)
    out = Image.new("RGBA", (w, h)); out.paste(im, (round(left), round(top))); return out

def picture(s):
    try: return whole(s, s.image.convert("RGBA"))
    except Exception:   # packed as a mesh the library can't follow: cut its rectangle out of the sheet
        t = s.m_RD.texture.deref().read().image.convert("RGBA"); r = s.m_RD.textureRect; o = s.m_RD.textureRectOffset
        c = t.crop((int(r.x), int(t.height - r.y - r.height), int(r.x + r.width), int(t.height - r.y)))
        im = Image.new("RGBA", (int(s.m_Rect.width), int(s.m_Rect.height))); im.paste(c, (int(o.x), int(im.height - o.y - c.height))); return im

def look(d, level, box, out, k=36, hide=()):
    e = scout.env(d, level); w = scout.World(e); x0, y0, x1, y1 = box; seen, items, lost = {}, [], {}
    for gid, g in w.go.items():
        p = w.path(gid) or g.m_Name
        if any(p.startswith(h) for h in hide): continue
        if not all(w.go[t.m_GameObject.path_id].m_IsActive for t in w.chain(gid) if t.m_GameObject.path_id in w.go): continue
        x, y, z, sx, sy, turn = w.at(gid)
        for c in scout.comps(g):
            try: o = c.deref()
            except Exception: continue
            if o.type.name != "SpriteRenderer": continue
            t = o.read_typetree()
            if not t["m_Enabled"]: continue
            try:
                sp = o.read().m_Sprite.deref(); key = (sp.assets_file.name, sp.path_id)
                if key not in seen: s = sp.read(); seen[key] = (picture(s), s.m_PixelsToUnits, s.m_Rect, s.m_Pivot)
            except Exception as why:
                if x0 - 3 < x < x1 + 3 and y0 - 3 < y < y1 + 3: lost[str(why)[:70]] = lost.get(str(why)[:70], 0) + 1
                continue
            items.append(((t["m_SortingLayer"], t["m_SortingOrder"]), -z, x, y, sx, sy, turn, t["m_Color"], seen[key]))
    items.sort(key=lambda i: i[:2])
    im = Image.new("RGBA", (int((x1 - x0) * k), int((y1 - y0) * k)), (10, 12, 18, 255))
    for _, nz, x, y, sx, sy, turn, col, (pic, ppu, rect, piv) in items:
        if not -3.5 <= -nz <= 30: continue   # what hangs before the camera hides the room
        W, H = pic.width / ppu * abs(sx) * k, pic.height / ppu * abs(sy) * k
        if not (1 <= W <= 6000 and 1 <= H <= 6000): continue
        q = pic.resize((int(W), int(H))); px, py = piv.x * rect.width / ppu * abs(sx) * k, (1 - piv.y) * rect.height / ppu * abs(sy) * k
        if sx < 0: q = q.transpose(Image.FLIP_LEFT_RIGHT); px = W - px
        if sy < 0: q = q.transpose(Image.FLIP_TOP_BOTTOM); py = H - py
        big = Image.new("RGBA", (int(2 * max(px, W - px) + 2), int(2 * max(py, H - py) + 2))); big.paste(q, (int(big.width / 2 - px), int(big.height / 2 - py)))
        if abs(turn) > 0.5: big = big.rotate(turn, expand=True)
        big = Image.merge("RGBA", [big.getchannel(i).point(lambda v, f=f: int(min(255, v * f))) for i, f in enumerate((col["r"], col["g"], col["b"], col["a"]))])
        lay = Image.new("RGBA", im.size); lay.paste(big, (int((x - x0) * k - big.width / 2), int((y1 - y) * k - big.height / 2))); im = Image.alpha_composite(im, lay)
    im.convert("RGB").save(out); print(out, im.size)
    for why, n in sorted(lost.items(), key=lambda i: -i[1]): print(f"  {n} not drawn: {why}")

if __name__ == "__main__":
    if len(sys.argv) < 5: sys.exit(__doc__)
    look(sys.argv[1], sys.argv[2], [float(v) for v in sys.argv[3].split(",")], sys.argv[4], int(sys.argv[5]) if len(sys.argv) > 5 else 36, sys.argv[6].split(",") if len(sys.argv) > 6 else ())
