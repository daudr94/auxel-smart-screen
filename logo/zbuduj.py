# Buduje ikonę programu i obrazki z logo. Wymaga: pip install cairosvg pillow shapely
# Znak: trzy równoległe ścieżki, które razem skręcają w prawo. Napis: jedna grubość kreski, środkowy pas E krótszy dokładnie o swoją grubość.
import cairosvg, io, os, math, struct
from PIL import Image
from shapely.geometry import LineString, box
from shapely.ops import unary_union
os.chdir(os.path.dirname(os.path.abspath(__file__)))
TLO, PAPIER, MORELA, NOC = '#1B1F2A', '#F6F1EA', '#FFB994', '#11131A'
def linia(p, t): return LineString(p).buffer(t / 2, cap_style=2, join_style=2, mitre_limit=20)
def miekko(g, r): return g.buffer(-r, quad_segs=6).buffer(2 * r, quad_segs=6).buffer(-r, quad_segs=6)
def sciezka(g, kolor):
    o = ''
    for p in getattr(g, 'geoms', [g]):
        for k in [p.exterior, *p.interiors]: o += 'M' + 'L'.join(f'{x:.2f} {y:.2f}' for x, y in list(k.simplify(.02).coords)[:-1]) + 'Z'
    return f'<path fill-rule="evenodd" fill="{kolor}" d="{o}"/>'
def znak(a=PAPIER, b=MORELA, t=36, p=88, r=.5):  # kwadrat 368 x 368; t: grubość, p: odstęp osi, r: pochylenie
    S = 368; k = math.sqrt(1 + r * r); o = t * k / 2; ramka = box(0, 0, S, S); s = ''
    for i in range(3):
        y = t / 2 + i * p; x = lambda v: o + r * (S - v) + i * p * k
        s += sciezka(miekko(linia([(x(S + 60), S + 60), (x(y), y), (S + 40, y)], t).intersection(ramka), 3), b if i else a)
    return s
def napis(a=PAPIER, b=MORELA, T=15, r=1.2):  # wysokość 100; poziome kreski o 6% cieńsze, bo oko widzi je jako grubsze
    H = 100; P = T * .94; tnij = box(-50, 0, 2000, H); c = []; x = 0
    s = .75; o = T * math.sqrt(1 + s * s) / 2
    c.append((linia([(x + o - s * 40, H + 40), (x + o + 75, 0), (x + o + 150 + s * 40, H + 40)], T).intersection(tnij), a)); x += 150 + 2 * o + 4
    def rura(x0, y1, w, R): return box(x0, -60, x0 + w, y1).buffer(-R).buffer(R, quad_segs=16)
    c.append((rura(x, H, 122, 34).difference(rura(x + T, H - P, 122 - 2 * T, 34 - T)).intersection(tnij), a)); x += 122 + 13
    q = 132 - T * math.sqrt(1 + 1.12 ** 2); s = q / H; o = T * math.sqrt(1 + s * s) / 2
    c.append((linia([(x + o - s * 20, -20), (x + 132 - o + s * 20, H + 20)], T).union(linia([(x + 132 - o + s * 20, -20), (x + o - s * 20, H + 20)], T)).intersection(tnij), a)); x += 132 + 14
    g = (H - 3 * P) / 2
    c.append((unary_union([box(x, i * (P + g), x + 108 - (P if i == 1 else 0), i * (P + g) + P) for i in range(3)]), b)); x += 108 + 22
    c.append((unary_union([box(x, 0, x + T, H), box(x, H - P, x + 100, H)]), a)); x += 100
    return ''.join(sciezka(miekko(g, r), f) for g, f in c), x
