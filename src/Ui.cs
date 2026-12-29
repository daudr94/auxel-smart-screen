using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Auxel
{
    public static class Ui
    {
        public static float S = 1;
        public static int U(int v) { return (int)Math.Round(v * S); }
        public static readonly Color Bg = Hex(0x161922), Side = Hex(0x1B1F2A), Field = Hex(0x272C3A), Hover = Hex(0x343A4B), Line = Hex(0x2D3342),
            Ink = Hex(0xF6F1EA), Dim = Hex(0xA6ABBA), Acc = Hex(0xFFB994), AccInk = Hex(0x11131A), Good = Hex(0x7BD3A0), Bad = Hex(0xFF7D73);
        static Color Hex(int c) { return Color.FromArgb(255, Color.FromArgb(c)); }
        /// Trochę mniejsze pismo, gdy napis w danym języku jest dłuższy niż jego miejsce. Najwyżej o jedną szóstą.
        public static Font Snug(Graphics g, string s, float px, bool strong, float w) { var f = F(px, strong); if (string.IsNullOrEmpty(s) || w <= 0) return f; float need = Renderer.Measure(g, s, f); return need <= w ? f : F((float)Math.Max(Math.Ceiling(px * S * .82), Math.Floor(px * S * w / need)) / S, strong); }
        public static Font F(float px, bool strong = false) { return Fonts.Get(L.Cjk ? strong ? Fonts.Cjk + "|b" : Fonts.Cjk : strong ? "Barlow Bold" : "Barlow", (float)Math.Round(px * S)); }
        public static void Quality(Graphics g) { Auxel.Renderer.NeedLock(); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.Half; }
        public static void Text(Graphics g, string s, Font f, Color c, RectangleF r, StringAlignment h = StringAlignment.Near, bool wrap = false)
        {
            Auxel.Renderer.NeedLock();
            if (!wrap && Glyphs.Split(s, f) != null)
            {   // flagi, emoji i pismo, którego czcionka nie ma
                string q = Renderer.Fit(g, s, f, r.Width); float w = Renderer.Measure(g, q, f), x = h == StringAlignment.Near ? r.X : h == StringAlignment.Far ? r.Right - w : r.X + (r.Width - w) / 2;
                using (var b = new SolidBrush(c)) Renderer.Base(g, q, f, b, x, r.Y + r.Height / 2 + f.Size * .36f); return;
            }
            using (var fmt = new StringFormat(StringFormat.GenericTypographic) { Alignment = h, LineAlignment = wrap ? StringAlignment.Near : StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
            using (var b = new SolidBrush(c)) { if (!wrap) fmt.FormatFlags = (fmt.FormatFlags | StringFormatFlags.NoWrap | StringFormatFlags.NoClip) & ~StringFormatFlags.LineLimit; /* wysokie pismo (chińskie, japońskie) nie znika, gdy wiersz jest wyższy niż pole */ g.DrawString(s, f, b, r, fmt); }
        }
        public static void Box(Graphics g, RectangleF r, float rad, Color c) { using (var p = Renderer.Round(r, rad)) using (var b = new SolidBrush(c)) g.FillPath(b, p); }
        public static int TextW(string s, Font f) { lock (Auxel.Renderer.Gdi) using (var b = new Bitmap(1, 1)) using (var g = Graphics.FromImage(b)) return (int)Math.Ceiling(Renderer.Measure(g, s, f)); }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string a, string b);
        public static void DarkTitle(Form f) { f.HandleCreated += (s, e) => { try { int on = 1; DwmSetWindowAttribute(f.Handle, 20, ref on, 4); } catch { } }; }
        public static void DarkScroll(Control c) { c.HandleCreated += (s, e) => { try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); } catch { } }; }
    }

    public class Ctl : Control
    {
        protected bool Over, Down;
        public Ctl() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); BackColor = Ui.Side; TabStop = false; }
        // całe malowanie kontrolek pod tą samą blokadą co rysowanie ekranu
        protected override void WndProc(ref Message m) { if (m.Msg == 0x0F || m.Msg == 0x318) lock (Auxel.Renderer.Gdi) base.WndProc(ref m); else base.WndProc(ref m); }
        protected override void OnMouseEnter(EventArgs e) { Over = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { Over = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { Down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { Down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected void FocusRing(Graphics g, float rad) { if (Focused) using (var p = Renderer.Round(new RectangleF(1, 1, Width - 2, Height - 2), rad)) using (var q = new Pen(Ui.Ink, Ui.U(1) + .5f)) g.DrawPath(q, p); }
    }

    public class Lbl : Ctl
    {
        public Font Face; public Color Tint = Ui.Dim; public bool Wrap; public StringAlignment Al = StringAlignment.Near;
        readonly float size; readonly bool thick; bool own { get { return Face == made; } } readonly Font made;
        public Lbl(string t, float px = 14, bool strong = false) { Text = t; size = px; thick = strong; Face = made = Ui.F(px, strong); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
        public int Fit(int w) { lock (Auxel.Renderer.Gdi) using (var b = new Bitmap(1, 1)) using (var g = Graphics.FromImage(b)) return (int)Math.Ceiling(g.MeasureString(Text, Face, w, StringFormat.GenericTypographic).Height) + Ui.U(3); }
        protected override void OnPaint(PaintEventArgs e) { Ui.Quality(e.Graphics); Ui.Text(e.Graphics, Text, Wrap || !own ? Face : Ui.Snug(e.Graphics, Text, size, thick, Width), Tint, new RectangleF(0, 0, Width, Height), Al, Wrap); }
    }

    public class Btn : Ctl
    {
        public bool Primary, Quiet, Left, Arrow; public Color? Chip;
        public Btn(string t, Action a) { Text = t; SetStyle(ControlStyles.Selectable, true); TabStop = true; Cursor = Cursors.Hand; Height = Ui.U(32); Click += (s, e) => a(); AutoW(); }
        public void AutoW() { Width = Ui.TextW(Text, Ui.F(15)) + Ui.U(26); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) OnClick(e); base.OnKeyDown(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Ui.Quality(g); float rad = Ui.U(6);
            var c = Primary ? (Over ? ControlPaint.Light(Ui.Acc, .3f) : Ui.Acc) : Over && Enabled ? Ui.Hover : Quiet ? BackColor : Ui.Field;
            Ui.Box(g, new RectangleF(0, 0, Width, Height), rad, c);
            int pad = Ui.U(11), x = pad;
            if (Chip.HasValue)
            {
                var q = new RectangleF(pad, Height / 2f - Ui.U(9), Ui.U(18), Ui.U(18));
                Chips.Swatch(g, RectangleF.Inflate(q, 1, 1), Chip.Value, false);
                x += Ui.U(27);
            }
            var ink = !Enabled ? Color.FromArgb(110, Ui.Dim) : Primary ? Ui.AccInk : Ui.Ink;
            Ui.Text(g, Text, Ui.Snug(g, Text, 15, false, Left || Chip.HasValue ? Width - x - (Arrow ? Ui.U(24) : Ui.U(4)) : Width - (Arrow ? Ui.U(26) : Ui.U(8))), ink, new RectangleF(Left || Chip.HasValue ? x : 0, 0, Width - (Left || Chip.HasValue ? x + (Arrow ? Ui.U(24) : Ui.U(4)) : 0), Height), Left || Chip.HasValue ? StringAlignment.Near : StringAlignment.Center);
            if (Arrow) using (var p = new Pen(Ui.Dim, Ui.U(1) + .5f)) { float ax = Width - Ui.U(17), ay = Height / 2f - Ui.U(2), d = Ui.U(4); g.DrawLines(p, new[] { new PointF(ax - d, ay), new PointF(ax, ay + d), new PointF(ax + d, ay) }); }
            FocusRing(g, rad);
        }
    }

    public class Toggle : Ctl
    {
        public bool On; public Action<bool> Changed;
        public Toggle(string t, bool on, Action<bool> a) { Text = t; On = on; Changed = a; Height = Ui.U(30); Cursor = Cursors.Hand; SetStyle(ControlStyles.Selectable, true); TabStop = true; }
        protected override void OnClick(EventArgs e) { On = !On; Invalidate(); Changed(On); base.OnClick(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) OnClick(e); base.OnKeyDown(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Ui.Quality(g); int w = Ui.U(36), h = Ui.U(20); float y = (Height - h) / 2f;
            Ui.Text(g, Text, Ui.Snug(g, Text, 15, false, Width - w - Ui.U(8)), Ui.Ink, new RectangleF(0, 0, Width - w - Ui.U(8), Height));
            Ui.Box(g, new RectangleF(Width - w - 1, y, w, h), h / 2f, On ? Ui.Acc : Ui.Hover);
            float d = h - Ui.U(6); using (var b = new SolidBrush(On ? Ui.AccInk : Ui.Ink)) g.FillEllipse(b, On ? Width - 1 - Ui.U(3) - d : Width - w - 1 + Ui.U(3), y + Ui.U(3), d, d);
            FocusRing(g, Ui.U(4));
        }
    }

    public class Slider : Ctl
    {
        public int Min, Max, Value; public bool Middle; public Action<int> Changed, Done; // Middle: wypełnienie idzie od środka
        public Slider(int min, int max, int v, Action<int> a) { Min = min; Max = max; Value = v; Changed = a; Height = Ui.U(26); SetStyle(ControlStyles.Selectable, true); TabStop = true; Cursor = Cursors.Hand; }
        float R { get { return Ui.U(8); } }
        void From(int x) { Put((int)Math.Round(Min + (Max - Min) * Math.Max(0, Math.Min(1, (x - R) / (Width - 2 * R))))); }
        public void Show(int v) { Value = Math.Max(Min, Math.Min(Max, v)); Invalidate(); }
        void Put(int v) { v = Math.Max(Min, Math.Min(Max, v)); if (v == Value) return; Value = v; Invalidate(); Changed(v); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); From(e.X); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (Down) From(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (Done != null) Done(Value); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Left) Put(Value - 1); if (e.KeyCode == Keys.Right) Put(Value + 1); if (Done != null) Done(Value); base.OnKeyDown(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Ui.Quality(g); float k = Max > Min ? (Value - Min) / (float)(Max - Min) : 0, x = R + (Width - 2 * R) * k, t = Ui.U(4), y = Height / 2f;
            Ui.Box(g, new RectangleF(R, y - t / 2, Width - 2 * R, t), t / 2, Ui.Hover);
            if (Middle) { float m = Width / 2f; if (Math.Abs(x - m) > 1) Ui.Box(g, new RectangleF(Math.Min(x, m), y - t / 2, Math.Abs(x - m), t), t / 2, Ui.Acc); using (var b = new SolidBrush(Ui.Dim)) g.FillRectangle(b, m - 1, y - t * 1.5f, 2, t * 3); }
            else if (x > R + 1) Ui.Box(g, new RectangleF(R, y - t / 2, x - R, t), t / 2, Ui.Acc);
            using (var b = new SolidBrush(Ui.Ink)) g.FillEllipse(b, x - R + 1, y - R + 1, 2 * R - 2, 2 * R - 2);
            if (Focused) using (var p = new Pen(Ui.Acc, 2)) g.DrawEllipse(p, x - R + 1, y - R + 1, 2 * R - 2, 2 * R - 2);
        }
    }

    /// Pole tekstowe w ciemnej ramce.
    public class Field : Ctl
    {
        public readonly TextBox Box = new TextBox();
        public bool Tall; /* kilka wierszy */ public bool All; /* pierwsze kliknięcie zaznacza całość */ public Action<string> Changed; bool quiet;
        public Field(string v, Action<string> a)
        {
            Changed = a; Height = Ui.U(32); Box.BorderStyle = BorderStyle.None; Box.BackColor = Ui.Field; Box.ForeColor = Ui.Ink;
            Box.Font = new Font("Segoe UI", Math.Max(8, 14 * Ui.S), GraphicsUnit.Pixel); Box.Text = v; Controls.Add(Box);
            Box.TextChanged += (s, e) => { if (!quiet && Changed != null) Changed(Box.Text); };
            Click += (s, e) => Box.Focus(); Cursor = Cursors.IBeam; bool came = false; Box.Enter += (s, e) => came = MouseButtons != MouseButtons.None; Box.MouseUp += (s, e) => { if (came && All && Box.SelectionLength == 0) Box.SelectAll(); came = false; };
        }
        public void Put(string v) { if (Box.Text == v) return; quiet = true; Box.Text = v; quiet = false; }
        protected override void OnLayout(LayoutEventArgs e) { base.OnLayout(e); if (Tall) { if (!Box.Multiline) { quiet = true; Box.Multiline = Box.AcceptsReturn = Box.WordWrap = true; quiet = false; } Box.SetBounds(Ui.U(9), Ui.U(6), Width - Ui.U(18), Height - Ui.U(12)); return; } Box.SetBounds(Ui.U(9), (Height - Box.PreferredHeight) / 2, Width - Ui.U(18), Box.PreferredHeight); }
        protected override void OnPaint(PaintEventArgs e) { Ui.Quality(e.Graphics); Ui.Box(e.Graphics, new RectangleF(0, 0, Width, Height), Ui.U(6), Ui.Field); }
    }

    /// Liczba: wpisywanie, strzałki, kółko myszy.
    public class NumField : Field
    {
        readonly string label; int min, max; Action<int> act; int val; public bool After; /* jednostka za liczbą */ public Action<int> Act { set { act = value; } }
        public NumField(string lab, int v, int mn, int mx, Action<int> a) : base(v.ToString(), null)
        {
            All = true; label = lab; min = mn; max = mx; act = a; val = v; Box.TextAlign = HorizontalAlignment.Right;
            Changed = s => { int x; if (int.TryParse(s, out x) && x >= min && x <= max && x != val) { val = x; if (act != null) act(x); } };
            Box.KeyDown += (s, e) => { if (e.KeyCode == Keys.Up) Step(1, e); if (e.KeyCode == Keys.Down) Step(-1, e); };
            Box.LostFocus += (s, e) => Put(val.ToString());
        }
        void Step(int d, KeyEventArgs e) { e.Handled = true; Show(Math.Max(min, Math.Min(max, val + (e.Shift ? 10 * d : d))), true); }
        public void Show(int v, bool fire = false) { if (v == val && !fire) { return; } bool ch = v != val; val = v; Put(v.ToString()); if (fire && ch && act != null) act(v); }
        protected override void OnLayout(LayoutEventArgs e) { base.OnLayout(e); int l = Ui.TextW(label ?? "", Ui.F(14)) + Ui.U(16); if (After) { l = string.IsNullOrEmpty(label) ? 0 : l - Ui.U(8); Box.SetBounds(Ui.U(6), Box.Top, Math.Max(10, Width - Ui.U(14) - l), Box.Height); return; } Box.SetBounds(l, Box.Top, Math.Max(10, Width - l - Ui.U(9)), Box.Height); }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); if (After) Ui.Text(e.Graphics, label, Ui.F(14), Ui.Dim, new RectangleF(0, 0, Width - Ui.U(8), Height), StringAlignment.Far); else Ui.Text(e.Graphics, label, Ui.F(14), Ui.Dim, new RectangleF(Ui.U(9), 0, Width, Height)); }
    }

    public class DarkMenu : ContextMenuStrip
    {
        class Table : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Ui.Field; } }
            public override Color ImageMarginGradientBegin { get { return Ui.Field; } }
            public override Color ImageMarginGradientMiddle { get { return Ui.Field; } }
            public override Color ImageMarginGradientEnd { get { return Ui.Field; } }
            public override Color MenuBorder { get { return Ui.Hover; } }
            public override Color MenuItemBorder { get { return Ui.Hover; } }
            public override Color MenuItemSelected { get { return Ui.Hover; } }
            public override Color SeparatorDark { get { return Ui.Hover; } }
            public override Color SeparatorLight { get { return Ui.Hover; } }
            public override Color CheckBackground { get { return Ui.Hover; } }
            public override Color CheckSelectedBackground { get { return Ui.Hover; } }
        }
        class Rend : ToolStripProfessionalRenderer
        {
            public Rend() : base(new Table()) { RoundedEdges = false; }
            protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { using (var b = new SolidBrush(Ui.Field)) e.Graphics.FillRectangle(b, e.AffectedBounds); }
            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                if (string.IsNullOrEmpty(e.Text)) return; // Windows woła to osobno dla (pustego) skrótu klawiszowego
                if (char.IsSurrogate(e.Text, 0))
                {
                    var st = e.Graphics.Save();
                    try { lock (Auxel.Renderer.Gdi) { Ui.Quality(e.Graphics); Ui.Text(e.Graphics, e.Text, Ui.F(15), Ui.Ink, new RectangleF(e.TextRectangle.X, 0, e.Item.Width - e.TextRectangle.X, e.Item.Height)); } }
                    finally { e.Graphics.Restore(st); }
                    return;
                } // języki z flagami
                e.TextColor = e.Item.Enabled ? Ui.Ink : Ui.Dim; base.OnRenderItemText(e); }
            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = Ui.Dim; base.OnRenderArrow(e); }
        }
        public DarkMenu() { Renderer = new Rend(); ShowImageMargin = false; ShowCheckMargin = true; Font = new Font("Segoe UI", Math.Max(8, 14 * Ui.S), GraphicsUnit.Pixel); }
        public ToolStripMenuItem Item(string t, Action a, bool check = false, ToolStripMenuItem parent = null)
        {
            var i = new ToolStripMenuItem(t) { Checked = check }; if (a != null) i.Click += (s, e) => a();
            if (parent == null) Items.Add(i); else { parent.DropDownItems.Add(i); parent.DropDown.Renderer = Renderer; var m = parent.DropDown as ToolStripDropDownMenu; if (m != null) { m.ShowImageMargin = false; m.ShowCheckMargin = true; } }
            return i;
        }
        public void Under(Control c) { Show(c, new Point(0, c.Height + 2)); }
    }

    public class ThemeCard : Ctl
    {
        public readonly Theme Theme; public bool Active; public string Mark = ""; Bitmap thumb;
        public ThemeCard(Theme t, int w) { Theme = t; Width = w; Height = w * 2 / 3 + Ui.U(30); Cursor = Cursors.Hand; string p = Print(); Tuple<string, Bitmap> had; if (Kept.TryGetValue(Theme.Id ?? "", out had) && had.Item1 == p) thumb = had.Item2; else Redraw(); }
        /// Miniatury z ostatniego rysowania, po jednej na motyw. Przebudowa listy nie rysuje niezmienionych od nowa.
        static readonly Dictionary<string, Tuple<string, Bitmap>> Kept = new Dictionary<string, Tuple<string, Bitmap>>();
        static readonly System.Xml.Serialization.XmlSerializer Ser = new System.Xml.Serialization.XmlSerializer(typeof(Theme));
        string Print() { using (var s = new System.IO.StringWriter()) { Ser.Serialize(s, Theme); return Width + L.Code + s.ToString().GetHashCode(); } }
        public void Redraw()
        {
            lock (Auxel.Renderer.Gdi) Make();
            Invalidate();
        }
        /// Zasłania rogi, których na okrągłym ekranie nie widać.
        public static void Bezel(Graphics g, Theme t, RectangleF r, Color c)
        {
            if (!Screens.Round || t.Width != t.Height) return; using (var p = new System.Drawing.Drawing2D.GraphicsPath()) using (var b = new SolidBrush(c)) { g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; p.AddRectangle(RectangleF.Inflate(r, 1, 1)); p.AddEllipse(r); g.FillPath(b, p); }
        }
        void Make()
        {
            var b = new Bitmap(Theme.Width, Theme.Height);
            using (var r = new Renderer { Still = true }) using (var g = Graphics.FromImage(b)) r.Draw(g, Theme, MainForm.Demo);
            int h = Width * 2 / 3 - Ui.U(8), w = h * Theme.Width / Theme.Height; if (w > Width - Ui.U(8)) { w = Width - Ui.U(8); h = Math.Max(1, w * Theme.Height / Theme.Width); }
            var n = new Bitmap(w, h);
            lock (Renderer.Gdi) using (var g = Graphics.FromImage(n)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(b, new Rectangle(0, 0, w, h)); Bezel(g, Theme, new RectangleF(0, 0, w, h), Ui.Field); }
            b.Dispose(); Tuple<string, Bitmap> old; if (Kept.TryGetValue(Theme.Id ?? "", out old)) old.Item2.Dispose(); thumb = n; Kept[Theme.Id ?? ""] = Tuple.Create(Print(), n);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Ui.Quality(g); int ph = Width * 2 / 3;
            Ui.Box(g, new RectangleF(0, 0, Width, ph), Ui.U(7), Active ? Ui.Acc : Over ? Ui.Hover : Ui.Field);
            if (thumb != null) g.DrawImage(thumb, (Width - thumb.Width) / 2, (ph - thumb.Height) / 2, thumb.Width, thumb.Height);
            float mw = 0; if (Mark != "") { mw = Math.Min(Width * .6f, Renderer.Measure(g, Mark, Ui.F(13)) + Ui.U(4)); Ui.Text(g, Mark, Ui.F(13), Ui.Good, new RectangleF(Width - mw, ph + Ui.U(1), mw, Ui.U(24)), StringAlignment.Far); }
            string name = mw > 0 ? Renderer.Fit(g, Theme.Title, Ui.F(15, Active), Width - Ui.U(8) - mw) : Theme.Title; Ui.Text(g, name, Ui.F(15, Active), Active ? Ui.Ink : Ui.Dim, new RectangleF(Ui.U(2), ph + Ui.U(1), Width - Ui.U(4) - mw, Ui.U(24)));
        }
    }
}
