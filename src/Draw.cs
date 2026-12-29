using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace Auxel
{
    /// Obrót elementu wokół jego środka.
    public static class Tilt
    {
        public static PointF Mid(Element e) { return new PointF(e.X + e.W / 2f, e.Y + e.H / 2f); }
        public static PointF Spin(PointF p, PointF c, double deg) { double a = deg * Math.PI / 180, x = p.X - c.X, y = p.Y - c.Y, s = Math.Sin(a), k = Math.Cos(a); return new PointF((float)(c.X + x * k - y * s), (float)(c.Y + x * s + y * k)); }
        public static int Norm(double a) { int n = (int)Math.Round(a) % 360; return n > 180 ? n - 360 : n <= -180 ? n + 360 : n; }
        /// Czy punkt leży na elemencie, także obróconym.
        public static bool Holds(Element e, PointF p, float slack) { if (e.Angle != 0) p = Spin(p, Mid(e), -e.Angle); return p.X >= e.X && p.X < e.X + e.W && p.Y >= e.Y - slack && p.Y < e.Y + e.H + slack; }
        /// Prostokąt, w którym mieści się obrócony element.
        public static Rectangle Box(Element e)
        {
            if (e.Angle == 0) return e.Rect; var c = Mid(e); var q = new[] { new PointF(e.X, e.Y), new PointF(e.X + e.W, e.Y), new PointF(e.X + e.W, e.Y + e.H), new PointF(e.X, e.Y + e.H) }.Select(p => Spin(p, c, e.Angle)).ToArray();
            return Rectangle.FromLTRB((int)Math.Floor(q.Min(p => p.X)), (int)Math.Floor(q.Min(p => p.Y)), (int)Math.Ceiling(q.Max(p => p.X)), (int)Math.Ceiling(q.Max(p => p.Y)));
        }
    }

    public partial class Renderer
    {
        readonly Dictionary<string, Bitmap> tones = new Dictionary<string, Bitmap>();
        /// Wzór zamiast jednolitego wypełnienia: 1 kropki, 2 kreski, 3 promienie do środka, 4 poziomy pęd. Zanikanie: 0 brak, 1 w prawo, 2 w lewo, 3 w dół, 4 w górę.
        Brush Tone(Element e, Color c, RectangleF r)
        {
            int w = Math.Max(1, (int)Math.Ceiling(r.Width)), h = Math.Max(1, (int)Math.Ceiling(r.Height)), s = Math.Max(2, e.ToneSize); string key = w + "," + h + "," + e.Tone + "," + s + "," + e.ToneFill + "," + e.ToneFade + "," + c.ToArgb(); Bitmap b;
            if (!tones.TryGetValue(key, out b))
            {
                if (tones.Count > 24) { foreach (var o in tones.Values) o.Dispose(); tones.Clear(); } b = new Bitmap(Px(w), Px(h), PixelFormat.Format32bppPArgb); double fill = Math.Max(3, Math.Min(97, e.ToneFill)) / 100.0; Func<double, double, double> k = (x, y) => { double t = e.ToneFade == 1 ? 1 - x / w : e.ToneFade == 2 ? x / w : e.ToneFade == 3 ? 1 - y / h : e.ToneFade == 4 ? y / h : 1; return Math.Max(0, Math.Min(1, t)); };
                using (var g = Sheet(b)) using (var q = new SolidBrush(c))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.Half;
                    if (e.Tone == 1) { double big = s * Math.Sqrt(fill / (2 * Math.PI)) * 1.05; int row = 0; for (double y = 0; y <= h + s; y += s / 2.0, row++) for (double x = row % 2 == 0 ? 0 : s / 2.0; x <= w + s; x += s) { double d = big * Math.Sqrt(k(x, y)); if (d > .25) g.FillEllipse(q, (float)(x - d), (float)(y - d), (float)(2 * d), (float)(2 * d)); } }
                    else if (e.Tone == 2) for (double x = -h; x < w + s; x += s)
                    {   // kreska pod kątem 45°, cieńsza tam, gdzie wzór zanika
                        double m = s * fill; var a = new List<PointF>(); var z = new List<PointF>(); for (int i = 0; i <= 12; i++) { double y = h * i / 12.0, X = x + h - y, d = m * (e.ToneFade == 0 ? 1 : k(X, y)) / 2; a.Add(new PointF((float)(X - d), (float)y)); z.Add(new PointF((float)(X + d), (float)y)); } z.Reverse(); a.AddRange(z); g.FillPolygon(q, a.ToArray());
                    }
                    else if (e.Tone == 3)
                    {   // linie skupienia: kliny od brzegu do pustego środka
                        var rnd = new Random(7); double cx = w / 2.0, cy = h / 2.0, far = Math.Sqrt(cx * cx + cy * cy) * 1.05, step = 360.0 * s / Math.Max(60, 2.2 * (w + h)); for (double a = 0; a < 360; a += step * (.6 + rnd.NextDouble() * .8))
                        {
                            double t = a * Math.PI / 180, half = step * (.12 + .5 * fill * rnd.NextDouble()) * Math.PI / 180, inn = (1 - fill) * (.72 + .5 * rnd.NextDouble()); g.FillPolygon(q, new[] { new PointF((float)(cx + Math.Cos(t) * cx * inn * 1.05), (float)(cy + Math.Sin(t) * cy * inn * 1.05)), new PointF((float)(cx + Math.Cos(t - half) * far), (float)(cy + Math.Sin(t - half) * far)), new PointF((float)(cx + Math.Cos(t + half) * far), (float)(cy + Math.Sin(t + half) * far)) });
                        }
                    }
                    else
                    {   // poziome smugi, zwężone na końcu
                        var rnd = new Random(11); for (double y = s * .3; y < h; y += s * (.6 + .8 * rnd.NextDouble())) { double d = s * fill * (.25 + .75 * rnd.NextDouble()) / 2, len = w * (.35 + .65 * rnd.NextDouble()); bool left = e.ToneFade != 2; float x0 = left ? 0 : w, x1 = left ? (float)len : (float)(w - len); g.FillPolygon(q, new[] { new PointF(x0, (float)(y - d)), new PointF(x1, (float)y), new PointF(x0, (float)(y + d)) }); }
                    }
                }
                tones[key] = b;
            }
            var br = new TextureBrush(b, WrapMode.Clamp); br.TranslateTransform(r.X, r.Y); if (dense != 1) br.ScaleTransform(1 / dense, 1 / dense); return br;
        }
    }

    /// Pióro na podglądzie: klik stawia punkt, przeciągnięcie rysuje odręcznie.
    public partial class Canvas
    {
        List<Peg> pen; readonly Stack<int> penSteps = new Stack<int>(); List<PointF> stroke; bool penOpen; PointF penAt; public Action<List<Peg>, bool> PenDone; public Action PenChanged;
        public bool Drawing { get { return pen != null; } }
        public void StartPen(bool open) { Points = false; Sels.Clear(); pen = new List<Peg>(); penSteps.Clear(); stroke = null; penOpen = open; Cursor = Cursors.Cross; Picked(); if (PenChanged != null) PenChanged(); Focus(); Invalidate(); }
        /// Koniec rysowania: ok = powstaje figura, inaczej szkic znika.
        public void StopPen(bool ok)
        {
            if (pen == null) return; var l = pen; pen = null; stroke = null; Cursor = Cursors.Default; if (ok && l.Count >= (penOpen ? 2 : 3)) PenDone(l, penOpen); if (PenChanged != null) PenChanged(); Invalidate();
        }
        public void PenBack() { if (pen == null) return; if (penSteps.Count > 0) { int n = penSteps.Pop(); pen.RemoveRange(n, pen.Count - n); } Invalidate(); }
        PointF Unit(Point p) { return new PointF(Math.Max(0, Math.Min(Theme.Width, (p.X - O.X) / Z)), Math.Max(0, Math.Min(Theme.Height, (p.Y - O.Y) / Z))); }
        bool AtStart(Point p) { return !penOpen && pen.Count > 2 && Near(Scr(pen[0]), p, Ui.U(9)); }
        PointF Straight(PointF p)
        {   // Shift: co 45 stopni od poprzedniego punktu
            if ((ModifierKeys & Keys.Shift) == 0 || pen.Count == 0) return p; var a = pen[pen.Count - 1]; double x = p.X - a.X, y = p.Y - a.Y, d = Math.Sqrt(x * x + y * y), t = Math.Round(Math.Atan2(y, x) / (Math.PI / 4)) * Math.PI / 4; return new PointF((float)(a.X + d * Math.Cos(t)), (float)(a.Y + d * Math.Sin(t)));
        }
        void PenDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { PenBack(); return; } if (e.Button != MouseButtons.Left) return; if (AtStart(e.Location) || e.Clicks == 2 && pen.Count > 1) { StopPen(true); return; } stroke = new List<PointF> { Unit(e.Location) }; Invalidate();
        }
        void PenMove(MouseEventArgs e)
        {
            penAt = Unit(e.Location); if (stroke != null) { var a = stroke[stroke.Count - 1]; if (Math.Abs(a.X - penAt.X) + Math.Abs(a.Y - penAt.Y) >= 1.2f / Z) stroke.Add(penAt); } Invalidate();
        }
        void PenUp(MouseEventArgs e)
        {
            if (stroke == null) return; var s = stroke; stroke = null; float len = 0; for (int i = 1; i < s.Count; i++) len += Math.Abs(s[i].X - s[i - 1].X) + Math.Abs(s[i].Y - s[i - 1].Y); penSteps.Push(pen.Count);
            if (len * Z < Ui.U(7)) { var p = Straight(s[0]); pen.Add(new Peg(Math.Round(p.X, 1), Math.Round(p.Y, 1))); } else { bool home = !penOpen && pen.Count + s.Count > 6 && Near(pen.Count > 0 ? Scr(pen[0]) : Scr(new Peg(s[0].X, s[0].Y)), e.Location, Ui.U(12)); pen.AddRange(Smooth(s, Figure.Most - pen.Count - 1, 1.1 / Math.Sqrt(Z))); if (home) { if (penSteps.Peek() == 0 && pen.Count > 4) { pen.RemoveAt(pen.Count - 1); var f = pen[0]; f.Round = 100; pen[0] = f; } StopPen(true); return; } if (penOpen && penSteps.Peek() == 0) { StopPen(true); return; } /* linia odręczna jest gotowa od razu po puszczeniu */ }
            if (pen.Count >= Figure.Most - 1) { StopPen(true); return; } Invalidate();
        }
        /// Kreska odręczna jako kilka punktów: łuki okrągłe, wyraźne załamania ostre.
        public static List<Peg> Smooth(List<PointF> s, int most, double eps)
        {
            List<PointF> l; do { l = Thin(s, eps); eps *= 1.4; } while (l.Count > Math.Max(2, most)); var r = new List<Peg>();
            for (int i = 0; i < l.Count; i++)
            {
                int round = 100; if (i == 0 || i == l.Count - 1) round = 0; else { double a = Math.Atan2(l[i].Y - l[i - 1].Y, l[i].X - l[i - 1].X), b = Math.Atan2(l[i + 1].Y - l[i].Y, l[i + 1].X - l[i].X), d = Math.Abs(Math.IEEERemainder(b - a, 2 * Math.PI)); if (d > 1.25) round = 0; } r.Add(new Peg(Math.Round(l[i].X, 1), Math.Round(l[i].Y, 1), round));
            }
            return r;
        }
        static List<PointF> Thin(List<PointF> s, double eps)
        {
            if (s.Count < 3) return s.ToList(); var keep = new bool[s.Count]; keep[0] = keep[s.Count - 1] = true; var todo = new Stack<int[]>(); todo.Push(new[] { 0, s.Count - 1 });
            while (todo.Count > 0)
            {
                var q = todo.Pop(); var a = s[q[0]]; var b = s[q[1]]; double best = eps, dx = b.X - a.X, dy = b.Y - a.Y, n = Math.Sqrt(dx * dx + dy * dy); int at = -1;
                for (int i = q[0] + 1; i < q[1]; i++) { double d = n < .01 ? Math.Sqrt(Math.Pow(s[i].X - a.X, 2) + Math.Pow(s[i].Y - a.Y, 2)) : Math.Abs(dy * (s[i].X - a.X) - dx * (s[i].Y - a.Y)) / n; if (d > best) { best = d; at = i; } } if (at < 0) continue; keep[at] = true; todo.Push(new[] { q[0], at }); todo.Push(new[] { at, q[1] });
            }
            return s.Where((p, i) => keep[i]).ToList();
        }
        void DrawPen(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; var l = pen.Select(p => { var q = Scr(p); return new Peg(q.X, q.Y, p.Round); }).ToList(); if (stroke != null && stroke.Count > 1) l.AddRange(stroke.Select(p => new Peg(O.X + p.X * Z, O.Y + p.Y * Z))); else if (pen.Count > 0) { var p = Straight(penAt); l.Add(new Peg(O.X + p.X * Z, O.Y + p.Y * Z)); }
            if (l.Count > 1) using (var path = Figure.Path(l, true)) { if (!penOpen && l.Count > 2) using (var b = new SolidBrush(Color.FromArgb(60, Ui.Acc))) g.FillPath(b, path); using (var p = new Pen(Color.FromArgb(190, 0, 0, 0), 4)) g.DrawPath(p, path); using (var p = new Pen(Ui.Acc, 2)) g.DrawPath(p, path); }
            for (int i = 0; i < pen.Count; i++) { var q = Scr(pen[i]); float d = Ui.U(i == 0 ? 5 : 3); var box = new RectangleF(q.X - d, q.Y - d, 2 * d, 2 * d); using (var b = new SolidBrush(i == 0 ? Ui.Acc : Color.White)) g.FillEllipse(b, box); using (var p = new Pen(Color.FromArgb(200, 0, 0, 0), 1)) g.DrawEllipse(p, box); }
        }

        // ---------- kadrowanie obrazu ----------

        Element cropped; const int Crop = 60; int cropX, cropY; public Action CropChanged;
        public static bool CanCrop(Element e) { return e != null && e.Kind == Kind.Picture && !string.IsNullOrEmpty(e.Path) && !Builtin.Inner(e.Path); }
        public bool Cropping { get { return cropped != null && cropped == Sel; } set { cropped = value && CanCrop(Sel) ? Sel : null; if (CropChanged != null) CropChanged(); Invalidate(); } }
        void CropDown(MouseEventArgs e) { start = last = e.Location; moved = false; cropX = cropped.CropX; cropY = cropped.CropY; mode = Crop; }
        void CropMove()
        {
            var s = rend.SizeOf(cropped); if (s.IsEmpty) return; if (!moved) { moved = true; Before(); } var p = Renderer.Part(s, cropped.W, cropped.H, cropped); double k = cropped.W / p.Width * Z; var v = Tilt.Spin(new PointF(last.X - start.X, last.Y - start.Y), PointF.Empty, -cropped.Angle); if (cropped.FlipX) v.X = -v.X; if (cropped.FlipY) v.Y = -v.Y;
            if (s.Width - p.Width > 1) cropped.CropX = (int)Math.Max(0, Math.Min(1000, cropX - v.X / k / (s.Width - p.Width) * 1000)); if (s.Height - p.Height > 1) cropped.CropY = (int)Math.Max(0, Math.Min(1000, cropY - v.Y / k / (s.Height - p.Height) * 1000)); Moved(); Invalidate();
        }
        /// Kółko w kadrowaniu powiększa obraz w ramce, trzymając w miejscu punkt pod kursorem.
        void CropZoom(int d, Point at)
        {
            var s = rend.SizeOf(cropped); if (s.IsEmpty) return; Before(); var a = Renderer.Part(s, cropped.W, cropped.H, cropped); double fx = Math.Max(0, Math.Min(1, ((at.X - O.X) / Z - cropped.X) / cropped.W)), fy = Math.Max(0, Math.Min(1, ((at.Y - O.Y) / Z - cropped.Y) / cropped.H)); if (cropped.FlipX) fx = 1 - fx; if (cropped.FlipY) fy = 1 - fy; cropped.Zoom = (int)Math.Max(100, Math.Min(1000, Math.Round(cropped.Zoom * (d > 0 ? 1.1 : 1 / 1.1))));
            var b = Renderer.Part(s, cropped.W, cropped.H, cropped); if (s.Width - b.Width > 1) cropped.CropX = (int)Math.Max(0, Math.Min(1000, (a.X + a.Width * fx - b.Width * fx) / (s.Width - b.Width) * 1000)); if (s.Height - b.Height > 1) cropped.CropY = (int)Math.Max(0, Math.Min(1000, (a.Y + a.Height * fy - b.Height * fy) / (s.Height - b.Height) * 1000)); Moved(); Commit(); Picked(); Invalidate();
        }

        // ---------- powiększenie ----------

        float zoom = 1; PointF pan; const int Pan = 50, Turn = 40; PointF panFrom; bool space; public Action Zoomed; public Action<int> WheelAway; public int Zoom { get { return (int)Math.Round(zoom * 100); } }
        public void ZoomTo(float k, PointF at)
        {
            k = Math.Max(1, Math.Min(8, k)); if (k < 1.03f) k = 1; float ux = (at.X - O.X) / Z, uy = (at.Y - O.Y) / Z; zoom = k; pan = PointF.Empty; if (k > 1) { var o = O; pan = new PointF(at.X - ux * Z - o.X, at.Y - uy * Z - o.Y); Hold(); } if (Zoomed != null) Zoomed(); Invalidate();
        }
        public void ZoomStep(int d) { var c = Sels.Count > 0 ? new PointF(Scr(Bounds2).X + Scr(Bounds2).Width / 2, Scr(Bounds2).Y + Scr(Bounds2).Height / 2) : new PointF(Width / 2f, Height / 2f); if (d == 0) ZoomTo(1, c); else ZoomTo(zoom * (d > 0 ? 1.5f : 1 / 1.5f), c); }
        /// Powiększony obraz nie ucieka poza okno podglądu.
        void Hold() { float w = Theme.Width * Z, h = Theme.Height * Z, mx = Math.Max(0, (w - Width) / 2 + Ui.U(40)), my = Math.Max(0, (h - Height) / 2 + Ui.U(40)); pan = new PointF(Math.Max(-mx, Math.Min(mx, pan.X)), Math.Max(-my, Math.Min(my, pan.Y))); }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); if (!ClientRectangle.Contains(e.Location)) { if (WheelAway != null) WheelAway(e.Delta); return; } if (mode < 0 && Cropping) { CropZoom(e.Delta, e.Location); return; } if (mode < 0) ZoomTo(zoom * (e.Delta > 0 ? 1.25f : .8f), e.Location); }

        // ---------- obrót ----------

        /// Uchwyt obrotu nad ramką pojedynczego elementu.
        PointF TurnAt() { var s = Scr(Bounds2); if (Sel == null) return new PointF(s.X + s.Width / 2, s.Y - Ui.U(20)); return Tilt.Spin(new PointF(s.X + s.Width / 2, s.Y - Ui.U(20)), new PointF(s.X + s.Width / 2, s.Y + s.Height / 2), Sel.Angle); }
        void TurnMove(bool free)
        {
            bool many = Sel == null; var e = Sels[0]; var c = Scr(many ? new Peg(orig.X + orig.Width / 2.0, orig.Y + orig.Height / 2.0) : new Peg(e.X + e.W / 2.0, e.Y + e.H / 2.0)); double a = (many ? 0 : from[0].Angle) + (Math.Atan2(last.Y - c.Y, last.X - c.X) - Math.Atan2(start.Y - c.Y, start.X - c.X)) * 180 / Math.PI;
            if ((ModifierKeys & Keys.Shift) != 0) a = Math.Round(a / 15) * 15; else if (!free) { double n = Math.Round(a / 45) * 45; if (Math.Abs(a - n) < 4) a = n; } if (many) TurnMany(a); else { e.Angle = Tilt.Norm(a); bubble = e.Angle + "°"; } if (trail != null) { if (!many) trail.Follow(Theme); else TurnTrail(a); } Moved(); Invalidate();
        }
        /// Przed edycją punktów obrót wchodzi w same punkty, więc rysuje się w tym, co widać.
        void Bake(Element e) { if (e.Angle == 0) return; Before(); var c = Tilt.Mid(e); double a = e.Angle; var l = Figure.Out(e).Select(p => { var q = Tilt.Spin(new PointF((float)p.X, (float)p.Y), c, a); return new Peg(q.X, q.Y, p.Round); }).ToList(); e.Angle = 0; Figure.Put(e, l); Moved(); }
    }

    public partial class MainForm
    {
        void CropProps(Element e)
        {
            if (!Canvas.CanCrop(e)) return; Part_(L.T("Kadr")); Row(U(34), new Btn(canvas.Cropping ? L.T("Zakończ kadrowanie") : L.T("Kadruj na podglądzie"), () => { canvas.Cropping = !canvas.Cropping; canvas.Focus(); }) { Primary = canvas.Cropping }); Note(L.T("Dwuklik w obraz robi to samo. Przeciąganie przesuwa obraz w ramce, kółko go powiększa."));
            SlideRow(L.T("Powiększenie obrazu"), 100, 1000, e.Zoom, "%", v => e.Zoom = v); if (e.Zoom != 100 || e.CropX != 500 || e.CropY != 500) Row(U(32), new Btn(L.T("Cały obraz"), () => Do(() => { e.Zoom = 100; e.CropX = e.CropY = 500; })));
        }
        Btn zoomBtn, zoomIn, zoomOut; static Element brush; // brush: wygląd ostatnio narysowanej figury
        void MakePen()
        {
            canvas.PenDone = PenShape; canvas.PenChanged = PlaceAligner; canvas.Zoomed = PlaceAligner; canvas.CropChanged = () => { BuildProps(); PlaceAligner(); }; canvas.WheelAway = d => { foreach (var p in new[] { right, list, layerBox }) if (p.Visible && p.RectangleToScreen(p.ClientRectangle).Contains(Cursor.Position)) p.AutoScrollPosition = new Point(0, Math.Max(0, -p.AutoScrollPosition.Y - Math.Sign(d) * U(90))); };
            zoomOut = new Btn("−", () => canvas.ZoomStep(-1)) { BackColor = Ui.Bg, Quiet = true }; zoomBtn = new Btn("100%", ViewMenu) { BackColor = Ui.Bg, Quiet = true, Arrow = true, Left = true }; helpBtn = new Btn("?", Help) { BackColor = Ui.Bg, Quiet = true }; tips.SetToolTip(helpBtn, L.T("Skróty i gesty")); mid.Controls.Add(helpBtn); canvas.Twin = () => Twin(0); canvas.Retext = (e, s) => Do(() => { e.Text = s; e.Own = true; }); View(); zoomIn = new Btn("+", () => canvas.ZoomStep(1)) { BackColor = Ui.Bg, Quiet = true }; tips.SetToolTip(zoomBtn, L.T("Powiększenie, siatka i przyciąganie")); mid.Controls.AddRange(new Control[] { zoomOut, zoomBtn, zoomIn });
        }
        void Pencil(bool open) { canvas.StartPen(open); }
        /// Narysowana figura. Kolejna bierze wygląd poprzedniej, więc serię kształtów rysuje się bez ustawiania kolorów od nowa.
        void PenShape(List<Peg> l, bool open)
        {
            Snapshot(null); Element e; bool same = brush != null && T.Items.Contains(brush) && Figure.IsOpen(brush) == open; if (same) { e = brush.Copy(); e.Name = e.Masks = e.Block = ""; e.Group = e.Key = e.Angle = e.Feather = 0; e.Erase = e.Hidden = e.Locked = false; e.Does &= ~Cutout.Only; }
            else { e = new Element { Kind = Kind.Panel, Style = 6, Color = "#FFFFFF", Color2 = "#FFFFFF", Thickness = open ? 4 : 3, Does = open ? Figure.Open : Figure.Fill }; Roles.Ready(T); Roles.Use(T, e, "Color", Roles.Text); }
            Figure.Put(e, l); T.Items.Add(e); brush = e; /* wygląd zmieniony później też przechodzi na następną figurę */ canvas.Sels.Clear(); canvas.Sels.Add(e); tabOne = 1; Changed(); BuildProps(); canvas.Focus();
        }
        void ShapeMenu(DarkMenu m)
        {
            m.Item(L.T("Narysuj figurę") + "   (P)", () => Pencil(false)); m.Item(L.T("Narysuj linię") + "   (L)", () => Pencil(true)); m.Items.Add(new ToolStripSeparator());
            Action<string, Func<Element>> add = (n, f) => { var k = New(n, f); m.Item(n, () => { k.Value(); if (Figure.Is(canvas.Sel)) brush = canvas.Sel; }); }; Func<int, Element> fig = i => new Element { Kind = Kind.Panel, Style = 6, W = i == 16 ? 150 : 110, H = i == 16 ? 80 : 110, Thickness = 3, Does = Figure.Fill, Dots = Figure.Ready(i), Color = "#FFB994", Color2 = "#F6F1EA" };
            add(L.T("Prostokąt"), () => new Element { Kind = Kind.Panel, W = 160, H = 90, Color = "#FFFFFF", Link = "Color:" + Roles.Card, Radius = 10 }); add(L.T("Koło"), () => fig(Figure.Oval)); add(L.T("Ramka"), () => new Element { Kind = Kind.Panel, W = 160, H = 90, Color = "#66FFFFFF", Radius = 10, Style = 1, Thickness = 2 });
            add(L.T("Linia"), () => new Element { Kind = Kind.Panel, W = 200, H = 2, Color = "#66FFFFFF" }); add(L.T("Linia z zagięciem"), () => new Element { Kind = Kind.Panel, W = 200, H = 100, Bend = 50, Thickness = 6 }); m.Items.Add(new ToolStripSeparator());
            for (int i = 0; i < Figure.Names.Length; i++) if (i != Figure.Oval) { int n = i; add(L.T(Figure.Names[i]), () => fig(n)); }
        }
        /// Lustrzane odbicie zaznaczenia jako całości. Napisy zostają czytelne.
        void Mirror(bool across)
        {
            if (canvas.Sels.Count == 0) return; Do(() =>
            {
                var l = canvas.Sels.ToList(); foreach (var x in T.Items) if (Figure.Is(x) && !l.Contains(x) && (x.Does & Cutout.Only) > 0) { var h = Cutout.Under(T, x); if (h.Count > 0 && h.All(l.Contains)) l.Add(x); } var b = canvas.Bounds2;
                foreach (var x in l) { if (across) x.X = b.Left + b.Right - x.X - x.W; else x.Y = b.Top + b.Bottom - x.Y - x.H; x.Angle = Tilt.Norm(-x.Angle); if (Figure.Is(x)) Figure.Mirror(x, across); if (x.Kind == Kind.Picture) { if (across) x.FlipX = !x.FlipX; else x.FlipY = !x.FlipY; } if (x.Bent) x.BendTo ^= across ? 2 : 1; if (x.Tone > 0) x.ToneFade = across ? x.ToneFade == 1 ? 2 : x.ToneFade == 2 ? 1 : x.ToneFade : x.ToneFade == 3 ? 4 : x.ToneFade == 4 ? 3 : x.ToneFade; if (across && (x.Kind == Kind.Text || x.Kind == Kind.Value)) x.Align = 2 - x.Align; }
            }); canvas.Invalidate();
        }
        void ToneProps(Element e)
        {
            Part_(L.T("Wzór wypełnienia"), e.Tone > 0); Pick(null, new[] { L.T("Bez wzoru"), L.T("Kropki (raster)"), L.T("Ukośne kreski"), L.T("Promienie do środka"), L.T("Smugi pędu") }, e.Tone, v => { e.Tone = v; if (v == 3 || v == 4) e.ToneSize = Math.Max(8, e.ToneSize); }); if (e.Tone == 0) return;
            SlideRow(e.Tone > 2 ? L.T("Odstęp linii") : L.T("Wielkość wzoru"), 3, 40, e.ToneSize, "px", v => e.ToneSize = v); SlideRow(L.T("Gęstość"), 5, 95, e.ToneFill, "%", v => e.ToneFill = v);
            if (e.Tone < 3) Pick(L.T("Zanikanie"), new[] { L.T("Brak"), L.T("W prawo"), L.T("W lewo"), L.T("W dół"), L.T("W górę") }, e.ToneFade, v => e.ToneFade = v); else if (e.Tone == 4) Pick(L.T("Kierunek"), new[] { L.T("W prawo"), L.T("W lewo") }, e.ToneFade == 2 ? 1 : 0, v => e.ToneFade = v == 1 ? 2 : 0);
        }
    }
}
