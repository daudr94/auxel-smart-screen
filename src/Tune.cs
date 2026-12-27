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
        /// Jedno pole w badanych kolorach, już po poprawce. Idzie na ekran wprost, z pominięciem bieżącej korekcji. Mniejsze jest szybsze na fabrycznym programie.
        public static ushort[] Field(int w, int h, ColorFix fix, Color[] target, bool full)
        {
            var f = new ushort[w * h]; int fw = full ? w : w / 2, fh = full ? h : h / 2, x0 = (w - fw) / 2, y0 = (h - fh) / 2;
            for (int y = 0; y < fh; y++) { ushort v = ColorFix.Raw(fix.Map(target[y * target.Length / fh])); for (int x = 0; x < fw; x++) f[(y0 + y) * w + x0 + x] = v; } return f;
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

    /// Dopasowanie kolorów na oko: w oknie wzór, na ekranie ten sam kolor, a suwak zmienia go od razu. Następny krok dopiero po „Dalej”.
    public class ColorForm : Form
    {
        class Knob { public string Less, More; public int Reach; public Func<ColorFix, int> Get; public Action<ColorFix, int> Set; }
        class Step { public string Name, Ask; public Color[] Target; public Knob[] Knobs = new Knob[0]; }
        /// Kwadraty kroków na górze: zrobione, bieżący i następne. Klik przenosi.
        class Trail : Ctl
        {
            readonly ColorForm f; public Trail(ColorForm f) { this.f = f; Cursor = Cursors.Hand; } float Each { get { return Width / (float)f.steps.Count; } }
            protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); int n = (int)(e.X / Each); if (n >= 0 && n < f.steps.Count) f.Go(n); }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics; Ui.Quality(g); float gap = U(6); for (int i = 0; i < f.steps.Count; i++) { var r = new RectangleF(i * Each, 0, Each - gap, U(20)); var t = f.steps[i].Target; if (t == null) Ui.Box(g, r, U(4), Ui.Field); else for (int k = 0; k < t.Length; k++) using (var b = new SolidBrush(t[k])) g.FillRectangle(b, r.X + k * r.Width / t.Length, r.Y, r.Width / t.Length, r.Height); if (f.done.Contains(i)) Tick(g, r); if (i == f.at) Ui.Box(g, new RectangleF(r.X, U(25), r.Width, U(4)), U(2), Ui.Acc); }
            }
            static void Tick(Graphics g, RectangleF r) { float x = r.X + r.Width / 2, y = r.Y + r.Height / 2, k = Ui.S; using (var b = new SolidBrush(Color.FromArgb(190, 0, 0, 0))) g.FillEllipse(b, x - 8 * k, y - 8 * k, 16 * k, 16 * k); using (var p = new Pen(Color.White, 2 * k)) g.DrawLines(p, new[] { new PointF(x - 4 * k, y), new PointF(x - 1 * k, y + 3 * k), new PointF(x + 4 * k, y - 3 * k) }); }
        }
        readonly App app; public ColorFix Result; ColorFix now; readonly ColorFix first; readonly int tone; readonly List<Step> steps = new List<Step>(); readonly HashSet<int> done = new HashSet<int>(); int at = -1; bool before; readonly Panel work; readonly Lbl head, ask; readonly Btn back, next; readonly Trail trail; static int U(int v) { return Ui.U(v); }
        static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }
        static Knob K(string less, string more, int reach, Func<ColorFix, int> get, Action<ColorFix, int> set) { return new Knob { Less = less, More = more, Reach = reach, Get = get, Set = set }; }
        /// Biel z dwóch pokręteł: ciepło (czerwony przeciw niebieskiemu) i róż przeciw zieleni. Najsilniejsza barwa zawsze ma 100%, żeby nie tracić jasności.
        static int Warm(ColorFix f) { return (f.Red - f.Blue) / 2; } static int Rose(ColorFix f) { return ((f.Red + f.Blue) / 2 - f.Green) / 2; }
        static void White(ColorFix f, int w, int m) { int r = w + m, g = -m, b = m - w, top = Math.Max(r, Math.Max(g, b)); f.Red = Math.Max(40, 100 + r - top); f.Green = Math.Max(40, 100 + g - top); f.Blue = Math.Max(40, 100 + b - top); }
        public ColorForm(App a)
        {
            app = a; now = app.Cfg.Colors.Copy(); now.On = true; first = now.Copy(); tone = app.Link.Own && app.Link.Fast ? app.Link.Tone : 0; Text = L.T("Dopasowanie kolorów"); Icon = App.AppIcon(); BackColor = Ui.Side; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(U(560), U(560)); Ui.DarkTitle(this);
            if (tone > 0) steps.Add(new Step { Name = "Punkt wyjścia", Ask = "Wybierz numer, przy którym ekran jest najbardziej podobny do obrazka. Drobne różnice poprawisz w następnych krokach." });
            steps.Add(new Step { Name = "Szary", Ask = "Szary na ekranie ma nie wpadać w żaden kolor.", Target = new[] { C(190, 190, 190), C(110, 110, 110) }, Knobs = new[] { K("chłodniejszy", "cieplejszy", 25, Warm, (f, v) => White(f, v, Rose(f))), K("zieleńszy", "bardziej różowy", 20, Rose, (f, v) => White(f, Warm(f), v)) } });
            steps.Add(new Step { Name = "Ciemne odcienie", Ask = "Wszystkie cztery pasy mają być widoczne, najniższy ledwo.", Target = new[] { C(64, 64, 64), C(44, 44, 44), C(28, 28, 28), C(16, 16, 16) }, Knobs = new[] { K("ciemniejsze", "jaśniejsze", 50, f => f.Dark, (f, v) => f.Dark = v) } });
            steps.Add(new Step { Name = "Jasny czerwony", Target = new[] { C(228, 30, 30) }, Knobs = new[] { K("bardziej różowy", "bardziej pomarańczowy", 100, f => f.HueR, (f, v) => f.HueR = v) } });
            steps.Add(new Step { Name = "Ciemny czerwony", Target = new[] { C(140, 16, 22), C(100, 10, 16) }, Knobs = new[] { K("bardziej różowy", "bardziej pomarańczowy", 100, f => f.HueRd, (f, v) => f.HueRd = v) } });
            steps.Add(new Step { Name = "Zielony", Target = new[] { C(40, 180, 60) }, Knobs = new[] { K("bardziej żółty", "bardziej turkusowy", 100, f => f.HueG, (f, v) => f.HueG = v) } });
            steps.Add(new Step { Name = "Niebieski", Target = new[] { C(36, 84, 220) }, Knobs = new[] { K("bardziej turkusowy", "bardziej fioletowy", 100, f => f.HueB, (f, v) => f.HueB = v) } });
            steps.Add(new Step { Name = "Pastele", Ask = "Górny pas to morela z logo Auxela. Ustaw, jak mocne mają być kolory.", Target = new[] { C(255, 185, 148), C(150, 190, 120), C(130, 170, 220) }, Knobs = new[] { K("bledsze", "żywsze", 100, f => f.Sat - 100, (f, v) => f.Sat = 100 + v) } });
            steps.Add(new Step { Name = "Porównaj i zapisz", Ask = "Ten sam obrazek jest teraz na ekranie. Przełączaj i sprawdź, czy jest lepiej." });
            Func<Control, int, int, int, int, Control> put = (c, x, y, w, h) => { c.SetBounds(U(x), U(y), U(w), U(h)); Controls.Add(c); return c; };
            trail = (Trail)put(new Trail(this), 26, 20, 514, 32); head = (Lbl)put(new Lbl("", 20, true) { Tint = Ui.Ink }, 26, 62, 508, 28); ask = (Lbl)put(new Lbl("", 15) { Wrap = true, Tint = Ui.Ink }, 26, 94, 508, 44); work = new Panel(); put(work, 26, 144, 508, 340);
            back = new Btn(L.T("Wstecz"), () => Go(at - 1)); next = new Btn(L.T("Dalej"), () => { done.Add(at); if (at == steps.Count - 1) { Result = now; DialogResult = DialogResult.OK; } else Go(at + 1); }) { Primary = true }; put(back, 26, 506, 100, 36); put(new Btn(L.T("Zacznij od zera"), () => { now = new ColorFix(); done.Clear(); if (tone > 0) app.Link.SetTone(1); Go(0); }), 134, 506, 150, 36); put(new Btn(L.T("Anuluj"), () => DialogResult = DialogResult.Cancel), 300, 506, 100, 36); put(next, 408, 506, 126, 36);
            FormClosed += (s, e) => { app.Link.Chart = null; ScreenLink.SetColors(app.Cfg.Colors); if (Result == null && tone > 0 && app.Link.Tone != tone) app.Link.SetTone(tone); app.Link.Nudge(); }; Go(0);
        }
        /// Wysyła na ekran to, co wynika z bieżących ustawień.
        void Send()
        {
            var s = steps[at]; var f = now.Copy(); bool full = app.Link.Fast; if (s.Target != null) { app.Link.Chart = (w, h) => Charts.Field(w, h, f, s.Target, full); return; }
            ScreenLink.SetColors(at == 0 && tone > 0 || before ? new ColorFix() : f); app.Link.Chart = (w, h) => { using (var b = Charts.Compare(w, h)) return Charts.Pixels(b); };
        }
        void Go(int n)
        {
            if (n < 0 || n >= steps.Count) return; if (at >= 0 && n > at) done.Add(at); at = n; before = false; var s = steps[at]; head.Text = L.T("Krok") + " " + (at + 1) + " " + L.T("z") + " " + steps.Count + ": " + L.T(s.Name); ask.Text = L.T(s.Ask ?? "Przesuwaj suwak, aż kolor na ekranie będzie taki sam jak wzór poniżej."); back.Enabled = at > 0; next.Text = at == steps.Count - 1 ? L.T("Zapisz") : L.T("Dalej"); trail.Invalidate();
            foreach (var c in work.Controls.Cast<Control>().ToArray()) c.Dispose(); work.Controls.Clear(); int W = work.Width, tall = s.Target == null ? U(270) : s.Knobs.Length > 1 ? U(196) : U(256);
            Control show; if (s.Target != null) { var p = new Panel(); p.Paint += (o, e) => { for (int i = 0; i < s.Target.Length; i++) using (var b = new SolidBrush(s.Target[i])) e.Graphics.FillRectangle(b, 0, i * p.Height / s.Target.Length, p.Width, p.Height); }; show = p; } else { var pic = new PictureBox { Image = Charts.Compare(W, tall) }; pic.Disposed += (o, e) => { if (pic.Image != null) pic.Image.Dispose(); }; show = pic; }
            show.SetBounds(0, 0, W, tall); work.Controls.Add(show); int y = tall + U(14);
            if (s.Target == null)
            {
                bool tones = at == 0 && tone > 0; var names = tones ? new[] { "1", "2", "3", "4", "5" } : new[] { L.T("Przed zmianą"), L.T("Po zmianie") }; var row = new List<Btn>(); int gap = U(8), bw = (W - gap * (names.Length - 1)) / names.Length, pick = tones ? app.Link.Tone - 1 : 1;
                for (int i = 0; i < names.Length; i++) { int k = i; var b = new Btn(names[i], () => { foreach (var o in row) { o.Primary = o == row[k]; o.Invalidate(); } if (tones) app.Link.SetTone(k + 1); else { before = k == 0; Send(); } }) { Primary = i == pick }; b.SetBounds(i * (bw + gap), y, bw, U(40)); row.Add(b); work.Controls.Add(b); }
            }
            foreach (var q in s.Knobs)
            {
                var k = q; Btn zero = null; Action tell = () => { bool any = k.Get(now) != 0; zero.Text = any ? L.T("Cofnij") : L.T("bez zmian"); zero.Enabled = any; zero.Invalidate(); }; var sl = new Slider(-k.Reach, k.Reach, Math.Max(-k.Reach, Math.Min(k.Reach, k.Get(now))), v => { k.Set(now, v); tell(); Send(); }) { Middle = true }; sl.SetBounds(0, y, W, U(28)); work.Controls.Add(sl);
                var l = new Lbl("‹  " + L.T(k.Less), 14); l.SetBounds(0, y + U(28), W / 3, U(22)); work.Controls.Add(l); var r = new Lbl(L.T(k.More) + "  ›", 14) { Al = StringAlignment.Far }; r.SetBounds(W * 2 / 3, y + U(28), W / 3, U(22)); work.Controls.Add(r);
                zero = new Btn("", () => { sl.Show(0); k.Set(now, 0); tell(); Send(); }) { Quiet = true }; tell(); zero.SetBounds((W - U(110)) / 2, y + U(27), U(110), U(26)); work.Controls.Add(zero); y += U(62);
            }
            Send(); if (Visible) next.Focus();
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
