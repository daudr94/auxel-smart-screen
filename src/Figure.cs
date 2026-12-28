using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;

namespace Auxel
{
    /// Punkt figury. W zapisie 0..1000 w poprzek ramki elementu, więc figura rośnie razem z nią. Round: 0 ostry róg, 100 najłagodniejszy.
    public struct Peg { public double X, Y; public int Round; public Peg(double x, double y, int r = 0) { X = x; Y = y; Round = r; } }

    /// Własna figura: zamknięty kształt z punktów.
    public static class Figure
    {
        public const int Fill = 1, Line = 2, Open = 8, Most = 120, Oval = 17;
        public static bool IsOpen(Element e) { return Is(e) && (e.Does & Open) > 0; }
        public static bool Is(Element e) { return e != null && e.Kind == Kind.Panel && e.Style == 6; }

        public static List<Peg> Read(string s)
        {
            var l = new List<Peg>(); if (!string.IsNullOrEmpty(s)) foreach (var p in s.Split(';'))
            {
                var v = p.Split(','); double x, y; int r = 0; if (v.Length < 2 || !double.TryParse(v[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x) || !double.TryParse(v[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y) || double.IsNaN(x + y) || double.IsInfinity(x + y)) continue;
                if (v.Length > 2) int.TryParse(v[2], out r); l.Add(new Peg(Math.Max(-1000, Math.Min(2000, x)), Math.Max(-1000, Math.Min(2000, y)), Math.Max(0, Math.Min(100, r)))); if (l.Count >= Most) break;
            }
            return l.Count >= 3 ? l : new List<Peg> { new Peg(500, 0), new Peg(1000, 1000), new Peg(0, 1000) };
        }
        public static string Write(IEnumerable<Peg> l) { return string.Join(";", l.Select(d => d.X.ToString("0.##", CultureInfo.InvariantCulture) + "," + d.Y.ToString("0.##", CultureInfo.InvariantCulture) + (d.Round > 0 ? "," + d.Round : "")).ToArray()); }

        /// Punkty w miejscach na ekranie.
        public static List<Peg> Out(Element e) { return Read(e.Dots).Select(d => new Peg(e.X + d.X * e.W / 1000, e.Y + d.Y * e.H / 1000, d.Round)).ToList(); }
        /// Zapisuje punkty z ekranu i dopasowuje do nich ramkę elementu.
        public static void Put(Element e, List<Peg> l)
        {
            double x0 = l.Min(d => d.X), y0 = l.Min(d => d.Y), x1 = l.Max(d => d.X), y1 = l.Max(d => d.Y); e.X = (int)Math.Floor(x0 + .001); e.Y = (int)Math.Floor(y0 + .001); e.W = Math.Max(1, (int)Math.Ceiling(x1 - .001) - e.X); e.H = Math.Max(1, (int)Math.Ceiling(y1 - .001) - e.Y);
            e.Dots = Write(l.Select(d => new Peg((d.X - e.X) * 1000 / e.W, (d.Y - e.Y) * 1000 / e.H, d.Round)));
        }
        public static GraphicsPath Path(RectangleF r, string dots, bool open = false) { return Path(Read(dots).Select(d => new Peg(r.X + d.X * r.Width / 1000, r.Y + d.Y * r.Height / 1000, d.Round)).ToList(), open); }
        public static GraphicsPath Path(List<Peg> l, bool open = false)
        {
            var p = new GraphicsPath(FillMode.Winding); int n = l.Count; PointF? last = null; Func<double, double, PointF> F = (x, y) => new PointF((float)x, (float)y);
            for (int i = 0; i < n; i++)
            {
                Peg a = l[(i + n - 1) % n], b = l[i], c = l[(i + 1) % n]; double la = Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)), lc = Math.Sqrt((c.X - b.X) * (c.X - b.X) + (c.Y - b.Y) * (c.Y - b.Y)), d = open && (i == 0 || i == n - 1) ? 0 : Math.Min(la, lc) * b.Round / 200;
                if (d < .3) { var q = F(b.X, b.Y); if (last != null) p.AddLine(last.Value, q); last = q; continue; }
                PointF s = F(b.X + (a.X - b.X) * d / la, b.Y + (a.Y - b.Y) * d / la), t = F(b.X + (c.X - b.X) * d / lc, b.Y + (c.Y - b.Y) * d / lc); if (last != null) p.AddLine(last.Value, s);
                p.AddBezier(s, F(s.X + (b.X - s.X) * .6667, s.Y + (b.Y - s.Y) * .6667), F(t.X + (b.X - t.X) * .6667, t.Y + (b.Y - t.Y) * .6667), t); last = t;
            }
            if (!open) p.CloseFigure(); return p;
        }

