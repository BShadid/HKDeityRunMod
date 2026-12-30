"""Paints the Pale Plancha's mask (Resources/plancha_mask.png) from a picture of the inventory's soul vessel.
Usage: python3 plancha_mask.py <vessel.png>     writes plancha_mask.png and compare2.png here; needs numpy, Pillow and scipy
"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage
SRC=sys.argv[1]
base=np.array(Image.open(SRC).convert('RGBA')).astype(np.float32)/255
W=base.shape[1]; H=base.shape[0]
rgb=base[...,:3]; a=base[...,3]
lum=rgb.mean(axis=2)
blur=ndimage.gaussian_filter(lum,2.2)
hp=lum-blur                                   # local detail: the engraving (dark lines) and the raised rims (bright)
def make(blue=(0.13,0.42,0.70), deep=(0.04,0.13,0.27), line_gain=8.0, rim_gain=5.0, out='plancha_mask.png'):
    blue=np.array(blue); deep=np.array(deep)
    # The body: blue, shaded by the sprite's own light (its broad shading, from the blurred light).
    shade=np.clip((blur-0.35)/0.6,0,1)[...,None]
    body=deep+(blue-deep)*(0.35+0.85*shade)
    # White detailing: the engraved lines (darker than their surroundings) and the bright rims.
    lines=np.clip(-hp*line_gain,0,1)
    rims=np.clip((hp-0.02)*rim_gain,0,1)*0.45
    # Away from the dark shapes' edges (the eye holes, the mouth, the outer ring), where the detail
    # filter sees their edge, not engraving: fade the white out within a few pixels of them.
    dark=lum<0.32
    far=ndimage.distance_transform_edt(~dark)
    away=np.clip((far-1.5)/2.5,0,1)
    white=(np.clip(lines+rims,0,1)*away)[...,None]
    col=body*(1-white)+np.array([0.97,0.98,1.0])*white
    # Keep the sprite's dark parts as they are: the eye holes, the mouth and the outer ring.
    keep=np.clip((0.36-lum)/0.08,0,1)[...,None]
    col=col*(1-keep)+rgb*keep
    res=np.dstack([np.clip(col,0,1),a])
    Image.fromarray((res*255).astype(np.uint8),'RGBA').save(out)
    return Image.open(out)
if __name__=='__main__':
    m=make()
    src=Image.open(SRC).convert('RGBA')
    big=Image.new('RGBA',(W*4+20,H*2),(40,44,60,255))
    s2=src.resize((W*2,H*2),Image.LANCZOS); big.paste(s2,(0,0),s2)
    m2=m.resize((W*2,H*2),Image.LANCZOS); big.paste(m2,(W*2+20,0),m2)
    big.save('compare2.png')
