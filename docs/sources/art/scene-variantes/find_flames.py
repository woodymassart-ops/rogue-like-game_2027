import sys, numpy as np
from PIL import Image
from scipy import ndimage as ndi
# usage: find_flames.py <scene dir> r g b tol ; liste les composantes de la couleur donnée (flammes peintes)
d=sys.argv[1]; col=tuple(map(int,sys.argv[2:5])); tol=int(sys.argv[5])
for name,ox in (("mur",-4),("premier-plan",-12)):
    a=np.asarray(Image.open(f"{d}/layers/{name}.png").convert("RGBA")).astype(int)
    m=(np.abs(a[...,:3]-np.array(col)).sum(axis=2)<=tol)&(a[...,3]>200)
    lab,n=ndi.label(m,structure=np.ones((3,3)))
    for i in range(1,n+1):
        ys,xs=np.where(lab==i)
        if len(ys)<4: continue
        print(name,"x%d-%d y%d-%d n=%d"%(xs.min()+ox,xs.max()+ox,ys.min(),ys.max(),len(ys)))
