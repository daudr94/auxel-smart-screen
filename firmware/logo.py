# Obraz pokazywany po wlaczeniu pradu -> logo.h (16 barw, bajt = 4 bity barwy i 4 bity dlugosci)
import sys
from PIL import Image,ImageDraw,ImageFont
logo,font=sys.argv[1:3]
W,H=148,176; im=Image.new('RGB',(W,H)); l=Image.open(logo).convert('RGBA').resize((132,132),Image.LANCZOS); im.paste(l,((W-132)//2,0),l)
d=ImageDraw.Draw(im); f=ImageFont.truetype(font,44); w=d.textlength('AUXEL',font=f); d.text(((W-w)/2,128),'AUXEL',font=f,fill=(241,240,235))
# Paleta ulozona recznie: czern oraz po piec odcieni kazdej barwy, bo automat mieszal blekit z zolcia
top=sorted(l.getcolors(1<<20),reverse=True); solid=[c[:3] for n,c in top if c[3]==255]; yellow=next(c for c in solid if c[0]>200 and c[2]<90); cyan=next(c for c in solid if c[2]>200 and c[0]<120)
pal=[(0,0,0)]+[tuple(int(v*k/5) for v in c) for c in (yellow,cyan,(241,240,235)) for k in range(1,6)]
near={}
def pick(v):
    if v not in near: near[v]=min(range(16),key=lambda k:sum((a-b)**2 for a,b in zip(pal[k],v)))
    return near[v]
px=[pick(im.getpixel((x,y))) for y in range(H) for x in range(W)]; p=[v for c in pal for v in c]
o=[];i=0
while i<len(px):
    n=1
    while n<16 and i+n<len(px) and px[i+n]==px[i]: n+=1
    o.append(px[i]<<4|n-1); i+=n
c=[]
for k in range(16):
    r,g,b=p[3*k:3*k+3]; v=0 if r+g+b<24 else (r>>3)<<11|(g>>2)<<5|b>>3; c+=[v>>8,v&255]
open('logo.h','w').write(f'#define LOGOW {W}\n#define LOGOH {H}\n__code uint8_t dPal[]={{{",".join(map(str,c))}}};\n__code uint8_t dLogo[]={{{",".join(map(str,o))}}};\n')
print('logo',len(o),'bajtow'); im.save('/tmp/lg.png')
