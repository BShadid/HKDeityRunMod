#!/usr/bin/env python3
"""Read-only scouting of Hollow Knight's data files (levelN, sharedassetsN.assets, resources.assets).
pip install --break-system-packages UnityPy
  scout.py scenes  DIR                        build index and scene name (needs globalgamemanagers)
  scout.py tree    DIR levelN [REGEX]         objects: path, world position, scale, components, sprites; REGEX filters the path
  scout.py fsm     DIR FILE REGEX [MACHINE]   PlayMaker machines on matching objects: states, actions and values
  scout.py mono    DIR FILE REGEX [CLASS]     every other script on matching objects, with its fields
  scout.py names   DIR FILE REGEX             every named asset (sprites, clips, textures, materials, objects) that matches
  scout.py png     DIR FILE REGEX OUT         save matching sprites and textures as pictures
  scout.py map     DIR levelN OUT.png [REGEX] [X0,Y0,X1,Y1]  the room's solid shapes; objects matching REGEX are marked with their names
  scout.py sheet   OUT.png PIC [PIC...]       one contact sheet of saved pictures, to look at in one go
DIR holds the staged files, and any files they lean on (sharedassetsN.assets, .resS, globalgamemanagers.assets).
fsm and mono also need DIR/Managed (the game's DLLs), globalgamemanagers.assets and pip's TypeTreeGeneratorAPI: see gamedata.py."""
import os, re, struct, sys
import UnityPy

def env(d, f):
    # The scene's own file, with the files beside it for what it points to.
    e = UnityPy.load(os.path.join(d, f))
    e.path = d
    return e

def scenes(d):
    e = UnityPy.load(os.path.join(d, "globalgamemanagers"))
    for o in e.objects:
        if o.type.name == "BuildSettings":
            t = o.read_typetree() if hasattr(o, "read_typetree") else {}
            for i, s in enumerate(t.get("scenes") or t.get("levels") or []):
                print(i, os.path.splitext(os.path.basename(s))[0])

def strings(raw, least=3):
    out, i, n = [], 0, len(raw)
    while i + 4 <= n:
        k = struct.unpack_from("<i", raw, i)[0]
        if least <= k <= 200 and i + 4 + k <= n:
            b = raw[i + 4:i + 4 + k]
            if all(32 <= c < 127 for c in b):
                out.append(b.decode()); i += 4 + (k + 3) // 4 * 4; continue
        i += 4
    return out

class World:
    def __init__(self, e):
        self.go, self.tr, self.of = {}, {}, {}
        for o in e.objects:
            if o.type.name in ("Transform", "RectTransform"):
                try: t = o.read()
                except Exception: continue
                self.tr[o.path_id] = t; self.of[t.m_GameObject.path_id] = o.path_id
        for o in e.objects:
            if o.type.name == "GameObject":
                try: self.go[o.path_id] = o.read()
                except Exception: pass
    def chain(self, gid):
        out, tid = [], self.of.get(gid)
        while tid in self.tr:
            t = self.tr[tid]; out.append(t); tid = t.m_Father.path_id if t.m_Father else 0
        return out
    def path(self, gid):
        return "/".join(self.go[t.m_GameObject.path_id].m_Name for t in reversed(self.chain(gid)) if t.m_GameObject.path_id in self.go)
    def at(self, gid):
        # Scale and offset only (rooms rarely turn a parent); turned parents are marked with a star.
        x = y = z = 0.0; sx = sy = 1.0; turned = False
        ch = self.chain(gid)
        for i, t in enumerate(ch):
            p, s, r = t.m_LocalPosition, t.m_LocalScale, t.m_LocalRotation
            if i: x, y = x * s.x, y * s.y; turned |= abs(r.z) > 1e-3 or abs(r.y) > 1e-3
            x += p.x; y += p.y; z += p.z; sx *= s.x; sy *= s.y
        return x, y, z, sx, sy, turned

def comps(g):
    for c in g.m_Component:
        yield getattr(c, "component", None) or (c[1] if isinstance(c, (tuple, list)) else c)

