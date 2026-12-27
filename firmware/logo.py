# Obraz pokazywany po wlaczeniu pradu -> logo.h (16 barw, bajt = 4 bity barwy i 4 bity dlugosci)
import sys
from PIL import Image
znak,napis=sys.argv[1:3]
W,H=222,122; im=Image.new('RGB',(W,H))
for f,w,h,y in ((znak,66,66,0),(napis,221,33,89)): l=Image.open(f).convert('RGBA').resize((w,h),Image.LANCZOS); im.paste(l,((W-w)//2,y),l)
# Paleta ulozona recznie: czern, siedem odcieni bieli i osiem moreli, bo automat mieszal barwy na krawedziach
pal=[(0,0,0)]+[tuple(int(v*k/7) for v in (246,241,234)) for k in range(1,8)]+[tuple(int(v*k/8) for v in (255,185,148)) for k in range(1,9)]
near={}
def pick(v):
    if v not in near: near[v]=min(range(16),key=lambda k:sum((a-b)**2 for a,b in zip(pal[k],v)))
    return near[v]
px=[pick(im.getpixel((x,y))) for y in range(H) for x in range(W)]; o=[];i=0
while i<len(px):
    n=1
    while n<16 and i+n<len(px) and px[i+n]==px[i]: n+=1
    o.append(px[i]<<4|n-1); i+=n
c=[]
for r,g,b in pal: v=0 if r+g+b<24 else (r>>3)<<11|(g>>2)<<5|b>>3; c+=[v>>8,v&255]
open('logo.h','w').write(f'#define LOGOW {W}\n#define LOGOH {H}\n__code uint8_t dPal[]={{{",".join(map(str,c))}}};\n__code uint8_t dLogo[]={{{",".join(map(str,o))}}};\n')
print('logo',len(o),'bajtow'); q=Image.new('RGB',(W,H)); q.putdata([pal[v] for v in px]); q.save('/tmp/lg.png')