        /// Nowy punkt na boku nr i, w części t jego długości (0..1). Sąsiednie rogi zachowują swój łuk, więc sam podział nie zmienia wyglądu.
        public static void Split(List<Peg> l, int i, double t)
        {
            int n = l.Count; Func<Peg, Peg, double> D = (p, q) => Math.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Y - q.Y) * (p.Y - q.Y)); Peg a = l[i], b = l[(i + 1) % n], a0 = l[(i + n - 1) % n], b1 = l[(i + 2) % n]; double s = D(a, b), la = D(a0, a), lb = D(b, b1);
            Func<int, double, double, int> R = (r, was, now) => r == 0 || now < .01 ? r : (int)Math.Min(100, Math.Round(r * was / now)); a.Round = R(a.Round, Math.Min(la, s), Math.Min(la, s * t)); b.Round = R(b.Round, Math.Min(lb, s), Math.Min(lb, s * (1 - t)));
            l[i] = a; l[(i + 1) % n] = b; l.Insert(i + 1, new Peg(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t));
        }

        // ---------- gotowe kształty ----------

        static string Ring(int n, double inner, double turn)
        {
            var l = new List<Peg>(); int m = inner > 0 ? 2 * n : n; for (int i = 0; i < m; i++) { double a = (turn + 360.0 * i / m) * Math.PI / 180, r = inner > 0 && i % 2 == 1 ? inner : 1; l.Add(new Peg(Math.Sin(a) * r, -Math.Cos(a) * r)); }
            double x0 = l.Min(d => d.X), y0 = l.Min(d => d.Y), w = l.Max(d => d.X) - x0, h = l.Max(d => d.Y) - y0; return Write(l.Select(d => new Peg((d.X - x0) * 1000 / w, (d.Y - y0) * 1000 / h)));
        }
        public static readonly string[] Names = { "Trójkąt", "Romb", "Trapez", "Równoległobok", "Pięciokąt", "Sześciokąt", "Ośmiokąt", "Gwiazda", "Strzałka", "Grot", "Krzyż", "Błyskawica", "Serce", "Kropla", "Dymek", "Herb", "Samochód", "Koło", "Wybuch", "Chmurka" };
        static readonly string[] made =
        {
            "500,0;1000,1000;0,1000", "500,0;1000,500;500,1000;0,500", "220,0;780,0;1000,1000;0,1000", "260,0;1000,0;740,1000;0,1000", Ring(5, 0, 0), "250,0;750,0;1000,500;750,1000;250,1000;0,500", Ring(8, 0, 22.5), Ring(5, .42, 0),
            "0,300;580,300;580,0;1000,500;580,1000;580,700;0,700", "0,0;650,0;1000,500;650,1000;0,1000;350,500", "330,0;670,0;670,330;1000,330;1000,670;670,670;670,1000;330,1000;330,670;0,670;0,330;330,330",
            "560,0;120,580;440,580;340,1000;880,380;540,380;760,0", "500,240;640,0,100;1000,0,100;1000,480,60;500,1000;0,480,60;0,0,100;360,0,100", "500,0;800,400,40;1000,690,80;900,1000,100;500,1000,30;100,1000,100;0,690,80;200,400,40",
            "0,0,40;1000,0,40;1000,740,40;480,740;250,1000;280,740;0,740,40", "0,130;500,0;1000,130;960,640,70;500,1000;40,640,70", "0,560,60;200,440,40;340,60,50;700,60,50;860,440,40;1000,540,60;1000,860,30;890,860;870,640,90;720,640,90;700,860;300,860;280,640,90;130,640,90;110,860;0,860,30",
            Round_(8, 1.0806), Ring(16, .62, 0), "120,420,100;180,150,100;400,120,100;520,0,100;760,40,100;840,240,100;1000,340,100;1000,640,100;860,760,100;800,980,100;540,900,100;380,1000,100;200,900,100;160,740,100;0,700,100;0,480,100"
        };
        /// Koło z gładkich łuków; rozciąga się w owal.
        static string Round_(int n, double r) { return Write(Enumerable.Range(0, n).Select(i => new Peg(500 + 500 * r * Math.Sin(i * 2 * Math.PI / n), 500 - 500 * r * Math.Cos(i * 2 * Math.PI / n), 100))); }
        /// Gwiazda o wybranej liczbie i głębokości ramion (w %).
        public static string Burst(int arms, int deep) { return Ring(Math.Max(3, Math.Min(Most / 2, arms)), 1 - Math.Max(3, Math.Min(95, deep)) / 100.0, 0); }
        public static bool Spiky(Element e) { if (e.Arms > 0 && e.Dots == Burst(e.Arms, e.Deep)) return true; if (e.Dots == made[7]) { e.Arms = 5; e.Deep = 58; return true; } if (e.Dots == made[18]) { e.Arms = 16; e.Deep = 38; return true; } return false; }
        public static string Ready(int i) { return made[i]; }
        /// Odbicie i obrót o ćwierć; kolejność punktów zostaje.
        public static void Mirror(Element e, bool across) { e.Dots = Write(Read(e.Dots).Select(d => across ? new Peg(1000 - d.X, d.Y, d.Round) : new Peg(d.X, 1000 - d.Y, d.Round))); }
        public static void Turn(Element e) { e.Dots = Write(Read(e.Dots).Select(d => new Peg(1000 - d.Y, d.X, d.Round))); int cx = e.X * 2 + e.W, cy = e.Y * 2 + e.H, w = e.H; e.H = e.W; e.W = w; e.X = (cx - e.W) / 2; e.Y = (cy - e.H) / 2; }
        public static void Round(Element e, int r) { e.Dots = Write(Read(e.Dots).Select(d => new Peg(d.X, d.Y, r))); }
    }
}
