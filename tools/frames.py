#!/usr/bin/env python3
"""Cuts every frame of a tk2d animation out of its atlas, one PNG each, named clip_NN.
  frames.py DIR FILE NAME OUT     e.g. frames.py hollow_knight_Data sharedassets457.assets "Sheo Anim" sheo
DIR is as for scout.py (see gamedata.py for what it needs)."""
import os, sys
if len(sys.argv) < 5: sys.exit(__doc__)
import scout, gamedata
from PIL import Image
D, F, WHO, OUT = sys.argv[1:5]; os.makedirs(OUT, exist_ok=True)
e=scout.env(D,F)
R=gamedata.Data(D)
ref=gamedata.Ref(e,D)
anim=None;colls={}
for o in e.objects:
    if o.type.name!="MonoBehaviour": continue
    try:k=R.klass(o)[0]
    except Exception:continue
    if k in("tk2dSpriteAnimation","tk2dSpriteCollectionData"):
        n,v=R.read(o); g=ref.name(v.get("m_GameObject",{})) if "m_GameObject" in v else "?"
        print(k,o.path_id,g,len(v.get("clips",[]) or v.get("spriteDefinitions",[])),v["_left"])
        if k=="tk2dSpriteAnimation" and WHO in str(g): anim=v
        if k=="tk2dSpriteCollectionData": colls[o.path_id]=v
if not anim: sys.exit()
tex={}
def atlas(c,d):
    key=(id(c),d["materialId"])
    if key not in tex:
        m=ref.obj(c["materials"][d["materialId"]]); mt=m.read(); t=None
        for n,x in mt.m_SavedProperties.m_TexEnvs:
            if x.m_Texture and x.m_Texture.path_id and str(n)=="_MainTex": t=x.m_Texture.read().image.convert("RGBA")
        tex[key]=t
    return tex[key]
names=[]
for cl in anim["clips"]:
    names.append((cl["name"],len(cl["frames"]),round(cl["fps"],1)))
    for i,f in enumerate(cl["frames"]):
        c=colls.get(f["spriteCollection"]["m_PathID"])
        if not c: continue
        d=c["spriteDefinitions"][f["spriteId"]]; t=atlas(c,d); W,H=t.size
        P=d["positions"];U=d["uvs"]
        us=[u["x"] for u in U];vs=[u["y"] for u in U]
        box=(round(min(us)*W),round((1-max(vs))*H),round(max(us)*W),round((1-min(vs))*H)); s=t.crop(box)
        # orientation: does u run with x?
        a,b=max(((i,j) for i in range(len(P)) for j in range(len(P))),key=lambda ij:abs(P[ij[0]]["x"]-P[ij[1]]["x"])-abs(P[ij[0]]["y"]-P[ij[1]]["y"]))
        du,dv=U[b]["x"]-U[a]["x"],U[b]["y"]-U[a]["y"];dx=P[b]["x"]-P[a]["x"]
        if abs(dv)>abs(du):
            s=s.transpose(Image.TRANSPOSE); s=s if dv*dx<0 else s.transpose(Image.FLIP_LEFT_RIGHT)
            # Which way is up (0.11.33)? After the transpose, u runs down the picture.
            g,h=max(((i,j) for i in range(len(P)) for j in range(len(P))),key=lambda ij:P[ij[1]]["y"]-P[ij[0]]["y"]-abs(P[ij[0]]["x"]-P[ij[1]]["x"]))
            if U[h]["x"]>U[g]["x"]: s=s.transpose(Image.FLIP_TOP_BOTTOM)
        elif du*dx<0: s=s.transpose(Image.FLIP_LEFT_RIGHT)
        s.save(f"{OUT}/{cl['name'].replace(' ','_')}_{i:02d}.png")
print(names)
