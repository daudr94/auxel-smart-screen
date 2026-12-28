using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Auxel
{
    /// Wiersz listy warstw.
    public class LayerRow
    {
        public const int Item = 0, Block = 1, Veil = 2, Back = 3;
        public int Kind, Depth; public Element E, Host; public char Op; public List<Element> Items; public bool Can, Open; public string Name, Sub, Sig;
        public bool Same(LayerRow o) { return o != null && Kind == o.Kind && E == o.E && Host == o.Host && (Kind != Block || Items[0].Group == o.Items[0].Group); }
    }
    /// Miejsce upuszczenia: na wierszu albo w szparze nad wierszem Gap.
    public class LayerSpot { public LayerRow On; public int Gap; public bool Deep; }

    /// Uchwyt między kolumnami okna. Dwuklik przywraca szerokość domyślną.
    class Grip : Ctl
    {
        readonly Action<int> move; readonly Action done, reset; int from;
        public Grip(Action<int> move, Action done, Action reset) { this.move = move; this.done = done; this.reset = reset; BackColor = Ui.Bg; Cursor = Cursors.SizeWE; }
        protected override void OnMouseDown(MouseEventArgs e) { from = e.X; base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (Down && e.X != from) move(Left + e.X - from); }
        protected override void OnMouseUp(MouseEventArgs e) { bool d = Down; base.OnMouseUp(e); if (d) done(); }
        protected override void OnMouseDoubleClick(MouseEventArgs e) { base.OnMouseDoubleClick(e); reset(); }
        protected override void OnPaint(PaintEventArgs e) { Ui.Quality(e.Graphics); if (Over || Down) using (var b = new SolidBrush(Ui.Acc)) e.Graphics.FillRectangle(b, Width / 2f - Ui.U(1), 0, Ui.U(2), Height); else Ui.Box(e.Graphics, new RectangleF(Width / 2f - Ui.U(1), Height / 2f - Ui.U(16), Ui.U(2), Ui.U(32)), Ui.U(1), Ui.Hover); }
    }

    /// Miniatury elementów. Klucz to wygląd, więc cofnięcie zmiany nie rysuje niczego od nowa.
    class Thumbs : IDisposable
    {
        readonly Dictionary<string, Bitmap> done = new Dictionary<string, Bitmap>(); readonly Renderer rend = new Renderer { Still = true };
        static readonly string[] Skip = { "X", "Y", "Hidden", "Locked", "Group", "Block", "Name", "Cond", "CondSource", "CondValue", "Key", "Masks", "Enter", "EnterDelay" };
        static readonly FieldInfo[] F = typeof(Element).GetFields().Where(f => !f.IsStatic && Array.IndexOf(Skip, f.Name) < 0).ToArray();
        public static string Sig(Theme t, IList<Element> l)
        {
            var s = new System.Text.StringBuilder(t.Back); int x0 = l.Count == 0 ? 0 : l[0].X, y0 = l.Count == 0 ? 0 : l[0].Y;
            foreach (var e in l) { One(s, e, x0, y0); foreach (var u in Cutout.Of(t, e)) { var f = Cutout.Find(t, u.Key); s.Append(u.Op).Append(f.Hidden); One(s, f, x0, y0); } } return s.ToString();
        }
        static void One(System.Text.StringBuilder s, Element e, int x, int y) { s.Append('#').Append(e.X - x).Append(',').Append(e.Y - y); foreach (var f in F) s.Append('|').Append(Convert.ToString(f.GetValue(e), CultureInfo.InvariantCulture)); }
        public Bitmap Ready(string sig) { Bitmap b; return done.TryGetValue(sig, out b) ? b : null; }
        public Bitmap Make(Theme t, LayerRow r, string sig, int w, int h)
        {
            if (done.Count > 300) { foreach (var o in done.Values) o.Dispose(); done.Clear(); } var n = new Bitmap(w, h, PixelFormat.Format32bppPArgb); done[sig] = n;
            lock (Renderer.Gdi) using (var g = Graphics.FromImage(n))
            {
                Ui.Quality(g); if (r.Kind == LayerRow.Veil)
                {
                    g.Clear(Ui.Bg); double k = Math.Min((w - 8.0) / r.E.W, (h - 8.0) / r.E.H); float a = (float)(r.E.W * k), c = (float)(r.E.H * k); using (var p = Figure.Path(new RectangleF((w - a) / 2, (h - c) / 2, a, c), r.E.Dots)) using (var b = new SolidBrush(Ui.Ink)) g.FillPath(b, p); return n;
                }
                using (var full = new Bitmap(t.Width, t.Height, PixelFormat.Format32bppPArgb))
                {
                    var one = t.Copy(false); if (r.Kind != LayerRow.Back) { one.Back2 = ""; one.BackImage = ""; one.CoverBack = false; } var figs = r.Items.SelectMany(e => Cutout.Of(t, e).Select(u => Cutout.Find(t, u.Key))).ToList();
                    one.Items = r.Kind == LayerRow.Back ? new List<Element>() : t.Items.Where(e => r.Items.Contains(e) || figs.Contains(e)).Select(e => { var c = e.Copy(); if (r.Items.Contains(e)) { c.Hidden = false; c.Erase = false; } else c.Does |= Cutout.Only; c.Cond = 0; return c; }).ToList();
                    var paper = Color.FromArgb(255, Col.Parse(t.Back, Color.Black)); int strong; using (var q = Graphics.FromImage(full)) rend.Draw(q, one, MainForm.Demo); var from = new Rectangle(0, 0, t.Width, t.Height);
                    if (r.Kind != LayerRow.Back) {
                        from = Ink(full, paper, out strong); if (strong > 0 && strong < 75) Boost(full, paper, 230.0 / strong); /* ciemny element na ciemnym tle */
                    }
                    if (from.Width < 1) { g.Clear(paper); return n; }
                    g.Clear(full.GetPixel(0, 0)); if (r.Kind != LayerRow.Back) g.Clear(paper);
                    double z = Math.Min(Math.Min(w / (double)from.Width, h / (double)from.Height), 2); if (r.Kind == LayerRow.Back) z = Math.Max(w / (double)from.Width, h / (double)from.Height); float W = (float)(from.Width * z), H = (float)(from.Height * z);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(full, new RectangleF((w - W) / 2, (h - H) / 2, W, H), from, GraphicsUnit.Pixel);
                }
            }
            return n;
        }
        /// Wzmacnia ledwie widoczny element (np. ciemną płytę na ciemnym tle), żeby miniatura coś pokazywała.
        static void Boost(Bitmap b, Color back, double k)
        {
            int w = b.Width, h = b.Height, sign = back.GetBrightness() < .5 ? 1 : -1, paper = (back.R * 3 + back.G * 6 + back.B) / 10; var row = new int[w]; var bits = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb); Func<int, int, int> F = (c, a) => Math.Max(0, Math.Min(255, a + (int)(Math.Abs(c - a) * k) * sign));
            for (int y = 0; y < h; y++) { var p = IntPtr.Add(bits.Scan0, y * bits.Stride); Marshal.Copy(p, row, 0, w); for (int x = 0; x < w; x++) { int c = row[x], far = Math.Max(Math.Abs((c >> 16 & 255) - back.R), Math.Max(Math.Abs((c >> 8 & 255) - back.G), Math.Abs((c & 255) - back.B))), v = F(paper + far, paper); if (far < 3) continue; row[x] = 255 << 24 | v << 16 | v << 8 | v; } Marshal.Copy(row, 0, p, w); } b.UnlockBits(bits);
        }
        /// Prostokąt, w którym coś widać na tle.
        static Rectangle Ink(Bitmap b, Color back, out int most)
        {
            most = 0;
            int w = b.Width, h = b.Height, x0 = w, y0 = h, x1 = -1, y1 = -1; var row = new int[w]; var bits = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            for (int y = 0; y < h; y++) { Marshal.Copy(IntPtr.Add(bits.Scan0, y * bits.Stride), row, 0, w); for (int x = 0; x < w; x++) { int c = row[x], far = Math.Abs((c >> 16 & 255) - back.R) + Math.Abs((c >> 8 & 255) - back.G) + Math.Abs((c & 255) - back.B); if (far < 14) continue; if (far > most) most = far; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; y1 = y; } }
            b.UnlockBits(bits); if (x1 < 0) return Rectangle.Empty; var r = Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1); r.Inflate(Math.Max(3, (24 - r.Width) / 2), Math.Max(3, (16 - r.Height) / 2)); return r;
        }
        public void Dispose() { foreach (var b in done.Values) b.Dispose(); done.Clear(); rend.Dispose(); }
    }

    /// Lista warstw: wierzch na górze, klocki do rozwijania, maski pod elementami, na dole tło.
    public class LayerList : Ctl
    {
        public List<LayerRow> Rows = new List<LayerRow>(); public Theme Theme; public Func<LayerRow, bool> Picked; public Action<LayerRow, Keys> Pick; public Action<LayerRow> Fold, Eye, Lock; public Action<LayerRow, string> Rename; public Action<List<Element>> Hover; public Action<LayerRow, LayerSpot> Drop; public Action<LayerRow> Menu;
        readonly Thumbs thumbs = new Thumbs(); readonly Timer later = new Timer { Interval = 30 }; int over = -1; Point at, press; LayerRow drag; LayerSpot spot; TextBox box; LayerRow naming; public string Tip = "";
        public LayerList() { SetStyle(ControlStyles.Selectable, true); TabStop = true; later.Tick += (s, e) => { later.Stop(); Invalidate(); }; }
        protected override void Dispose(bool d) { if (d) { later.Dispose(); thumbs.Dispose(); } base.Dispose(d); }
        static int RH { get { return Ui.U(42); } } static int S { get { return Ui.U(26); } } int Indent(LayerRow r) { return Ui.U(8) + r.Depth * Ui.U(20); }
        public void Put(Theme t, List<LayerRow> rows) { Theme = t; Rows = rows; over = Math.Min(over, rows.Count - 1); int h = Tall(rows.Count); if (Height != h) Height = h; Invalidate(); }
        public static int Tall(int rows) { return rows * RH + Ui.U(84); }
        public Rectangle Place(int i) { return new Rectangle(0, i * RH, Width, RH); }
        int Hit(Point p) { int i = p.Y / RH; return p.Y >= 0 && i < Rows.Count ? i : -1; }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e); at = e.Location; if (Down && drag != null && (spot != null || Math.Abs(e.Y - press.Y) > Ui.U(5))) { Aim(e.Location); Invalidate(); Edge(); return; }
            int i = Hit(e.Location); if (i != over) { over = i; if (Hover != null) Hover(i < 0 || Rows[i].Kind == LayerRow.Back ? null : Rows[i].Items); } Invalidate(); Cursor = Cursors.Hand;
        }
        protected override void OnMouseLeave(EventArgs e) { over = -1; at = new Point(-1, -1); if (Hover != null) Hover(null); base.OnMouseLeave(e); }
        /// Przy krawędzi listy sama się przewija.
        void Edge() { var p = Parent as Panel; if (p == null) return; int y = Top + at.Y, d = y < Ui.U(20) ? -Ui.U(14) : y > p.ClientSize.Height - Ui.U(20) ? Ui.U(14) : 0; if (d != 0) p.AutoScrollPosition = new Point(0, Math.Max(0, -p.AutoScrollPosition.Y + d)); }
        void Aim(Point p)
        {
            int i = Math.Max(0, Math.Min(Rows.Count - 1, p.Y / RH)); var r = Rows[i]; double f = (p.Y - i * RH) / (double)RH; spot = new LayerSpot { Gap = i }; bool fig = drag.Items.Count == 1 && Figure.Is(drag.Items[0]);
            if (f > .28 && f < .72 && !r.Same(drag) && !r.Items.Any(drag.Items.Contains) && (r.Kind == LayerRow.Block && drag.Kind != LayerRow.Veil || r.Kind == LayerRow.Item && fig)) { spot.On = r; return; }
            int g = f < .5 ? i : i + 1; int back = Rows.Count - 1; g = Math.Min(g, back); if (!(drag.Kind == LayerRow.Veil && (g > 0 && Rows[g - 1].Host == drag.Host || g > 0 && Rows[g - 1].E == drag.Host && Rows[g - 1].Kind == LayerRow.Item))) while (g < back && Rows[g].Kind == LayerRow.Veil) g++;
            spot.Gap = g; spot.Deep = p.X >= Ui.U(28);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e); Name_(true); Focus(); int i = Hit(e.Location); drag = null; spot = null; if (i < 0) return; var r = Rows[i]; if (e.Button == MouseButtons.Right) { if (!Picked(r)) Pick(r, Keys.None); if (r.Kind != LayerRow.Back) Menu(r); Down = false; return; } if (e.Button != MouseButtons.Left) return;
            if (r.Can && e.X < Indent(r) + Ui.U(16)) { Fold(r); return; } if (r.Kind != LayerRow.Back && e.X > Width - S) { Lock(r); return; } if (r.Kind != LayerRow.Back && e.X > Width - 2 * S) { Eye(r); return; }
            if (e.Clicks == 2 && r.Kind != LayerRow.Back) { Down = false; Begin(r); return; } press = e.Location; if (!Picked(r) || ModifierKeys != Keys.None) Pick(r, ModifierKeys); else held = true; if (r.Kind != LayerRow.Back) drag = r;
        }
        bool held; // klik w zaznaczony wiersz zawęża wybór dopiero po puszczeniu, bo może to być początek przeciągania
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e); var d = drag; var s = spot; drag = null; spot = null; bool h = held; held = false; if (d != null && s != null) Drop(d, s); else if (h && d != null) Pick(d, Keys.None); Invalidate();
        }
        protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            int i = Rows.FindIndex(r => Picked(r)); if (e.KeyCode == Keys.Escape && drag != null) { drag = null; spot = null; Invalidate(); } else if (e.KeyCode == Keys.Up && i > 0) Pick(Rows[i - 1], Keys.None); else if (e.KeyCode == Keys.Down && i + 1 < Rows.Count) Pick(Rows[i + 1], Keys.None);
            else if (i >= 0 && Rows[i].Can && (e.KeyCode == Keys.Left && Rows[i].Open || e.KeyCode == Keys.Right && !Rows[i].Open)) Fold(Rows[i]); else if (i >= 0 && e.KeyCode == Keys.F2 && Rows[i].Kind != LayerRow.Back) Begin(Rows[i]); base.OnKeyDown(e);
        }
        /// Zmiana nazwy w miejscu: Enter zapisuje, Esc odrzuca.
        public void Begin(LayerRow r)
        {
            Name_(true); int i = Rows.IndexOf(r); if (i < 0) return; naming = r; int x = Indent(r) + Ui.U(70); box = new TextBox { Text = r.Name, BorderStyle = BorderStyle.FixedSingle, BackColor = Ui.Field, ForeColor = Ui.Ink, Font = new Font("Segoe UI", Math.Max(8, 14 * Ui.S), GraphicsUnit.Pixel) }; box.SetBounds(x, i * RH + (RH - box.PreferredHeight) / 2, Math.Max(Ui.U(60), Width - x - Ui.U(8)), box.PreferredHeight);
            box.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; bool ok = e.KeyCode == Keys.Enter; BeginInvoke((Action)(() => Name_(ok))); } }; box.LostFocus += (s, e) => { if (IsHandleCreated) BeginInvoke((Action)(() => Name_(true))); }; Controls.Add(box); box.Focus(); box.SelectAll();
        }
        void Name_(bool keep) { if (box == null) return; var b = box; var r = naming; string v = b.Text.Trim(); box = null; naming = null; Controls.Remove(b); b.Dispose(); if (keep && v != r.Name) Rename(r, v); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Ui.Quality(g); int tw = Ui.U(46), th = Ui.U(31); var clock = System.Diagnostics.Stopwatch.StartNew(); bool more = false;
            for (int i = 0; i < Rows.Count; i++)
            {
                var b = Place(i); if (!b.IntersectsWith(e.ClipRectangle)) continue; var r = Rows[i]; bool on = Picked(r), hot = i == over && spot == null; if (on) { using (var q = new SolidBrush(Color.FromArgb(38, Ui.Acc))) g.FillRectangle(q, b); using (var q = new SolidBrush(Ui.Acc)) g.FillRectangle(q, 0, b.Y, Ui.U(3), b.Height); } else if (hot) using (var q = new SolidBrush(Ui.Field)) g.FillRectangle(q, b);
                int x = Indent(r); float my = b.Y + b.Height / 2f; bool off = r.Kind != LayerRow.Back && r.Items.All(q => q.Hidden);
                if (r.Can) using (var p = new Pen(hot && at.X < x + Ui.U(16) ? Ui.Ink : Ui.Dim, Ui.U(1) + .5f)) { float d = Ui.U(4), cx = x + Ui.U(6); g.DrawLines(p, r.Open ? new[] { new PointF(cx - d, my - d / 2), new PointF(cx, my + d / 2), new PointF(cx + d, my - d / 2) } : new[] { new PointF(cx - d / 2, my - d), new PointF(cx + d / 2, my), new PointF(cx - d / 2, my + d) }); }
                x += Ui.U(16); var pic = thumbs.Ready(r.Sig); if (pic == null) { if (clock.ElapsedMilliseconds < 60) pic = thumbs.Make(Theme, r, r.Sig, tw, th); else more = true; } var tr = new RectangleF(x, my - th / 2f, tw, th);
                if (pic != null) { if (off) using (var ia = new ImageAttributes()) { ia.SetColorMatrix(new ColorMatrix { Matrix33 = .35f }); g.DrawImage(pic, Rectangle.Round(tr), 0, 0, tw, th, GraphicsUnit.Pixel, ia); } else g.DrawImage(pic, tr.X, tr.Y, tw, th); } using (var p = new Pen(Ui.Hover, 1)) g.DrawRectangle(p, tr.X, tr.Y, tw - 1, th - 1);
                x += tw + Ui.U(8); float w = Width - x - (r.Kind == LayerRow.Back ? Ui.U(6) : 2 * S); var ink = off ? Color.FromArgb(130, Ui.Dim) : Ui.Ink; if (r.Sub == "") Ui.Text(g, Renderer.Fit(g, r.Name, Ui.F(15), w), Ui.F(15), ink, new RectangleF(x, b.Y, w, b.Height)); else { Ui.Text(g, Renderer.Fit(g, r.Name, Ui.F(15), w), Ui.F(15), ink, new RectangleF(x, b.Y + Ui.U(2), w, Ui.U(22))); Ui.Text(g, Renderer.Fit(g, r.Sub, Ui.F(12), w), Ui.F(12), Ui.Dim, new RectangleF(x, b.Y + Ui.U(20), w, Ui.U(18))); }
                if (r.Kind == LayerRow.Back) continue; bool locked = r.Items.All(q => q.Locked); Signs(g, off, locked, hot || on, hot && at.X > Width - 2 * S && at.X <= Width - S, hot && at.X > Width - S, my);
            }
            if (spot != null) using (var p = new Pen(Ui.Acc, Ui.U(2)))
                if (spot.On != null) { var b = Place(Rows.IndexOf(spot.On)); using (var q = Renderer.Round(new RectangleF(b.X + 2, b.Y + 1, b.Width - 4, b.Height - 2), Ui.U(5))) g.DrawPath(p, q); }
                else { float y = Math.Max(1, spot.Gap * RH), x = Ui.U(DeepAt() ? 28 : 6); g.DrawLine(p, x, y, Width - Ui.U(6), y); }
            if (Tip != "" && e.ClipRectangle.Bottom > Rows.Count * RH) Ui.Text(g, Tip, Ui.F(13), Ui.Dim, new RectangleF(Ui.U(14), Rows.Count * RH + Ui.U(10), Width - Ui.U(28), Ui.U(74)), StringAlignment.Near, true); if (more) later.Start();
        }
        bool DeepAt() { if (spot.Gap < Rows.Count && Rows[spot.Gap].Depth > 0) return true; int i = spot.Gap - 1; while (i >= 0 && Rows[i].Kind == LayerRow.Veil && Rows[i].Depth == 2) i--; return spot.Deep && i >= 0 && Rows[i].Depth > 0 && Rows[i].Kind == LayerRow.Item || spot.Deep && drag != null && drag.Kind == LayerRow.Veil && spot.Gap > 0 && (Rows[spot.Gap - 1].Host == drag.Host || Rows[spot.Gap - 1].E == drag.Host); }
        void Signs(Graphics g, bool off, bool locked, bool lit, bool eye, bool key, float cy)
        {
            float k = Ui.S; var faint = lit ? Ui.Dim : Color.FromArgb(90, Ui.Dim);
            using (var p = new Pen(eye ? Ui.Ink : off ? Ui.Acc : faint, 1.5f * k)) { float cx = Width - S * 1.5f; g.DrawArc(p, cx - 7 * k, cy - 4.5f * k, 14 * k, 11 * k, 205, 130); g.DrawArc(p, cx - 7 * k, cy - 6.5f * k, 14 * k, 11 * k, 25, 130); g.DrawEllipse(p, cx - 2 * k, cy - 2 * k, 4 * k, 4 * k); if (off) g.DrawLine(p, cx - 6 * k, cy + 6 * k, cx + 6 * k, cy - 6 * k); }
            if (locked || lit) using (var p = new Pen(key ? Ui.Ink : locked ? Ui.Acc : faint, 1.5f * k)) { float cx = Width - S * .55f; g.DrawRectangle(p, cx - 5 * k, cy - 1 * k, 10 * k, 7 * k); g.DrawArc(p, cx - 3.5f * k, cy - 6.5f * k, 7 * k, 9 * k, 180, locked ? 180 : 130); }
        }
    }

    public partial class MainForm
    {
        readonly Panel layerBox = new Panel { BackColor = Ui.Side, AutoScroll = true }; readonly LayerList layers = new LayerList(); readonly Timer layerWait = new Timer { Interval = 250 }; Tabs leftTabs; Btn joinBtn, maskBtn, copyBtn, dropBtn; Grip gripL, gripR; static int tabLeft;
        readonly HashSet<string> opened = new HashSet<string>(); readonly HashSet<Element> shut = new HashSet<Element>(); static int pw; List<Element> lastSels = new List<Element>();
        const int LeftDef = 264, RightDef = 322;

        void MakeLayers()
        {
            Ui.DarkScroll(layerBox); layerBox.Controls.Add(layers); leftTabs = new Tabs(new[] { L.T("Motywy"), L.T("Warstwy") }, tabLeft, v => { tabLeft = v; Place(); if (v == 1) LookLayers(true); }); joinBtn = new Btn(L.T("W klocek"), () => { if (CanGroup) Join(); else Split(); }); maskBtn = new Btn(L.T("Maska"), MaskMenu); copyBtn = new Btn(L.T("Powiel"), Clone); dropBtn = new Btn(L.T("Usuń"), Delete);
            left.Controls.AddRange(new Control[] { leftTabs, layerBox, joinBtn, maskBtn, copyBtn, dropBtn }); layerWait.Tick += (s, e) => { layerWait.Stop(); LookLayers(false); };
            layers.Tip = L.T("Przeciągnij wiersz, żeby zmienić kolejność albo włożyć go do klocka. Dwuklik zmienia nazwę."); layers.Picked = IsOn; layers.Pick = PickRow; layers.Hover = l => canvas.Hint(l); layers.Drop = DropRow; layers.Menu = r => ElementMenu(canvas.PointToClient(Cursor.Position));
            layers.Fold = r => { if (r.Kind == LayerRow.Block) { string k = BlockKey(r.Items[0].Group); if (!opened.Remove(k)) opened.Add(k); } else if (!shut.Remove(r.E)) shut.Add(r.E); LookLayers(false); };
            layers.Eye = r => { bool v = r.Items.Any(x => !x.Hidden); Do(() => { foreach (var x in r.Items) x.Hidden = v; }); }; layers.Lock = r => { bool v = r.Items.Any(x => !x.Locked); Do(() => { foreach (var x in r.Items) x.Locked = v; }); };
            layers.Rename = (r, s) => Do(() => { if (r.Kind == LayerRow.Block) foreach (var x in T.Items.Where(x => x.Group == r.Items[0].Group)) x.Block = s; else r.E.Name = s; });
            gripL = new Grip(x => { app.Cfg.LeftW = (int)Math.Round(x / Ui.S); Place(); }, Wide, () => { app.Cfg.LeftW = 0; Wide(); }); gripR = new Grip(x => { app.Cfg.RightW = (int)Math.Round((ClientSize.Width - x - gripR.Width) / Ui.S); Place(); }, Wide, () => { app.Cfg.RightW = 0; Wide(); }); Controls.Add(gripL); Controls.Add(gripR);
        }
        /// Po puszczeniu uchwytu: zapis i nowe rozmieszczenie tego, co ma stałą szerokość.
        void Wide() { Place(); Store.Save(app.Cfg); int at = -list.AutoScrollPosition.Y; BuildList(); list.AutoScrollPosition = new Point(0, at); BuildProps(); }
        static int Between(int v, int a, int b) { return Math.Max(a, Math.Min(Math.Max(a, b), v)); }
        string BlockKey(int g) { return T.Id + "/" + g; }

        /// Nazwa klocka: własna, napis z klocka, temat odczytów albo pierwszy element.
        static string BlockName(List<Element> l)
        {
            var own = l.FirstOrDefault(x => !string.IsNullOrEmpty(x.Block)); if (own != null) return own.Block; var t = l.FirstOrDefault(x => x.Kind == Kind.Text && x.Shown.Trim().Length > 1 && x.Shown.Length < 20); if (t != null) return t.Shown.Trim().Replace('\n', ' ');
            var s = l.Select(x => x.Kind == Kind.Notify ? null : Sources.Get(x.Source)).Where(x => x != null).GroupBy(x => x.Group).OrderByDescending(x => x.Count()).FirstOrDefault(); if (s != null) return s.Key; var m = l.FirstOrDefault(x => x.Kind != Kind.Panel); return m != null ? KindName(m) : L.T("Klocek");
        }
        List<LayerRow> LayerRows()
        {
            var r = new List<LayerRow>(); var only = new HashSet<Element>(T.Items.Where(x => Figure.Is(x) && (x.Does & Cutout.Only) > 0 && Cutout.Under(T, x).Count > 0)); var seen = new HashSet<int>();
            Action<Element, int> add = (e, depth) =>
            {
                var u = Cutout.Of(T, e); bool open = !shut.Contains(e); r.Add(new LayerRow { E = e, Depth = depth, Items = new List<Element> { e }, Name = Figure.Is(e) ? FigName(e) : KindName(e), Sub = e.Kind == Kind.Panel && e.Erase && Figure.Is(e) ? L.T("Gumka") : "", Can = u.Count > 0, Open = open }); if (!open) return;
                foreach (var m in u) { var f = Cutout.Find(T, m.Key); r.Add(new LayerRow { Kind = LayerRow.Veil, E = f, Host = e, Op = m.Op, Depth = depth + 1, Items = new List<Element> { f }, Name = FigName(f), Sub = L.T("Maska: ") + OpName(m.Op) }); }
            };
            for (int i = T.Items.Count - 1; i >= 0; i--)
            {
                var e = T.Items[i]; if (only.Contains(e)) continue; if (e.Group == 0) { add(e, 0); continue; } if (!seen.Add(e.Group)) continue;
                var all = T.Items.Where(x => x.Group == e.Group && !only.Contains(x)).ToList(); if (all.Count == 1) { add(e, 0); continue; } bool open = opened.Contains(BlockKey(e.Group)); r.Add(new LayerRow { Kind = LayerRow.Block, Items = all, Name = BlockName(all), Sub = L.T("Elementów: ") + all.Count, Can = true, Open = open });
                if (open) for (int k = all.Count - 1; k >= 0; k--) add(all[k], 1);
            }
            r.Add(new LayerRow { Kind = LayerRow.Back, Items = new List<Element>(), Name = L.T("Tło motywu"), Sub = L.T("Ustawienia całego motywu") }); foreach (var x in r) x.Sig = (x.Kind == LayerRow.Back ? "T" + T.Back2 + T.BackImage + T.Dim + T.CoverBack + T.Portrait : x.Kind == LayerRow.Veil ? "M" : "E") + Thumbs.Sig(T, x.Items); return r;
        }
        /// Odświeża listę. show: przewiń do zaznaczenia i rozwiń klocek z zaznaczonym elementem.
        void LookLayers(bool show)
        {
            if (tabLeft != 1 || leftTabs == null) return; var s = canvas.Sels; bool changed = !s.SequenceEqual(lastSels); lastSels = s.ToList(); show |= changed;
            if (changed && s.Count == 1 && s[0].Group != 0 && canvas.Family(s[0]).Count > 1) opened.Add(BlockKey(s[0].Group)); var rows = LayerRows(); FitLayers(rows.Count); layers.Put(T, rows);
            bool any = s.Count > 0; joinBtn.Text = CanUngroup && !CanGroup ? L.T("Rozdziel") : L.T("W klocek"); joinBtn.Enabled = CanGroup || CanUngroup; maskBtn.Enabled = copyBtn.Enabled = dropBtn.Enabled = any; if (!show || !any) return;
            int i = layers.Rows.FindIndex(IsOn); if (i < 0) return; var b = layers.Place(i); int top = -layerBox.AutoScrollPosition.Y, h = layerBox.ClientSize.Height; if (b.Top < top) layerBox.AutoScrollPosition = new Point(0, b.Top); else if (b.Bottom > top + h) layerBox.AutoScrollPosition = new Point(0, b.Bottom - h);
        }
        /// Szerokość listy z miejscem na pasek przewijania, żeby nie pojawiał się drugi, poziomy.
        void FitLayers(int rows) { int w = layerBox.Width - (LayerList.Tall(rows) > layerBox.Height ? SystemInformation.VerticalScrollBarWidth : 0); if (layers.Width != w) layers.Width = w; }
        bool IsOn(LayerRow r) { return r.Kind == LayerRow.Back ? canvas.Sels.Count == 0 : r.Kind == LayerRow.Block ? r.Items.All(canvas.Sels.Contains) : canvas.Sels.Contains(r.E) && (r.Depth == 0 || r.Kind == LayerRow.Veil || canvas.Sels.Count == 1 || !T.Items.Where(x => x.Group == r.E.Group).All(canvas.Sels.Contains)); }
        void PickRow(LayerRow r, Keys k)
        {
            var s = canvas.Sels; canvas.Points = false; if (r.Kind == LayerRow.Back) s.Clear(); var l = r.Kind == LayerRow.Block ? T.Items.Where(x => x.Group == r.Items[0].Group).ToList() : r.Items;
            if ((k & Keys.Shift) != 0 && s.Count > 0 && r.Kind != LayerRow.Back) { int a = layers.Rows.FindIndex(IsOn), b = layers.Rows.FindIndex(x => x.Same(r)); if (a >= 0 && b >= 0) for (int i = Math.Min(a, b); i <= Math.Max(a, b); i++) if (layers.Rows[i].Kind < LayerRow.Veil) foreach (var x in layers.Rows[i].Items) if (!s.Contains(x)) s.Add(x); }
            else if ((k & Keys.Control) != 0) { if (l.All(s.Contains)) s.RemoveAll(l.Contains); else s.AddRange(l.Where(x => !s.Contains(x))); } else { s.Clear(); s.AddRange(l); }
            lastSels = s.ToList(); BuildProps(); canvas.Invalidate();
        }

        void MaskMenu()
        {
            var m = new DarkMenu(); List<Element> f, r; if (MaskSplit(out f, out r)) { foreach (char o in Cutout.Ops) { char q = o; m.Item(OpName(q), () => MaskPicked(q)); } }
            else if (canvas.Sel != null) { var e = canvas.Sel; for (int i = 0; i < Figure.Names.Length; i++) { int n = i; m.Item(L.T(Figure.Names[i]), () => Do(() => NewMask(e, n))); } }
            else m.Item(L.T("Zaznacz jeden element albo figurę razem z elementami"), null).Enabled = false; m.Show(maskBtn, new Point(0, -m.PreferredSize.Height - 4));
        }

        // ---------- upuszczanie ----------

        void DropRow(LayerRow d, LayerSpot s)
        {
            if (d.Kind == LayerRow.Veil) { DropMask(d, s); return; } var move = new HashSet<Element>(d.Items); if (IsOn(d)) foreach (var x in canvas.Sels) move.Add(x); if (d.Kind == LayerRow.Block) foreach (var x in T.Items.Where(x => x.Group == d.Items[0].Group)) move.Add(x);
            if (s.On != null && s.On.Kind == LayerRow.Item) { Do(() => { foreach (var f in move.Where(Figure.Is).ToList()) AsMask(s.On.E, f, '+'); }); return; }
            if (s.On != null) { int g = s.On.Items[0].Group; if (move.Any(x => x.Group == g)) return; Do(() => MoveTo(move, g, null, true)); return; }
            LayerRow to = s.Gap < layers.Rows.Count ? layers.Rows[s.Gap] : null; int into = 0; if (to != null && to.Kind != LayerRow.Back && to.Depth > 0) into = to.E.Group; else if (s.Deep) { int i = s.Gap - 1; while (i >= 0 && layers.Rows[i].Kind == LayerRow.Veil) i--; if (i >= 0 && layers.Rows[i].Depth > 0) { into = layers.Rows[i].E.Group; to = null; } }
            if (into != 0 && d.Kind == LayerRow.Block && d.Items[0].Group == into) return; int at = s.Gap; while (to != null && to.Kind != LayerRow.Back && to.Items.All(move.Contains)) { at++; to = at < layers.Rows.Count ? layers.Rows[at] : null; if (to != null && to.Kind == LayerRow.Veil) continue; if (to != null && into != 0 && (to.Kind == LayerRow.Back || to.Depth == 0)) to = null; }
            Do(() => MoveTo(move, into, to, false));
        }
        /// Przenosi elementy tuż nad wiersz to. into: numer klocka, do którego trafiają; to == null i into: na spód klocka; top: na jego wierzch.
        void MoveTo(HashSet<Element> move, int into, LayerRow to, bool top)
        {
            var m = T.Items.Where(move.Contains).ToList(); var rest = T.Items.Where(x => !move.Contains(x)).ToList(); if (m.Count == 0) return; var mates = into == 0 ? new List<Element>() : rest.Where(x => x.Group == into).ToList(); int at;
            if (to != null) at = to.Kind == LayerRow.Back ? 0 : to.Items.Where(rest.Contains).Select(x => rest.IndexOf(x)).DefaultIfEmpty(rest.Count - 1).Max() + 1; else if (mates.Count > 0) at = top ? mates.Max(x => rest.IndexOf(x)) + 1 : mates.Min(x => rest.IndexOf(x)); else at = 0;
            // figura będąca samą maską należy do tego samego klocka co jej element
            var tied = rest.Where(x => Figure.Is(x) && (x.Does & Cutout.Only) > 0).Select(x => new { F = x, H = Cutout.Under(T, x) }).Where(x => x.H.Count > 0 && x.H.All(move.Contains)).ToList(); string name = mates.Select(x => x.Block).FirstOrDefault(x => x != "") ?? "";
            if (into != 0) foreach (var x in m) { x.Group = into; x.Block = name; } else foreach (var g in m.Where(x => x.Group != 0).GroupBy(x => x.Group).ToList()) if (rest.Any(x => x.Group == g.Key && !tied.Any(y => y.F == x))) foreach (var x in g) { x.Group = 0; x.Block = ""; }
            foreach (var x in tied) { x.F.Group = x.H[0].Group; x.F.Block = x.H[0].Block; } rest.InsertRange(at, m); T.Items.Clear(); T.Items.AddRange(rest); Tidy();
        }
        /// Figura z samym wypełnieniem po pierwszym użyciu jako maska przestaje być rysowana. Obrys zostaje, bo bywa ramką.
        void AsMask(Element e, Element f, char op) { bool first = Cutout.Under(T, f).Count == 0; Cutout.Put(T, e, f, op); if (first && (f.Does & Figure.Line) == 0) f.Does |= Cutout.Only; }
        void DropMask(LayerRow d, LayerSpot s)
        {
            if (s.On != null) { if (s.On.E == d.Host || s.On.E == d.E) return; Do(() => { Cutout.Take(d.Host, d.E.Key); Cutout.Put(T, s.On.E, d.E, d.Op); }); return; }
            var rows = layers.Rows; int first = rows.FindIndex(x => x.Kind == LayerRow.Item && x.E == d.Host) + 1, n = Cutout.Of(T, d.Host).Count; if (first > 0 && s.Gap >= first && s.Gap <= first + n && (s.Gap < first + n || s.Deep))
            {
                var l = Cutout.Of(T, d.Host); int from = l.FindIndex(u => u.Key == d.E.Key), to = s.Gap - first; if (to > from) to--; if (to == from) return; Do(() => { var u = l[from]; l.RemoveAt(from); l.Insert(to, u); d.Host.Masks = Cutout.Write(l); }); return;
            }
            LayerRow at = s.Gap < rows.Count ? rows[s.Gap] : null; if (at != null && at.Kind == LayerRow.Veil) return; Do(() => { Cutout.Take(d.Host, d.E.Key); if (Cutout.Under(T, d.E).Count == 0) d.E.Does &= ~Cutout.Only; MoveTo(new HashSet<Element> { d.E }, at != null && at.Depth > 0 ? at.E.Group : 0, at, false); });
        }
    }
}