def svg(s, w, h): return f'<svg xmlns="http://www.w3.org/2000/svg" width="{w:g}" height="{h:g}" viewBox="0 0 {w:g} {h:g}">{s}</svg>'
def kafel(tlo, s, m=72, rx=112): return svg(f'<rect width="512" height="512" rx="{rx}" fill="{tlo}"/><g transform="translate({m} {m}) scale({(512 - 2 * m) / 368:.5f})">{s}</g>', 512, 512)
# Małe ikony mają własny rysunek dla każdego rozmiaru: poziome kreski, dół i prawy brzeg leżą równo na pikselach, więc nic się nie rozmywa.
# rozmiar: margines, grubość kreski, odstęp kresek, pochylenie
PIKSELE = {16: (2, 2, 4, .36), 20: (2, 3, 5, .34), 24: (3, 3, 6, .36), 28: (3, 3, 7, .4), 30: (3, 4, 8, .36), 32: (4, 4, 8, .36), 36: (4, 4, 9, .4), 40: (5, 5, 10, .38), 42: (5, 5, 11, .4), 48: (6, 5, 11, .42), 60: (7, 6, 14, .42), 64: (8, 6, 14, .44), 72: (9, 7, 16, .44), 80: (10, 8, 18, .44), 96: (12, 9, 21, .46)}
def drobna(n):
    m, t, p, r = PIKSELE[n]; S = n - 2 * m; k = math.sqrt(1 + r * r); s = ''
    for i in range(3):
        y = t / 2 + i * p; x = lambda v: t * k / 2 + r * (S - v) + i * p * k
        s += sciezka(linia([(x(S + 30), S + 30), (x(y), y), (S + 30, y)], t).intersection(box(0, 0, S, S)), MORELA if i else PAPIER)
    return svg(f'<rect width="{n}" height="{n}" rx="{n * .2:g}" fill="{TLO}"/><g transform="translate({m} {m})">{s}</g>', n, n)
def ico(plik, obrazy):  # do 96 px zwykłe bitmapy 32-bitowe, bo czyta je każda część Windows; większe jako PNG
    dane = []
    for im in obrazy:
        n = im.width; b = io.BytesIO()
        if n > 96: im.save(b, 'PNG')
        else:
            q = im.transpose(Image.FLIP_TOP_BOTTOM); b.write(struct.pack('<IiiHHIIiiII', 40, n, 2 * n, 1, 32, 0, 0, 0, 0, 0, 0)); b.write(q.tobytes('raw', 'BGRA')); a = q.getchannel('A').tobytes(); w = (n + 31) // 32 * 4
            for y in range(n):
                v = bytearray(w)
                for x in range(n):
                    if a[y * n + x] == 0: v[x // 8] |= 128 >> x % 8
                b.write(v)
        dane.append(b.getvalue())
    o = 6 + 16 * len(dane)
    with open(plik, 'wb') as f:
        f.write(struct.pack('<HHH', 0, 1, len(dane)))
        for im, d in zip(obrazy, dane): f.write(struct.pack('<BBBBHHII', im.width % 256, im.width % 256, 0, 0, 1, 32, len(d), o)); o += len(d)
        for d in dane: f.write(d)
def png(s, w): return Image.open(io.BytesIO(cairosvg.svg2png(s.encode(), output_width=w))).convert('RGBA')
if __name__ == '__main__':
    ikona = kafel(TLO, znak())
    n, w = napis(); goly, nap = svg(znak(), 368, 368), svg(n, round(w, 1), 100)
    for f, s in (('auxel.svg', ikona), ('auxel-znak.svg', goly), ('auxel-napis.svg', nap)): open(f, 'w').write(s)
    png(ikona, 512).save('auxel.png'); png(goly, 184).save('logo.png'); png(nap, 528).save('napis.png')
    ico('../auxel.ico', [png(drobna(k), k) for k in PIKSELE] + [png(ikona, 256)])
    # baner do README (własne tło, więc wygląda tak samo w jasnym i ciemnym GitHubie) i obrazek podglądu linku
    def uklad(W, H, zh, y, rx=0):  # znak ma dwie wysokości napisu, odstęp 0,7 wysokości
        k = zh / 100; zn = 2 * zh; return svg(f'<rect width="{W}" height="{H}" rx="{rx}" fill="{NOC}"/><g transform="translate({(W - zn) / 2:.1f} {y}) scale({zn / 368:.5f})">{znak()}</g><g transform="translate({(W - w * k) / 2:.1f} {y + zn + .7 * zh:.1f}) scale({k:.4f})">{n}</g>', W, H)
    open('baner.svg', 'w').write(uklad(1280, 400, 64, 82, 24)); png(uklad(1280, 640, 92, 150), 1280).convert('RGB').save('podglad-linku.png')
