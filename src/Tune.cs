using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace Auxel
{
    /// Korekcja kolorów ekranu, liczona w komputerze, więc działa z każdym programem ekranu. Same zera i setki = brak zmian.
    public class ColorFix
    {
        [XmlAttribute] public bool On = true;
        [XmlAttribute] public int Red = 100, Green = 100, Blue = 100;            // siła barw w %
        [XmlAttribute] public int HueR, HueRd, HueG, HueB;                        // -100..100: jasna i ciemna czerwień ku pomarańczowi, zieleń ku turkusowi, niebieski ku fioletowi
        [XmlAttribute] public int Sat = 100, Dark;                                // nasycenie w %, jasność ciemnych odcieni -50..50
        public ColorFix Copy() { return (ColorFix)MemberwiseClone(); }
        [XmlIgnore] public bool Plain { get { return Red == 100 && Green == 100 && Blue == 100 && HueR == 0 && HueRd == 0 && HueG == 0 && HueB == 0 && Sat == 100 && Dark == 0; } }
        public string Print() { return On && !Plain ? string.Join(",", new[] { Red, Green, Blue, HueR, HueRd, HueG, HueB, Sat, Dark }.Select(x => x.ToString()).ToArray()) : ""; }
        static double Cut(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

        public Color Map(Color c) { double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0; Map(ref r, ref g, ref b); return Color.FromArgb((int)Math.Round(r * 255), (int)Math.Round(g * 255), (int)Math.Round(b * 255)); }
        /// Szarości nie zmieniają barwy przy zmianie odcieni i nasycenia, a czerń zawsze zostaje czernią.
        public void Map(ref double r, ref double g, ref double b)
        {
            if (Sat != 100) { double l = .3 * r + .59 * g + .11 * b, k = Sat / 100.0; r = Cut(l + (r - l) * k); g = Cut(l + (g - l) * k); b = Cut(l + (b - l) * k); }
            // każda barwa podstawowa przesuwa się tylko na tyle, na ile dominuje w danym kolorze
            double wr = Math.Max(0, r - Math.Max(g, b)), wg = Math.Max(0, g - Math.Max(r, b)), wb = Math.Max(0, b - Math.Max(r, g));
            double part = Cut((r - .3) / .5), ar = (HueRd + (HueR - HueRd) * part) / 100 * .45 * wr, ag = HueG / 100.0 * .45 * wg, ab = HueB / 100.0 * .45 * wb;
            r += ab - ag; g += ar - ab; b += ag - ar; r = Cut(r); g = Cut(g); b = Cut(b);
            if (Dark != 0) { double p = Math.Pow(2, -Dark / 50.0); r = Math.Pow(r, p); g = Math.Pow(g, p); b = Math.Pow(b, p); }
            r = Cut(r * Red / 100); g = Cut(g * Green / 100); b = Cut(b * Blue / 100);
        }
        /// Tabela dla wszystkich kolorów z dokładnością do 6 bitów na barwę; null, gdy nic nie zmienia.
        public ushort[] Table()
        {
            if (!On || Plain) return null; var t = new ushort[1 << 18];
            for (int i = 0; i < t.Length; i++) { double r = (i >> 12) / 63.0, g = (i >> 6 & 63) / 63.0, b = (i & 63) / 63.0; Map(ref r, ref g, ref b); t[i] = (ushort)((int)(r * 31 + .5) << 11 | (int)(g * 63 + .5) << 5 | (int)(b * 31 + .5)); } return t;
        }
        public static ushort Raw(Color c) { return (ushort)((c.R * 31 + 127) / 255 << 11 | (c.G * 63 + 127) / 255 << 5 | (c.B * 31 + 127) / 255); }
    }

    /// Obrazy do strojenia ekranu.
    public static class Charts
    {
        static readonly int[] Steps = { 0, 8, 16, 24, 32, 48, 64, 88 };
        static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }
        /// Wzór do porównania: przejście szarości, ciemne stopnie, barwy jasne i ciemne, czerwienie, kolory z życia.
        public static Bitmap Compare(int w, int h)
        {
            var b = new Bitmap(w, h, PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(b))
            {
                g.Clear(Color.Black); int row = h / 6; Action<int, Color[]> line = (y, cs) => { for (int i = 0; i < cs.Length; i++) { int x0 = i * w / cs.Length, x1 = (i + 1) * w / cs.Length; using (var q = new SolidBrush(cs[i])) g.FillRectangle(q, x0, y * row, x1 - x0, y == 5 ? h - 5 * row : row); } };
                for (int x = 0; x < w; x++) { int v = x * 255 / (w - 1); using (var q = new SolidBrush(C(v, v, v))) g.FillRectangle(q, x, 0, 1, row); }
                line(1, Steps.Select(v => C(v, v, v)).ToArray()); line(2, new[] { C(255, 0, 0), C(255, 255, 0), C(0, 255, 0), C(0, 255, 255), C(0, 0, 255), C(255, 0, 255) }); line(3, new[] { C(110, 0, 0), C(110, 110, 0), C(0, 110, 0), C(0, 110, 110), C(0, 0, 110), C(110, 0, 110) });
                line(4, new[] { C(225, 30, 30), C(190, 22, 26), C(150, 16, 22), C(120, 14, 20), C(90, 10, 16), C(60, 8, 12) }); line(5, new[] { C(236, 188, 160), C(170, 112, 80), C(255, 138, 40), C(90, 150, 60), C(110, 170, 225), C(246, 241, 234) });
            }
            return b;
        }
        public static ushort[] Pixels(Bitmap b) { var f = new ushort[b.Width * b.Height]; ScreenLink.To565(b, f); return f; }
        /// Pięć ponumerowanych pól: ten sam kolor po pięciu różnych poprawkach. Idą na ekran wprost, z pominięciem bieżącej korekcji.
        public static ushort[] Five(int w, int h, ColorFix[] fix, Color[] target)
        {
            var f = new ushort[w * h]; using (var b = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
            {
                int foot = 44, n = fix.Length, t = target.Length; using (var g = Graphics.FromImage(b)) { Ui.Quality(g); g.Clear(Color.Black); for (int i = 0; i < n; i++) Ui.Text(g, (i + 1).ToString(), Fonts.Get("Saira Bold", 28), Color.FromArgb(200, 200, 200), new RectangleF(i * w / n, h - foot, w / n, foot), StringAlignment.Center); }
                var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); var line = new int[w]; for (int y = 0; y < h; y++) { Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), line, 0, w); for (int x = 0; x < w; x++) f[y * w + x] = ColorFix.Raw(Color.FromArgb(line[x])); } b.UnlockBits(d);
                for (int i = 0; i < n; i++) for (int k = 0; k < t; k++) { ushort v = ColorFix.Raw(fix[i].Map(target[k])); int y0 = k * (h - foot) / t, y1 = (k + 1) * (h - foot) / t, x0 = i * w / n + 2, x1 = (i + 1) * w / n - 2; for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) f[y * w + x] = v; }
            }
            return f;
        }
        /// Trzy pasy zielonych punktów, które przy złym napięciu VCOM migoczą. Każdy pasuje do innego sposobu odświeżania matrycy, więc nie trzeba wiedzieć, którego używa ta.
        public static ushort[] Flicker(int w, int h)
        {
            var f = new ushort[w * h]; bool wide = w > h; int W = wide ? h : w, H = wide ? w : h; ushort on = ColorFix.Raw(Color.FromArgb(0, 130, 0));
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int band = y * 3 / H; bool lit = band == 0 ? (x & 1) == 0 : band == 1 ? (x + y & 1) == 0 : (x + y / 2 & 1) == 0; if (lit) f[wide ? x * w + y : y * w + x] = on; } return f;
        }
    }

    public partial class ScreenLink
    {
        // ---------- kolory, wzory i odświeżanie matrycy ----------

        static volatile ushort[] dye; static string dyed = "";
        public static bool SetColors(ColorFix c) { string p = c.Print(); if (p == dyed) return false; dyed = p; dye = c.Table(); return true; }
        /// Obraz pokazywany zamiast motywu: dostaje szerokość i wysokość. null = zwykły motyw.
        volatile Func<int, int, ushort[]> chart; ushort[] chartPix; Func<int, int, ushort[]> chartOf; public Func<int, int, ushort[]> Chart { get { return chart; } set { if (chart == value) return; chart = value; wake.Set(); } }
        public void Nudge() { wake.Set(); }

        long cureAt, cureTo; static readonly ushort[] Cycle = { 0xFFFF, 0x0000, 0xFFFF, 0xF800, 0x07E0, 0x001F }; public const int CureLight = 25;
        /// Program odświeżania matrycy: jednolite kolory na zmianę, przygaszone. Zmiana co 2 s, na fabrycznym programie co 5 s.
        public void Cure(int minutes) { long now = Environment.TickCount & int.MaxValue; cureAt = now; cureTo = minutes <= 0 ? 0 : now + minutes * 60000L; if (minutes > 0) Log.Add("Odświeżanie matrycy: " + minutes + " min"); wake.Set(); }
        public int CureLeft { get { long to = cureTo; return to == 0 ? 0 : (int)Math.Max(0, (to - (Environment.TickCount & int.MaxValue) + 999) / 1000); } }
        int CureStep { get { return (int)(((Environment.TickCount & int.MaxValue) - cureAt) / (Fast ? 2000 : 5000)) % Cycle.Length; } }

        /// Co ile minut obraz przesuwa się o piksel, żeby krawędzie nie stały w jednym miejscu; 0 = nigdy.
        public volatile int ShiftMin; static readonly Point[] Ring = { new Point(0, 0), new Point(1, 0), new Point(1, 1), new Point(0, 1), new Point(-1, 1), new Point(-1, 0), new Point(-1, -1), new Point(0, -1), new Point(1, -1) }; ushort[] moved;
        /// Ostatni krok przed wysłaniem: odświeżanie, wzór albo przesunięcie. Zwraca true, gdy na ekranie nie ma teraz motywu.
        bool Overlay(ushort[] f, int w, int h)
        {
            if (CureLeft > 0) { ushort v = Cycle[CureStep]; for (int i = 0; i < f.Length; i++) f[i] = v; return true; }
            var c = chart; if (c != null) { if (chartOf != c || chartPix == null || chartPix.Length != f.Length) { chartPix = c(w, h); chartOf = c; } Array.Copy(chartPix, f, Math.Min(f.Length, chartPix.Length)); return true; } chartOf = null;
            int m = ShiftMin; if (m > 0) { var p = Ring[(int)(DateTime.UtcNow.Ticks / TimeSpan.TicksPerMinute / m % Ring.Length)]; if (p.X != 0 || p.Y != 0) { if (moved == null || moved.Length != f.Length) moved = new ushort[f.Length]; for (int y = 0; y < h; y++) { int sy = Math.Max(0, Math.Min(h - 1, y - p.Y)); for (int x = 0; x < w; x++) moved[y * w + x] = f[sy * w + Math.Max(0, Math.Min(w - 1, x - p.X))]; } Array.Copy(moved, f, f.Length); } }
            return false;
        }

        // ---------- napięcie VCOM (tylko nasz program ekranu od wersji 5) ----------

        static int Vcom(byte[] c) { if (c == null || c[126] == 0 || c[20] < Script(c[126]).Length + 5) return -1; int at = 21 + Script(c[126]).Length; return c[at] == 0xC5 && c[at + 1] == 3 ? c[at + 3] : -1; }
        /// Własne napięcie zapamiętane w ekranie; -1 = fabryczne.
        public int VcomSaved { get { return Vcom(cfg); } } public volatile int VcomNow = -1; public volatile bool Panel9488; public bool CanVcom { get { return Own && Fast && ChipVer >= 5 && Panel9488; } }
        static byte[] WithVcom(byte[] q, int v) { return v < 0 ? q : q.Concat(new byte[] { 0xC5, 3, 0, (byte)v, 0x80 }).ToArray(); }
        /// Na próbę: działa od razu, znika po odłączeniu ekranu.
        public void TryVcom(int v) { VcomNow = v; Job(() => { if (!CanVcom) return; Aux(14, 0, 0); Aux(14, 1, VcomNow); Aux(14, 2, 0x80); Ask(15, 0xC5, 3); }); }
        public void KeepVcom(int v)
        {
            Job(() =>
            {
                if (!CanVcom) return; if (cfg[126] == 0) Tint(1); var c = (byte[])cfg.Clone(); var q = WithVcom(Script(c[126]), v); for (int i = 20; i < 112; i++) c[i] = 0; c[20] = (byte)q.Length; Array.Copy(q, 0, c, 21, q.Length); Seal(c); Upload(cfg, c); cfg = c; VcomNow = v;
                bool on = Ask(6)[0] != 0, kept = Ask(5)[0] != 0; Log.Add("Napięcie VCOM: " + (v < 0 ? "fabryczne" : v.ToString()) + (on ? "" : ", wyświetlacz nie ruszył") + (kept ? "" : ", nie zapamiętane")); shown = null; Again();
            });
        }
    }

    /// Dopasowanie kolorów na oko: na ekranie pięć pól, w oknie wzór, użytkownik klika numer najbardziej podobnego.
    public class ColorForm : Form
    {
        class Step { public string Name, Ask; public Color[] Target; public int Wide, Fine, Min = -100, Max = 100; public Func<ColorFix, int> Get; public Action<ColorFix, int> Set; }
        readonly App app; public ColorFix Result; ColorFix now; readonly List<Step> steps; readonly Stack<ColorFix> past = new Stack<ColorFix>(); readonly Stack<int[]> where = new Stack<int[]>(); int at, round; readonly Panel swatch; readonly Lbl head, ask, note; readonly Btn back, skip; readonly List<Btn> nums = new List<Btn>(); static int U(int v) { return Ui.U(v); }
        static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }
        public ColorForm(App a)
        {
            app = a; now = app.Cfg.Colors.Copy(); now.On = true; Text = L.T("Dopasowanie kolorów"); Icon = App.AppIcon(); BackColor = Ui.Side; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(U(520), U(470)); Ui.DarkTitle(this);
            steps = new List<Step>
            {
                new Step { Name = "Szary", Target = new[] { C(190, 190, 190), C(110, 110, 110) }, Wide = 10, Fine = 4, Min = -50, Max = 50, Get = f => f.Red < 100 ? f.Red - 100 : 100 - f.Blue, Set = (f, v) => { f.Blue = v > 0 ? 100 - v : 100; f.Red = v < 0 ? 100 + v : 100; } },
                new Step { Name = "Ciemne odcienie", Target = new[] { C(64, 64, 64), C(44, 44, 44), C(28, 28, 28), C(16, 16, 16) }, Wide = 16, Fine = 6, Min = -50, Max = 50, Get = f => f.Dark, Set = (f, v) => f.Dark = v },
                new Step { Name = "Jasny czerwony", Target = new[] { C(228, 30, 30) }, Wide = 34, Fine = 12, Get = f => f.HueR, Set = (f, v) => f.HueR = v },
                new Step { Name = "Ciemny czerwony", Target = new[] { C(140, 16, 22), C(100, 10, 16) }, Wide = 34, Fine = 12, Get = f => f.HueRd, Set = (f, v) => f.HueRd = v },
                new Step { Name = "Zielony", Target = new[] { C(40, 180, 60) }, Wide = 30, Fine = 12, Get = f => f.HueG, Set = (f, v) => f.HueG = v },
                new Step { Name = "Niebieski", Target = new[] { C(36, 84, 220) }, Wide = 30, Fine = 12, Get = f => f.HueB, Set = (f, v) => f.HueB = v },
                new Step { Name = "Nasycenie", Target = new[] { C(236, 188, 160), C(120, 160, 90), C(120, 165, 215) }, Wide = 24, Fine = 10, Min = 0, Max = 200, Get = f => f.Sat, Set = (f, v) => f.Sat = v }
            };
            Func<Control, int, int, int, int, Control> put = (c, x, y, w, h) => { c.SetBounds(U(x), U(y), U(w), U(h)); Controls.Add(c); return c; };
            head = (Lbl)put(new Lbl("", 20, true) { Tint = Ui.Ink }, 26, 18, 468, 28); ask = (Lbl)put(new Lbl("", 15) { Wrap = true, Tint = Ui.Ink }, 26, 52, 468, 46); swatch = new Panel(); put(swatch, 26, 106, 468, 190); swatch.Paint += (s, e) => { var t = steps[at].Target; for (int i = 0; i < t.Length; i++) using (var b = new SolidBrush(t[i])) e.Graphics.FillRectangle(b, 0, i * swatch.Height / t.Length, swatch.Width, swatch.Height); };
            for (int i = 0; i < 5; i++) { int n = i; var b = new Btn((i + 1).ToString(), () => Choose(n)); nums.Add(b); put(b, 26 + i * 95, 310, 88, 44); } note = (Lbl)put(new Lbl(L.T("Patrz na ekran na wprost i ustaw mu zwykłą jasność. Wzorem jest Twój monitor, więc wynik będzie do niego podobny."), 14) { Wrap = true }, 26, 366, 468, 40);
            back = new Btn(L.T("Wstecz"), Back); skip = new Btn(L.T("Pomiń ten kolor"), () => { Keep(); at++; round = 0; Next(); }); put(back, 26, 420, 100, 34); put(skip, 134, 420, 150, 34); put(new Btn(L.T("Anuluj"), () => DialogResult = DialogResult.Cancel), 394, 420, 100, 34);
            FormClosed += (s, e) => app.Link.Chart = null; Next();
        }
        void Keep() { past.Push(now.Copy()); where.Push(new[] { at, round }); }
        int Off(int n) { var s = steps[at]; return Math.Max(s.Min, Math.Min(s.Max, s.Get(now) + (n - 2) * (round == 0 ? s.Wide : s.Fine))); }
        void Back() { if (past.Count == 0) return; now = past.Pop(); var w = where.Pop(); at = w[0]; round = w[1]; Next(); }
        void Choose(int n)
        {
            Keep(); steps[at].Set(now, Off(n)); // skrajny numer: właściwy może być jeszcze dalej, więc ten sam krok od nowa
            if (round == 0 && (n == 0 || n == 4) && Off(0) != Off(4) && where.Count(x => x[0] == at) < 4) { Next(); return; } if (++round > 1) { round = 0; at++; } Next();
        }
        void Next()
        {
            if (at >= steps.Count) { Result = now; DialogResult = DialogResult.OK; at = steps.Count - 1; return; }
            var s = steps[at]; head.Text = L.T(s.Name) + "   " + (at + 1) + "/" + steps.Count; ask.Text = round == 0 ? L.T("Poniżej jest wzór. Które pole na ekranie jest do niego najbardziej podobne?") : L.T("Teraz różnice są mniejsze. Które pole jest najbliżej wzoru?"); back.Enabled = past.Count > 0; swatch.Invalidate();
            var five = Enumerable.Range(0, 5).Select(i => { var f = now.Copy(); s.Set(f, Off(i)); return f; }).ToArray(); app.Link.Chart = (w, h) => Charts.Five(w, h, five, s.Target);
        }
    }

    public partial class SettingsForm
    {
        // ---------- kolory ekranu ----------

        void ColorPage()
        {
            var c = app.Cfg.Colors; var k = app.Link; Watch(() => (k.State == LinkState.Connected) + "" + k.Own + k.Fast); Note(L.T("Gdy kolory na ekranie różnią się od tych na monitorze, na przykład czerwony wygląda na różowy. Działa z każdym programem ekranu i nie zmienia motywów."));
            Btns(new Btn(L.T("Dopasuj krok po kroku…"), () => { k.Chart = null; using (var f = new ColorForm(app)) if (f.ShowDialog(this) == DialogResult.OK) { app.Cfg.Colors = f.Result; app.ApplyAll(); } Again(); }) { Primary = true, Enabled = k.State == LinkState.Connected }, new Btn(L.T("Przywróć zwykłe kolory"), () => { app.Cfg.Colors = new ColorFix(); app.ApplyAll(); Again(); }) { Enabled = !c.Plain });
            if (!c.Plain) { Switch(L.T("Używaj korekcji"), c.On, v => { c.On = v; app.ApplyAll(); }); Note(L.T("Wyłącz na chwilę, żeby porównać obraz przed zmianą i po niej.")); }
            Head(L.T("Wzór do porównania")); Switch(L.T("Pokaż ten wzór na ekranie"), k.Chart != null, v => k.Chart = v ? ShowCompare : (Func<int, int, ushort[]>)null); var pic = new PictureBox { Image = Charts.Compare(U(Inner), U(170)) }; pic.Disposed += (s, e) => { if (pic.Image != null) pic.Image.Dispose(); }; pic.SetBounds(U(32), y, U(Inner), U(170)); body.Controls.Add(pic); y += U(182);
            Func<string, string, Func<int, string>> way = (minus, plus) => v => v == 0 ? L.T("bez zmian") : Math.Abs(v) + " " + (v < 0 ? minus : plus); Func<int, string> pct = v => v + "%";
            Head(L.T("Odcienie")); Slide(L.T("Jasny czerwony"), -100, 100, c.HueR, way(L.T("róż"), L.T("pomarańcz")), v => c.HueR = v); Slide(L.T("Ciemny czerwony"), -100, 100, c.HueRd, way(L.T("róż"), L.T("pomarańcz")), v => c.HueRd = v); Slide(L.T("Zielony"), -100, 100, c.HueG, way(L.T("żółty"), L.T("turkus")), v => c.HueG = v); Slide(L.T("Niebieski"), -100, 100, c.HueB, way(L.T("turkus"), L.T("fiolet")), v => c.HueB = v);
            Head(L.T("Jasność i nasycenie")); Slide(L.T("Ciemne odcienie"), -50, 50, c.Dark, way(L.T("ciemniej"), L.T("jaśniej")), v => c.Dark = v); Slide(L.T("Nasycenie"), 0, 200, c.Sat, pct, v => c.Sat = v); Slide(L.T("Siła czerwonego"), 40, 100, c.Red, pct, v => c.Red = v); Slide(L.T("Siła zielonego"), 40, 100, c.Green, pct, v => c.Green = v); Slide(L.T("Siła niebieskiego"), 40, 100, c.Blue, pct, v => c.Blue = v); Note(L.T("Gdy szarości są niebieskie, zmniejsz siłę niebieskiego. Gdy żółte, zmniejsz czerwony i zielony."));
            if (k.Own && k.Fast && k.Tone > 0)
            {
                Head(L.T("Zestaw barw matrycy")); Note(L.T("Pięć gotowych ustawień samej matrycy. Wybierz najładniejsze, zanim zaczniesz dopasowywać kolory."));
                var row = new List<Btn>(); for (int i = 1; i <= ScreenLink.Tones; i++) { int n = i; var b = new Btn(i.ToString(), () => { }) { Primary = k.Tone == i }; b.Click += (s, e) => { k.SetTone(n); foreach (var o in row) { o.Primary = o == b; o.Invalidate(); } }; row.Add(b); }
                int x = 0; foreach (var b in row) { Put(b, U(34), x, U(60)); x += U(68); } y += U(42);
            }
        }
        static readonly Func<int, int, ushort[]> ShowCompare = (w, h) => { using (var b = Charts.Compare(w, h)) return Charts.Pixels(b); };

        // ---------- ślady poprzednich obrazów ----------

        void TracePage()
        {
            var c = app.Cfg; var k = app.Link; bool cure = k.CureLeft > 0; Watch(() => (k.CureLeft > 0) + "" + (k.State == LinkState.Connected) + k.CanVcom);
            Note(L.T("Gdy na czarnym tle widać cienie poprzednich motywów. Zwykle to pamięć obrazu matrycy: część śladów znika po odświeżeniu, część może zostać na stałe."));
            Head(L.T("Odświeżanie matrycy")); if (cure) { Fact(L.T("Zostało"), () => k.CureLeft / 60 + ":" + (k.CureLeft % 60).ToString("00")); y += U(6); Btns(new Btn(L.T("Przerwij"), () => { k.Cure(0); Again(); })); Note(L.T("Ekran zmienia kolory co 2 do 5 sekund. Możesz zamknąć to okno i odejść.")); }
            else { Note(L.T("Ekran przez wybrany czas pokazuje na zmianę biel, czerń i czyste barwy, przygaszony. Zacznij od 15 minut, najlepiej gdy odchodzisz od komputera.")); var l = new List<Btn>(); foreach (int m in new[] { 5, 15, 60, 240 }) { int n = m; l.Add(new Btn(m < 60 ? m + " min" : m / 60 + L.T(" godz."), () => { k.Chart = null; k.Cure(n); Again(); }) { Primary = m == 15, Enabled = k.State == LinkState.Connected }); } int x = 0; foreach (var b in l) { Put(b, U(34), x, U(117)); x += U(125); } y += U(46); }
            Head(L.T("Zapobieganie")); Slide(L.T("Przesuwaj obraz o piksel co"), 0, 30, c.ShiftMin, v => v == 0 ? L.T("nigdy") : v + " min", v => c.ShiftMin = v); Note(L.T("Przesunięcia prawie nie widać, a krawędzie napisów nie stoją wciąż w tym samym miejscu. Pomaga też zmiana motywów w zestawie i niższa jasność."));
            if (!c.Advanced || !k.CanVcom) return;
            Head(L.T("Napięcie matrycy (VCOM)")); Note(L.T("Źle dobrane napięcie zostawia ślady i miganie. Włącz wzór i znajdź położenie suwaka, przy którym zielone pasy migoczą najmniej. Zmiana działa od razu, a dopóki jej nie zapamiętasz, znika po odłączeniu ekranu."));
            Switch(L.T("Pokaż migoczący wzór na ekranie"), k.Chart == Flick, v => k.Chart = v ? Flick : null); int start = k.VcomNow >= 0 ? k.VcomNow : k.VcomSaved >= 0 ? k.VcomSaved : 64; Slide(L.T("Napięcie"), 0, 255, start, v => v.ToString(), v => k.TryVcom(v));
            Fact(L.T("W ekranie zapisane"), () => k.VcomSaved < 0 ? L.T("fabryczne") : k.VcomSaved.ToString()); y += U(6); Btns(new Btn(L.T("Zapamiętaj w ekranie"), () => { if (k.VcomNow >= 0) k.KeepVcom(k.VcomNow); }) { Primary = true }, new Btn(L.T("Wróć do fabrycznego"), () => { k.KeepVcom(-1); Again(); }));
        }
        static readonly Func<int, int, ushort[]> Flick = Charts.Flicker;
    }
}
