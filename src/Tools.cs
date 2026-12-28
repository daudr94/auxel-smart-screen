using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Auxel
{
    /// Komunikaty w wyglądzie programu. Ta sama nazwa co w Windows Forms, więc trafiają tu wszystkie okna z pytaniami.
    public static class MessageBox
    {
        public static DialogResult Show(string s, string title) { return Show(null, s, title, MessageBoxButtons.OK, MessageBoxIcon.None, MessageBoxDefaultButton.Button1); }
        public static DialogResult Show(IWin32Window w, string s, string title) { return Show(w, s, title, MessageBoxButtons.OK, MessageBoxIcon.None, MessageBoxDefaultButton.Button1); }
        public static DialogResult Show(string s, string title, MessageBoxButtons b) { return Show(null, s, title, b, MessageBoxIcon.None, MessageBoxDefaultButton.Button1); }
        public static DialogResult Show(string s, string title, MessageBoxButtons b, MessageBoxIcon i) { return Show(null, s, title, b, i, MessageBoxDefaultButton.Button1); }
        public static DialogResult Show(IWin32Window w, string s, string title, MessageBoxButtons b) { return Show(w, s, title, b, MessageBoxIcon.None, MessageBoxDefaultButton.Button1); }
        public static DialogResult Show(IWin32Window w, string s, string title, MessageBoxButtons b, MessageBoxIcon i) { return Show(w, s, title, b, i, MessageBoxDefaultButton.Button1); }
        public static DialogResult Show(IWin32Window w, string s, string title, MessageBoxButtons b, MessageBoxIcon i, MessageBoxDefaultButton d)
        {
            // przed startem okien, z wątku w tle i po błędzie własne okno mogłoby się nie narysować
            if (Application.MessageLoop && Thread.CurrentThread.GetApartmentState() == ApartmentState.STA) try { using (var f = new SayForm(s, title, b, d)) return w == null ? f.ShowDialog() : f.ShowDialog(w); } catch (Exception e) { Log.Add(e); }
            return w == null ? System.Windows.Forms.MessageBox.Show(s, title, b, i, d) : System.Windows.Forms.MessageBox.Show(w, s, title, b, i, d);
        }
    }
    class SayForm : Form
    {
        static int U(int v) { return Ui.U(v); } readonly DialogResult first, last; readonly string text;
        public SayForm(string s, string title, MessageBoxButtons kind, MessageBoxDefaultButton def)
        {
            text = s; Text = title; Icon = App.AppIcon(); BackColor = Ui.Side; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; AutoScaleMode = AutoScaleMode.None; StartPosition = FormStartPosition.CenterParent; KeyPreview = true; Ui.DarkTitle(this);
            bool two = kind == MessageBoxButtons.OKCancel || kind == MessageBoxButtons.YesNo, yes = kind == MessageBoxButtons.YesNo; first = yes ? DialogResult.Yes : DialogResult.OK; last = yes ? DialogResult.No : two ? DialogResult.Cancel : DialogResult.OK;
            var l = new Lbl(s, 15) { Wrap = true, Tint = Ui.Ink }; int w = s.Length > 260 ? U(520) : U(400), x = U(22), h = l.Fit(w); l.SetBounds(x, U(20), w, h + U(4)); Controls.Add(l); int y = U(20) + h + U(22), bw = U(130);
            bool safe = two && def == MessageBoxDefaultButton.Button2; var a = new Btn(yes ? L.T("Tak") : L.T("OK"), () => End(first)) { Primary = !safe, Bounds = new Rectangle(x + w - (two ? 2 * bw + U(8) : bw), y, bw, U(34)) }; Controls.Add(a);
            Btn c = null; if (two) { c = new Btn(yes ? L.T("Nie") : L.T("Anuluj"), () => End(last)) { Primary = safe, Bounds = new Rectangle(x + w - bw, y, bw, U(34)) }; Controls.Add(c); }
            ClientSize = new Size(w + 2 * x, y + U(34) + U(18)); DialogResult = DialogResult.None; ActiveControl = safe ? c : a;
        }
        void End(DialogResult r) { DialogResult = r; Close(); }
        protected override void OnFormClosing(FormClosingEventArgs e) { if (DialogResult == DialogResult.None || DialogResult == DialogResult.Cancel) DialogResult = last; base.OnFormClosing(e); }
        protected override bool ProcessCmdKey(ref Message m, Keys k)
        {
            if (k == Keys.Escape) { End(last); return true; } if (k == (Keys.Control | Keys.C)) { try { Clipboard.SetText(text); } catch (Exception e) { Log.Add(e); } return true; }
            if (k == Keys.Enter) { var b = ActiveControl as Btn; End(b != null && b.Text != Controls[1].Text ? last : first); return true; } return base.ProcessCmdKey(ref m, k);
        }
    }

    /// Ukryte maski idą za swoim elementem: przesunięcie, zmiana rozmiaru i obrót elementu robią to samo z maską.
    public class Trail
    {
        class Bit { public Element F, Was; public List<Element> Of; public Rectangle Box; public int Angle; }
        readonly List<Bit> bits = new List<Bit>(); public IEnumerable<Element> Figures { get { return bits.Select(b => b.F); } }
        static Rectangle Around(List<Element> l) { var r = l[0].Rect; foreach (var x in l) r = Rectangle.Union(r, x.Rect); return r; }
        /// moving: tylko maski, których cała zawartość właśnie się rusza; null = wszystkie.
        public Trail(Theme t, List<Element> moving = null)
        {
            if (t.Items.All(x => x.Masks == "")) return;
            foreach (var f in t.Items) if (f.Key != 0 && (f.Does & Cutout.Only) > 0 && !f.Loose && Figure.Is(f) && (moving == null || !moving.Contains(f))) { var of = Cutout.Under(t, f); if (of.Count > 0 && (moving == null || of.All(moving.Contains))) bits.Add(new Bit { F = f, Was = f.Copy(), Of = of, Box = Around(of), Angle = of[0].Angle }); }
        }
        public void Follow(Theme t)
        {
            foreach (var b in bits)
            {
                if (!t.Items.Contains(b.F) || !b.Of.All(t.Items.Contains)) continue; var n = Around(b.Of); var f = b.F; var o = b.Was; double kx = n.Width / (double)Math.Max(1, b.Box.Width), ky = n.Height / (double)Math.Max(1, b.Box.Height);
                int l = (int)Math.Round(n.X + (o.X - b.Box.X) * kx), u = (int)Math.Round(n.Y + (o.Y - b.Box.Y) * ky); f.W = Math.Max(1, (int)Math.Round(o.W * kx)); f.H = Math.Max(1, (int)Math.Round(o.H * ky)); f.X = l; f.Y = u; f.Angle = o.Angle;
                int d = b.Of.Count == 1 ? Tilt.Norm(b.Of[0].Angle - b.Angle) : 0; if (d != 0) Turn(f, new PointF(n.X + n.Width / 2f, n.Y + n.Height / 2f), d);
            }
        }
        /// To samo po dowolnej zmianie w panelu, ale bez masek, które ta zmiana sama ruszyła.
        public void After(Theme t) { bits.RemoveAll(b => b.F.Rect != b.Was.Rect || b.F.Angle != b.Was.Angle || !t.Items.Contains(b.F) || !b.Of.All(t.Items.Contains) || Around(b.Of) == b.Box && b.Of[0].Angle == b.Angle); Follow(t); }
        /// Obraca element razem ze środkiem wokół punktu.
        public static void Turn(Element e, PointF c, double d) { var m = Tilt.Mid(e); var q = Tilt.Spin(m, c, d); e.X = (int)Math.Round(q.X - e.W / 2f); e.Y = (int)Math.Round(q.Y - e.H / 2f); e.Angle = Tilt.Norm(e.Angle + d); }
        /// Zaznaczenie razem z ukrytymi maskami. all: także z tymi, których używa coś jeszcze.
        public static List<Element> With(Theme t, List<Element> l, bool all) { return t.Items.Where(x => l.Contains(x) || x.Key != 0 && (x.Does & Cutout.Only) > 0 && Figure.Is(x) && Hold(Cutout.Under(t, x), l, all)).ToList(); }
        static bool Hold(List<Element> under, List<Element> l, bool all) { return under.Count > 0 && (all ? under.Any(l.Contains) : under.All(l.Contains)); }
    }

    public partial class Renderer
    {
        // ---------- cień i poświata ----------

        readonly Dictionary<string, Bitmap> drops = new Dictionary<string, Bitmap>(); bool noCast, silent; // noCast: rysuje samą sylwetkę; silent: cień kładzie już maska
        public static bool CanCast(Element e) { return e.Kind == Kind.Picture || e.Kind == Kind.Cover || e.Kind == Kind.Panel && (e.Style < 2 || e.Style == 6) && e.Move != 6; }
        static bool Casts(Element e) { return (e.Shadow > 0 || e.Glow > 0) && CanCast(e); }
        static string CastKey(Element e) { return string.Join("|", new object[] { e.Kind, e.Style, e.W, e.H, e.Radius, e.Cut, e.Stair, e.Does & 11, e.Thickness, e.Dots, e.Bend, e.BendTo, e.Path, e.Zoom, e.CropX, e.CropY, e.FlipX, e.FlipY, e.Tone, e.ToneSize, e.ToneFill, e.ToneFade, Col.Parse(e.Color).A, Col.Parse(e.Color2).A, e.Pix, e.Glow, e.ShadowColor }); }
        void DropDrops() { foreach (var o in drops.Values) o.Dispose(); drops.Clear(); }
        /// Sylwetka elementu rozmyta i w kolorze cienia. Liczona raz i trzymana, dopóki element się nie zmieni.
        void Cast(Graphics g, Element e, DataView d)
        {
            int m = 2 * e.Glow + 2, w = e.W + 2 * m, h = e.H + 2 * m; string key = CastKey(e); Bitmap b; if (!drops.TryGetValue(key, out b))
            {
                b = new Bitmap(w, h, PixelFormat.Format32bppPArgb); int part = figPart; figPart = 0; noCast = true;
                try { using (var q = Graphics.FromImage(b)) { Fine(q); q.TranslateTransform(m - e.X, m - e.Y); One(q, e, d); } } finally { figPart = part; noCast = false; } Soften(b, e); if (drops.Count > 24) DropDrops(); drops[key] = b;
            }
            var v = Tilt.Spin(new PointF(e.Shadow, e.Shadow), PointF.Empty, -e.Angle); /* światło pada zawsze z tej samej strony, także na obrócony element */ g.DrawImage(b, e.X - m + v.X, e.Y - m + v.Y, w, h);
        }
        static void Fine(Graphics q) { q.SmoothingMode = SmoothingMode.AntiAlias; q.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; q.InterpolationMode = InterpolationMode.HighQualityBicubic; q.PixelOffsetMode = PixelOffsetMode.Half; }
        static void Soften(Bitmap b, Element e)
        {
            int w = b.Width, h = b.Height; var c = Col.Parse(e.ShadowColor); var a = new byte[w * h]; var row = new int[w]; var bits = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
            try
            {
                for (int y = 0; y < h; y++) { Marshal.Copy(IntPtr.Add(bits.Scan0, y * bits.Stride), row, 0, w); for (int x = 0; x < w; x++) a[y * w + x] = (byte)(row[x] >> 24); }
                if (e.Glow > 0) for (int i = 0; i < 2; i++) { Blur(a, w, h, 1, w, e.Glow * 2); Blur(a, h, w, w, 1, e.Glow * 2); }
                for (int y = 0; y < h; y++) { for (int x = 0; x < w; x++) { int n = a[y * w + x] * c.A / 255; row[x] = n << 24 | c.R * n / 255 << 16 | c.G * n / 255 << 8 | c.B * n / 255; } Marshal.Copy(row, 0, IntPtr.Add(bits.Scan0, y * bits.Stride), w); }
            }
            finally { b.UnlockBits(bits); }
        }
        /// Cień elementu z maską: z tego, co po masce zostało.
        void CastVeil(Graphics g, Theme t, Element e, string mask, Rectangle box)
        {
            string key = t.Width + "#" + e.X + "," + e.Y + "," + e.Angle + "#" + mask + "#" + CastKey(e); Bitmap b; if (!drops.TryGetValue(key, out b)) { b = new Bitmap(t.Width, t.Height, PixelFormat.Format32bppPArgb); using (var q = Graphics.FromImage(b)) q.DrawImage(veil, box, box.X, box.Y, box.Width, box.Height, GraphicsUnit.Pixel); Soften(b, e); if (drops.Count > 24) DropDrops(); drops[key] = b; }
            g.DrawImage(b, new Rectangle(e.Shadow, e.Shadow, t.Width, t.Height), 0, 0, t.Width, t.Height, GraphicsUnit.Pixel);
        }

        // ---------- kolory obrazu ----------

        /// Jasność, kontrast, nasycenie i zabarwienie jako jedna macierz; null = obraz bez zmian.
        static ImageAttributes Wash(Element e)
        {
            if (e == null || e.Light == 0 && e.Contrast == 0 && e.Vivid == 100 && e.Dye == 0) return null; float s = e.Vivid / 100f, k = e.Contrast >= 0 ? 1 + e.Contrast / 50f : 1 + e.Contrast / 100f, t = e.Dye / 100f, add = e.Light / 100f * .6f + .5f * (1 - k); var c = Col.Parse(e.DyeColor); var to = new[] { c.R / 255f * 1.25f, c.G / 255f * 1.25f, c.B / 255f * 1.25f }; var lum = new[] { .299f, .587f, .114f };
            var m = new float[5][]; for (int i = 0; i < 3; i++) { m[i] = new float[5]; for (int j = 0; j < 3; j++) m[i][j] = k * ((1 - t) * ((1 - s) * lum[i] + (i == j ? s : 0)) + t * lum[i] * to[j]); }
            m[3] = new float[] { 0, 0, 0, 1, 0 }; m[4] = new[] { add, add, add, 0, 1 }; var a = new ImageAttributes(); a.SetColorMatrix(new ColorMatrix(m)); return a;
        }
        static string WashKey(Element e) { return e.Light + "," + e.Contrast + "," + e.Vivid + "," + e.Dye + "," + (e.Dye > 0 ? e.DyeColor : ""); }

        // ---------- odstępy między literami ----------

        static float track; // ustawiane tylko na czas rysowania jednego napisu, pod blokadą Gdi
        static float Tracks(string s) { return track == 0 || s.Length < 2 ? 0 : track * (new System.Globalization.StringInfo(s).LengthInTextElements - 1); }
        static void Spaced(Graphics g, string s, Font f, Brush b, float x, float baseline)
        {
            float k = track; track = 0; try { var i = System.Globalization.StringInfo.GetTextElementEnumerator(s); int n = 0; while (i.MoveNext()) { int at = i.ElementIndex; Base(g, i.GetTextElement(), f, b, x + (at == 0 ? 0 : Measure(g, s.Substring(0, at), f)) + k * n++, baseline); } } finally { track = k; }
        }
        /// Ile miejsca zajmuje napis z własnymi podziałami wiersza.
        public static Size SizeOfText(Element e)
        {
            lock (Gdi) using (var b = new Bitmap(1, 1)) using (var g = Graphics.FromImage(b)) { var f = Fonts.Get(e.Font, e.Size); track = e.Spread; try { var l = (e.Caps ? e.Shown.ToUpper(L.Culture) : e.Shown).Split('\n'); return new Size((int)Math.Ceiling(l.Max(x => Measure(g, x, f))) + 2, (int)Math.Ceiling(e.Size * (1.12 * l.Length + .05))); } finally { track = 0; } }
        }
    }

    public partial class Canvas
    {
        // ---------- pomoc przy układaniu ----------

        public int Grid; public bool Magnet = true; public Func<bool> Twin; public Action<Element, string> Retext; Trail trail; string bubble = "";
        readonly List<Rectangle> spans = new List<Rectangle>(); // równe odstępy pokazane kreskami
        int GridSnap(params int[] mine) { if (Grid < 2) return 0; int best = 99; foreach (int m in mine) { int d = (int)Math.Round(m / (double)Grid) * Grid - m; if (Math.Abs(d) < Math.Abs(best)) best = d; } return best; }
        /// Przyciąga tak, żeby odstęp był taki sam jak po drugiej stronie albo jak między sąsiadami. down: w pionie.
        int EqualGap(int a, int z, int from, int to, bool down)
        {
            Func<Element, int> lo = e => down ? e.Y : e.X, hi = e => down ? e.Y + e.H : e.X + e.W, lo2 = e => down ? e.X : e.Y, hi2 = e => down ? e.X + e.W : e.Y + e.H; var l = Theme.Items.Where(e => !Sels.Contains(e) && !e.Hidden && !Big(e) && lo2(e) < to && hi2(e) > from).ToList();
            var p = l.Where(e => hi(e) <= a + 4).OrderByDescending(hi).FirstOrDefault(); var n = l.Where(e => lo(e) >= z - 4).OrderBy(lo).FirstOrDefault(); int size = z - a, best = 99; int[] show = null;
            Action<int, int[]> test = (at, s) => { if (Math.Abs(at - a) <= 4 && Math.Abs(at - a) < Math.Abs(best) && s[1] > s[0]) { best = at - a; show = s; } };
            if (p != null && n != null) { int at = (hi(p) + lo(n) - size) / 2; test(at, new[] { hi(p), at, at + size, lo(n) }); }
            if (p != null) { var q = l.Where(e => hi(e) <= lo(p)).OrderByDescending(hi).FirstOrDefault(); if (q != null) { int g = lo(p) - hi(q); test(hi(p) + g, new[] { hi(p), hi(p) + g, hi(q), lo(p) }); } }
            if (n != null) { var q = l.Where(e => lo(e) >= hi(n)).OrderBy(lo).FirstOrDefault(); if (q != null) { int g = lo(q) - hi(n); test(lo(n) - g - size, new[] { lo(n) - g, lo(n), hi(n), lo(q) }); } }
            if (show == null) return 0; int mid = (from + to) / 2; for (int i = 0; i < 4; i += 2) spans.Add(down ? new Rectangle(mid, show[i], 0, show[i + 1] - show[i]) : new Rectangle(show[i], mid, show[i + 1] - show[i], 0)); return best;
        }
        void DrawAids(Graphics g)
        {
            if (Grid > 1 && Grid * Z >= 4) using (var p = new Pen(Color.FromArgb(38, 255, 255, 255), 1)) { var r = Scr(new Rectangle(0, 0, Theme.Width, Theme.Height)); for (int x = Grid; x < Theme.Width; x += Grid) g.DrawLine(p, O.X + x * Z, r.Y, O.X + x * Z, r.Bottom); for (int y = Grid; y < Theme.Height; y += Grid) g.DrawLine(p, r.X, O.Y + y * Z, r.Right, O.Y + y * Z); }
            if (Theme.Items.Count == 0 && pen == null) { var r = Scr(new Rectangle(0, 0, Theme.Width, Theme.Height)); r.Inflate(-Ui.U(30), 0); bool light = Col.Parse(Theme.Back).GetBrightness() > .6; float h = Ui.U(56); Ui.Text(g, L.T("Dodaj pierwszy element przyciskami pod podglądem albo upuść tu obraz."), Ui.F(17), light ? Color.FromArgb(60, 60, 60) : Ui.Dim, new RectangleF(r.X, r.Y + (r.Height - h) / 2, r.Width, h), StringAlignment.Center, true); }
            if (mode < 0) return; using (var p = new Pen(Ui.Bad, 1.5f)) foreach (var s in spans) { var q = Scr(s); float d = Ui.U(4); if (s.Height == 0) { g.DrawLine(p, q.X, q.Y, q.Right, q.Y); g.DrawLine(p, q.X, q.Y - d, q.X, q.Y + d); g.DrawLine(p, q.Right, q.Y - d, q.Right, q.Y + d); } else { g.DrawLine(p, q.X, q.Y, q.X, q.Bottom); g.DrawLine(p, q.X - d, q.Y, q.X + d, q.Y); g.DrawLine(p, q.X - d, q.Bottom, q.X + d, q.Bottom); } }
            if (bubble != "" && moved && Sels.Count > 0) { var b = Scr(Sel != null ? Tilt.Box(Sel) : Bounds2); var f = Ui.F(14, true); float w = Renderer.Measure(g, bubble, f) + Ui.U(16), h = Ui.U(24), x = Math.Max(4, Math.Min(Width - w - 4, b.X + (b.Width - w) / 2)), y = b.Bottom + Ui.U(12); if (y + h > Height - 2) y = Math.Max(2, b.Y - h - Ui.U(34)); Ui.Box(g, new RectangleF(x, y, w, h), Ui.U(6), Ui.Acc); Ui.Text(g, bubble, f, Ui.AccInk, new RectangleF(x, y, w, h), StringAlignment.Center); }
        }
        /// Obrót kilku elementów wokół środka zaznaczenia.
        void TurnMany(double d) { var c = new PointF(orig.X + orig.Width / 2f, orig.Y + orig.Height / 2f); for (int i = 0; i < Sels.Count; i++) { Restore(Sels[i], from[i]); Sels[i].Angle = from[i].Angle; Trail.Turn(Sels[i], c, d); } bubble = Tilt.Norm(d) + "°"; }

        void TurnTrail(double d) { var c = new PointF(orig.X + orig.Width / 2f, orig.Y + orig.Height / 2f); foreach (var p in trailFrom) { Restore(p.Key, p.Value); p.Key.Angle = p.Value.Angle; Trail.Turn(p.Key, c, d); } } Dictionary<Element, Element> trailFrom;

        // ---------- napis poprawiany na podglądzie ----------

        TextBox write;
        public void EditText(Element e)
        {
            if (e == null || e.Kind != Kind.Text || write != null) return; var r = Scr(Tilt.Box(e)); int w = (int)Math.Max(Ui.U(200), r.Width), h = (int)Math.Max(Ui.U(34), r.Height); var box = write = new TextBox { Multiline = true, WordWrap = true, BorderStyle = BorderStyle.FixedSingle, BackColor = Ui.Field, ForeColor = Ui.Ink, Font = new Font("Segoe UI", Math.Max(Ui.U(14), Math.Min(Ui.U(30), e.Size * Z * .75f)), GraphicsUnit.Pixel), Text = e.Shown.Replace("\n", "\r\n"), TextAlign = e.Align == 1 ? HorizontalAlignment.Center : e.Align == 2 ? HorizontalAlignment.Right : HorizontalAlignment.Left };
            string was = box.Text; bool done = false; Action<bool> end = ok => { if (done) return; done = true; write = null; string s = box.Text; Controls.Remove(box); box.Dispose(); if (ok && s != was && Theme.Items.Contains(e)) Retext(e, s.Replace("\r\n", "\n").TrimEnd('\n')); Invalidate(); };
            box.SetBounds((int)Math.Max(2, Math.Min(Width - w - 2, r.X)), (int)Math.Max(2, Math.Min(Height - h - 2, r.Y + (r.Height - h) / 2)), w, h); box.KeyDown += (s, k) => { if (k.KeyCode == Keys.Escape || k.KeyCode == Keys.Enter && !k.Shift) { k.Handled = k.SuppressKeyPress = true; bool ok = k.KeyCode == Keys.Enter; Focus(); end(ok); } };
            box.LostFocus += (s, k) => end(true); Controls.Add(box); box.Focus(); box.SelectAll();
        }
        public bool Writing { get { return write != null; } }

        /// Element pod punktem okna, także wśród zasłoniętych.
        public List<Element> AllAt(Point p) { var q = new PointF((p.X - O.X) / Z, (p.Y - O.Y) / Z); return Theme.Items.Where(x => Tilt.Holds(x, q, x.H < 10 ? 5 : 0)).Reverse().ToList(); }
        public PointF OnScreen(Point p) { return new PointF((p.X - O.X) / Z, (p.Y - O.Y) / Z); }
    }

    public partial class MainForm
    {
        // ---------- upuszczanie i wklejanie plików ----------

        static readonly string[] PicTypes = { ".png", ".jpg", ".jpeg", ".bmp", ".gif" }, OwnTypes = { ".auxel", ".ekranik", ".auxelset", ".auxelpart" };
        static string Ext(string f) { return Path.GetExtension(f).ToLowerInvariant(); }
        static string[] Files(IDataObject d) { var f = d != null && d.GetDataPresent(DataFormats.FileDrop) ? d.GetData(DataFormats.FileDrop) as string[] : null; return (f ?? new string[0]).Where(x => PicTypes.Contains(Ext(x)) || OwnTypes.Contains(Ext(x))).ToArray(); }
        void MakeDrop()
        {
            foreach (Control c in new Control[] { canvas, list })
            {
                try { c.AllowDrop = true; } catch (Exception e) { Log.Add(e); return; } var q = c; DragEventHandler over = (s, e) => e.Effect = Files(e.Data).Length > 0 ? DragDropEffects.Copy : DragDropEffects.None; c.DragEnter += over; c.DragOver += over;
                c.DragDrop += (s, e) => { var f = Files(e.Data); var at = canvas.PointToClient(new Point(e.X, e.Y)); BeginInvokeSafe(() => { Activate(); foreach (var x in f) TakeFile(x, q == canvas ? at : (Point?)null); }); };
            }
        }
        public void TakeFile(string f, Point? at)
        {
            try
            {
                string x = Ext(f); if (x == ".auxelset") { var s = app.ImportSet(f); if (s == null) Say(L.T("Ten plik nie jest zestawem Auxela.")); else EditSet(s); return; }
                if (x == ".auxelpart") { var p = Store.ImportPart(f); if (p == null) Say(L.T("Ten plik nie jest klockiem Auxela.")); else AddPart(); return; }
                if (OwnTypes.Contains(x)) { var t = Store.Import(f); if (t == null) Say(L.T("Ten plik nie jest motywem Auxela.")); else if (T.Greeting) ToGreetings(t); else AddTheme(t); return; }
                TakePicture(Store.Keep(File.ReadAllBytes(f), x), at);
            }
            catch (Exception e) { Log.Add(e); Say(L.T("Nie udało się wczytać pliku: ") + e.Message); }
        }
        /// Obraz z pliku albo schowka: do ramki obrazu lub figury pod kursorem, a na pustym miejscu jako nowy element w swoich proporcjach.
        void TakePicture(string file, Point? at)
        {
            Size s; try { using (var i = Image.FromStream(new MemoryStream(File.ReadAllBytes(file)))) s = i.Size; } catch (Exception e) { Log.Add(e); Say(L.T("Nie udało się wczytać pliku: ") + e.Message); return; }
            var over = at == null ? null : canvas.AllAt(at.Value).FirstOrDefault(x => !x.Locked && !x.Hidden); if (over != null && over.Kind == Kind.Picture && !Builtin.Inner(over.Path)) { canvas.Sels.Clear(); canvas.Sels.Add(over); Do(() => { over.Path = file; over.Zoom = 100; over.CropX = over.CropY = 500; }); return; }
            if (over != null && Figure.Is(over) && !Figure.IsOpen(over) && !over.Erase && Cutout.Under(T, over).Count == 0) { Inside(over, file); return; }
            double k = Math.Min(1, Math.Min(T.Width * .7 / s.Width, T.Height * .7 / s.Height)); int w = Math.Max(16, (int)(s.Width * k)), h = Math.Max(16, (int)(s.Height * k)); var c = at == null ? new PointF(T.Width / 2f, T.Height / 2f) : canvas.OnScreen(at.Value);
            var e2 = new Element { Kind = Kind.Picture, Path = file, W = w, H = h, X = (int)Math.Max(0, Math.Min(T.Width - w, c.X - w / 2f)), Y = (int)Math.Max(0, Math.Min(T.Height - h, c.Y - h / 2f)) }; canvas.Sels.Clear(); canvas.Sels.Add(e2); Do(() => T.Items.Add(e2)); canvas.Focus();
        }
        /// Obraz wypełniający figurę: figura zostaje jego maską.
        void Inside(Element f, string file)
        {
            var e = new Element { Kind = Kind.Picture, Path = file, X = f.X, Y = f.Y, W = f.W, H = f.H, Group = f.Group, Block = f.Block }; Do(() => { T.Items.Insert(T.Items.IndexOf(f) + 1, e); AsMask(e, f, '+'); canvas.Sels.Clear(); canvas.Sels.Add(e); }); canvas.Invalidate(); canvas.Focus();
        }
        /// Obraz ze schowka: skopiowany w przeglądarce, programie graficznym albo jako plik.
        bool PastePicture()
        {
            try
            {
                var d = Clipboard.GetDataObject(); if (d == null || d.GetDataPresent("Auxel")) return false; var f = Files(d); if (f.Length > 0) { foreach (var x in f) TakeFile(x, null); return true; }
                var png = d.GetDataPresent("PNG") ? d.GetData("PNG") as Stream : null; if (png != null) { using (var m = new MemoryStream()) { png.CopyTo(m); TakePicture(Store.Keep(m.ToArray(), ".png"), null); } return true; } // z zachowaną przezroczystością
                if (!Clipboard.ContainsImage()) return false; using (var i = Clipboard.GetImage()) using (var m = new MemoryStream()) { i.Save(m, ImageFormat.Png); TakePicture(Store.Keep(m.ToArray(), ".png"), null); } return true;
            }
            catch (Exception e) { Log.Add(e); return false; }
        }

        // ---------- widok i pomoc ----------

        Btn helpBtn;
        void ViewMenu()
        {
            var m = new DarkMenu(); var mid2 = new PointF(canvas.Width / 2f, canvas.Height / 2f); m.Item(L.T("Cały ekran w oknie") + "   (Ctrl+0)", () => canvas.ZoomTo(1, mid2), canvas.Zoom == 100); foreach (int z in new[] { 200, 400 }) { int v = z; m.Item(v + "%", () => canvas.ZoomTo(v / 100f, mid2), canvas.Zoom == v); } m.Items.Add(new ToolStripSeparator());
            var g = m.Item(L.T("Siatka"), null); foreach (int n in new[] { 0, 5, 10, 20, 40 }) { int v = n; m.Item(v == 0 ? L.T("Brak") : v + " px", () => { app.Cfg.Grid = v; View(); }, app.Cfg.Grid == v, g); }
            m.Item(L.T("Przyciągaj do krawędzi i równych odstępów"), () => { app.Cfg.NoSnap = !app.Cfg.NoSnap; View(); }, !app.Cfg.NoSnap); m.Items.Add(new ToolStripSeparator()); m.Item(L.T("Skróty i gesty") + "   (F1)", Help); m.Under(zoomBtn);
        }
        void View() { canvas.Grid = app.Cfg.Grid; canvas.Magnet = !app.Cfg.NoSnap; canvas.Invalidate(); if (app.Cfg != null && IsHandleCreated) Store.Save(app.Cfg); }
        void Help() { using (var f = new HelpForm()) f.ShowDialog(this); canvas.Focus(); }
        /// Zasłonięte elementy pod kursorem.
        void BelowMenu(DarkMenu m, Point p)
        {
            var l = canvas.AllAt(p); if (l.Count < 2) return; var s = m.Item(L.T("Zaznacz pod kursorem"), null); foreach (var x in l) { var e = x; m.Item(KindName(e), () => Solo(e), canvas.Sels.Contains(e), s); }
        }
        /// Dodatkowe ustawienia obrazu.
        void WashProps(Element e)
        {
            Part_(L.T("Barwy obrazu"), e.Light != 0 || e.Contrast != 0 || e.Vivid != 100 || e.Dye > 0); SlideRow(L.T("Rozjaśnienie"), -100, 100, e.Light, "", v => e.Light = v); SlideRow(L.T("Kontrast"), -100, 100, e.Contrast, "", v => e.Contrast = v); SlideRow(L.T("Nasycenie"), 0, 200, e.Vivid, "%", v => e.Vivid = v);
            bool had = e.Dye > 0; SlideRow(L.T("Zabarwienie"), 0, 100, e.Dye, "%", v => { bool on = e.Dye > 0; if (!on && v > 0) { Roles.Ready(T); Roles.Use(T, e, "DyeColor", Roles.Main); } e.Dye = v; if (on != v > 0) BeginInvokeSafe(BuildProps); }); if (had) Colour(L.T("Kolor zabarwienia"), e, "DyeColor");
            if (e.Light != 0 || e.Contrast != 0 || e.Vivid != 100 || had) Row(U(32), new Btn(L.T("Barwy oryginału"), () => Do(() => { e.Light = e.Contrast = e.Dye = 0; e.Vivid = 100; })));
        }
        void CastProps(Element e)
        {
            if (!Renderer.CanCast(e)) return; int now = e.Shadow > 0 ? 1 : e.Glow > 0 ? 2 : 0; Part_(L.T("Cień i poświata"), now > 0);
            Pick(null, new[] { L.T("Brak"), L.T("Cień"), L.T("Poświata") }, now, v => { e.Shadow = v == 1 ? 6 : 0; e.Glow = v == 1 ? 5 : v == 2 ? 10 : 0; Roles.SetLink(e, "ShadowColor", -1); if (v == 1) e.ShadowColor = "#B0000000"; if (v == 2) { Roles.Ready(T); Roles.Use(T, e, "ShadowColor", Roles.Main); } }); if (now == 0) return;
            if (now == 1) SlideRow(L.T("Przesunięcie"), 1, 30, e.Shadow, "px", v => e.Shadow = v); SlideRow(L.T("Rozmycie"), now == 1 ? 0 : 1, 30, e.Glow, "px", v => e.Glow = v); Colour(L.T("Kolor"), e, "ShadowColor");
        }
        void FitText(Element e) { Do(() => { var s = Renderer.SizeOfText(e); int x = e.X + (e.W - s.Width) * e.Align / 2; e.Y += (e.H - s.Height) / 2; e.X = x; e.W = s.Width; e.H = s.Height; }); canvas.Invalidate(); }
    }

    /// Ściągawka: co robi mysz i które klawisze działają w edytorze.
    public class HelpForm : Form
    {
        static int U(int v) { return Ui.U(v); }
        public HelpForm()
        {
            Text = L.T("Skróty i gesty"); Icon = App.AppIcon(); BackColor = Ui.Side; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; AutoScaleMode = AutoScaleMode.None; StartPosition = FormStartPosition.CenterParent; KeyPreview = true; Ui.DarkTitle(this);
            string ctrl = L.Code == "de" ? "Strg + " : "Ctrl + ", shift = L.Code == "de" ? "Umschalt + " : "Shift + ", del = L.Code == "de" ? "Entf" : "Delete"; var a = new List<string[]> {
                new[] { L.T("Mysz") },
                new[] { L.T("Dwuklik w napis"), L.T("poprawia tekst na miejscu") }, new[] { L.T("Dwuklik w figurę"), L.T("pokazuje jej punkty") }, new[] { L.T("Dwuklik w obraz"), L.T("kadruje go") }, new[] { L.T("Dwuklik w klocek"), L.T("zaznacza jeden element") },
                new[] { L.T("Alt + przeciąganie"), L.T("robi kopię") }, new[] { L.T("Shift + przeciąganie"), L.T("rusza tylko w jednej osi") }, new[] { L.T("Ctrl + przeciąganie"), L.T("wyłącza przyciąganie") }, new[] { L.T("Alt + uchwyt ramki"), L.T("zachowuje proporcje") }, new[] { L.T("Kółko myszy"), L.T("powiększa podgląd") }, new[] { L.T("Spacja + przeciąganie"), L.T("przesuwa powiększony podgląd") }, new[] { L.T("Upuszczenie pliku"), L.T("dodaje obraz, motyw lub zestaw") },
                new[] { L.T("Klawisze") },
                new[] { ctrl + "Z,  " + ctrl + "Y", L.T("cofa i ponawia") }, new[] { ctrl + "C,  X,  V", L.T("kopiuje, wycina, wkleja, także obraz") }, new[] { ctrl + shift + "C,  V", L.T("kopiuje i wkleja sam wygląd") }, new[] { ctrl + "D", L.T("powiela zaznaczenie") }, new[] { ctrl + "G", L.T("łączy w klocek") }, new[] { ctrl + shift + "G", L.T("rozdziela klocek") }, new[] { ctrl + "A", L.T("zaznacza wszystko") }, new[] { L.T("Strzałki"), L.T("przesuwają o 1 px, z Shiftem o 10 px") }, new[] { del, L.T("usuwa element albo punkt") }, new[] { "P,  L", L.T("rysuje figurę albo linię") }, new[] { "Esc", L.T("kończy bieżącą czynność") } };
            int half = 12, col = U(450), x = U(22), y = U(16), most = 0; for (int i = 0; i < a.Count; i++) { if (i == half) { x += col + U(20); y = U(16); } if (a[i].Length == 1) { Controls.Add(new Lbl(a[i][0], 16, true) { Tint = Ui.Ink, Bounds = new Rectangle(x, y, col, U(28)) }); y += U(34); } else { Controls.Add(new Lbl(a[i][0], 15) { Tint = Ui.Acc, Bounds = new Rectangle(x, y, U(186), U(26)) }); Controls.Add(new Lbl(a[i][1], 15) { Tint = Ui.Ink, Bounds = new Rectangle(x + U(190), y, col - U(190), U(26)) }); y += U(28); } most = Math.Max(most, y); }
            int w = 2 * col + U(20) + 2 * U(22); Controls.Add(new Btn(L.T("Gotowe"), Close) { Primary = true, Bounds = new Rectangle(w - U(22) - U(130), most + U(12), U(130), U(34)) }); ClientSize = new Size(w, most + U(12) + U(34) + U(18));
        }
        protected override bool ProcessCmdKey(ref Message m, Keys k) { if (k == Keys.Escape || k == Keys.Enter || k == Keys.F1) { Close(); return true; } return base.ProcessCmdKey(ref m, k); }
    }
}
