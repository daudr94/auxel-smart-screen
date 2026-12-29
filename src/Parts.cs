using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Auxel
{
    /// Klocek: kilka elementów, które razem coś pokazują. Po wstawieniu to zwykłe elementy w jednej grupie.
    public class Part
    {
        public string Name, Cat, File, From; public bool Scenery; Kind? just; int look = -1; Rectangle area; int row; Theme own; string font;
        public static readonly string[] Cats = { "Czas i pogoda", "Podzespoły", "Gry", "Muzyka", "Wiadomości", "Tła i ozdoby", "Moje klocki" };
        public string Title { get { return own != null ? Name : L.T(Name) + (From == null ? "" : " · " + L.T(From)); } }

        static Part P(string cat, string name, string from, string theme, int x, int y, int w, int h) { return new Part { Cat = cat, Name = name, From = from, File = theme, area = new Rectangle(x, y, w, h) }; }
        /// Wiersz ze ścieżką: ścieżki obejmują się nawzajem, więc o przynależności decyduje numer klocka, nie położenie.
        static Part L3(string cat, string name, string theme, int row) { return new Part { Cat = cat, Name = name, From = "Auxel", File = theme, row = row, area = new Rectangle(0, 0, 480, 320) }; }
        static Part S(string name, string from, string theme) { return new Part { Cat = Cats[5], Name = name, From = from, File = theme, Scenery = true }; }
        static Part Pet(string name, string theme) { return new Part { Cat = Cats[5], Name = name, From = "Piksele", File = theme, just = Kind.Pet, area = new Rectangle(0, 0, 480, 320) }; }
        static Part View(string cat, string name, string theme, int look) { return new Part { Cat = cat, Name = name, From = "Miasto", File = theme, just = Kind.City, look = look, Scenery = cat == Cats[5], area = new Rectangle(0, 0, 480, 320) }; }
        static Part Deep(string cat, string name, string theme, int look) { return new Part { Cat = cat, Name = name, From = "Kosmos", File = theme, just = Kind.Space, look = look, Scenery = cat == Cats[5], area = new Rectangle(0, 0, 480, 320) }; }
        static List<Part> stock;
        /// Klocki wycięte z gotowych motywów, więc zawsze wyglądają dokładnie tak jak tam.
        public static List<Part> Stock
        {
            get
            {
                if (stock != null) return stock; const string Ko = "Kosmos", Mi = "Miasto", O = "Piksele", X = "Auxel", N = "Neon", G = "Szkło", T = "Terminal", F = "Synthwave", Z = "Zegary", M = "Prosty"; string a = Cats[0], b = Cats[1], c = Cats[2], d = Cats[3], e = Cats[4];
                return stock = new List<Part>
                {
                    P(a, "Zegar z datą", X, "auxel", 88, 0, 304, 132), P(a, "Pogoda teraz", X, "auxel-pogoda", 116, 0, 282, 140), P(a, "Prognoza na 3 dni", X, "auxel-pogoda", 58, 176, 362, 130), L3(b, "Procesor", "auxel-gra", 2), L3(b, "Karta graficzna", "auxel-gra", 1), L3(b, "RAM", "auxel-gra", 3), P(e, "Trzy aplikacje", X, "auxel-wiadomosc", 64, 142, 352, 166), P(b, "Procesor i karta obok siebie", X, "auxel", 10, 116, 460, 194), P(b, "Pobieranie i wysyłanie", X, "auxel", 120, 260, 242, 48), P(c, "FPS", X, "auxel-gra", 8, 0, 460, 110), P(d, "Teraz gra", X, "auxel-muzyka", 12, 10, 456, 172), P(d, "Widmo dźwięku", X, "auxel-muzyka", 114, 226, 354, 84),
                    P(a, "Zegar z datą", N, "neon", 12, 28, 300, 112), P(a, "Zegar z datą", G, "szklo", 14, 14, 296, 176), P(a, "Zegar z datą", T, "terminal", 18, 202, 238, 104), P(a, "Zegar z datą", F, "fala", 20, 6, 440, 148), P(a, "Zegar klapkowy", Z, "zegary", 100, 8, 280, 84), P(a, "Zegar ze wskazówkami", Z, "zegary-pogoda", 10, 10, 196, 196), P(a, "Zegar z datą", M, "noc", 24, 28, 322, 156),
                    P(a, "Pogoda teraz", N, "neon", 322, 28, 146, 112), P(a, "Pogoda teraz", G, "szklo", 320, 14, 146, 176), P(a, "Pogoda teraz", T, "terminal-pogoda", 22, 52, 440, 116), P(a, "Pogoda teraz", F, "fala-pogoda", 46, 18, 422, 152), P(a, "Pogoda teraz", Z, "zegary-pogoda", 220, 8, 254, 200), P(a, "Pogoda teraz", M, "noc", 350, 24, 116, 160),
                    P(a, "Prognoza na 3 dni", N, "neon-pogoda", 12, 198, 456, 112), P(a, "Prognoza na 3 dni", G, "szklo-pogoda", 14, 184, 452, 122), P(a, "Prognoza na 3 dni", T, "terminal-pogoda", 18, 184, 444, 118), P(a, "Prognoza na 3 dni", F, "fala-pogoda", 14, 192, 452, 114), P(a, "Prognoza na 3 dni", Z, "zegary-pogoda", 10, 218, 460, 94), P(a, "Kalendarz", M, "papier", 246, 0, 234, 320),
                    P(b, "Procesor", N, "neon", 12, 164, 148, 110), P(b, "Procesor", G, "szklo", 14, 200, 142, 106), P(b, "Procesor", T, "terminal", 18, 52, 446, 30), P(b, "Procesor", F, "fala", 14, 200, 142, 106), P(b, "Procesor", Z, "zegary", 260, 100, 214, 214), P(b, "Procesor", M, "noc", 26, 212, 101, 80),
                    P(b, "Karta graficzna", N, "neon", 166, 164, 148, 110), P(b, "Karta graficzna", G, "szklo", 169, 200, 142, 106), P(b, "Karta graficzna", T, "terminal", 18, 86, 446, 30), P(b, "Karta graficzna", F, "fala", 169, 200, 142, 106), P(b, "Karta graficzna", Z, "zegary", 6, 100, 214, 214), P(b, "Karta graficzna", M, "noc", 135, 212, 101, 80),
                    P(b, "RAM", N, "neon", 320, 164, 148, 110), P(b, "RAM", G, "szklo", 324, 200, 142, 106), P(b, "RAM", T, "terminal", 18, 120, 446, 30), P(b, "RAM", F, "fala", 324, 200, 142, 106), P(b, "RAM", Z, "zegary", 210, 232, 62, 70), P(b, "RAM", M, "noc", 244, 212, 101, 80),
                    P(b, "Duży odczyt karty", N, "neon-gra", 8, 26, 142, 132), P(b, "Pierścień z temperaturą", M, "kokpit", 14, 56, 146, 186), P(b, "Pobieranie i wysyłanie", N, "neon", 12, 278, 358, 40), P(b, "Lista odczytów", T, "terminal", 260, 202, 204, 106), P(b, "Wykres z podpisem", M, "wykresy", 16, 10, 216, 138), P(b, "Dwie linie na wykresie", G, "szklo-gra", 14, 168, 452, 138), P(b, "Łuk z temperaturą", F, "fala-gra", 10, 26, 150, 172),
                    P(c, "FPS", N, "neon-gra", 156, 28, 168, 124), P(c, "FPS", G, "szklo-gra", 14, 14, 200, 144), P(c, "FPS", T, "terminal-gra", 16, 48, 216, 142), P(c, "FPS", F, "fala-gra", 160, 20, 160, 152), P(c, "FPS", Z, "zegary-gra", 110, 6, 260, 260), P(c, "Pasek odczytów", F, "fala-gra", 14, 232, 452, 74), P(c, "Pasek odczytów", Z, "zegary-gra", 6, 270, 468, 44),
                    P(d, "Teraz gra", N, "neon-muzyka", 12, 12, 456, 166), P(d, "Teraz gra", G, "szklo-muzyka", 14, 14, 452, 204), P(d, "Teraz gra", T, "terminal-muzyka", 18, 50, 446, 72), P(d, "Teraz gra", F, "fala-muzyka", 14, 14, 454, 184), P(d, "Teraz gra", Z, "zegary-muzyka", 6, 6, 466, 224), P(d, "Teraz gra", M, "plyta", 22, 22, 438, 200),
                    P(d, "Widmo dźwięku", N, "neon-muzyka", 12, 222, 456, 88), P(d, "Widmo dźwięku", G, "szklo-muzyka", 14, 228, 316, 78), P(d, "Widmo dźwięku", T, "terminal-muzyka", 18, 128, 444, 120), P(d, "Widmo dźwięku", F, "fala-muzyka", 14, 212, 452, 100), P(d, "Widmo dźwięku", Z, "zegary-muzyka", 8, 238, 464, 74),
                    P(e, "Trzy aplikacje", N, "neon-wiadomosc", 12, 72, 456, 190), P(e, "Trzy aplikacje", G, "szklo-wiadomosc", 14, 62, 452, 242), P(e, "Trzy aplikacje", T, "terminal-wiadomosc", 18, 52, 444, 224), P(e, "Trzy aplikacje", F, "fala-wiadomosc", 14, 62, 452, 218), P(e, "Trzy aplikacje", Z, "zegary-wiadomosc", 12, 82, 456, 224),
                    P(a, "Zegar z datą", Ko, "kosmos", 86, 14, 220, 98), P(a, "Pogoda teraz", Ko, "kosmos", 86, 112, 142, 50), P(a, "Prognoza na 3 dni", Ko, "kosmos-pogoda", 249, 175, 224, 142), P(b, "Procesor", Ko, "kosmos", 9, 218, 146, 99), P(b, "Karta graficzna", Ko, "kosmos", 167, 218, 146, 99), P(b, "RAM", Ko, "kosmos", 325, 218, 146, 99), P(c, "FPS", Ko, "kosmos-gra", 108, 54, 264, 154), P(d, "Teraz gra", Ko, "kosmos-muzyka", 5, 5, 470, 136), Deep(d, "Scena w kantynie", "kosmos-muzyka", 2), P(e, "Trzy aplikacje", Ko, "kosmos-wiadomosc", 8, 92, 464, 222),
                    Deep(Cats[5], "Kokpit", "kosmos", 0), Deep(Cats[5], "Lot w nadświetlnej", "kosmos-gra", 1), Deep(Cats[5], "Stół z hologramem", "kosmos-pogoda", 3), Deep(Cats[5], "Ściana statku", "kosmos-wiadomosc", 4),
                    P(a, "Zegar z datą", Mi, "miasto", 10, 0, 240, 108), P(a, "Pogoda teraz", Mi, "miasto", 334, 6, 146, 62), P(a, "Prognoza na 3 dni", Mi, "miasto-pogoda", 268, 10, 204, 304), P(b, "Procesor", Mi, "miasto", 12, 240, 146, 76), P(b, "Karta graficzna", Mi, "miasto", 170, 240, 146, 76), P(b, "RAM", Mi, "miasto", 328, 240, 146, 76), P(c, "FPS", Mi, "miasto-gra", 10, -8, 226, 112), P(d, "Teraz gra", Mi, "miasto-muzyka", 12, 8, 460, 170), View(d, "Wieżowce grające z muzyką", "miasto-muzyka", 2), P(e, "Trzy aplikacje", Mi, "miasto-wiadomosc", 4, 84, 474, 232),
                    View(Cats[5], "Panorama miasta", "miasto", 0), View(Cats[5], "Autostrada", "miasto-gra", 1), View(Cats[5], "Miasto z lotu ptaka", "miasto-pogoda", 3), View(Cats[5], "Ściana budynku", "miasto-wiadomosc", 5),
                    P(a, "Zegar z datą", O, "piksele", 10, 2, 274, 120), P(a, "Pogoda teraz", O, "piksele-pogoda", 10, 0, 290, 160), P(a, "Prognoza na 3 dni", O, "piksele-pogoda", 10, 208, 462, 106), P(b, "Procesor", O, "piksele", 14, 216, 456, 34), P(b, "Karta graficzna", O, "piksele", 14, 250, 456, 34), P(b, "RAM", O, "piksele", 14, 284, 456, 34), P(c, "FPS", O, "piksele-gra", 10, -4, 260, 140), P(d, "Teraz gra", O, "piksele-muzyka", 10, 10, 462, 184), P(d, "Widmo dźwięku", O, "piksele-muzyka", 10, 208, 460, 104), P(e, "Trzy aplikacje", O, "piksele-wiadomosc", 10, 136, 460, 178), Pet("Stworek w krajobrazie", "piksele"), Pet("Stworek na drodze", "piksele-wiadomosc"), Pet("Stworek", "piksele-muzyka"),
                    S("Zachód słońca i siatka", F, "fala"), S("Płynąca siatka", F, "fala-gra"), S("Ramka i linie kineskopu", T, "terminal"), S("Kolorowe światła", G, "szklo"), P(Cats[5], "Szklana karta", G, "szklo-wiadomosc", 12, 62, 456, 78), P(Cats[5], "Pasy ostrzegawcze", N, "neon", 12, 148, 456, 8), P(Cats[5], "Kontrolka przegrzania", N, "neon", 328, 4, 142, 22)
                };
            }
        }
        /// Style kreatora i czcionka, której używają, gdy klocek pochodzi z innego stylu.
        public static readonly string[] Styles = { "Auxel", "Neon", "Szkło", "Terminal", "Synthwave", "Zegary", "Prosty", "Piksele", "Miasto", "Kosmos" }; public static readonly string[] StyleTheme = { "auxel", "neon", "szklo", "terminal", "fala", "zegary", "noc", "piksele", "miasto", "kosmos" };
        static readonly string[] fonts = { "Saira", "Chakra Petch", "Barlow", "Plex Mono", "Chakra Petch", "Barlow Condensed", "Barlow", "Pixel", "Barlow Condensed", "Chakra Petch" };
        public static Part For(int style, string name) { var l = Stock.Where(p => p.Name == name).ToList(); var hit = l.FirstOrDefault(p => p.From == Styles[style]) ?? (name == "Zegar z datą" ? l.FirstOrDefault(p => p.From == "Zegary") ?? Stock.FirstOrDefault(p => p.Name == "Zegar klapkowy" && style == 5) : null); if (hit != null) return hit; hit = l.FirstOrDefault(); return hit == null ? null : new Part { Cat = hit.Cat, Name = hit.Name, From = hit.From, File = hit.File, area = hit.area, row = hit.row, font = fonts[style] }; }

        public static Part Mine(Theme t) { return new Part { Cat = Cats[6], Name = t.Name, File = t.Id, own = t }; }
        public bool IsMine { get { return own != null; } } public Theme Own { get { return own; } }
        /// Świeże elementy klocka, od lewego górnego rogu. Ozdoby tła zostają na swoim miejscu.
        public List<Element> Make()
        {
            var t = own ?? Builtin.Find(File); if (t == null) return new List<Element>(); var r = Rectangle.Inflate(area, 2, 2); var l = (own != null ? t.Items : t.Items.Where(e => Scenery && just == null ? e.Locked : !e.Locked && r.Contains(e.Rect) && (just == null || e.Kind == just && (look < 0 || e.Style == look)) && (row == 0 || e.Group == row))).Select(e => e.Copy()).ToList();
            if (row > 0 && Name == "RAM") foreach (var e in l) { if (e.Text == "VRAM") e.Text = "RAM"; if (e.Source == "gpu.vram") e.Source = "ram.load"; if (e.Source == "gpu.vramgb") e.Source = "ram.used"; }
            var road = row > 0 ? l.FirstOrDefault(e => e.Bent) : null; if (road != null)
            {   // sam wiersz: krótsza noga i jedna szerokość, żeby trzy takie klocki pasowały do siebie
                const int H = 60, Wide = 330; int dx = (road.H - H) * road.Bend / 100, cut = road.W - Wide; foreach (var e in l) if (e != road) e.X -= e.Align == 0 ? dx : cut; road.H = H; road.W = Wide;
            }
            if (From == "Piksele" && Cat == Cats[1] && l.Count > 0) { var q = Rectangle.Inflate(Arrange.Around(l), 8, 6); l.Insert(0, new Element { Kind = Kind.Panel, X = q.X, Y = q.Y, W = q.Width, H = q.Height, Color = Builtin.Families[6][0][0], Radius = 8, Stair = true, Link = "Color:3" }); } // jasne napisy potrzebują ciemnej tablicy
            if ((just == Kind.City || just == Kind.Space) && Scenery) foreach (var e in l) e.Locked = true;
            if (just == Kind.Pet) foreach (var e in l) if (e.Mood == 4) { e.Mood = 0; e.Source = "cpu.load"; e.W = 240; }
            if (!Scenery && l.Count > 0) { var b = Arrange.Around(l); foreach (var e in l) { e.X -= b.X; e.Y -= b.Y; e.Locked = false; } }
            if (font != null) foreach (var e in l) if (e.Kind == Kind.Text || e.Kind == Kind.Value) { bool bold = e.Font.Contains("Bold") || e.Font.Contains("Strong"); e.Font = font == "Plex Mono" || font == "DM Serif" ? font : bold ? font + " Bold" : font; } return l;
        }
        public Theme Preview(Theme like)
        {
            var t = new Theme { Back = like.Back, Back2 = like.Back2, Ink = like.Ink }; var l = Make(); if (own == null || like.Ink != "") Roles.Adopt(t, l); if (Scenery) { t.Items = l; return t; }
            var b = Arrange.Around(l); double k = Math.Min(2.6, Math.Min(440.0 / Math.Max(1, b.Width), 296.0 / Math.Max(1, b.Height))); var to = new RectangleF((float)(480 - b.Width * k) / 2, (float)(320 - b.Height * k) / 2, (float)(b.Width * k), (float)(b.Height * k)); foreach (var e in l) Arrange.Move(e, b, to); t.Items = l; return t;
        }
        /// Wstawia klocek: kolory z palety motywu, wielkość dopasowana do ekranu, pierwsze wolne miejsce.
        public List<Element> Into(Theme t)
        {
            var l = Make(); if (l.Count == 0) return l; Roles.Adopt(t, l); if (Scenery) { if (t.Width != 480 || t.Height != 320) foreach (var e in l) Arrange.Move(e, new RectangleF(0, 0, 480, 320), new RectangleF(0, 0, t.Width, t.Height)); t.Items.InsertRange(0, l.Where(e => !(e.Kind == Kind.Panel && e.Style == 3))); t.Items.AddRange(l.Where(e => e.Kind == Kind.Panel && e.Style == 3)); return l; }
            var b = Arrange.Around(l); double k = Math.Min(1, Math.Min((t.Width - 16.0) / b.Width, (t.Height - 16.0) / b.Height)); if (k < 1) { var to = new RectangleF(0, 0, (float)(b.Width * k), (float)(b.Height * k)); foreach (var e in l) Arrange.Move(e, b, to); b = Arrange.Around(l); }
            var taken = t.Items.Where(e => !e.Locked && e.W * e.H < t.Width * t.Height * .55).Select(e => e.Rect).ToList(); Point? at = null; for (int y = 8; y + b.Height <= t.Height - 4 && at == null; y += 6) for (int x = 8; x + b.Width <= t.Width - 4; x += 6) { var r = new Rectangle(x - 4, y - 4, b.Width + 8, b.Height + 8); if (!taken.Any(q => q.IntersectsWith(r))) { at = new Point(x, y); break; } }
            var p = at ?? new Point((t.Width - b.Width) / 2, (t.Height - b.Height) / 2); int g = l.Count > 1 ? t.Items.Select(e => e.Group).DefaultIfEmpty(0).Max() + 1 : 0; foreach (var e in l) { e.X += p.X; e.Y += p.Y; e.Group = g; } t.Items.AddRange(l); Cutout.Rekey(l, t.Items); return l;
        }
        /// Kreator: motyw w wybranym stylu z wybranych rzeczy. Układa je ten sam algorytm, co zmianę orientacji.
        public static Theme Build(int style, bool tall, IEnumerable<string> what)
        {
            var src = Builtin.Find(StyleTheme[style]); var t = new Theme { Id = Store.NewId(), Name = L.T("Mój motyw"), Wide = Screens.Wide == 480 ? 0 : Screens.Wide, Portrait = tall, Back = src.Back, Back2 = src.Back2, Ink = src.Ink, Palette = src.Palette, Family = src.Family, Enter = src.Enter, EnterMs = src.EnterMs, EnterGap = src.EnterGap, EnterOrder = src.EnterOrder };
            var bs = new List<Arrange.Block>(); int g = 0; foreach (var n in what) { var p = For(style, n); if (p == null) continue; var l = p.Make(); Roles.Adopt(t, l); g++; foreach (var e in l) e.Group = l.Count > 1 ? g : 0; if (l.Count > 0) bs.Add(new Arrange.Block { Items = l }); }
            foreach (var e in src.Items.Where(e => e.Locked && !(style == 3 && e.Style != 4 && e.H > 3))) { var c = e.Copy(); if (t.Width != 480 || t.Height != 320) Arrange.Move(c, new RectangleF(0, 0, 480, 320), new RectangleF(0, 0, t.Width, t.Height)); t.Items.Add(c); }
            int m = Screens.Round ? 44 : style == 2 ? 18 : 12; Arrange.Justify(bs, t.Width, t.Height, m, style == 2 ? 10 : 8); var top = t.Items.Where(e => e.Kind == Kind.Panel && e.Style == 3).ToList(); t.Items.RemoveAll(top.Contains); foreach (var b in bs) t.Items.AddRange(b.Items); t.Items.AddRange(top); return t;
        }
    }

    /// Miniatura z podpisem.
    class Thumb : Ctl
    {
        Bitmap bmp; public bool Active; public Thumb(Theme t, string name, int w, Action a) { Text = name; Width = w; Height = w * 2 / 3 + Ui.U(26); SetStyle(ControlStyles.Selectable, true); TabStop = true; Cursor = Cursors.Hand; Click += (s, e) => a(); bmp = Shot(t, w - Ui.U(8), w * 2 / 3 - Ui.U(8)); }
        public static Bitmap Shot(Theme t, int w, int h)
        {
            lock (Auxel.Renderer.Gdi) using (var b = new Bitmap(t.Width, t.Height))
            {
                using (var r = new Renderer { Still = true }) using (var g = Graphics.FromImage(b)) r.Draw(g, t, MainForm.Demo); double k = Math.Min(w / (double)t.Width, h / (double)t.Height); var n = new Bitmap(Math.Max(1, (int)(t.Width * k)), Math.Max(1, (int)(t.Height * k)));
                using (var g = Graphics.FromImage(n)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(b, new Rectangle(0, 0, n.Width, n.Height)); ThemeCard.Bezel(g, t, new RectangleF(0, 0, n.Width, n.Height), Ui.Field); } return n;
            }
        }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) OnClick(e); base.OnKeyDown(e); }
        protected override void Dispose(bool d) { if (d && bmp != null) { bmp.Dispose(); bmp = null; } base.Dispose(d); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Ui.Quality(g); int ph = Height - Ui.U(26); Ui.Box(g, new RectangleF(0, 0, Width, ph), Ui.U(7), Active ? Ui.Acc : Over || Focused ? Ui.Hover : Ui.Field); if (bmp != null) g.DrawImage(bmp, (Width - bmp.Width) / 2, (ph - bmp.Height) / 2, bmp.Width, bmp.Height);
            Ui.Text(g, Renderer.Fit(g, Text, Ui.F(14), Width - 4), Ui.F(14), Active || Over ? Ui.Ink : Ui.Dim, new RectangleF(2, ph, Width - 4, Ui.U(24)));
        }
    }

    /// Biblioteka klocków w kolorach bieżącego motywu.
    public class PartsForm : Form
    {
        public Part Chosen; readonly Theme like; readonly Panel nav, body; static int at; static int U(int v) { return Ui.U(v); }
        public PartsForm(Theme t)
        {
            like = t; Text = L.T("Gotowe klocki"); Icon = App.AppIcon(); BackColor = Ui.Side; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; AutoScaleMode = AutoScaleMode.None; Ui.DarkTitle(this);
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea; ClientSize = new Size(Math.Min(U(900), wa.Width - U(20)), Math.Min(U(640), wa.Height - U(60))); nav = new Panel { BackColor = Ui.Bg, Bounds = new Rectangle(0, 0, U(200), ClientSize.Height) }; body = new Panel { BackColor = Ui.Side, AutoScroll = true, Bounds = new Rectangle(U(200), 0, ClientSize.Width - U(200), ClientSize.Height) }; Ui.DarkScroll(body); Controls.Add(body); Controls.Add(nav); Nav(); Fill();
        }
        void Nav()
        {
            foreach (var c in nav.Controls.Cast<Control>().ToList()) { nav.Controls.Remove(c); c.Dispose(); } int y = U(14);
            for (int i = 0; i < Part.Cats.Length; i++) { int n = i; var b = new Btn(L.T(Part.Cats[i]), () => { at = n; BeginInvoke((Action)(() => { Nav(); Fill(); })); }) { Left = true, Quiet = at != i, BackColor = Ui.Bg }; b.SetBounds(U(10), y, U(180), U(36)); nav.Controls.Add(b); y += U(40); }
            var load = new Btn(L.T("Wczytaj z pliku…"), LoadFile) { Left = true, Quiet = true, BackColor = Ui.Bg }; load.SetBounds(U(10), nav.Height - U(48), U(180), U(34)); nav.Controls.Add(load);
        }
        void LoadFile() { using (var d = new OpenFileDialog { Filter = L.T("Klocek Auxela|*.auxelpart") }) if (d.ShowDialog(this) == DialogResult.OK) { if (Store.ImportPart(d.FileName) == null) { MessageBox.Show(this, L.T("Ten plik nie jest klockiem Auxela."), "Auxel"); return; } at = 6; Nav(); Fill(); } }
        void Fill()
        {
            body.SuspendLayout(); foreach (var c in body.Controls.Cast<Control>().ToList()) { body.Controls.Remove(c); c.Dispose(); } var l = at == 6 ? Store.LoadParts().Select(Part.Mine).ToList() : Part.Stock.Where(p => p.Cat == Part.Cats[at]).ToList(); int cols = 3, w = (body.Width - U(48) - U(12) * (cols - 1) - U(6)) / cols, top = U(18);
            var tip = new Lbl(at == 6 ? L.T("Zaznacz elementy w edytorze i wybierz „Zapisz jako klocek”. Prawy przycisk na klocku: zapis do pliku i usuwanie.") : at == 5 ? L.T("Tło trafia pod Twoje elementy i jest zablokowane. Odblokujesz je na liście elementów motywu.") : L.T("Kliknij klocek, żeby dodać go do motywu. Przejmie jego kolory, a każdą część zmienisz osobno."), 14) { Wrap = true }; int h = tip.Fit(body.Width - U(60)); tip.SetBounds(U(24), top, body.Width - U(60), h); body.Controls.Add(tip); top += h + U(12);
            for (int i = 0; i < l.Count; i++) { var p = l[i]; var c = new Thumb(p.Preview(like), p.Title, w, () => { }); c.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) Take(p); else if (p.IsMine) Menu(p); }; c.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) Take(p); }; c.Location = new Point(U(24) + i % cols * (w + U(12)), top + i / cols * (c.Height + U(10))); body.Controls.Add(c); }
            body.ResumeLayout(); body.AutoScrollPosition = Point.Empty;
        }
        void Take(Part p) { Chosen = p; DialogResult = DialogResult.OK; }
        void Menu(Part p)
        {
            var m = new DarkMenu(); m.Item(L.T("Dodaj do motywu"), () => Take(p)); m.Item(L.T("Zapisz do pliku…"), () => { using (var d = new SaveFileDialog { Filter = L.T("Klocek Auxela|*.auxelpart"), DefaultExt = "auxelpart", FileName = string.Concat(p.Name.Split(Path.GetInvalidFileNameChars())) + ".auxelpart" }) if (d.ShowDialog(this) == DialogResult.OK) try { Store.Export(p.Own, d.FileName); } catch (Exception x) { Log.Add(x); MessageBox.Show(this, x.Message, "Auxel"); } });
            m.Item(L.T("Usuń klocek"), () => { if (MessageBox.Show(this, L.T("Usunąć klocek? Motywy, w których już jest, zostaną bez zmian."), "Auxel", MessageBoxButtons.OKCancel) == DialogResult.OK) { Store.DeletePart(p.Own); Fill(); } }); m.Show(Cursor.Position);
        }
    }

    /// Kreator motywu: styl, układ i zawartość, z podglądem na żywo.
    public class WizardForm : Form
    {
        public Theme Result; static int style; static bool tall;  static readonly List<string> what = new List<string> { "Zegar z datą", "Procesor", "Karta graficzna", "RAM", "Pogoda teraz" };
        static readonly string[] Offer = { "Zegar z datą", "Pogoda teraz", "Prognoza na 3 dni", "Procesor", "Karta graficzna", "RAM", "FPS", "Pobieranie i wysyłanie", "Teraz gra", "Widmo dźwięku", "Trzy aplikacje" }; static readonly string[] Label = { "Zegar", "Pogoda teraz", "Prognoza na 3 dni", "Procesor", "Karta graficzna", "RAM", "FPS", "Pobieranie i wysyłanie", "Muzyka", "Widmo dźwięku", "Wiadomości" };
        readonly PictureBox view = new PictureBox { SizeMode = PictureBoxSizeMode.CenterImage, BackColor = Ui.Bg }; readonly Lbl note; readonly List<Thumb> styles = new List<Thumb>(); readonly Btn flat, high; static int U(int v) { return Ui.U(v); }
        public WizardForm()
        {
            Text = L.T("Kreator motywu"); Icon = App.AppIcon(); BackColor = Ui.Side; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; AutoScaleMode = AutoScaleMode.None; Ui.DarkTitle(this); int W = U(420), x = U(24), y = U(18); ClientSize = new Size(U(980), U(640));
            Action<string> head = s => { var l = new Lbl(s, 16, true) { Tint = Ui.Ink }; l.SetBounds(x, y, W, U(24)); Controls.Add(l); y += U(30); };
            head("1. " + L.T("Wybierz styl")); const int cols = 5; int w = (W - (cols - 1) * U(8)) / cols; for (int i = 0; i < Part.Styles.Length; i++) { int n = i; var c = new Thumb(Builtin.Find(Part.StyleTheme[i]), L.T(Part.Styles[i]), w, () => { style = n; Show2(); }); c.Location = new Point(x + i % cols * (w + U(8)), y + i / cols * (c.Height + U(6))); styles.Add(c); Controls.Add(c); } y += (styles.Count + cols - 1) / cols * (styles[0].Height + U(6)) + U(8);
            head("2. " + L.T("Ułożenie ekranu")); flat = new Btn(L.T("Poziomo"), () => { tall = false; Show2(); }); high = new Btn(L.T("Pionowo"), () => { tall = true; Show2(); }); flat.SetBounds(x, y, W / 2 - U(4), U(34)); high.SetBounds(x + W / 2 + U(4), y, W / 2 - U(4), U(34)); Controls.Add(flat); Controls.Add(high); y += U(50);
            head("3. " + L.T("Co ma pokazywać")); for (int i = 0; i < Offer.Length; i++) { string id = Offer[i]; var t = new Toggle(L.T(Label[i]), what.Contains(id), v => { if (v) what.Add(id); else what.Remove(id); Show2(); }); t.SetBounds(x + i % 2 * (W / 2 + U(6)), y + i / 2 * U(31), W / 2 - U(6), U(30)); Controls.Add(t); }
            view.SetBounds(U(468), U(18), ClientSize.Width - U(492), U(500)); Controls.Add(view); note = new Lbl("", 14) { Wrap = true }; note.SetBounds(U(468), U(526), ClientSize.Width - U(492), U(40)); Controls.Add(note);
            var ok = new Btn(L.T("Utwórz motyw"), () => { Result = Make(); DialogResult = DialogResult.OK; }) { Primary = true }; ok.SetBounds(ClientSize.Width - U(24) - U(160), ClientSize.Height - U(52), U(160), U(36)); Controls.Add(ok); var no = new Btn(L.T("Anuluj"), () => DialogResult = DialogResult.Cancel); no.SetBounds(ok.Location.X - U(128), ok.Top, U(120), U(36)); Controls.Add(no); Show2();
        }
        static Theme Make() { return Part.Build(style, tall, Offer.Where(what.Contains)); }
        void Show2()
        {
            for (int i = 0; i < styles.Count; i++) { styles[i].Active = i == style; styles[i].Invalidate(); } flat.Primary = !tall; high.Primary = tall; flat.Invalidate(); high.Invalidate(); var old = view.Image; view.Image = Thumb.Shot(Make(), view.Width - U(20), view.Height - U(20)); if (old != null) old.Dispose();
            note.Text = what.Count == 0 ? L.T("Wybierz przynajmniej jedną rzecz albo zacznij od samego tła.") : what.Count > 6 ? L.T("To dużo jak na taki mały ekran. Najczytelniej jest z 3–6 rzeczami.") : L.T("To tylko punkt wyjścia. Potem przesuniesz i zmienisz wszystko w edytorze."); note.Tint = what.Count > 6 ? Ui.Acc : Ui.Dim; note.Invalidate();
        }
        protected override void Dispose(bool d) { if (d && view.Image != null) { view.Image.Dispose(); view.Image = null; } base.Dispose(d); }
    }
}