def tree(d, f, rx=None):
    e = env(d, f); w = World(e); rx = re.compile(rx, re.I) if rx else None
    for gid, g in sorted(w.go.items(), key=lambda kv: w.path(kv[0])):
        p = w.path(gid) or g.m_Name
        if rx and not rx.search(p): continue
        bits = []
        for c in comps(g):
            try: o = c.deref()
            except Exception: bits.append("?"); continue
            n = o.type.name
            if n in ("Transform", "RectTransform"): continue
            if n == "SpriteRenderer":
                try: n += "=" + o.read().m_Sprite.read().m_Name
                except Exception: n += "=?"
            elif n == "MonoBehaviour":
                try: n = o.read(check_read=False).m_Script.read().m_ClassName
                except Exception: n = "script"
            bits.append(n)
        x, y, z, sx, sy, turned = w.at(gid)
        print(f"{p}{'' if g.m_IsActive else ' (off)'} @ {x:.2f},{y:.2f},{z:.2f}{'*' if turned else ''} x{sx:.2f},{sy:.2f} [{', '.join(bits)}]")

def scripts(d, f, rx):
    from gamedata import Data, Ref
    e = env(d, f); w = World(e); rx = re.compile(rx, re.I); data = Data(d); ref = Ref(e, d)
    for gid, g in w.go.items():
        p = w.path(gid) or g.m_Name
        if not rx.search(p): continue
        for c in comps(g):
            try: o = c.deref()
            except Exception: continue
            if o.type.name != "MonoBehaviour": continue
            try: yield p, data, ref, o, *data.read(o)
            except Exception as x: print(f"## {p}: {data.klass(o)[0]} couldn't be read ({x}); strings: " + " | ".join(strings(o.get_raw_data())))

def fsm(d, f, rx, only=None):
    from gamedata import machine
    for p, _, ref, o, k, t in scripts(d, f, rx):
        if k == "PlayMakerFSM" and (not only or re.search(only, t["fsm"]["name"], re.I)): print(f"## {p}: {machine(t, ref)}")

def mono(d, f, rx, only=None):
    def tidy(v, ref):
        if isinstance(v, dict): return ref.name(v) if set(v) == {"m_FileID", "m_PathID"} else {k: tidy(x, ref) for k, x in v.items()}
        if isinstance(v, list): return [tidy(x, ref) for x in v[:40]]
        return round(v, 4) if isinstance(v, float) else v
    for p, _, ref, o, k, t in scripts(d, f, rx):
        if k != "PlayMakerFSM" and (not only or re.search(only, k)):
            print(f"## {p}: {k} " + str({a: tidy(b, ref) for a, b in t.items() if a not in ("m_GameObject", "m_Script", "m_Name", "_left")}))

def named(e, rx, kinds=None):
    for o in e.objects:
        if kinds and o.type.name not in kinds: continue
        try: n = o.peek_name() if hasattr(o, "peek_name") else getattr(o.read(), "m_Name", None)
        except Exception: continue
        if n and rx.search(n): yield o, n

def names(d, f, rx):
    seen = {}
    for o, n in named(env(d, f), re.compile(rx, re.I)): seen.setdefault((o.type.name, n), []).append(o.path_id)
    for (k, n), ids in sorted(seen.items()): print(f"{k:16} {n}{f' x{len(ids)}' if len(ids) > 1 else ''}")

def png(d, f, rx, out):
    os.makedirs(out, exist_ok=True); k = 0
    for o, n in named(env(d, f), re.compile(rx, re.I), ("Sprite", "Texture2D")):
        try: im = o.read().image
        except Exception as x: print("  couldn't draw", n, x); continue
        im.save(os.path.join(out, re.sub(r"[^\w.-]", "_", n) + f"_{o.type.name}_{o.path_id}.png")); k += 1
        print(o.type.name, n, im.size)
    print(k, "saved in", out)

