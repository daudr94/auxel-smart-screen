using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Auxel
{
    /// Nagłówek działu, który da się zwinąć. Kropka: dział jest zwinięty, ale coś w nim ustawiono.
    class Fold : Ctl
    {
        readonly bool open, on;
        public Fold(string t, bool open, bool on, Action a) { Text = t; this.open = open; this.on = on; Cursor = Cursors.Hand; SetStyle(ControlStyles.Selectable, true); TabStop = true; Click += (s, e) => a(); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) OnClick(e); base.OnKeyDown(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Ui.Quality(g); Ui.Text(g, Text, Ui.F(16, true), open || Over ? Ui.Ink : Color.FromArgb(215, Ui.Ink), new RectangleF(0, 0, Width - Ui.U(34), Height)); float d = Ui.U(4), x = Width - Ui.U(9), y = Height / 2f;
            using (var p = new Pen(Over ? Ui.Ink : Ui.Dim, Ui.U(1) + .5f)) g.DrawLines(p, open ? new[] { new PointF(x - d, y - d / 2), new PointF(x, y + d / 2), new PointF(x + d, y - d / 2) } : new[] { new PointF(x - d / 2, y - d), new PointF(x + d / 2, y), new PointF(x - d / 2, y + d) });
            if (on && !open) using (var b = new SolidBrush(Ui.Acc)) g.FillEllipse(b, Width - Ui.U(30), y - Ui.U(3), Ui.U(6), Ui.U(6)); FocusRing(g, Ui.U(4));
        }
    }
    /// Przycisk wyrównywania z rysunkiem: 0 lewo, 1 środek, 2 prawo, 3 góra, 4 środek w pionie, 5 dół, 6 i 7 równe odstępy.
    class AlignBtn : Ctl
    {
        readonly int how; public AlignBtn(int how, string tip, ToolTip tips, Action a) { this.how = how; BackColor = Ui.Bg; Cursor = Cursors.Hand; Text = tip; tips.SetToolTip(this, tip); Click += (s, e) => a(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Ui.Quality(g); Ui.Box(g, new RectangleF(0, 0, Width, Height), Ui.U(5), Over ? Ui.Hover : Ui.Field); float k = Ui.S; var st = g.Save(); g.TranslateTransform(Width / 2f, Height / 2f); g.ScaleTransform(k, k); bool down = how >= 3 && how < 6 || how == 7; if (down) { g.RotateTransform(90); g.ScaleTransform(1, -1); }
            using (var bar = new SolidBrush(Ui.Ink)) using (var line = new SolidBrush(Ui.Acc))
            {
                if (how >= 8) { if (how == 9) g.RotateTransform(90); g.FillRectangle(line, -.8f, -9, 1.6f, 18); g.FillPolygon(bar, new[] { new PointF(-3, -6), new PointF(-3, 6), new PointF(-10, 6) }); using (var p = new Pen(Ui.Ink, 1.3f)) g.DrawPolygon(p, new[] { new PointF(3, -6), new PointF(3, 6), new PointF(10, 6) }); }
                else if (how >= 6) { g.FillRectangle(line, -9, -8, 1.6f, 16); g.FillRectangle(line, 7.4f, -8, 1.6f, 16); g.FillRectangle(bar, -2.5f, -5, 5, 10); }
                else { int w = how % 3; float x = w == 0 ? -8 : w == 1 ? -.8f : 6.4f; g.FillRectangle(line, x, -8, 1.6f, 16); Func<float, float> at = n => w == 0 ? -5 : w == 1 ? -n / 2 : 5 - n; g.FillRectangle(bar, at(12), -5.5f, 12, 4); g.FillRectangle(bar, at(7), 1.5f, 7, 4); }
            }
            g.Restore(st);
        }
    }

    public partial class MainForm
    {
        NumField na; Panel into; int foldAt = -1, foldY; readonly HashSet<string> stay = new HashSet<string>(); string sideKey; readonly ToolTip tips = new ToolTip(); readonly List<AlignBtn> aligns = new List<AlignBtn>(); Btn savePart; Lbl alignHint; int hatH;

        /// Rzadziej używany dział: zwinięty, dopóki nic w nim nie ustawiono. on: coś jest ustawione.
        void Part_(string s, bool on)
        {
            EndPart(); if (on) stay.Add(s); var l = app.Cfg.Folds; bool open = l.Contains("+" + s) || !l.Contains("-" + s) && stay.Contains(s);
            if (py > U(20)) { py += open ? U(8) : U(2); into.Controls.Add(new Ctl { BackColor = Ui.Line, Bounds = new Rectangle(U(16), py, PW, 1) }); py += U(8); }
            Row(U(28), new Fold(s, open, on, () => { l.Remove("+" + s); l.Remove("-" + s); l.Add((open ? "-" : "+") + s); if (l.Count > 80) l.RemoveAt(0); Store.Save(app.Cfg); BeginInvokeSafe(BuildProps); })); if (!open) { foldAt = into.Controls.Count; foldY = py - U(4); }
        }
        /// Usuwa zawartość zwiniętego działu, który właśnie się skończył.
        void EndPart() { if (foldAt < 0) return; for (int i = into.Controls.Count - 1; i >= foldAt; i--) { var c = into.Controls[i]; into.Controls.RemoveAt(i); c.Dispose(); } py = foldY; foldAt = -1; }

        /// Nagłówek prawej kolumny: nazwa, a przy zaznaczeniu położenie, rozmiar i krycie. Nie przewija się.
        void Header(string big, string small, Element e, bool many, string[] names, int at, Action<int> go)
        {
            big = big.Replace('\n', ' '); small = small.Replace('\n', ' '); if (small == big) small = L.T("Element"); into = hat; bool any = many || e != null; hat.Controls.Add(new Lbl(big, 20, true) { Tint = Ui.Ink, Bounds = new Rectangle(U(16), U(10), PW - (any ? U(92) : 0), U(28)) }); hat.Controls.Add(new Lbl(small, 14) { Bounds = new Rectangle(U(16), U(38), PW - U(4), U(20)) });
            if (any) hat.Controls.Add(new Btn(L.T("Motyw"), () => { canvas.Sel = null; BuildProps(); canvas.Invalidate(); }) { Bounds = new Rectangle(U(16) + PW - U(84), U(10), U(84), U(28)) }); py = U(66);
            if (e != null && !many)
            {
                nx = new NumField("X", e.X, -T.Width, T.Width, v => Set("x", () => e.X = v)); ny = new NumField("Y", e.Y, -T.Height, T.Height, v => Set("y", () => e.Y = v)); nw = new NumField(L.T("Szer."), e.W, 1, Math.Max(960, 2 * T.Width), v => Set("w", () => e.W = v)); nh = new NumField(L.T("Wys."), e.H, 1, Math.Max(960, 2 * T.Height), v => Set("h", () => e.H = v)); tips.SetToolTip(nw, L.T("Szerokość")); tips.SetToolTip(nh, L.T("Wysokość"));
                na = new NumField(L.T("Obrót"), e.Angle, -180, 180, v => Set("a", () => e.Angle = v)); tips.SetToolTip(na, L.T("Obrót w stopniach"));
                if (PW >= U(470)) Row(U(30), nx, ny, na, nw, nh); else { Row(U(30), nx, ny, na); py -= U(2); Row(U(30), nw, nh); }
            }
            if (many)
            {   // klocek albo kilka elementów: położenie całości
                var b = canvas.Bounds2; Action<int, int> go2 = (x, y) => Set("xy", () => { var n = canvas.Bounds2; foreach (var q in canvas.Sels) { q.X += x == int.MinValue ? 0 : x - n.X; q.Y += y == int.MinValue ? 0 : y - n.Y; } });
                nx = new NumField("X", b.X, -T.Width, T.Width, v => go2(v, int.MinValue)); ny = new NumField("Y", b.Y, -T.Height, T.Height, v => go2(int.MinValue, v)); Row(U(30), nx, ny);
            }
            if (any)
            {
                var l = Picks; int v0 = l.Count == 0 ? 100 : l[0].Opacity; bool busy = false; Slider sl = null; NumField num = null; Action<int> set = v => Set("Krycie", () => { foreach (var x in l) x.Opacity = v; });
                num = new NumField("%", v0, 5, 100, v => { if (busy) return; busy = true; sl.Value = v; sl.Invalidate(); busy = false; set(v); }) { After = true }; sl = new Slider(5, 100, v0, v => { if (busy) return; busy = true; num.Show(v); busy = false; set(v); });
                var t = new Lbl(L.T("Krycie"), 14); int tw = Ui.TextW(t.Text, Ui.F(14)) + U(10), nwid = U(66); t.SetBounds(U(16), py, tw, U(28)); num.SetBounds(U(16) + PW - nwid, py, nwid, U(28)); sl.SetBounds(U(16) + tw, py + U(1), PW - tw - nwid - U(8), U(26)); hat.Controls.Add(t); hat.Controls.Add(num); hat.Controls.Add(sl); py += U(32);
            }
            if (names.Length > 1) { hat.Controls.Add(new Tabs(names, at, go) { Bounds = new Rectangle(U(8), py, PW + U(16), U(36)) }); py += U(38); } if (hatH != py) { hatH = py; PlaceSide(); } into = right;
        }
        void PlaceSide() { int hh = U(50), rw = hat.Width; hat.SetBounds(hat.Left, hh + 1, rw, hatH); right.SetBounds(hat.Left, hh + 1 + hatH, rw, Math.Max(U(60), ClientSize.Height - hh - 1 - hatH)); }

        // ---------- pasek nad podglądem ----------

        void MakeAligner()
        {
            var n = new[] { L.T("Do lewej"), L.T("Do środka w poziomie"), L.T("Do prawej"), L.T("Do góry"), L.T("Do środka w pionie"), L.T("Do dołu"), L.T("Równe odstępy w poziomie"), L.T("Równe odstępy w pionie"), L.T("Odbij w poziomie"), L.T("Odbij w pionie") };
            for (int i = 0; i < 10; i++) { int k = i; var b = new AlignBtn(k, n[k], tips, () => { if (k < 6) Line(k); else if (k < 8) Spread(k == 7); else Mirror(k == 8); canvas.Focus(); }); aligns.Add(b); mid.Controls.Add(b); }
            savePart = new Btn(L.T("Zapisz jako klocek…"), SavePart) { BackColor = Ui.Bg, Quiet = true }; mid.Controls.Add(savePart); alignHint = new Lbl(L.T("Kliknij element, żeby go zmienić. Ctrl i kliknięcie zaznacza kilka."), 14) { BackColor = Ui.Bg }; mid.Controls.Add(alignHint); MakePen();
        }
        void PlaceAligner()
        {
            if (alignHint == null) return; bool pencil = canvas.Drawing, any = canvas.Sels.Count > 0 && !pencil && !canvas.Cropping; pencil |= canvas.Cropping; bool three = any && CanGroup && Units2().Count > 2; /* wnętrza jednego klocka nie rozsuwamy */ int x = U(18), y = U(12), w = U(34); int zr = mid.Width - U(12); helpBtn.SetBounds(zr -= U(28), y, U(28), U(30)); zoomBtn.Text = canvas.Zoom + "%"; zoomIn.SetBounds(zr -= U(30), y, U(30), U(30)); zoomBtn.SetBounds(zr -= U(76), y, U(76), U(30)); zoomOut.SetBounds(zr -= U(30), y, U(30), U(30)); foreach (int i in new[] { 0, 1, 2, 3, 4, 5, 8, 9, 6, 7 }) { bool show = i < 6 || i > 7 || three; if (i == 3 || i == 6 && three || i == 8) x += U(8); aligns[i].SetBounds(x, y, w, U(30)); aligns[i].Visible = any && show && x + w < zr; if (show) x += w + U(4); }
            savePart.SetBounds(zr - U(4) - savePart.Width, y, savePart.Width, U(30)); savePart.Visible = any && x < savePart.Location.X; alignHint.Text = canvas.Cropping ? L.T("Przeciągaj obraz w ramce, kółko go powiększa. Esc kończy.") : pencil ? L.T("Klikaj punkty albo rysuj, przeciągając. Enter kończy, Backspace cofa, Esc anuluje.") : L.T("Kliknij element, żeby go zmienić. Ctrl i kliknięcie zaznacza kilka."); alignHint.Tint = pencil ? Ui.Acc : Ui.Dim; alignHint.SetBounds(U(20), y, Math.Max(U(20), zr - U(24)), U(30)); alignHint.Visible = !any;
        }
    }
}
