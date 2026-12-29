using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Auxel
{
    /// Podgląd ekranu, na którym elementy przesuwa się i skaluje myszą.
    public partial class Canvas : Ctl
    {
        public Theme Theme; public DataView Data;
        /// Zaznaczone elementy. Sel to jedyny zaznaczony element (null, gdy żaden albo kilka); przypisanie zaznacza całą jego grupę.
        public readonly List<Element> Sels = new List<Element>();
        public Element Sel { get { return Sels.Count == 1 ? Sels[0] : null; } set { Sels.Clear(); if (value != null) Sels.AddRange(Family(value)); } }
        public Action Picked, Before, Moved, Commit; public Action<Point> Context;
        const int Slide = 10, Band = 20;
        readonly Renderer rend = new Renderer { Editing = true }; Bitmap frame; int mode = -1; Point start, last; Rectangle orig; bool moved, scaled, altHeld;
        // ---------- punkty figury ----------

        List<Element> hint; public void Hint(List<Element> l) { if (l == null && hint == null) return; hint = l; Invalidate(); }
        Element pointed; const int Knot = 30; List<Peg> held; int added; public int Node = -1, Side = -1; PointF? ghost;
        /// Edycja punktów zaznaczonej figury. Kończy się sama, gdy zaznaczenie się zmieni.
        public bool Points { get { return pointed != null && pointed == Sel && Figure.Is(pointed); } set { pointed = value && Figure.Is(Sel) ? Sel : null; if (pointed != null) Bake(pointed); Node = Side = -1; ghost = null; } }
        PointF Scr(Peg d) { return new PointF(O.X + (float)d.X * Z, O.Y + (float)d.Y * Z); }
        static Peg Half(List<Peg> l, int i) { var a = l[i]; var b = l[(i + 1) % l.Count]; return new Peg((a.X + b.X) / 2, (a.Y + b.Y) / 2); }
        static bool Near(PointF a, Point b, float d) { return (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) <= d * d; }
        /// Numer punktu albo, po punktach, numer krawędzi z plusem; -1 = nic.
        int KnotAt(Point p)
        {
            var l = Figure.Out(Sel); int best = -1; float d = Ui.U(9); for (int i = 0; i < l.Count; i++) if (Near(Scr(l[i]), p, d)) { best = i; if (i == Node) break; } if (best >= 0) return best;
            if (l.Count < Figure.Most) for (int i = 0; i < l.Count; i++) if (Wide(l, i) && Near(Scr(Half(l, i)), p, Ui.U(8))) return l.Count + i; return -1;
        }
        bool Wide(List<Peg> l, int i) { var a = Scr(l[i]); var b = Scr(l[(i + 1) % l.Count]); return Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) > Ui.U(34); }
        /// Bok pod kursorem i miejsce na nim (0..1); -1 = kursor nie jest nad krawędzią.
        int SideAt(Point p, out double t)
        {
            var l = Figure.Out(Sel); int best = -1; double d = Ui.U(7); t = 0;
            for (int i = 0; i < l.Count; i++)
            {
                var a = Scr(l[i]); var b = Scr(l[(i + 1) % l.Count]); double x = b.X - a.X, y = b.Y - a.Y, s = x * x + y * y; if (s < 1) continue; double u = Math.Max(0, Math.Min(1, ((p.X - a.X) * x + (p.Y - a.Y) * y) / s)), q = Math.Sqrt(Math.Pow(a.X + u * x - p.X, 2) + Math.Pow(a.Y + u * y - p.Y, 2)); if (q < d) { d = q; best = i; t = u; }
            }
            return best;
        }
        /// Dodaje punkt na boku: w części t jego długości, 0,5 = w połowie. Zaznacza nowy punkt albo zostawia zaznaczoną pierwszą połowę boku.
        public void Cut(int side, double t, bool keep)
        {
            if (!Points) return; var l = Figure.Out(Sel); if (side < 0 || side >= l.Count || l.Count >= Figure.Most) return; Before(); Figure.Split(l, side, t); Figure.Put(Sel, l); Side = keep ? side : -1; Node = keep ? -1 : side + 1; added = Environment.TickCount; ghost = null; Moved(); Commit(); Picked(); Invalidate();
        }
        void Hover(Point p)
        {
            PointF? n = null; double t; if (mode < 0 && KnotAt(p) < 0) { int i = SideAt(p, out t); var l = Figure.Out(Sel); if (i >= 0 && l.Count < Figure.Most) { var a = Scr(l[i]); var b = Scr(l[(i + 1) % l.Count]); n = new PointF((float)(a.X + (b.X - a.X) * t), (float)(a.Y + (b.Y - a.Y) * t)); } }
            if (n != ghost) { ghost = n; Invalidate(); }
        }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (ghost != null) { ghost = null; Invalidate(); } }

        void DrawKnots(Graphics g)
        {
            var l = Figure.Out(Sel); var q = l.Select(Scr).ToArray(); g.SmoothingMode = SmoothingMode.AntiAlias; using (var p = new Pen(Color.FromArgb(170, 0, 0, 0), 3)) g.DrawPolygon(p, q); using (var p = new Pen(Ui.Acc, 1.2f) { DashStyle = DashStyle.Dash }) g.DrawPolygon(p, q);
            if (Side >= 0 && Side < q.Length) using (var p = new Pen(Ui.Field, Ui.U(8))) using (var p2 = new Pen(Color.White, Ui.U(4))) { var b = q[(Side + 1) % q.Length]; g.DrawLine(p, q[Side], b); g.DrawLine(p2, q[Side], b); }
            if (ghost != null && mode < 0) { var m = ghost.Value; float d = Ui.U(5); using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, m.X - d, m.Y - d, 2 * d, 2 * d); using (var p = new Pen(Ui.Field, Ui.U(2))) g.DrawEllipse(p, m.X - d, m.Y - d, 2 * d, 2 * d); }
            if (l.Count < Figure.Most && mode != Knot) for (int i = 0; i < l.Count; i++) if (Wide(l, i))
            {
                var m = Scr(Half(l, i)); float d = Ui.U(6), s = Ui.U(3); using (var b = new SolidBrush(Color.FromArgb(225, Ui.Field))) g.FillEllipse(b, m.X - d, m.Y - d, 2 * d, 2 * d); using (var p = new Pen(Ui.Acc, 1.5f)) { g.DrawEllipse(p, m.X - d, m.Y - d, 2 * d, 2 * d); g.DrawLine(p, m.X - s, m.Y, m.X + s, m.Y); g.DrawLine(p, m.X, m.Y - s, m.X, m.Y + s); }
            }
            for (int i = 0; i < q.Length; i++)
            {   // kwadrat = ostry róg, kółko = okrągły
                float d = Ui.U(i == Node ? 7 : 5); var box = new RectangleF(q[i].X - d, q[i].Y - d, 2 * d, 2 * d); using (var b = new SolidBrush(i == Node ? Ui.Acc : Color.White)) using (var p = new Pen(i == Node ? Color.White : Ui.Acc, 2)) if (l[i].Round > 0) { g.FillEllipse(b, box); g.DrawEllipse(p, box.X, box.Y, box.Width, box.Height); } else { g.FillRectangle(b, box); g.DrawRectangle(p, box.X, box.Y, box.Width, box.Height); }
            }
        }
        /// Kliknięcie w trybie punktów; false = nie trafiło w żaden.
        bool KnotDown(MouseEventArgs e)
        {
            int k = KnotAt(e.Location); if (k < 0) return SideDown(e); Side = -1; ghost = null; var l = Figure.Out(Sel); if (e.Button == MouseButtons.Right) { if (k < l.Count) { Node = k; Picked(); Invalidate(); DropNode(); } return true; } if (e.Button != MouseButtons.Left) return true;
            if (k >= l.Count) { int i = k - l.Count; Before(); Figure.Split(l, i, .5); Figure.Put(Sel, l); Node = i + 1; added = Environment.TickCount; Moved(); moved = true; }
            else
            {
                bool twice = e.Clicks == 2 && Node == k && Environment.TickCount - added > 700; /* trzecie kliknięcie po dodaniu punktu niczego nie zaokrągla */ Node = k; moved = false; if (twice) { Before(); var d = l[k]; d.Round = d.Round > 0 ? 0 : 60; l[k] = d; Figure.Put(Sel, l); Moved(); Commit(); Picked(); Invalidate(); return true; }
            }
            held = Figure.Out(Sel); start = last = e.Location; mode = Knot; Picked(); Invalidate(); return true;
        }
        /// Bok: klik zaznacza, dwuklik dodaje punkt w tym miejscu, przeciągnięcie przesuwa cały bok, prawy przycisk pokazuje menu.
        bool SideDown(MouseEventArgs e)
        {
            double t; int i = SideAt(e.Location, out t); if (i < 0) return false; if (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right) return true; bool twice = e.Clicks == 2 && Side == i && e.Button == MouseButtons.Left; if (twice) { Cut(i, t, false); return true; }
            Side = i; Node = -1; ghost = null; moved = false; if (e.Button == MouseButtons.Left) { held = Figure.Out(Sel); start = last = e.Location; mode = Knot; }
            Picked(); Invalidate(); if (e.Button == MouseButtons.Right && Figure.Out(Sel).Count < Figure.Most) { var m = new DarkMenu(); m.Item(L.T("Dodaj punkt w tym miejscu"), () => Cut(i, t, false)); m.Item(L.T("Podziel bok na pół"), () => Cut(i, .5, true)); m.Show(this, e.Location); }
            return true;
        }
        /// Przesuwa zaznaczony bok, nie wychodząc poza ekran.
        void Shift(List<Peg> l, double dx, double dy)
        {
            int j = (Side + 1) % l.Count; Peg a = l[Side], b = l[j]; dx = Math.Max(-Math.Min(a.X, b.X), Math.Min(Theme.Width - Math.Max(a.X, b.X), dx)); dy = Math.Max(-Math.Min(a.Y, b.Y), Math.Min(Theme.Height - Math.Max(a.Y, b.Y), dy)); a.X += dx; b.X += dx; a.Y += dy; b.Y += dy; l[Side] = a; l[j] = b; Figure.Put(Sel, l); Moved(); Invalidate();
        }
        void KnotMove()
        {
            if (Side >= 0)
            {
                if (!moved && Math.Abs(last.X - start.X) + Math.Abs(last.Y - start.Y) < Ui.U(4)) return; if (!moved) { moved = true; Before(); }
                Shift(held.ToList(), Math.Round((last.X - start.X) / Z), Math.Round((last.Y - start.Y) / Z)); return;
            }
            if (!moved) { moved = true; Before(); } var l = held.ToList(); var d = l[Node]; double x = d.X + (last.X - start.X) / Z, y = d.Y + (last.Y - start.Y) / Z; gx.Clear(); gy.Clear();
            if ((ModifierKeys & Keys.Control) == 0)
            {   // równo z sąsiednimi punktami, a potem z innymi elementami
                Peg a = l[(Node + l.Count - 1) % l.Count], b = l[(Node + 1) % l.Count]; x = Math.Round(x); y = Math.Round(y); var ex = Edges(false); var ey = Edges(true); ex.InsertRange(0, new[] { (int)Math.Round(a.X), (int)Math.Round(b.X) }); ey.InsertRange(0, new[] { (int)Math.Round(a.Y), (int)Math.Round(b.Y) }); x += Snap(ex, gx, (int)x); y += Snap(ey, gy, (int)y);
            }
            d.X = Math.Max(0, Math.Min(Theme.Width, x)); d.Y = Math.Max(0, Math.Min(Theme.Height, y)); l[Node] = d; Figure.Put(Sel, l); Moved(); Invalidate();
        }
        /// Usuwa zaznaczony punkt; false = nie ma czego, więc Delete usuwa cały element.
        public bool DropNode()
        {
            if (!Points || Node < 0) return Points && Side >= 0; var l = Figure.Out(Sel); if (Node >= l.Count || l.Count <= 3) return true; Before(); l.RemoveAt(Node); Node = -1; Figure.Put(Sel, l); Moved(); Commit(); Picked(); Invalidate(); return true;
        }
        public bool NudgeNode(Keys k)
        {
            if (!Points || Node < 0 && Side < 0) return false; var q = k & ~Keys.Shift; double s = (k & Keys.Shift) != 0 ? 10 : 1, dx = q == Keys.Left ? -s : q == Keys.Right ? s : 0, dy = q == Keys.Up ? -s : q == Keys.Down ? s : 0; if (dx == 0 && dy == 0) return false;
            var l = Figure.Out(Sel); if (Side >= 0) { if (Side >= l.Count) return false; Before(); Shift(l, dx, dy); Commit(); return true; } if (Node >= l.Count) return false; Before(); var d = l[Node]; d.X = Math.Max(0, Math.Min(Theme.Width, d.X + dx)); d.Y = Math.Max(0, Math.Min(Theme.Height, d.Y + dy)); l[Node] = d; Figure.Put(Sel, l); Moved(); Commit(); Invalidate(); return true;
        }

        List<Element> from = new List<Element>(); List<Element> bandKeep = new List<Element>(); Rectangle band;
        readonly List<int> gx = new List<int>(), gy = new List<int>();
        public Canvas() { BackColor = Ui.Bg; SetStyle(ControlStyles.Selectable, true); TabStop = true; }
        public void PlayIn() { rend.Play2(Theme); Invalidate(); }
        public int NextMs { get { return rend.NextMs; } }
        protected override void Dispose(bool d) { if (d) { rend.Dispose(); if (frame != null) frame.Dispose(); } base.Dispose(d); }

        float Z { get { return Math.Max(.2f, Math.Min((Width - Ui.U(56)) / (float)Theme.Width, (Height - Ui.U(44)) / (float)Theme.Height)) * zoom; } }
        PointF O { get { return new PointF((float)Math.Round((Width - Theme.Width * Z) / 2 + pan.X), (float)Math.Round((Height - Theme.Height * Z) / 2 + pan.Y)); } }
        RectangleF Scr(Rectangle r) { return new RectangleF(O.X + r.X * Z, O.Y + r.Y * Z, r.Width * Z, r.Height * Z); }
        Point Pt(Point p) { return new Point((int)Math.Floor((p.X - O.X) / Z), (int)Math.Floor((p.Y - O.Y) / Z)); }

        public List<Element> Family(Element x) { return x.Group == 0 ? new List<Element> { x } : Theme.Items.Where(i => i.Group == x.Group).ToList(); }
        public Rectangle Bounds2 { get { return Around(Sels); } }
        static Rectangle Around(List<Element> l) { var r = l[0].Rect; foreach (var i in l) r = Rectangle.Union(r, i.Rect); return r; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; if (Theme == null) return;
            if (frame == null || frame.Width != Theme.Width || frame.Height != Theme.Height) { if (frame != null) frame.Dispose(); frame = new Bitmap(Theme.Width, Theme.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); }
            using (var f = Graphics.FromImage(frame)) rend.Draw(f, Theme, Data);
            Ui.Quality(g); var r = Scr(new Rectangle(0, 0, Theme.Width, Theme.Height)); float m = Ui.U(9);
            Ui.Box(g, new RectangleF(r.X - m, r.Y - m, r.Width + 2 * m, r.Height + 2 * m), Ui.U(9), Color.FromArgb(9, 10, 11));
            g.InterpolationMode = zoom > 2.5f ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic; g.DrawImage(frame, r); ThemeCard.Bezel(g, Theme, r, Color.FromArgb(225, Ui.Hover)); if (pen != null) { DrawPen(g); return; }
            DrawAids(g); if (gx.Count + gy.Count > 0)
                using (var p = new Pen(Ui.Acc, 1)) { foreach (int x in gx) g.DrawLine(p, O.X + x * Z, r.Y, O.X + x * Z, r.Bottom); foreach (int y in gy) g.DrawLine(p, r.X, O.Y + y * Z, r.Right, O.Y + y * Z); }
            if (mode == Band && moved)
            {
                var q = new RectangleF(band.X, band.Y, band.Width, band.Height);
                using (var b = new SolidBrush(Color.FromArgb(36, Ui.Acc))) g.FillRectangle(b, q); using (var p = new Pen(Ui.Acc, 1)) g.DrawRectangle(p, q.X, q.Y, q.Width, q.Height);
            }
            if (hint != null) using (var p = new Pen(Color.FromArgb(230, Ui.Ink), 1.5f) { DashStyle = DashStyle.Dash }) foreach (var i in hint) if (Theme.Items.Contains(i)) { var q = Scr(Tilt.Box(i)); g.DrawRectangle(p, q.X, q.Y, q.Width, q.Height); }
            if (Sels.Count == 0) return; if (Points) { DrawKnots(g); return; }
            bool tilted = Sel != null && Sel.Angle != 0; var keep = g.Save(); if (tilted) { var mt = Scr(new Peg(Sel.X + Sel.W / 2.0, Sel.Y + Sel.H / 2.0)); g.TranslateTransform(mt.X, mt.Y); g.RotateTransform(Sel.Angle); g.TranslateTransform(-mt.X, -mt.Y); }
            g.SmoothingMode = tilted ? SmoothingMode.AntiAlias : SmoothingMode.None;
            if (Sels.Count > 1 && !(Sels[0].Group != 0 && Sels.All(i => i.Group == Sels[0].Group))) foreach (var i in Sels) { var q = Scr(Tilt.Box(i)); using (var p = new Pen(Color.FromArgb(150, 0, 0, 0), 3)) g.DrawRectangle(p, q.X, q.Y, q.Width, q.Height); using (var p = new Pen(Color.FromArgb(190, Ui.Acc), 1)) g.DrawRectangle(p, q.X, q.Y, q.Width, q.Height); }
            var s = Scr(Bounds2);
            using (var p = new Pen(Color.FromArgb(200, 0, 0, 0), 3)) g.DrawRectangle(p, s.X, s.Y, s.Width, s.Height);
            using (var p = new Pen(Ui.Acc, Cropping ? 4 : 1.5f)) { if (Sels.Count > 1) p.DashStyle = DashStyle.Dash; g.DrawRectangle(p, s.X, s.Y, s.Width, s.Height); }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Cropping) { g.Restore(keep); return; }
            foreach (var h in Handles(s)) if (h.Width > 0) { using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, h); using (var p = new Pen(Ui.Acc, 2)) g.DrawEllipse(p, h.X, h.Y, h.Width, h.Height); }
            { float d = Ui.U(6), x = s.X + s.Width / 2, y = s.Y - Ui.U(20); using (var p = new Pen(Ui.Acc, 1.5f)) g.DrawLine(p, x, s.Y, x, y); using (var b = new SolidBrush(Ui.Acc)) g.FillEllipse(b, x - d, y - d, 2 * d, 2 * d); using (var p = new Pen(Ui.AccInk, 1.5f)) g.DrawArc(p, x - d / 2, y - d / 2, d, d, 30, 270); }
            g.Restore(keep);
        }
        static RectangleF[] Handles(RectangleF s)
        {   // 0 lewy górny, 1 prawy górny, 2 prawy dolny, 3 lewy dolny, 4 prawy bok, 5 dół, 6 lewy bok, 7 góra
            float d = Ui.U(10); Func<float, float, RectangleF> H = (x, y) => new RectangleF(x - d / 2, y - d / 2, d, d);
            return new[] { H(s.X, s.Y), H(s.Right, s.Y), H(s.Right, s.Bottom), H(s.X, s.Bottom), H(s.Right, s.Y + s.Height / 2), H(s.X + s.Width / 2, s.Bottom), s.Height < Ui.U(34) ? RectangleF.Empty : H(s.X, s.Y + s.Height / 2), s.Width < Ui.U(34) ? RectangleF.Empty : H(s.X + s.Width / 2, s.Y) };
        }
        int HandleAt(Point p)
        {
            if (Sels.Count == 0 || Points || Cropping) return -1; if (Near(TurnAt(), p, Ui.U(9))) return Turn; var h = Handles(Scr(Bounds2)); float pad = Ui.U(3); PointF at = p; if (Sel != null && Sel.Angle != 0) at = Tilt.Spin(p, Scr(new Peg(Sel.X + Sel.W / 2.0, Sel.Y + Sel.H / 2.0)), -Sel.Angle);
            for (int i = 0; i < h.Length; i++) if (h[i].Width > 0 && RectangleF.Inflate(h[i], pad, pad).Contains(at)) return i;
            return -1;
        }
        Element At(Point p)
        {
            var q = new PointF((p.X - O.X) / Z, (p.Y - O.Y) / Z);
            for (int i = Theme.Items.Count - 1; i >= 0; i--)
            {
                if (Theme.Items[i].Locked) continue; var x = Theme.Items[i]; if (Tilt.Holds(x, q, x.H < 10 ? 5 : 0)) return x;
            }
            return null;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e); Focus(); if (mode >= 0) return; /* drugi przycisk w trakcie przeciągania */ if (e.Button == MouseButtons.Middle || space && e.Button == MouseButtons.Left) { start = last = e.Location; panFrom = pan; mode = Pan; Cursor = Cursors.SizeAll; return; } if (pen != null) { PenDown(e); return; } if (Cropping) { if (e.Button == MouseButtons.Left && Tilt.Holds(cropped, new PointF((e.X - O.X) / Z, (e.Y - O.Y) / Z), 0)) { CropDown(e); return; } Cropping = false; } if (Points) { if (KnotDown(e)) return; Node = Side = -1; }
            bool add = (ModifierKeys & (Keys.Control | Keys.Shift)) != 0 && e.Button == MouseButtons.Left;
            int h = e.Button == MouseButtons.Left && !add ? HandleAt(e.Location) : -1; Element hit = null;
            if (h < 0)
            {
                hit = At(e.Location);
                if (add)
                {   // Ctrl lub Shift dokłada element (z całą grupą) do zaznaczenia albo go z niego zdejmuje
                    if (hit != null) { var f = Family(hit); if (f.All(Sels.Contains)) Sels.RemoveAll(f.Contains); else Sels.AddRange(f.Where(x => !Sels.Contains(x))); Picked(); Invalidate(); return; }
                }
                else if (e.Clicks == 2 && hit != null && e.Button == MouseButtons.Left && Figure.Is(hit) && (hit.Group == 0 || Sel == hit) && !Points) { Sels.Clear(); Sels.Add(hit); Points = true; Picked(); Invalidate(); return; } // dwuklik w figurę: punkty
                else if (e.Clicks == 2 && e.Button == MouseButtons.Left && hit != null && hit.Kind == Kind.Text && (hit.Group == 0 || Sel == hit) && Retext != null) { Sels.Clear(); Sels.Add(hit); Picked(); Invalidate(); EditText(hit); return; } // dwuklik w napis: poprawianie tekstu
                else if (e.Clicks == 2 && CanCrop(hit) && e.Button == MouseButtons.Left && (hit.Group == 0 || Sel == hit)) { Sels.Clear(); Sels.Add(hit); Cropping = true; return; } // dwuklik w obraz: kadrowanie
                else if (e.Clicks == 2 && hit != null && e.Button == MouseButtons.Left && hit.Masks != "" && (hit.Group == 0 || Sel == hit) && Cutout.Of(Theme, hit).Count > 0) { var f = Cutout.Find(Theme, Cutout.Of(Theme, hit)[0].Key); Sels.Clear(); Sels.Add(f); Points = true; Picked(); Invalidate(); return; } // dwuklik w element z maską: kształt maski
                else if (e.Clicks == 2 && hit != null && hit.Group != 0 && e.Button == MouseButtons.Left) { Sels.Clear(); Sels.Add(hit); Picked(); } // dwuklik: jeden element z grupy
                // kliknięcie w już zaznaczony element (np. leżący pod spodem) go nie odznacza
                else if (!(hit != null && (Sels.Contains(hit) || Big(hit) && Sels.Any(x => x.Rect.Contains(Pt(e.Location))))))
                {
                    bool inside = Sel != null && Sel.Group != 0 && hit != null && hit.Group == Sel.Group; // praca wewnątrz grupy trwa
                    if (hit != null || Sels.Count > 0) { Sel = hit; if (inside) { Sels.Clear(); Sels.Add(hit); } Picked(); }
                }
            }
            if (e.Button == MouseButtons.Right) { Invalidate(); Context(e.Location); return; }
            if (e.Button != MouseButtons.Left) return;
            start = last = e.Location; moved = scaled = false;
            if (h < 0 && hit == null) { mode = Band; bandKeep = Sels.ToList(); band = Rectangle.Empty; }
            else if (Sels.Count > 0) { mode = h >= 0 ? h : Slide; orig = Bounds2; Grab(); }
            Invalidate();
        }
        void Grab() { from = Sels.Select(x => x.Copy()).ToList(); trail = new Trail(Theme, Sels); trailFrom = trail.Figures.ToDictionary(x => x, x => x.Copy()); }
        bool Big(Element x) { return x.W * x.H > Theme.Width * Theme.Height / 2; }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e); if (mode == Pan) { pan = new PointF(panFrom.X + e.X - start.X, panFrom.Y + e.Y - start.Y); if (zoom > 1) Hold(); else pan = PointF.Empty; Invalidate(); return; } if (pen != null) { PenMove(e); return; }
            if (mode < 0 && Points) Hover(e.Location); if (mode < 0 && Points && (KnotAt(e.Location) >= 0 || ghost != null)) { Cursor = Cursors.Hand; return; }
            if (mode < 0) { int h = HandleAt(e.Location); Cursor = h == Turn ? Cursors.Hand : h == 0 || h == 2 ? Cursors.SizeNWSE : h == 1 || h == 3 ? Cursors.SizeNESW : h == 4 || h == 6 ? Cursors.SizeWE : h == 5 || h == 7 ? Cursors.SizeNS : At(e.Location) != null ? Cursors.SizeAll : Cursors.Default; return; }
            last = e.Location; if (!moved && Math.Abs(e.X - start.X) + Math.Abs(e.Y - start.Y) < 4) return;
            if (mode == Knot) { KnotMove(); return; } if (mode == Crop) { CropMove(); return; }
            if (mode == Band)
            {
                moved = true; band = Rectangle.FromLTRB(Math.Min(start.X, last.X), Math.Min(start.Y, last.Y), Math.Max(start.X, last.X), Math.Max(start.Y, last.Y));
                var a = Pt(band.Location); var z = Pt(new Point(band.Right, band.Bottom)); var q = Rectangle.FromLTRB(a.X, a.Y, z.X + 1, z.Y + 1);
                // tło na pół ekranu wchodzi do zaznaczenia tylko wtedy, gdy ramka obejmie je całe
                var got = Theme.Items.Where(i => Big(i) ? q.Contains(i.Rect) : q.IntersectsWith(i.Rect)).SelectMany(Family).Concat(bandKeep).ToList();
                Sels.Clear(); Sels.AddRange(Theme.Items.Where(got.Contains)); Invalidate(); return;
            }
            if (!moved) { moved = true; if (mode == Slide && (ModifierKeys & Keys.Alt) != 0 && Twin != null && Twin()) { altHeld = scaled = true; orig = Bounds2; Grab(); } else Before(); }
            if (mode == Turn) { TurnMove((ModifierKeys & Keys.Control) != 0); return; } Drag();
        }

        /// Liczy położenie od stanu z początku przeciągania, więc proporcje nie rozjeżdżają się od zaokrągleń.
        void Drag()
        {
            bool alt = (ModifierKeys & Keys.Alt) != 0, free = (ModifierKeys & Keys.Control) != 0; if (alt) altHeld = true; double tilt = Sels.Count == 1 && mode != Slide ? from[0].Angle : 0; if (tilt != 0) free = true;
            int dx = (int)Math.Round((last.X - start.X) / Z), dy = (int)Math.Round((last.Y - start.Y) / Z); if (tilt != 0) { var v = Tilt.Spin(new PointF((last.X - start.X) / Z, (last.Y - start.Y) / Z), PointF.Empty, -tilt); dx = (int)Math.Round(v.X); dy = (int)Math.Round(v.Y); }
            int l = orig.Left, t = orig.Top, r = orig.Right, b = orig.Bottom; bool all = mode == Slide, west = mode == 0 || mode == 3 || mode == 6, north = mode == 0 || mode == 1 || mode == 7; if (all && (ModifierKeys & Keys.Shift) != 0) { if (Math.Abs(dx) >= Math.Abs(dy)) dy = 0; else dx = 0; } if (!Magnet && Grid < 2) free = true; spans.Clear();
            if (all || west) l += dx; if (all || mode == 1 || mode == 2 || mode == 4) r += dx;
            if (all || north) t += dy; if (all || mode == 2 || mode == 3 || mode == 5) b += dy;
            gx.Clear(); gy.Clear(); var ex = Edges(false); var ey = Edges(true); int s;
            if (all)
            {
                if (!free) { s = Magnet ? Snap(ex, gx, l, r, (l + r) / 2) : 0; if (Magnet && gx.Count == 0) s = EqualGap(l, r, t, b, false); if (s == 0 && gx.Count == 0 && spans.Count == 0) s = GridSnap(l); l += s; r += s; int had = spans.Count; s = Magnet ? Snap(ey, gy, t, b, (t + b) / 2) : 0; if (Magnet && gy.Count == 0) s = EqualGap(t, b, l, r, true); if (s == 0 && gy.Count == 0 && spans.Count == had) s = GridSnap(t); t += s; b += s; }
                // element zawsze zostaje choć trochę na ekranie
                int w = r - l, h = b - t; l = Math.Max(8 - w, Math.Min(Theme.Width - 8, l)); t = Math.Max(4 - h, Math.Min(Theme.Height - 4, t));
                for (int i = 0; i < Sels.Count; i++) { var e = Sels[i]; Restore(e, from[i]); e.X = from[i].X + l - orig.X; e.Y = from[i].Y + t - orig.Y; }
            }
            else if (alt)
            {
                // jedna skala dla obu boków: ruch myszy rzutowany na przekątną, przeciwny róg stoi w miejscu
                double W = orig.Width, H = orig.Height, k = mode == 4 || mode == 6 ? (r - l) / W : mode == 5 || mode == 7 ? (b - t) / H : ((r - l) * W + (b - t) * H) / (W * W + H * H);
                double min = Math.Max(4 / W, 1 / H), max = Math.Max(1, Math.Min(2.0 * Theme.Width / W, 2.0 * Theme.Height / H)); k = Math.Max(Math.Min(1, min), Math.Min(max, k));
                if (!free)
                {
                    int px = (int)Math.Round(west ? orig.Right - W * k : orig.Left + W * k), py = (int)Math.Round(north ? orig.Bottom - H * k : orig.Top + H * k);
                    int sx = mode == 5 || mode == 7 ? 0 : Snap(ex, gx, px), sy = mode == 4 || mode == 6 || sx != 0 || gx.Count > 0 ? 0 : Snap(ey, gy, py);
                    if (gx.Count > 0) k = (west ? orig.Right - px - sx : px + sx - orig.Left) / W; else if (gy.Count > 0) k = (north ? orig.Bottom - py - sy : py + sy - orig.Top) / H;
                }
                double nw = W * k, nh = H * k, nx = west ? orig.Right - nw : mode == 5 || mode == 7 ? orig.X + (W - nw) / 2 : orig.X, ny = north ? orig.Bottom - nh : mode == 4 || mode == 6 ? orig.Y + (H - nh) / 2 : orig.Y;
                Fit(nx, ny, k, k, k);
            }
            else
            {
                if (!free)
                {
                    Func<List<int>, List<int>, int, int> pull = (to, line, at) => { int q = Magnet ? Snap(to, line, at) : 0; return line.Count > 0 ? q : GridSnap(at); };
                    if (west) l += pull(ex, gx, l); else if (mode != 5 && mode != 7) r += pull(ex, gx, r);
                    if (north) t += pull(ey, gy, t); else if (mode != 4 && mode != 6) b += pull(ey, gy, b);
                }
                if (r - l < 4) { if (west) l = r - 4; else r = l + 4; } if (b - t < 1) { if (north) t = b - 1; else b = t + 1; }
                double kx = (r - l) / (double)orig.Width, ky = (b - t) / (double)orig.Height;
                // pojedyncze pole zmienia tylko ramkę; w grupie napisy muszą zmaleć razem z nią, bo inaczej by się nie zmieściły
                Fit(l, t, kx, ky, Sels.Count > 1 ? Math.Min(kx, ky) : 1);
            }
            if (tilt != 0) { var e = Sels[0]; var c0 = Tilt.Mid(from[0]); var c1 = Tilt.Mid(e); var c = Tilt.Spin(c1, c0, tilt); e.X += (int)Math.Round(c.X - c1.X); e.Y += (int)Math.Round(c.Y - c1.Y); } // przeciwny róg stoi w miejscu także po obrocie
            if (trail != null) trail.Follow(Theme); var bb = Bounds2; bubble = all ? "X " + bb.X + "   Y " + bb.Y : bb.Width + " × " + bb.Height; Moved(); Invalidate();
        }
        static void Restore(Element e, Element o) { e.X = o.X; e.Y = o.Y; e.W = o.W; e.H = o.H; e.Size = o.Size; e.Thickness = o.Thickness; e.Radius = o.Radius; }
        void Fit(double x, double y, double kx, double ky, double k)
        {
            for (int i = 0; i < Sels.Count; i++)
            {
                var e = Sels[i]; var o = from[i]; Func<double, int> R = v => (int)Math.Round(v);
                int l = R(x + (o.X - orig.X) * kx), t = R(y + (o.Y - orig.Y) * ky), r = R(x + (o.X + o.W - orig.X) * kx), b = R(y + (o.Y + o.H - orig.Y) * ky);
                e.X = l; e.Y = t; e.W = Math.Max(1, r - l); e.H = Math.Max(1, b - t); e.Size = o.Size; e.Thickness = o.Thickness; e.Radius = o.Radius; if (k == 1) continue;
                if (o.Kind == Kind.Text || o.Kind == Kind.Value || o.Kind == Kind.Calendar) e.Size = Math.Max(Math.Min(o.Size, 8), Math.Min(300, R(o.Size * k)));
                if (o.Kind == Kind.Ring || o.Kind == Kind.Panel) e.Thickness = Math.Max(1, R(o.Thickness * k));
                if (o.Radius > 0) e.Radius = Math.Max(1, R(o.Radius * k)); if (e.Size != o.Size || e.Thickness != o.Thickness || e.Radius != o.Radius) scaled = true;
            }
        }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); altHeld = space = false; }
        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e); if (e.KeyCode == Keys.Space) space = false; if (e.KeyCode != Keys.Menu) return;
            if (mode >= 0 && mode < Slide && moved) Drag();
            if (altHeld || mode >= 0) { e.Handled = true; altHeld = false; } // puszczony Alt nie otwiera menu okna
        }
        List<int> Edges(bool y)
        {
            int full = y ? Theme.Height : Theme.Width; var a = new List<int> { 0, full / 2, full };
            foreach (var i in Theme.Items) if (!Sels.Contains(i)) { int p = y ? i.Y : i.X, s = y ? i.H : i.W; a.Add(p); a.Add(p + s / 2); a.Add(p + s); }
            return a;
        }
        static int Snap(List<int> to, List<int> guide, params int[] mine)
        {
            int best = 99, at = 0;
            foreach (int m in mine) foreach (int t in to) if (Math.Abs(t - m) < Math.Abs(best)) { best = t - m; at = t; }
            if (Math.Abs(best) > 4) return 0; guide.Add(at); return best;
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e); if (mode == Pan) { mode = -1; Cursor = pen != null ? Cursors.Cross : Cursors.Default; return; } if (pen != null) { if (e.Button == MouseButtons.Left) PenUp(e); return; } if (e.Button != MouseButtons.Left || mode < 0) return;
            spans.Clear(); bubble = ""; bool m = moved, z = scaled, picked = mode == Band; mode = -1; moved = scaled = false; gx.Clear(); gy.Clear(); Invalidate();
            if (held != null) { held = null; if (m) { Commit(); Picked(); } } else if (picked) { if (m) Picked(); } else if (m) { Commit(); if (z) Picked(); }
        }
        protected override bool IsInputKey(Keys k) { var c = k & Keys.KeyCode; return c == Keys.Left || c == Keys.Right || c == Keys.Up || c == Keys.Down || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e); if (e.KeyCode == Keys.Space) { space = true; e.Handled = true; return; } if (pen != null) return; if (e.KeyCode == Keys.Menu && mode >= 0) { e.Handled = true; altHeld = true; if (mode < Slide && moved) Drag(); return; }
            if (Sels.Count == 0 || mode >= 0) return; int s = e.Shift ? 10 : 1, dx = 0, dy = 0;
            if (e.KeyCode == Keys.Left) dx = -s; else if (e.KeyCode == Keys.Right) dx = s; else if (e.KeyCode == Keys.Up) dy = -s; else if (e.KeyCode == Keys.Down) dy = s; else return;
            Before(); var tr = new Trail(Theme, Sels); foreach (var x in Sels) { x.X += dx; x.Y += dy; } tr.Follow(Theme); Moved(); Commit(); Invalidate(); e.Handled = true;
        }
    }
}
