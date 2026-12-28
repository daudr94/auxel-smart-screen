using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Auxel
{
    /// Auta na autostradzie i konsole statku.
    public partial class Renderer
    {
        static readonly Dictionary<string, GraphicsPath> sketches = new Dictionary<string, GraphicsPath>();
        /// Kształt zapisany jak w SVG, wielkimi literami: M, L, Q, C, Z.
        static GraphicsPath Sketch(string s)
        {
            GraphicsPath p; lock (sketches) if (sketches.TryGetValue(s, out p)) return p; p = new GraphicsPath(FillMode.Winding); PointF at = PointF.Empty;
            foreach (Match m in Regex.Matches(s, "([MLQCZ])([^MLQCZ]*)"))
            {
                var n = Regex.Matches(m.Groups[2].Value, @"-?\d+(\.\d+)?"); var v = new PointF[n.Count / 2]; for (int i = 0; i < v.Length; i++) v[i] = new PointF(float.Parse(n[i * 2].Value, CultureInfo.InvariantCulture), float.Parse(n[i * 2 + 1].Value, CultureInfo.InvariantCulture));
                switch (m.Groups[1].Value[0])
                {
                    case 'M': p.StartFigure(); at = v[0]; break; case 'L': foreach (var q in v) { p.AddLine(at, q); at = q; } break; case 'Z': p.CloseFigure(); break;
                    case 'Q': for (int i = 0; i + 1 < v.Length; i += 2) { PointF c = v[i], e = v[i + 1]; p.AddBezier(at, new PointF(at.X + (c.X - at.X) * 2 / 3, at.Y + (c.Y - at.Y) * 2 / 3), new PointF(e.X + (c.X - e.X) * 2 / 3, e.Y + (c.Y - e.Y) * 2 / 3), e); at = e; } break;
                    case 'C': for (int i = 0; i + 2 < v.Length; i += 3) { p.AddBezier(at, v[i], v[i + 1], v[i + 2]); at = v[i + 2]; } break;
                }
            }
            lock (sketches) sketches[s] = p; return p;
        }

        /// Auto od przodu albo od tyłu. x to środek, y to droga, w to szerokość; z daleka zostają tylko bryła, szyba i światła.
        static void Vehicle(Graphics g, float x, float y, float w, bool front, bool van, Color body, Color glass, Color lamp, int al)
        {
            var st = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(w / 100, w / 100); g.TranslateTransform(-50, -72); bool mid = w > 15, full = w > 30;
            Action<string, Color> f = (s, c) => { using (var b = new SolidBrush(Color.FromArgb(c.A * al / 255, c))) g.FillPath(b, Sketch(s)); };
            Color dark = Col.Mix(body, Color.Black, .82), low = Col.Mix(body, Color.Black, .45), hi = Col.Mix(body, Color.White, .28);
            if (mid) { using (var b = new SolidBrush(Color.FromArgb(al * 110 / 255, 0, 0, 0))) g.FillEllipse(b, 0, 67, 100, 10); }
            f("M8 54L25 54L25 71L9 71Z M75 54L92 54L91 71L75 71Z", Color.FromArgb(10, 8, 16));
            if (!van)
            {
                f("M20 34C25 20 28 11 34 8Q50 5 66 8C72 11 75 20 80 34Z", low); f("M26 32C30 21 33 14 36 12Q50 9.5 64 12C67 14 70 21 74 32Z", glass); if (full) f("M36 31L44 11.3L50 11L43 31Z", Color.FromArgb(36, 255, 255, 255));
                if (mid) f("M13 32Q6 32 6 27Q11 25 17 29Z M87 32Q94 32 94 27Q89 25 83 29Z", low);
                f("M4 60C2 46 6 37 14 33Q50 27 86 33C94 37 98 46 96 60Q95 65 88 65L12 65Q5 65 4 60Z", body); f("M12 35Q50 29 88 35Q93 38 94.5 43Q50 35 5.5 43Q7 38 12 35Z", Color.FromArgb(150, hi));
            }
            else
            {
                if (mid) f("M12 22L4 22L4 34L12 34Z M88 22L96 22L96 34L88 34Z", low); f("M12 42L16 2Q17 -4 23 -5L77 -5Q83 -4 84 2L88 42Z", body); f("M17 0Q18 -4 23 -4.5L77 -4.5Q82 -4 83 0Z", Color.FromArgb(160, hi));
                if (front) { f("M20 32L23 7Q50 4 77 7L80 32Z", glass); if (full) f("M34 32L42 6L50 5.5L43 32Z", Color.FromArgb(36, 255, 255, 255)); } else f("M22 24L24 7L48.5 7L48.5 24Z M78 24L76 7L51.5 7L51.5 24Z", glass);
                f("M6 60L8 40Q9 35 14 34L86 34Q91 35 92 40L94 60Q94 65 88 65L12 65Q6 65 6 60Z", body); if (!front && mid) f("M49.3 0L50.7 0L50.7 57L49.3 57Z", dark);
            }
            f("M5 57L95 57Q95 65 88 66L12 66Q5 65 5 57Z", dark);
            if (front) { if (mid) f("M34 45L66 45L62 55L38 55Z", Col.Mix(dark, Color.Black, .5)); if (full) f("M36 48L64 48L64 49L36 49Z M37.5 51L62.5 51L62.5 52L37.5 52Z", Color.FromArgb(150, hi)); f(mid ? "M7 42L30 46L28 53L11 52Q6 49 7 42Z M93 42L70 46L72 53L89 52Q94 49 93 42Z" : "M5 40L31 43L31 55L5 55Z M95 40L69 43L69 55L95 55Z", Col.Mix(lamp, Color.White, .5)); }
            else { f(van ? mid ? "M8 38L16 38L16 55L8 55Z M92 38L84 38L84 55L92 55Z" : "M5 36L20 36L20 56L5 56Z M95 36L80 36L80 56L95 56Z" : mid ? "M7 40L31 44L31 50L10 51Q5 49 7 40Z M93 40L69 44L69 50L90 51Q95 49 93 40Z" : "M5 39L33 42L33 52L5 52Z M95 39L67 42L67 52L95 52Z", Col.Mix(lamp, Color.White, .1)); if (full && !van) f("M31 45L69 45L69 46.4L31 46.4Z", Color.FromArgb(150, lamp)); }
            if (mid) f(front || van ? "M42 58L58 58L58 63L42 63Z" : "M41 50L59 50L59 55.5L41 55.5Z", Color.FromArgb(214, 210, 222)); if (full && !front && !van) f("M17 62L25 62L25 65L17 65Z M75 62L83 62L83 65L75 65Z", Color.FromArgb(120, 120, 126)); g.Restore(st);
        }

        /// Konsola: obudowa z ekranem jak ze starego monitora. Odczyty kładzie się na niej jako zwykłe elementy.
        /// Color = obudowa, Color2 = ekran, Thickness = ramka, Align = w którą stronę jest skręcona.
        public const int ConsoleLines = 1;
        static void ConsoleBox(Graphics g, Element e, Color c, Color glow)
        {
            var r = (RectangleF)e.Rect; if (r.Width < 12 || r.Height < 12) return; int A = c.A; float t = Math.Max(2, Math.Min(e.Thickness, Math.Min(r.Width, r.Height) / 3)), s = Math.Min(t * .8f, 6), q = Math.Min(4, t), l = e.Align == 2 ? s : 0, d = e.Align == 0 ? s : 0; Func<double, Color, Color> k = (m, to) => Color.FromArgb(A, Col.Mix(c, to, m));
            using (var p = new GraphicsPath())
            {
                float x1 = r.X + s * .45f, x2 = r.Right - s * .45f, top = r.Y; p.AddPolygon(Pts(x1 + q, top + d, x2 - q, top + l, x2, top + l + q, r.Right, r.Bottom - 1, r.X, r.Bottom - 1, x1, top + d + q));
                using (var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), k(.24, Color.White), k(.34, Color.Black), 90f)) g.FillPath(b, p); using (var n = new Pen(Color.FromArgb(A * 170 / 255, 0, 0, 0), 1)) g.DrawPath(n, p); using (var n = new Pen(k(.5, Color.White), 1)) g.DrawLine(n, x1 + q, top + d + 1, x2 - q, top + l + 1);
            }
            if (t >= 6) foreach (float x in new[] { r.X + 2, r.Right - 5 }) { using (var b = new SolidBrush(k(.42, Color.White))) g.FillEllipse(b, x, r.Bottom - 6, 3, 3); }
            var o = RectangleF.Inflate(r, -t, -t); if (t >= 5) { o.Y += s * .4f; o.Height -= s * .4f; } float rad = Math.Min(e.Radius, Math.Min(o.Width, o.Height) / 2); var ring = RectangleF.Inflate(o, Math.Min(2.5f, t - 1.5f), Math.Min(2.5f, t - 1.5f)); using (var p = Round(ring, rad + 2)) using (var b = new SolidBrush(Color.FromArgb(A, Col.Mix(c, Color.Black, .86)))) g.FillPath(b, p);
            using (var p = Round(o, rad))
            {
                using (var b = new SolidBrush(Color.FromArgb(A, Col.Mix(glow, Color.Black, .93)))) g.FillPath(b, p); var st = g.Save(); g.SetClip(p, CombineMode.Intersect); Glow(g, o.X + o.Width / 2, o.Y + o.Height * .45f, o.Width * .7f, o.Height * .85f, Color.FromArgb(A * 60 / 255, glow));
                if ((e.Does & ConsoleLines) > 0) using (var b = new SolidBrush(Color.FromArgb(A * 62 / 255, 0, 0, 0))) for (float y = o.Y + 1; y < o.Bottom; y += 3) g.FillRectangle(b, o.X, y, o.Width, 1);
                using (var b = new SolidBrush(Color.FromArgb(A * 13 / 255, 255, 255, 255))) g.FillPolygon(b, Pts(o.X, o.Y, o.X + o.Width * .66f, o.Y, o.X + o.Width * .4f, o.Y + o.Height * .45f, o.X, o.Y + o.Height * .62f)); g.Restore(st);
                using (var n = new Pen(Color.FromArgb(A, Col.Mix(glow, Color.Black, .62)), 1)) g.DrawPath(n, p);
            }
        }
    }
}