def room_map(d, f, out, rx=None, box=None):
    from PIL import Image, ImageDraw
    e = env(d, f); w = World(e); rx = re.compile(rx, re.I) if rx else None; lines, marks = [], []
    for gid, g in w.go.items():
        p = w.path(gid) or g.m_Name; x, y, z, sx, sy, _ = w.at(gid)
        live = all(w.go[t.m_GameObject.path_id].m_IsActive for t in w.chain(gid) if t.m_GameObject.path_id in w.go)
        for c in comps(g):
            try: o = c.deref()
            except Exception: continue
            n = o.type.name
            if not n.endswith("Collider2D"): continue
            t = o.read_typetree(); q = t["m_Offset"]
            kind = "off" if not live else "trigger" if t["m_IsTrigger"] else "solid" if g.m_Layer == 8 else "other"
            at = lambda v: (x + (v[0] + q["x"]) * sx, y + (v[1] + q["y"]) * sy)
            if n == "BoxCollider2D":
                a, b = t["m_Size"]["x"] / 2, t["m_Size"]["y"] / 2; ps = [[(-a, -b), (a, -b), (a, b), (-a, b), (-a, -b)]]
            elif n == "EdgeCollider2D": ps = [[(v["x"], v["y"]) for v in t["m_Points"]]]
            elif n == "PolygonCollider2D": ps = [[(v["x"], v["y"]) for v in r + r[:1]] for r in t["m_Points"]["m_Paths"]]
            else: continue
            if kind == "trigger" and not (rx and rx.search(p)): continue
            for r in ps: lines.append((kind, [at(v) for v in r]))
        if rx and rx.search(p): marks.append((x, y, p.split("/")[-1] + ("" if live else " (off)")))
    solid = [v for k, r in lines if k == "solid" for v in r]
    if box: x0, y0, x1, y1 = map(float, box.split(","))
    else: x0, x1 = min(v[0] for v in solid) - 2, max(v[0] for v in solid) + 2; y0, y1 = min(v[1] for v in solid) - 2, max(v[1] for v in solid) + 2
    k = min(1600 / (x1 - x0), 1600 / (y1 - y0), 40)
    im = Image.new("RGB", (int((x1 - x0) * k), int((y1 - y0) * k)), (24, 26, 34)); dr = ImageDraw.Draw(im); P = lambda v: ((v[0] - x0) * k, (y1 - v[1]) * k)
    for i in range(int(x0 // 10 + 1) * 10, int(x1), 10): dr.line([P((i, y0)), P((i, y1))], (44, 48, 60)); dr.text((P((i, y0))[0] + 2, im.height - 12), str(i), (120, 126, 140))
    for i in range(int(y0 // 10 + 1) * 10, int(y1), 10): dr.line([P((x0, i)), P((x1, i))], (44, 48, 60)); dr.text((2, P((x0, i))[1] - 12), str(i), (120, 126, 140))
    for kd, r in lines: dr.line([P(v) for v in r], {"solid": (240, 240, 245), "trigger": (90, 170, 120), "other": (220, 150, 70), "off": (90, 90, 100)}[kd], 2 if kd == "solid" else 1)
    for x, y, n in marks: a, b = P((x, y)); dr.ellipse([a - 3, b - 3, a + 3, b + 3], (255, 80, 90)); dr.text((a + 5, b - 6), n, (255, 170, 170))
    im.save(out); print(f"{out} {im.size}; solid from {x0:.1f},{y0:.1f} to {x1:.1f},{y1:.1f}; {len(marks)} marked")

def sheet(out, pics, cell=220, across=6):
    from PIL import Image, ImageDraw
    rows = (len(pics) + across - 1) // across
    s = Image.new("RGB", (across * cell, rows * (cell + 18)), (70, 74, 84)); dr = ImageDraw.Draw(s)
    for i, p in enumerate(pics):
        im = Image.open(p).convert("RGBA"); im.thumbnail((cell - 8, cell - 8))
        x, y = i % across * cell, i // across * (cell + 18)
        s.paste(im, (x + (cell - im.width) // 2, y + (cell - im.height) // 2), im)
        dr.text((x + 4, y + cell), os.path.basename(p)[:34], fill="white")
    s.save(out); print(out, s.size)

if __name__ == "__main__":
    import signal; signal.signal(signal.SIGPIPE, signal.SIG_DFL)   # so a pipe to head ends quietly
    a = sys.argv[1:]
    if not a or a[0] not in ("scenes", "tree", "fsm", "mono", "map", "names", "png", "sheet"): sys.exit(__doc__)
    if a[0] == "sheet": sheet(a[1], a[2:])
    else: globals()["room_map" if a[0] == "map" else a[0]](*a[1:])
