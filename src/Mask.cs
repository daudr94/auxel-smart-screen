using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Auxel
{
    /// Maski: element ma listę "numer figury + działanie", stosowaną po kolei. '+' pokazuje wnętrze i sumuje się z poprzednimi, '-' wycina, '*' zostawia część wspólną.
    public static class Cutout
    {
        public struct Use { public int Key; public char Op; public Use(int k, char o) { Key = k; Op = o; } }
        public const string Ops = "+-*"; public const int Only = 4, Most = 8; // Only (w Does figury): sama maska, bez rysowania figury
        static readonly Random rnd = new Random();
        public static List<Use> Read(string s)
        {
            var l = new List<Use>(); if (string.IsNullOrEmpty(s)) return l;
            foreach (var p in s.Split(';')) { int k; if (p.Length > 1 && Ops.IndexOf(p[p.Length - 1]) >= 0 && int.TryParse(p.Substring(0, p.Length - 1), out k) && k != 0 && l.Count < Most) l.Add(new Use(k, p[p.Length - 1])); } return l;
        }
        public static string Write(IEnumerable<Use> l) { return string.Join(";", l.Select(u => u.Key.ToString() + u.Op).ToArray()); }
        public static Element Find(Theme t, int key) { return key == 0 ? null : t.Items.FirstOrDefault(x => x.Key == key && Figure.Is(x)); }
        /// Maski elementu, których figury są w motywie.
        public static List<Use> Of(Theme t, Element e) { return e.Masks == "" ? new List<Use>() : Read(e.Masks).Where(u => u.Key != e.Key && Find(t, u.Key) != null).ToList(); }
        public static List<Element> Under(Theme t, Element fig) { return fig.Key == 0 ? new List<Element>() : t.Items.Where(x => x != fig && x.Masks != "" && Read(x.Masks).Any(u => u.Key == fig.Key)).ToList(); }

        /// Zakłada maskę albo zmienia jej działanie.
        public static void Put(Theme t, Element e, Element fig, char op)
        {
            if (e == fig || !Figure.Is(fig)) return; if (fig.Key == 0) fig.Key = Fresh(t.Items); var l = Read(e.Masks).Where(u => Find(t, u.Key) != null).ToList(); int at = l.FindIndex(u => u.Key == fig.Key); if (at < 0 && l.Count >= Most) return;
            bool first = Under(t, fig).Count == 0; if (at >= 0) l[at] = new Use(fig.Key, op); else l.Add(new Use(fig.Key, op)); e.Masks = Write(l); if (!first) return;
            // wycinająca figura zasłoniłaby własną dziurę, a wypełniona zasłoniłaby swoją zawartość
            if (op == '-') fig.Does |= Only; else { int a = t.Items.IndexOf(fig), b = t.Items.IndexOf(e); if (a > b && b >= 0) { t.Items.RemoveAt(a); t.Items.Insert(b, fig); } }
        }
        public static void Take(Element e, int key) { e.Masks = Write(Read(e.Masks).Where(u => u.Key != key)); }
        static int Fresh(List<Element> l) { int k; lock (rnd) do k = rnd.Next(1, int.MaxValue); while (l.Any(x => x.Key == k)); return k; }
        /// Kopie figur dostają własne numery, a skopiowana z nimi zawartość trzyma się kopii.
        public static void Rekey(List<Element> copies, List<Element> all)
        {
            var map = new Dictionary<int, int>(); foreach (var x in copies) if (x.Key != 0 && all.Any(y => y != x && y.Key == x.Key)) { int k = Fresh(all); map[x.Key] = k; x.Key = k; }
            if (map.Count > 0) foreach (var x in copies) if (x.Masks != "") x.Masks = Write(Read(x.Masks).Select(u => new Use(map.ContainsKey(u.Key) ? map[u.Key] : u.Key, u.Op)));
        }
    }

    public partial class Renderer
    {
        class Cover2 { public byte[] A; public Rectangle Box; }
        readonly Dictionary<string, Cover2> covers = new Dictionary<string, Cover2>(); Bitmap veil; int figPart; // figPart: 0 cała figura, 1 samo wypełnienie, 2 sam obrys
        int[] line = new int[0];

        /// Zakrycie figury: 0..255 na każdy piksel ekranu, z gładkimi brzegami.
        byte[] Coverage(Theme t, Element f, Point at, DataView d, out string key)
        {
            int soft = (f.Does & Cutout.Only) > 0 || f.Erase ? f.Opacity : 100; bool there = Shown(f, d); key = !there ? "0" : f.Dots + "|" + f.X + "," + f.Y + "," + f.W + "," + f.H + "|" + f.Angle + "|" + at.X + "," + at.Y + "|" + f.Feather + "|" + soft;
            string k = t.Width + ":" + key; Cover2 c; if (covers.TryGetValue(k, out c)) return c.A; int tw = PxW(t), th = PxH(t), soften = f.Feather > 0 ? Px(f.Feather) : 0; var a = new byte[tw * th];
            if (there) using (var b = new Bitmap(tw, th, PixelFormat.Format32bppPArgb))
            {
                using (var g = Sheet(b)) using (var p = Outline(f, at)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.Half; g.FillPath(Brushes.White, p); }
                var bits = b.LockBits(new Rectangle(0, 0, tw, th), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); var row = new int[tw]; for (int y = 0; y < th; y++) { Marshal.Copy(IntPtr.Add(bits.Scan0, y * bits.Stride), row, 0, tw); for (int x = 0; x < tw; x++) a[y * tw + x] = (byte)(row[x] >> 24); } b.UnlockBits(bits);
                if (soften > 0) for (int i = 0; i < 2; i++) { Blur(a, tw, th, 1, tw, soften); Blur(a, th, tw, tw, 1, soften); }
                if (soft < 100) for (int i = 0; i < a.Length; i++) a[i] = (byte)(a[i] * soft / 100);
            }
            if (covers.Count > 40) covers.Clear(); covers[k] = new Cover2 { A = a }; return a;
        }
        /// Zarys figury na ekranie, z jej obrotem.
        static GraphicsPath Outline(Element f, Point at)
        {
            var p = Figure.Path(new RectangleF(f.X + at.X, f.Y + at.Y, f.W, f.H), f.Dots); if (f.Angle != 0) using (var m = new Matrix()) { m.RotateAt(f.Angle, new PointF(f.X + at.X + f.W / 2f, f.Y + at.Y + f.H / 2f)); p.Transform(m); } return p;
        }
        static void Blur(byte[] a, int n, int lines, int step, int next, int px)
        {
            int r = Math.Max(1, px / 2); var o = new byte[n]; for (int l = 0; l < lines; l++)
            {
                int at = l * next, sum = 0; for (int i = 0; i < n; i++) o[i] = a[at + i * step]; for (int i = -r; i <= r; i++) sum += o[Math.Max(0, Math.Min(n - 1, i))];
                for (int i = 0; i < n; i++) { a[at + i * step] = (byte)(sum / (2 * r + 1)); sum += o[Math.Min(n - 1, i + r + 1)] - o[Math.Max(0, i - r)]; }
            }
        }
        /// Wszystkie maski elementu złożone w jedną.
        Cover2 Mixed(Theme t, List<Cutout.Use> l, Func<Element, Point> at, DataView d)
        {
            string key = t.Width + "#"; var parts = new List<byte[]>(); foreach (var u in l) { var f = Cutout.Find(t, u.Key); string k; parts.Add(Coverage(t, f, at(f), d, out k)); key += u.Op + k + "/"; }
            Cover2 c; if (covers.TryGetValue(key, out c)) return c; var a = new byte[PxW(t) * PxH(t)]; bool cut = l[0].Op == '-'; if (cut) for (int i = 0; i < a.Length; i++) a[i] = 255; else Buffer.BlockCopy(parts[0], 0, a, 0, a.Length);
            for (int n = cut ? 0 : 1; n < l.Count; n++) { var m = parts[n]; char op = l[n].Op; for (int i = 0; i < a.Length; i++) { int v = a[i], w = m[i]; a[i] = (byte)(op == '-' ? v * (255 - w) / 255 : op == '*' ? v * w / 255 : v + w - v * w / 255); } }
            return covers[key] = new Cover2 { A = a, Box = Around(a, PxW(t), PxH(t)) };
        }
        static Rectangle Around(byte[] a, int w, int h)
        {
            int x0 = w, y0 = h, x1 = -1, y1 = -1; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (a[y * w + x] > 0) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; y1 = y; } return x1 < 0 ? Rectangle.Empty : Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1);
        }
        /// Rysuje na osobnej kartce, przycina ją maską i nakłada.
        void Veiled(Graphics g, Theme t, Cover2 c, Action<Graphics> draw, Element cast = null, string mask = "")
        {
            var r = c.Box; if (r.Width < 1 || r.Height < 1) return; int tw = PxW(t), th = PxH(t); if (veil == null || veil.Width != tw || veil.Height != th) { if (veil != null) veil.Dispose(); veil = new Bitmap(tw, th, PixelFormat.Format32bppPArgb); }
            using (var l = Sheet(veil)) { l.Clear(Color.Transparent); l.SmoothingMode = SmoothingMode.AntiAlias; l.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; l.InterpolationMode = InterpolationMode.HighQualityBicubic; l.PixelOffsetMode = PixelOffsetMode.Half; draw(l); }
            if (line.Length < r.Width) line = new int[tw]; var bits = veil.LockBits(new Rectangle(0, 0, tw, th), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
            try
            {
                for (int y = 0; y < r.Height; y++)
                {
                    var p = IntPtr.Add(bits.Scan0, (y + r.Y) * bits.Stride + r.X * 4); Marshal.Copy(p, line, 0, r.Width); int o = (y + r.Y) * tw + r.X;
                    for (int x = 0; x < r.Width; x++) { int m = c.A[o + x]; if (m == 255 || line[x] == 0) continue; if (m == 0) { line[x] = 0; continue; } uint v = (uint)line[x], n = (uint)m; line[x] = (int)(((v >> 24) * n / 255) << 24 | ((v >> 16 & 255) * n / 255) << 16 | ((v >> 8 & 255) * n / 255) << 8 | (v & 255) * n / 255); }
                    Marshal.Copy(line, 0, p, r.Width);
                }
            }
            finally { veil.UnlockBits(bits); }
            if (cast != null) CastVeil(g, t, cast, mask, r); var old = g.InterpolationMode; g.InterpolationMode = InterpolationMode.NearestNeighbor; if (dense == 1) g.DrawImage(veil, r, r.X, r.Y, r.Width, r.Height, GraphicsUnit.Pixel); else g.DrawImage(veil, new RectangleF(r.X / dense, r.Y / dense, r.Width / dense, r.Height / dense), r, GraphicsUnit.Pixel); g.InterpolationMode = old;
        }

        /// Jeden element z maskami, gumką i obrysem figury nad jej zawartością. last: figury użyte jako maski i miejsce ostatniego elementu z ich zawartości.
        void Item1(Graphics g, Theme t, int i, DataView d, Dictionary<Element, int> last, Func<Element, Point> at)
        {
            var e = t.Items[i]; bool fig = Figure.Is(e), used = fig && last != null && last.ContainsKey(e), only = used && (e.Does & Cutout.Only) > 0;
            if (fig && e.Erase && Shown(e, d) && !e.Hidden) { string k; var a = Coverage(t, e, at(e), d, out k); string ek = "E" + t.Width + k; Cover2 c; if (!covers.TryGetValue(ek, out c)) covers[ek] = c = new Cover2 { A = a, Box = Around(a, PxW(t), PxH(t)) }; Veiled(g, t, c, l => Background(l, t, d)); }
            if (Editing && fig && (only || e.Erase)) { var o = at(e); using (var p = Outline(e, o)) using (var q = new Pen(Color.FromArgb(130, 150, 150, 160), 1) { DashStyle = DashStyle.Dash }) g.DrawPath(q, p); }
            if (!only && !(fig && e.Erase && (e.Does & Figure.Line) == 0))
            {
                bool split = used && last[e] > i && (e.Does & Figure.Line) > 0; if (split) figPart = 1; else if (fig && e.Erase) figPart = 2; try { Lone(g, t, e, d, at); } finally { figPart = 0; }
            }
            if (last != null) foreach (var p in last) if (p.Value == i && (p.Key.Does & Cutout.Only) == 0 && (p.Key.Does & Figure.Line) > 0 && t.Items.IndexOf(p.Key) < i) { figPart = 2; try { Lone(g, t, p.Key, d, at); } finally { figPart = 0; } }
        }
        void Lone(Graphics g, Theme t, Element e, DataView d, Func<Element, Point> at)
        {
            var o = at(e); var l = e.Masks == "" ? null : Cutout.Of(t, e); if (l != null) l.RemoveAll(u => Cutout.Find(t, u.Key).Hidden); /* oko przy masce ją wyłącza */ Action<Graphics> draw = x => { var st = x.Save(); try { if (!o.IsEmpty) x.TranslateTransform(o.X, o.Y); if (e.Angle != 0) { var c = Tilt.Mid(e); x.TranslateTransform(c.X, c.Y); x.RotateTransform(e.Angle); x.TranslateTransform(-c.X, -c.Y); } Element1(x, t, e, d); } finally { x.Restore(st); } };
            if (l == null || l.Count == 0) { draw(g); return; } if (!Editing && (e.Hidden || !Shown(e, d))) return; bool cast = Casts(e) && !entering && !silent && figPart != 2; var mix = Mixed(t, l, at, d); silent = true; try { Veiled(g, t, mix, draw, cast ? e : null, cast ? string.Join("/", l.Select(u => { var f = Cutout.Find(t, u.Key); string k; Coverage(t, f, at(f), d, out k); return u.Op + k; }).ToArray()) + o : ""); } finally { silent = false; }
        }
        static Dictionary<Element, int> MaskUse(Theme t)
        {
            Dictionary<Element, int> r = null; for (int i = 0; i < t.Items.Count; i++) if (t.Items[i].Masks != "") foreach (var u in Cutout.Of(t, t.Items[i])) { if (r == null) r = new Dictionary<Element, int>(); r[Cutout.Find(t, u.Key)] = i; } return r;
        }
    }

    public partial class MainForm
    {
        static string OpName(char o) { return o == '-' ? L.T("Wytnij kształt") : o == '*' ? L.T("Część wspólna") : L.T("Pokaż wnętrze"); }
        /// Nazwa gotowego kształtu, dopóki użytkownik go nie zmienił.
        static string Shape_(Element f) { for (int i = 0; i < Figure.Names.Length; i++) if (f.Dots == Figure.Ready(i)) return L.T(Figure.Names[i]); return L.T("Własna figura"); }
        string FigName(Element f) { if (!string.IsNullOrEmpty(f.Name)) return f.Name; string n = Shape_(f); var l = T.Items.Where(x => Figure.Is(x) && string.IsNullOrEmpty(x.Name) && Shape_(x) == n).ToList(); return n + (l.Count > 1 ? " " + (l.IndexOf(f) + 1) : ""); }

        /// Maski elementu: lista figur z działaniem i dodawanie.
        void MaskProps(Element e)
        {
            var l = Cutout.Of(T, e); Part_(L.T("Maski"), l.Count > 0);
            for (int i = 0; i < l.Count; i++)
            {
                var u = l[i]; int n = i; var f = Cutout.Find(T, u.Key); Label(FigName(f));
                Row(U(32), Drop(OpName(u.Op), m => { foreach (char o in Cutout.Ops) { char q = o; m.Item(OpName(q), () => Do(() => Cutout.Put(T, e, f, q)), q == u.Op); } if (n > 0) { m.Items.Add(new ToolStripSeparator()); m.Item(L.T("Przesuń wyżej"), () => Do(() => { var q = Cutout.Of(T, e); var x = q[n]; q.RemoveAt(n); q.Insert(n - 1, x); e.Masks = Cutout.Write(q); })); } m.Items.Add(new ToolStripSeparator()); m.Item(L.T("Zdejmij maskę"), () => Do(() => Cutout.Take(e, u.Key))); }),
                    new Btn(L.T("Zmień kształt"), () => { canvas.Sels.Clear(); canvas.Sels.Add(f); canvas.Points = true; tabOne = 1; BuildProps(); canvas.Invalidate(); canvas.Focus(); }));
            }
            if (l.Count < Cutout.Most) Row(U(32), Drop(L.T("Dodaj maskę"), m =>
            {
                var p = m.Item(L.T("Nowa figura"), null); for (int i = 0; i < Figure.Names.Length; i++) { int n = i; m.Item(L.T(Figure.Names[i]), () => Do(() => NewMask(e, n)), false, p); }
                foreach (var f in T.Items.Where(x => x != e && Figure.Is(x) && !l.Any(u => u.Key == x.Key && x.Key != 0)).ToList()) { var q = f; m.Item(FigName(f), () => Do(() => Cutout.Put(T, e, q, '+'))); }
            }));
            Note(l.Count == 0 ? L.T("Maska to figura, która pokazuje albo wycina część elementu.") : l.Count > 1 ? L.T("Maski działają po kolei, od góry: każda dodaje, wycina albo zostawia część wspólną.") : L.T("Przycisk „Zmień kształt” pokazuje punkty maski."));
            if (l.Select(u => Cutout.Find(T, u.Key)).Any(f => (f.Does & Cutout.Only) > 0)) Flip(L.T("Maska rusza się razem z elementem"), l.Select(u => Cutout.Find(T, u.Key)).Where(f => (f.Does & Cutout.Only) > 0).All(f => !f.Loose), v => { foreach (var f in l.Select(u => Cutout.Find(T, u.Key))) f.Loose = !v; }, false);
        }
        /// Nowa niewidoczna figura dopasowana do elementu.
        void NewMask(Element e, int shape)
        {
            var r = e.Rect; int a = Math.Min(r.Width, r.Height); if (Math.Max(r.Width, r.Height) <= 2 * a) r = new Rectangle(r.X + (r.Width - a) / 2, r.Y + (r.Height - a) / 2, a, a);
            var f = new Element { Kind = Kind.Panel, Style = 6, X = r.X, Y = r.Y, W = r.Width, H = r.Height, Thickness = 3, Does = Figure.Fill | Cutout.Only, Dots = Figure.Ready(shape), Color = "#FFB994", Color2 = "#F6F1EA", Group = e.Group }; f.Block = e.Block; T.Items.Insert(T.Items.IndexOf(e), f); Cutout.Put(T, e, f, '+');
        }
        /// Figura jako maska dla innych i jako gumka.
        void MaskFor(Element f)
        {
            var l = Cutout.Under(T, f); Part_(L.T("Figura jako maska"), l.Count > 0 || f.Erase); var names = l.Select(KindName).ToList();
            Row(U(32), Drop(l.Count == 0 ? L.T("Wybierz elementy") : string.Join(", ", names.ToArray()), m => { for (int i = T.Items.Count - 1; i >= 0; i--) { var x = T.Items[i]; if (x == f) continue; bool on = l.Contains(x); m.Item(KindName(x), () => Do(() => { if (on) Cutout.Take(x, f.Key); else Cutout.Put(T, x, f, '+'); }), on); } }));
            if (l.Count > 0)
            {
                Func<Element, char> op = x => Cutout.Read(x.Masks).First(u => u.Key == f.Key).Op; char now = l.All(x => op(x) == op(l[0])) ? op(l[0]) : '\0'; Row(U(32), Drop(now == '\0' ? L.T("Różnie") : OpName(now), m => { foreach (char o in Cutout.Ops) { char q = o; m.Item(OpName(q), () => Do(() => { foreach (var x in l) Cutout.Put(T, x, f, q); }), q == now); } }));
                Flip(L.T("Ukryj figurę, zostaw samą maskę"), (f.Does & Cutout.Only) > 0, v => Bit(f, Cutout.Only, v));
            }
            if (l.Count == 0 && !f.Erase) Row(U(32), new Btn(L.T("Wstaw obraz do figury"), () => PickImage(p => Inside(f, p), false)));
            Flip(L.T("Gumka: kasuj wszystko pod spodem"), f.Erase, v => f.Erase = v); if (f.Erase) Note(L.T("Figura robi dziurę aż do tła motywu we wszystkim, co leży pod nią na liście warstw.")); if (l.Count > 0 || f.Erase) SlideRow(L.T("Miękka krawędź"), 0, 40, f.Feather, "px", v => f.Feather = v);
        }
        /// Zaznaczenie, które da się zmaskować: figury i to, co mają przyciąć. Same figury: maską jest ta na wierzchu.
        bool MaskSplit(out List<Element> figs, out List<Element> rest)
        {
            var p = Picks; figs = p.Where(Figure.Is).ToList(); rest = p.Where(x => !Figure.Is(x)).ToList(); if (rest.Count == 0 && figs.Count > 1) { rest = figs.Take(figs.Count - 1).ToList(); figs = figs.Skip(figs.Count - 1).ToList(); } return figs.Count > 0 && rest.Count > 0;
        }
        void MaskPicked(char op) { List<Element> f, r; if (!MaskSplit(out f, out r)) return; Do(() => { foreach (var x in r) foreach (var y in f) { if (Cutout.Read(x.Masks).Any(u => u.Key == y.Key && y.Key != 0)) Cutout.Put(T, x, y, op); else AsMask(x, y, op); } }); canvas.Invalidate(); }
    }
}
