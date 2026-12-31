#!/usr/bin/env python3
"""The Shade Stroke's ink (Resources/ink_*.png), made from Sheo's paint. Needs numpy, scipy and Pillow.
  frames.py DIR sharedassets457.assets "Sheo Anim" sheo      cut his frames out first
  ink.py sheo OUT
Each strip is six pictures: two of the brush on its way, one whole, three of it drying. After a change, set the strokes'
middles in Blessings/ShadeStroke.cs again (the centre of the ink in the third picture)."""
import sys,os,numpy as np; from PIL import Image; from scipy import ndimage as N
if len(sys.argv)<3: sys.exit(__doc__)
F=os.path.join(sys.argv[1],""); OUT=sys.argv[2]; os.makedirs(OUT,exist_ok=True)
rng=np.random.default_rng(7); grid=N.gaussian_filter(rng.random((24,90)),(.75,.55))
CUT={'GreatSlash1_00':lambda h,w,y,x:y>.42*h,'GreatSlash2_00':lambda h,w,y,x:(x>.44*w)&(y>.62*h)}   # his cloth, near enough the paint's colour
def paint(name,hue):
    a=np.asarray(Image.open(F+name+".png").convert("RGBA")).astype(float); r,g,b,al=[a[...,i]/255 for i in range(4)]
    # how much of each point is that paint, not Sheo
    c=np.array(hue)/255.; d=np.sqrt((r-c[0])**2+(g-c[1])**2+(b-c[2])**2)
    m=al*np.clip((.36-d)/.12,0,1)
    if name in CUT: y,x=np.mgrid[0:m.shape[0],0:m.shape[1]]; m=np.where(CUT[name](*m.shape,y,x),0,m)
    lab,n=N.label(m>.3); 
    if n:
        s=N.sum(m>.3,lab,range(1,n+1)); keep=np.isin(lab,[i+1 for i in range(n) if s[i]>25]); m=m*N.binary_dilation(keep,iterations=3)
    ys,xs=np.where(m>.2); m=m[ys.min():ys.max()+1,xs.min():xs.max()+1]
    return m
def closed(m,k=5):   # the brush's tip and bristles left holes at the edge: smooth them over
    return np.clip(N.gaussian_filter(np.maximum(m,N.grey_closing(m,size=(k,k))),.8),0,1)
def ring(m,w):       # void ink's pale edge
    big=N.maximum_filter(N.gaussian_filter((m>.45).astype(float),.6),footprint=N.iterate_structure(N.generate_binary_structure(2,1),int(w)))
    return np.clip(N.gaussian_filter(big,.9),0,1)
def compose(m,w=3,glow=7):
    ink=np.clip((m-.35)/.3,0,1); edge=ring(m,w)
    g=np.clip(N.gaussian_filter(edge,glow)*1.1,0,1)*.38
    tone=N.gaussian_filter(rng.random(m.shape),(1.2,14)); tone=(tone-tone.min())/(tone.max()-tone.min())
    k=.035+.05*tone                      # near black, with a trace of the bristles
    pale=np.array([.93,.95,1.]); col=np.zeros(m.shape+(3,)); al=np.maximum(np.maximum(ink,edge),g)
    for i in range(3):
        c=pale[i]*np.ones_like(m); c=c*(1-ink)+k*(1.25 if i==2 else 1)*ink; col[...,i]=c
    return np.dstack([col,al])
def pad(m,p=26): return np.pad(m,p)
def blobs(m,d,t,across):   # the ink letting go: broken in streaks along the stroke, and rounded into drops
    n=N.map_coordinates(grid,[np.clip(t,0,1)*13+3,across/8.5+3],order=3,mode="reflect"); q=np.sort(n[m>.4]); k=((n>q[int(d*len(q))])&(m>.4)).astype(float)
    k=N.gaussian_filter(k,2.6); return np.clip((k-.4)/.16,0,1)
def travel(m,kind):     # 0..1 along the brush's way
    h,w=m.shape; y,x=np.mgrid[0:h,0:w].astype(float); ys,xs=np.where(m>.5)
    if kind=="line":
        c=np.c_[xs-xs.mean(),ys-ys.mean()]; v=np.linalg.svd(c[::7],full_matrices=False)[2][0]; v=v*np.sign(v[0] or 1); p=(x-xs.mean())*v[0]+(y-ys.mean())*v[1]; across=(x-xs.mean())*v[1]-(y-ys.mean())*v[0]
    else:                # an arc: the angle round the circle that fits it best
        A=np.c_[2*xs,2*ys,np.ones(len(xs))]; s=np.linalg.lstsq(A[::7],(xs**2+ys**2)[::7],rcond=None)[0]; a=np.arctan2(y-s[1],x-s[0]); am=a[m>.5]; mid=np.arctan2(np.sin(am).mean(),np.cos(am).mean()); p=np.angle(np.exp(1j*(a-mid))); across=np.hypot(x-s[0],y-s[1])
    q=p[m>.5]; lo,hi=np.percentile(q,[.5,99.5]); return (p-lo)/(hi-lo),across-across[m>.5].min()
def fit(m,size):
    k=size/max(m.shape); im=Image.fromarray((m*255).astype("uint8")).resize((max(1,int(m.shape[1]*k)),max(1,int(m.shape[0]*k))),Image.LANCZOS); return np.asarray(im)/255.
def save(frames,name):
    im=np.concatenate(frames,1); Image.fromarray((np.clip(im,0,1)*255).astype("uint8"),"RGBA").save(f"{OUT}/{name}.png",optimize=True); print(name,frames[0].shape[1],"x",frames[0].shape[0],os.path.getsize(f"{OUT}/{name}.png")//1024,"KB")
S=[("S2_00",(74,112,255),"arc",0),("JumpSlash2_00",(196,62,62),"arc",0),("JumpSlash3_00",(196,62,62),"arc",1),("GreatSlash1_00",(176,80,160),"line",0)]
if __name__=="__main__":
    for i,(n,h,k,back) in enumerate(S):
        m=pad(closed(fit(closed(paint(n,h)),330)))
        t,across=travel(m,k); t=1-t if back else t
        bristle=N.gaussian_filter1d(rng.random(400),2.2); bristle=(bristle-bristle.mean())/bristle.std()*.075
        rag=np.interp(across,np.arange(400),bristle)
        out=[]
        for to in (.36,.74): out.append(compose(m*np.clip((to+rag-t)/.03,0,1)))
        out.append(compose(m))
        for d in (.36,.64,.86): out.append(compose(blobs(m,d,t,across),2,5))
        save(out,f"ink_stroke{i+1}")
    fr=[Image.open(F+f"Splash_Blue_{i:02d}.png") for i in range(6)]; W,H=max(f.width for f in fr),max(f.height for f in fr); out=[]
    for i,f in enumerate(fr):
        a=np.zeros((H,W)); s=np.asarray(f)[...,3]/255.; o=(W-s.shape[1])//2; a[:s.shape[0],o:o+s.shape[1]]=s; out.append(compose(pad(closed(a,3)),3 if i<3 else 2,6))
    save(out,"ink_splash")
