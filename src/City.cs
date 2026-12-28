using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;

namespace Auxel
{
    /// Miasto: panorama, autostrada, wieżowce grające z muzyką, widok z lotu ptaka, dach i ściana budynku.
    /// Color = światła okien, Color2 = łuna, Color3 = budynki, Color4 = niebo, WarnColor = alarm i światła ostrzegawcze.
    public partial class Renderer
    {
        public static double Lat = 52.2, Lon = 21;
        public const int CityWeather = 2, CityWater = 4, CityTraffic = 8, CitySweep = 16;
        public static IEnumerable<string> CityNeeds(Element e) { yield return e.Source ?? ""; yield return e.Source2 ?? ""; yield return e.Source3 ?? ""; if ((e.Does & CityWeather) > 0 && e.Style != 2 && e.Style < 4) yield return "weather.temp"; }

        class Tower { public int X, W, H, Kind, Top, Part; public bool Beacon; }
        class CityState { public double[] V = new double[3]; public long At; public double Wait; public double Road; public string Key; public Bitmap Back; public string TKey; public List<Tower> Near, Mid; }
        readonly Dictionary<Element, CityState> cities = new Dictionary<Element, CityState>();
        void CityForget() { foreach (var q in cities.Values) if (q.Back != null) q.Back.Dispose(); cities.Clear(); }

        static double Rnd(int n) { uint x = (uint)n * 2654435761u + 0x9E37u; x ^= x >> 15; x *= 2246822519u; x ^= x >> 13; x *= 3266489917u; x ^= x >> 16; return (x & 0xFFFFFF) / 16777216.0; }
        static double Clamp01(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

        /// Wysokość słońca w stopniach dla miasta z ustawień pogody.
        public static double SunAt(DateTime t)
        {
            double off = TimeZoneInfo.Local.GetUtcOffset(t).TotalHours, h = t.Hour + t.Minute / 60.0 + Lon / 15 - off, de = -23.44 * Math.Cos(2 * Math.PI * (t.DayOfYear + 10) / 365.0) * Math.PI / 180, la = Lat * Math.PI / 180, ha = (h - 12) * 15 * Math.PI / 180;
            return Math.Asin(Math.Sin(la) * Math.Sin(de) + Math.Cos(la) * Math.Cos(de) * Math.Cos(ha)) * 180 / Math.PI;
        }

        struct Sky { public Color Top, Mid, Low, Wall; public double Day, Glow; }
        static Sky SkyOf(Element e, DateTime now, int code)
        {
            double sun = e.Mood == 1 ? 1 : e.Mood == 2 ? 40 : e.Mood == 3 ? -30 : Math.Round(SunAt(now)), day = Clamp01((sun + 1) / 13), glow = Clamp01(1 - Math.Abs(sun - 1) / 9); Color top = Col.Parse(e.Color4), low = Col.Parse(e.Color2), wall = Col.Parse(e.Color3); var s = new Sky { Day = day, Glow = glow };
            Color nt = Col.Mix(top, wall, .62), nm = Col.Mix(top, wall, .2), nl = Col.Mix(top, low, .5), dt = Col.Mix(Color.FromArgb(0x1F, 0x5C, 0xA8), top, .3), dm = Col.Mix(Color.FromArgb(0x4C, 0x8C, 0xC8), top, .2), dl = Col.Mix(Color.FromArgb(0xA6, 0xCC, 0xE8), low, .22);
            s.Top = Col.Mix(Col.Mix(nt, dt, day), top, glow * .7); s.Mid = Col.Mix(Col.Mix(nm, dm, day), Col.Mix(top, low, .55), glow * .85); s.Low = Col.Mix(Col.Mix(nl, dl, day), Col.Mix(low, Color.White, .22), glow * .9);
            if (code >= 3) { var grey = Color.FromArgb(0x5E, 0x66, 0x74); double k = code >= 51 ? .5 : .3; s.Top = Col.Mix(s.Top, Col.Mix(grey, wall, .35 + .4 * (1 - day)), k); s.Mid = Col.Mix(s.Mid, Col.Mix(grey, wall, .5 * (1 - day)), k); s.Low = Col.Mix(s.Low, Col.Mix(grey, low, .3), k * .7); }
            s.Wall = Col.Mix(wall, Col.Mix(s.Mid, wall, .4), day * .45); return s;
        }

        static List<Tower> Build(int w, int max, int wmin, int wmax, double low, int seed, bool crown)
        {
            var l = new List<Tower>(); int x = -4, i = seed; while (x < w)
            {
                int bw = wmin + (int)(Rnd(i * 5 + 1) * (wmax - wmin)); double mid = 1 - .32 * Math.Abs((x + bw / 2.0) / w - .5) * 2, r = Rnd(i * 5 + 2); int h = (int)(max * mid * (low + (1 - low) * r * r)); if (i % 5 == 2) h = (int)(max * mid * (.82 + .18 * r));
                l.Add(new Tower { X = x, W = bw, H = Math.Max(12, h), Kind = (int)(Rnd(i * 5 + 3) * 3), Top = crown ? (int)(Rnd(i * 5 + 4) * 6) : 0, Beacon = h > max * .74, Part = Math.Max(0, Math.Min(2, (x + bw / 2) * 3 / Math.Max(1, w))) }); x += bw + (Rnd(i * 5) < .35 ? 2 + (int)(Rnd(i * 9) * 5) : 0); i++;
            }
            return l;
        }
        static int CrownH(Tower t) { return t.Top == 1 ? 8 : t.Top == 2 ? t.W / 2 : t.Top == 3 ? 26 : t.Top == 4 ? 7 : t.Top == 5 ? 10 : 0; }
        static void Body(Graphics g, Tower t, int ground, Color c, Color edge)
        {
            int y = ground - t.H; float cx = t.X + t.W / 2f; using (var b = new SolidBrush(c))
            {
                g.FillRectangle(b, t.X, y, t.W, t.H);
                if (t.Top == 1) { g.FillRectangle(b, t.X + 4, y - 5, t.W - 8, 5); g.FillRectangle(b, t.X + 9, y - 8, Math.Max(2, t.W - 18), 3); }
                else if (t.Top == 2) g.FillPolygon(b, new[] { new PointF(t.X, y + 1), new PointF(t.X + t.W, y - t.W / 2f), new PointF(t.X + t.W, y + 1) });
                else if (t.Top == 3) { g.FillPolygon(b, new[] { new PointF(t.X + 3, y), new PointF(cx - 2, y - 12), new PointF(cx + 2, y - 12), new PointF(t.X + t.W - 3, y) }); g.FillRectangle(b, cx - 1, y - 26, 2, 16); }
                else if (t.Top == 4) { g.FillRectangle(b, t.X + t.W * .2f, y - 7, t.W * .28f, 7); g.FillRectangle(b, t.X + t.W * .62f, y - 4, t.W * .2f, 4); }
                else if (t.Top == 5) g.FillEllipse(b, t.X + 2, y - 10, t.W - 4, 20);
            }
            using (var b = new SolidBrush(edge)) g.FillRectangle(b, t.X, y, 1, t.H);
        }
        static void Grid(Tower t, out int ww, out int wh, out int sx, out int sy) { if (t.Kind == 0) { ww = 3; wh = 4; sx = 7; sy = 9; } else if (t.Kind == 1) { ww = 7; wh = 3; sx = 10; sy = 8; } else { ww = 2; wh = 7; sx = 6; sy = 11; } }
        /// Każde okno ma swój próg: zapala się, gdy odczyt go przekroczy, więc liczba świateł idzie dokładnie za odczytem.
        static void Windows(List<Tower> l, int ground, int foot, Func<Tower, int, double, bool> on, List<Rectangle>[] into, Func<Tower, double, int> shade)
        {
            int n = 0; foreach (var t in l)
            {
                int ww, wh, sx, sy; Grid(t, out ww, out wh, out sx, out sy); int cols = Math.Max(1, (t.W - 6 + sx - ww) / sx), x0 = t.X + (t.W - (cols * sx - (sx - ww))) / 2, y0 = ground - t.H + 6; n += 1000;
                for (int y = y0, r = 0; y + wh < ground - foot; y += sy, r++) for (int c = 0; c < cols; c++) { int id = n + r * 40 + c; double q = Rnd(id); if (on(t, x0 + c * sx, q)) into[shade(t, Rnd(id + 77777))].Add(new Rectangle(x0 + c * sx, y, ww, wh)); }
            }
        }
        static void Fill(Graphics g, List<Rectangle> l, Color c) { if (l.Count > 0) using (var b = new SolidBrush(c)) g.FillRectangles(b, l.ToArray()); }
        static void Glow(Graphics g, float x, float y, float rx, float ry, Color c)
        {
            if (rx < 1 || ry < 1) return; using (var p = new GraphicsPath()) { p.AddEllipse(x - rx, y - ry, rx * 2, ry * 2); using (var b = new PathGradientBrush(p) { CenterPoint = new PointF(x, y), CenterColor = c, SurroundColors = new[] { Color.FromArgb(0, c) } }) g.FillPath(b, p); }
        }
        static void SkyFill(Graphics g, Rectangle r, Sky s)
        {
            if (r.Height < 2) return; using (var b = new LinearGradientBrush(new Rectangle(r.X, r.Y - 1, r.Width, r.Height + 2), s.Top, s.Low, 90f)) { b.InterpolationColors = new ColorBlend { Colors = new[] { s.Top, s.Mid, s.Low }, Positions = new[] { 0, .58f, 1 } }; g.FillRectangle(b, r); }
        }

        void City(Graphics g, Element e, DataView d)
        {
            long now = Millis(); CityState s; if (cities.Count > 40) CityForget(); if (!cities.TryGetValue(e, out s)) cities[e] = s = new CityState { At = now, V = new[] { -1.0, -1, -1 } };
            bool quiet = Still || !Motion.On; double dt = quiet ? 0 : Math.Min(1, (now - s.At) / 1000.0); s.At = now; var src = new[] { e.Source, e.Source2, e.Source3 }; bool[] bad = new bool[3]; bool moving = false;
            for (int i = 0; i < 3; i++)
            {
                string id = string.IsNullOrEmpty(src[i]) ? e.Source : src[i]; double v = string.IsNullOrEmpty(id) ? 0 : d.Num(id), to = string.IsNullOrEmpty(id) ? 0 : Part(id, v, d); bad[i] = e.Warn > 0 && !double.IsNaN(v) && v >= e.Warn; if (string.IsNullOrEmpty(id)) to = .04;
                if (s.V[i] < 0 || quiet) s.V[i] = to; else { s.V[i] += (to - s.V[i]) * Math.Min(1, dt * ((e.Does & CitySweep) > 0 ? 8 : 1.6)); if (Math.Abs(to - s.V[i]) > .004) moving = true; else s.V[i] = to; }
            }
            var st = g.Save(); g.SetClip(e.Rect, CombineMode.Intersect); g.TranslateTransform(e.X, e.Y);
            switch (e.Style) { case 1: Highway(g, e, d, s, now, dt, quiet); break; case 2: Dancers(g, e, d); break; case 3: Aerial(g, e, d, s, now, quiet); break; case 4: Rooftop(g, e, s); break; case 5: Facade(g, e, s); break; default: Panorama(g, e, d, s, bad, now, quiet); break; }
            g.Restore(st); if (moving) Next(Motion.Slow ? 400 : Math.Max(Motion.Frame, (e.Does & CitySweep) > 0 ? 60 : 160));
        }

        int CityCode(Element e, DataView d) { if ((e.Does & CityWeather) == 0) return 0; bool n; return Math.Max(0, d.WeatherCode(0, out n)); }
        /// Nieruchoma część rysunku powstaje raz i leży w pamięci.
        Bitmap Cached(CityState s, Element e, string more, Action<Graphics> draw)
        {
            string key = e.Style + "|" + e.W + "x" + e.H + "|" + e.Color + e.Color2 + e.Color3 + e.Color4 + "|" + e.Does + "|" + e.Align + "|" + more; if (s.Key == key && s.Back != null) return s.Back; if (s.Back != null) s.Back.Dispose();
            s.Back = new Bitmap(Math.Max(1, e.W), Math.Max(1, e.H), PixelFormat.Format32bppPArgb); s.Key = key; using (var k = Graphics.FromImage(s.Back)) { k.SmoothingMode = SmoothingMode.AntiAlias; k.PixelOffsetMode = PixelOffsetMode.Half; draw(k); } return s.Back;
        }
        void Plan(CityState s, int w, int near, int mid) { string k = w + "/" + near + "/" + mid; if (s.TKey == k) return; s.TKey = k; int z = Math.Max(16, Math.Min(44, near / 3)); s.Near = Build(w, near, z * 2 / 3, z + 6, .3, 11, true); s.Mid = Build(w, mid, z * 2 / 3, z, .5, 57, true); }

        void Panorama(Graphics g, Element e, DataView d, CityState s, bool[] bad, long now, bool quiet)
        {
            int w = e.W, h = e.H, code = CityCode(e, d); bool water = (e.Does & CityWater) > 0, decor = !quiet && Motion.Decor; int gr = water ? (int)(h * .74) : h; var sk = SkyOf(e, d.Now, code); int near = (int)(gr * .52), mid = (int)(gr * .66); Plan(s, w, near, mid);
            Color lit = Col.Parse(e.Color), glow = Col.Parse(e.Color2), wm = Col.Mix(sk.Wall, sk.Low, .3), wf = Col.Mix(sk.Wall, sk.Low, .55); bool fog = code == 45 || code == 48;
            g.DrawImageUnscaled(Cached(s, e, sk.Top.ToArgb() + "|" + sk.Low.ToArgb() + "|" + code, k =>
            {
                SkyFill(k, new Rectangle(0, 0, w, gr), sk); if (sk.Day < .2 && code < 3) using (var b = new SolidBrush(Color.FromArgb((int)(150 * (1 - sk.Glow * .7)), 255, 255, 255))) for (int i = 0; i < w / 9; i++) { float q = Rnd(i * 3 + 9) < .15 ? 1.8f : 1; k.FillEllipse(b, (float)(Rnd(i * 3 + 7) * w), (float)(Rnd(i * 3 + 8) * gr * .45), q, q); }
                Glow(k, w * .5f, gr, w * .62f, gr * .62f, Color.FromArgb(code >= 3 ? 70 : (int)(110 + 60 * sk.Glow), Col.Mix(glow, Color.White, .12)));
                if (sk.Glow > .25 && code < 3) { float r = gr * .2f; Glow(k, w * .5f, gr * .62f, r * 2.6f, r * 2.6f, Color.FromArgb(120, lit)); using (var b = new LinearGradientBrush(new RectangleF(0, gr * .62f - r - 1, w, 2 * r + 2), Col.Mix(lit, Color.White, .45), glow, 90f)) k.FillEllipse(b, w * .5f - r, gr * .62f - r, 2 * r, 2 * r); }
                foreach (var t in Build(w, (int)(gr * .5), 14, 34, .55, 203, false)) Body(k, t, gr, wf, Color.Transparent); foreach (var t in s.Mid) Body(k, t, gr, wm, Color.FromArgb(26, 255, 255, 255));
                using (var b = new LinearGradientBrush(new Rectangle(0, gr - near - 1, w, near + 2), Color.FromArgb(0, sk.Low), Color.FromArgb(fog ? 190 : 70, sk.Low), 90f)) k.FillRectangle(b, 0, gr - near, w, near);
                foreach (var t in s.Near) Body(k, t, gr, sk.Wall, Color.FromArgb(34, 255, 255, 255)); var off = new[] { new List<Rectangle>() }; Windows(s.Near, gr, 8, (t, x, q) => true, off, (t, q) => 0); Fill(k, off[0], Color.FromArgb(16, 255, 255, 255)); if (fog) using (var b = new LinearGradientBrush(new Rectangle(0, gr - near - 1, w, near + 2), Color.FromArgb(20, sk.Low), Color.FromArgb(130, sk.Low), 90f)) k.FillRectangle(b, 0, gr - near, w, near);
                if (!water) return;
                using (var top = new Bitmap(w, gr, PixelFormat.Format32bppPArgb)) { using (var q = Graphics.FromImage(top)) q.DrawImageUnscaled(s.Back, 0, 0); top.RotateFlip(RotateFlipType.RotateNoneFlipY); k.DrawImage(top, new Rectangle(0, gr, w, h - gr), 0, 0, w, (h - gr) * 1.7f, GraphicsUnit.Pixel); }
                using (var b = new LinearGradientBrush(new Rectangle(0, gr - 1, w, h - gr + 2), Color.FromArgb(120, sk.Wall), Color.FromArgb(225, Col.Mix(sk.Wall, Color.Black, .35)), 90f)) k.FillRectangle(b, 0, gr, w, h - gr);
                using (var b = new SolidBrush(Col.Mix(sk.Wall, Color.Black, .4))) k.FillRectangle(b, 0, gr - 3, w, 4); for (int i = 0; i < w / 14; i++) using (var b = new SolidBrush(Color.FromArgb(14 + (int)(Rnd(i + 900) * 18), sk.Low))) k.FillRectangle(b, (float)(Rnd(i + 500) * w), gr + 5 + (float)(Rnd(i + 700) * (h - gr - 6)), 12 + (float)Rnd(i + 800) * 34, 1);
            }), 0, 0);

            // światła w oknach: trzy dzielnice, każda ze swoim odczytem
            bool sweep = (e.Does & CitySweep) > 0; Func<Tower, int, double, bool> on = (t, x, q) => { double v = s.V[t.Part]; if (sweep) return q < .72 && x < (v * 1.25 - q * .22) * w; return q < .03 + .95 * v; };
            var a = new[] { new List<Rectangle>(), new List<Rectangle>(), new List<Rectangle>(), new List<Rectangle>() }; Windows(s.Near, gr, 8, on, a, (t, q) => bad[t.Part] ? 3 : q < .55 ? 0 : q < .8 ? 1 : 2); var c = new[] { lit, Col.Mix(lit, Color.White, .45), Col.Mix(lit, glow, .55), Col.Parse(e.WarnColor) };
            var far = new[] { new List<Rectangle>(), null, null, new List<Rectangle>() }; Windows(s.Mid, gr, near / 3, (t, x, q) => on(t, x, Math.Min(1, q * 1.5)), far, (t, q) => bad[t.Part] ? 3 : 0); int alpha = (int)(255 - 70 * sk.Day - (fog ? 90 : 0)); foreach (int i in new[] { 0, 3 }) Fill(g, far[i].Where(r => !s.Near.Any(t => r.Right > t.X && r.X < t.X + t.W && r.Bottom > gr - t.H - CrownH(t))).ToList(), Color.FromArgb(alpha * 130 / 255, c[i]));
            for (int i = 0; i < 4; i++) { Fill(g, a[i], Color.FromArgb(alpha, c[i])); if (water) Fill(g, a[i].Select(r => new Rectangle(r.X, gr + 3 + (int)((gr - r.Bottom) * .6), r.Width, Math.Max(1, r.Height - 1))).Where(r => r.Bottom < h).ToList(), Color.FromArgb(46, c[i])); }

            if ((e.Does & CityTraffic) > 0) Shore(g, w, gr, s.V.Average(), water, lit, Col.Parse(e.WarnColor), decor ? now : 0, h);
            var red = Col.Parse(e.WarnColor); bool blink = !decor || now % 1900 < 1000; foreach (var t in s.Near.Concat(s.Mid)) if (t.Beacon && blink) { float y = gr - t.H - CrownH(t) - 1, x = t.Top == 2 ? t.X + t.W - 1 : t.X + t.W / 2f; Glow(g, x, y, 7, 7, Color.FromArgb(120, red)); using (var b = new SolidBrush(red)) g.FillEllipse(b, x - 1.5f, y - 1.5f, 3, 3); }
            if ((e.Does & CityTraffic) > 0 && decor && code < 45) { long q = now % 47000; if (q < 17000) { float x = -20 + (w + 40) * q / 17000f, y = gr * .3f - x * .05f; using (var b = new SolidBrush(Color.FromArgb(210, 255, 255, 255))) g.FillEllipse(b, x, y, 2, 2); if (q % 900 < 200) { Glow(g, x - 3, y + 1, 6, 6, Color.FromArgb(160, red)); } Next(150); } }
            Falling(g, w, gr, code, decor ? now : 0, decor, sk.Day); if (decor) Next(1900 - now % 1900 > 900 ? Math.Max(40, 1000 - now % 1900) : 1900 - now % 1900);
        }
        /// Samochody na nabrzeżu.
        void Shore(Graphics g, int w, int y, double busy, bool water, Color lit, Color red, long now, int h)
        {
            int n = 4 + (int)(busy * 26); for (int i = 0; i < n; i++) { bool back = i % 2 == 0; double v = 14 + Rnd(i + 40) * 16; float x = (float)((Rnd(i + 20) * w + now / 1000.0 * v) % (w + 12)) - 6; if (back) x = w - x; var c = back ? red : Col.Mix(lit, Color.White, .6); int yy = y - (back ? 5 : 3); using (var b = new SolidBrush(c)) g.FillRectangle(b, (int)x, yy, 3, 1.6f); if (water) using (var b = new SolidBrush(Color.FromArgb(60, c))) g.FillRectangle(b, (int)x, y + 4, 2, 7); }
            if (now > 0) Next(Math.Max(Motion.Frame, 90));
        }
        /// Deszcz, śnieg i błyskawice w całym obrazie.
        void Falling(Graphics g, int w, int h, int code, long now, bool live, double day)
        {
            bool snow = code >= 71 && code <= 77 || code == 85 || code == 86, storm = code >= 95, rain = !snow && code >= 51; if (!snow && !rain) return; int n = w * h / (storm || code == 65 || code == 82 ? 1500 : 2600);
            if (rain) using (var p = new Pen(Color.FromArgb(90, 210, 226, 245), 1)) for (int i = 0; i < n; i++) { double q = (Rnd(i + 3000) + now / 1000.0 * (1.5 + Rnd(i + 4000) * .7)) % 1; float x = (float)(Rnd(i + 5000) * (w + 30)) - (float)q * 14, y = (float)q * (h + 14) - 14; g.DrawLine(p, x, y, x - 2, y + 9); }
            else using (var b = new SolidBrush(Color.FromArgb(200, 255, 255, 255))) for (int i = 0; i < n; i++) { double q = (Rnd(i + 3000) + now / 1000.0 * (.09 + Rnd(i + 4000) * .07)) % 1; float z = 1.4f + (float)Rnd(i + 6000) * 1.8f, x = (float)(Rnd(i + 5000) * w + Math.Sin(q * 12 + i) * 7), y = (float)q * (h + 4) - 4; g.FillEllipse(b, x, y, z, z); }
            if (storm && (!live || now % 7300 < 260 && now % 130 < 80))
            {
                using (var b = new SolidBrush(Color.FromArgb(live ? 46 : 14, 230, 235, 255))) g.FillRectangle(b, 0, 0, w, h); int seed = live ? (int)(now / 7300) : 3; float x = w * (.25f + .55f * (float)Rnd(seed + 60)), y = 0; var pts = new List<PointF> { new PointF(x, y) }; for (int i = 0; i < 8; i++) { x += (float)(Rnd(seed * 20 + i) - .5) * 34; y += h * .075f; pts.Add(new PointF(x, y)); }
                using (var p = new Pen(Color.FromArgb(70, 200, 215, 255), 6)) g.DrawLines(p, pts.ToArray()); using (var p = new Pen(Color.White, 1.8f)) g.DrawLines(p, pts.ToArray());
            }
            if (live) Next(Math.Max(Motion.Frame, snow ? 110 : 70)); if (storm && live) Next(Math.Max(30, 7300 - now % 7300));
        }

        void Highway(Graphics g, Element e, DataView d, CityState s, long now, double dt, bool quiet)
        {
            int w = e.W, h = e.H, code = CityCode(e, d), hz = (int)(h * .42); float vx = w * (e.Align == 0 ? .3f : e.Align == 2 ? .7f : .5f), half = w * .72f; var sk = SkyOf(e, d.Now, code); Color lit = Col.Parse(e.Color), glow = Col.Parse(e.Color2), red = Col.Parse(e.WarnColor), road = Col.Mix(sk.Wall, Color.Black, .25); int near = (int)(hz * .4); Plan(s, w, near, near); double v = s.V[0]; bool decor = !quiet && Motion.Decor;
            Func<double, float> Y = p => hz + (float)((h - hz) * p); Func<double, double, float> X = (lane, p) => vx + (float)(lane * half * p);
            g.DrawImageUnscaled(Cached(s, e, sk.Top.ToArgb() + "|" + sk.Low.ToArgb(), k =>
            {
                SkyFill(k, new Rectangle(0, 0, w, hz), sk); if (sk.Day < .2 && code < 3) using (var b = new SolidBrush(Color.FromArgb(130, 255, 255, 255))) for (int i = 0; i < w / 12; i++) k.FillEllipse(b, (float)(Rnd(i * 3 + 7) * w), (float)(Rnd(i * 3 + 8) * hz * .5), 1, 1); Glow(k, vx, hz, w * .5f, hz * .8f, Color.FromArgb(150, Col.Mix(glow, Color.White, .1)));
                foreach (var t in s.Mid) Body(k, new Tower { X = t.X + 9, W = t.W, H = t.H, Top = t.Top }, hz, Col.Mix(sk.Wall, sk.Low, .35), Color.Transparent); foreach (var t in s.Near) Body(k, t, hz, sk.Wall, Color.FromArgb(30, 255, 255, 255));
                using (var b = new LinearGradientBrush(new Rectangle(0, hz - 1, w, h - hz + 2), Col.Mix(sk.Wall, glow, .16), Col.Mix(sk.Wall, Color.Black, .3), 90f)) k.FillRectangle(b, 0, hz, w, h - hz);
                using (var b = new LinearGradientBrush(new Rectangle(0, hz - 1, w, h - hz + 2), Col.Mix(road, glow, .3), road, 90f)) k.FillPolygon(b, new[] { new PointF(vx - 2, hz), new PointF(vx + 2, hz), new PointF(X(1, 1), h), new PointF(X(-1, 1), h) });
                using (var p = new Pen(Color.FromArgb(190, Col.Mix(glow, Color.White, .2)), 2)) { k.DrawLine(p, vx, hz, X(1, 1), h); k.DrawLine(p, vx, hz, X(-1, 1), h); } using (var b = new SolidBrush(Col.Mix(road, Color.White, .2))) k.FillPolygon(b, new[] { new PointF(vx, hz), new PointF(X(.035, 1), h), new PointF(X(-.035, 1), h) });
            }), 0, 0);
            var a = new[] { new List<Rectangle>(), new List<Rectangle>() }; Windows(s.Near, hz, 3, (t, x, q) => q < .1 + .85 * v, a, (t, q) => q < .7 ? 0 : 1); Fill(g, a[0], Color.FromArgb(220, lit)); Fill(g, a[1], Color.FromArgb(200, Col.Mix(lit, Color.White, .45)));

            double pace = .1 + .5 * v; if (Motion.Slow || !Motion.Decor) pace *= .6; int beat = Motion.Slow ? 350 : Motion.Saving ? 160 : 80; s.Wait += dt; if (s.Wait * 1000 >= beat - 5) { s.Road += pace * s.Wait; s.Wait = 0; } double t0 = quiet ? 3.1 : s.Road;
            foreach (double lane in new[] { -.68, -.35, .35, .68 }) for (int i = 0; i < 7; i++) { double z = (i / 7.0 + t0 * .9) % 1, p1 = Math.Pow(z, 2.4), p2 = Math.Pow(Math.Min(1, z + .055), 2.4); if (p1 < .012) continue; float q = (float)(.009 * half * p1); using (var b = new SolidBrush(Color.FromArgb(110, 255, 255, 255))) g.FillPolygon(b, new[] { new PointF(X(lane, p1) - q, Y(p1)), new PointF(X(lane, p1) + q, Y(p1)), new PointF(X(lane, p2) + q, Y(p2)), new PointF(X(lane, p2) - q, Y(p2)) }); }
            for (int i = 4; i >= 0; i--) foreach (int side in new[] { -1, 1 }) { double z = (i / 5.0 + t0 * .9) % 1, p = Math.Pow(z, 2.4); if (p < .02) continue; float x = X(1.08 * side, p), y = Y(p), hh = (float)(p * h * .62), arm = (float)(p * half * .1) * -side; using (var pen = new Pen(Col.Mix(road, Color.White, .22), Math.Max(1, (float)p * 5))) { g.DrawLine(pen, x, y, x, y - hh); g.DrawLine(pen, x, y - hh, x + arm, y - hh); } Glow(g, x + arm, y - hh, (float)p * 40 + 3, (float)p * 30 + 3, Color.FromArgb(170, lit)); }
            // im większe obciążenie, tym więcej aut; po lewej nadjeżdżają, po prawej odjeżdżają
            const int All = 34; double many = 3 + v * (All - 3); var cars = new List<double[]>(); for (int i = 0; i < All && i < many; i++) { bool come = i % 2 == 0; double z = (Rnd(i + 70) + t0 * (.55 + Rnd(i + 90) * .5) * (come ? 1 : .55)) % 1; if (!come) z = 1 - z; cars.Add(new[] { Math.Pow(z, 2.4), (come ? -1 : 1) * new[] { .19, .515, .84 }[(int)(Rnd(i + 110) * 3)], come ? 1 : 0, Math.Min(1, many - i), i }); }
            var paints = new[] { Col.Mix(glow, Color.White, .08), Col.Mix(lit, Color.FromArgb(150, 120, 90), .35), Color.FromArgb(92, 116, 168), Color.FromArgb(196, 200, 212), Color.FromArgb(58, 62, 78), Color.FromArgb(104, 142, 138) }; Color glass = Col.Mix(Col.Mix(sk.Low, Color.FromArgb(20, 16, 36), .62), Color.White, .12 * sk.Day);
            foreach (var q in cars.OrderBy(x => x[0]))
            {
                double p = q[0]; if (p < .006) continue; bool come = q[2] > 0; float cw = (float)(half * .2 * p), ch = cw * .62f, x = X(q[1], p), y = Y(p); int al = (int)(255 * q[3]); Color c = come ? Color.FromArgb(255, 250, 232) : red;
                int id = (int)q[4]; bool van = Rnd(id + 170) < .24; float lx = cw * .32f, ly = y - ch * .4f; Color paint = Col.Mix(paints[(int)(Rnd(id + 150) * paints.Length)], road, .42 - .3 * sk.Day);
                Glow(g, x, y + ch * .1f, cw * (come ? 1.3f : 1), ch * .9f, Color.FromArgb(al * (come ? 50 : 80) / 255, c)); if (cw > 5) Vehicle(g, x, y, cw, come, van, paint, glass, c, al);
                float lr = Math.Max(1, cw * .11f); foreach (int side in new[] { -1, 1 }) { Glow(g, x + side * lx, ly, lr * (come ? 2.5f : 2.2f), lr * (come ? 2.3f : 2), Color.FromArgb(al * (cw > 5 ? 120 : 190) / 255, c)); if (cw <= 5) using (var b = new SolidBrush(Color.FromArgb(al, Col.Mix(c, Color.White, come ? .6 : .2)))) g.FillRectangle(b, x + side * lx - lr, ly - lr * .7f, lr * 2, lr * 1.4f); }
            }
            Falling(g, w, h, code, decor ? now : 0, decor, sk.Day); if (!quiet) Next(beat);
        }

        /// Wieżowce jako widmo dźwięku: piętra zapalają się do wysokości dźwięku.
        void Dancers(Graphics g, Element e, DataView d)
        {
            int n = Math.Max(4, Math.Min(40, e.Segments > 0 ? e.Segments : 14)), w = e.W, h = e.H; var v = d.Spectrum(n, e.Hear); Color lit = Col.Parse(e.Color), glow = Col.Parse(e.Color2), wall = Col.Parse(e.Color3), edge = Col.Mix(wall, Color.White, .16), dark = Col.Mix(wall, Color.White, .1); float step = w / (float)n; const int F = 9;
            Glow(g, w / 2f, h, w * .6f, h * .8f, Color.FromArgb(90, glow)); var on = new[] { new List<Rectangle>(), new List<Rectangle>(), new List<Rectangle>() }; var off = new List<Rectangle>();
            for (int i = 0; i < n; i++)
            {
                int x = (int)(i * step) + 1, bw = (int)((i + 1) * step) - x - 1, H = (int)(h * (.66 + .28 * Rnd(i + 31))) / F * F, cols = Math.Max(1, (bw - 5) / 7), x0 = x + (bw - cols * 7 + 3) / 2, floors = (H - 8) / F; double q = v == null || i >= v.Length || !d.Playing ? .04 : v[i]; int up = (int)Math.Round(Clamp01(q * (e.Gain > 0 ? e.Gain / 100.0 : 1)) * floors); int y = h - H; var t = new Tower { X = x, W = bw, H = H, Top = bw < 12 ? 0 : new[] { 0, 1, 4, 3, 5, 0, 1 }[(int)(Rnd(i + 91) * 7)] };
                if (y - CrownH(t) < 0) t.Top = 0; Body(g, t, h, wall, edge); for (int f = 0; f < floors; f++) for (int c = 0; c < cols; c++) { var r = new Rectangle(x0 + c * 7, h - 6 - (f + 1) * F + 4, 4, 5); if (f < up) on[f == up - 1 ? 1 : f > floors * .62 ? 2 : 0].Add(r); else off.Add(r); }
                if (up >= floors * .8) { float ty = y - CrownH(t) - 2; Glow(g, x + bw / 2f, ty, 9, 9, Color.FromArgb(200, glow)); }
            }
            Fill(g, off, dark); Fill(g, on[0], lit); Fill(g, on[1], Col.Mix(lit, Color.White, .65)); Fill(g, on[2], Col.Mix(lit, glow, .6)); if (Live && d.Playing) Next(Motion.Frame);
        }

        /// Ulice i dachy widziane z góry; budynki odchylają się od środka obrazu.
        void Aerial(Graphics g, Element e, DataView d, CityState s, long now, bool quiet)
        {
            int w = e.W, h = e.H, code = CityCode(e, d); bool decor = !quiet && Motion.Decor; var sk = SkyOf(e, d.Now, code); Color lit = Col.Parse(e.Color), glow = Col.Parse(e.Color2), red = Col.Parse(e.WarnColor); const int C = 72, S = 18; int level = (int)(s.V[0] * 24); double v = level / 24.0; bool snow = code >= 71 && code <= 77 || code == 85 || code == 86;
            g.DrawImageUnscaled(Cached(s, e, sk.Wall.ToArgb() + "|" + sk.Low.ToArgb() + "|" + level + snow, k =>
            {
                using (var b = new SolidBrush(Col.Mix(Col.Mix(sk.Wall, Color.Black, .35), glow, .1 + .1 * sk.Day))) k.FillRectangle(b, 0, 0, w, h); for (int x = -C / 2; x < w + C; x += C) for (int y = -C / 2; y < h + C; y += C) Glow(k, x + C - S / 2f, y + C - S / 2f, 34, 34, Color.FromArgb(105, Col.Mix(lit, glow, .4)));
                using (var p = new Pen(Color.FromArgb(70, 255, 255, 255), 1) { DashPattern = new[] { 5f, 6 } }) { for (int x = -C / 2 + C - S / 2; x < w; x += C) k.DrawLine(p, x, 0, x, h); for (int y = -C / 2 + C - S / 2; y < h; y += C) k.DrawLine(p, 0, y, w, y); }
                var l = new List<Rectangle>(); for (int x = -C / 2; x < w + C; x += C) for (int y = -C / 2; y < h + C; y += C) { int id = x * 7 + y * 31, m = C - S; if (Rnd(id) < .3) l.Add(new Rectangle(x, y, m, m)); else if (Rnd(id) < .65) { l.Add(new Rectangle(x, y, m / 2 - 2, m)); l.Add(new Rectangle(x + m / 2 + 1, y, m / 2 - 1, m)); } else { l.Add(new Rectangle(x, y, m, m / 2 - 2)); l.Add(new Rectangle(x, y + m / 2 + 1, m, m / 2 - 1)); } }
                foreach (var r in l.OrderByDescending(r => Math.Abs(r.X + r.Width / 2 - w / 2) + Math.Abs(r.Y + r.Height / 2 - h / 2)))
                {
                    int id = r.X * 13 + r.Y * 17; double z = .04 + .15 * Rnd(id + 5); Func<int, int, PointF> up = (x, y) => new PointF((float)(w / 2 + (x - w / 2) * (1 + z)), (float)(h / 2 + (y - h / 2) * (1 + z))); PointF[] a = { new PointF(r.X, r.Y), new PointF(r.Right, r.Y), new PointF(r.Right, r.Bottom), new PointF(r.X, r.Bottom) }, t = { up(r.X, r.Y), up(r.Right, r.Y), up(r.Right, r.Bottom), up(r.X, r.Bottom) };
                    for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; using (var b = new SolidBrush(Col.Mix(sk.Wall, i % 2 == 0 ? glow : Color.White, .1))) k.FillPolygon(b, new[] { a[i], a[j], t[j], t[i] }); bool face = i == 0 ? r.Y > h / 2 : i == 1 ? r.Right < w / 2 : i == 2 ? r.Bottom < h / 2 : r.X > w / 2; if (face) for (int f = 1; f < 4; f++) for (int c = 0; c < 6; c++) if (Rnd(id * 3 + i * 100 + f * 10 + c) < .1 + .8 * v) { float q = (c + .5f) / 6, m = f / 4f; float ax = a[i].X + (a[j].X - a[i].X) * q, ay = a[i].Y + (a[j].Y - a[i].Y) * q, bx = t[i].X + (t[j].X - t[i].X) * q, by = t[i].Y + (t[j].Y - t[i].Y) * q; using (var b = new SolidBrush(Color.FromArgb(230, lit))) k.FillRectangle(b, ax + (bx - ax) * m - 1, ay + (by - ay) * m - 1, 2, 2); } }
                    Color roof = snow ? Color.FromArgb(0xC9, 0xD4, 0xE2) : Col.Mix(sk.Wall, Color.White, .07 + .09 * Rnd(id + 9)); using (var b = new SolidBrush(roof)) k.FillPolygon(b, t); using (var p = new Pen(Color.FromArgb(46, 255, 255, 255), 1)) k.DrawPolygon(p, t); using (var b = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) k.FillRectangle(b, t[0].X + (t[1].X - t[0].X) * .2f, t[0].Y + (t[3].Y - t[0].Y) * .25f, 8, 6);
                }
            }), 0, 0);
            if ((e.Does & CityTraffic) > 0) { long q = decor ? now : 0; int n = 0; for (int x = -C / 2 + C - S / 2; x < w; x += C) for (int i = 0; i < 2 + v * 3; i++, n++) Car(g, x, h, true, n, q, red); for (int y = -C / 2 + C - S / 2; y < h; y += C) for (int i = 0; i < 2 + v * 4; i++, n++) Car(g, y, w, false, n, q, red); if (decor) Next(Math.Max(Motion.Frame, 90)); }
            Falling(g, w, h, code, decor ? now : 0, decor, sk.Day);
        }
        static void Car(Graphics g, int lane, int len, bool down, int n, long now, Color red)
        {
            bool back = n % 2 == 0; float at = (float)((Rnd(n + 210) * len + now / 1000.0 * (16 + 14 * Rnd(n + 230))) % (len + 16)) - 8; if (back) at = len - at; int off = back == down ? 3 : -5; Color c = Color.FromArgb(255, 246, 222); int f = back ? -1 : 1;
            using (var b = new SolidBrush(c)) if (down) g.FillRectangle(b, lane + off, at + 3 * f, 3, 2); else g.FillRectangle(b, at + 3 * f, lane - off - 2, 2, 3); using (var b = new SolidBrush(red)) if (down) g.FillRectangle(b, lane + off, at - 2 * f, 3, 2); else g.FillRectangle(b, at - 2 * f, lane - off - 2, 2, 3); if (down) Glow(g, lane + off + 1.5f, at + 8 * f, 5, 8, Color.FromArgb(90, c)); else Glow(g, at + 8 * f, lane - off - .5f, 8, 5, Color.FromArgb(90, c));
        }

        /// Dach wieżowca jako tablica na odczyty: attyka, klimatyzatory i ściana z oknami na dole.
        void Rooftop(Graphics g, Element e, CityState s)
        {
            int w = e.W, h = e.H, m = Math.Min(16, h / 6); Color wall = Col.Parse(e.Color3), glow = Col.Parse(e.Color2), lit = Col.Parse(e.Color), roof = Col.Mix(wall, Col.Parse(e.Color4), .35); var r = new RectangleF(0, 0, w - 6, h - m - 5);
            using (var b = new SolidBrush(Color.FromArgb(120, 0, 0, 0))) g.FillRectangle(b, 6, 8, w - 6, h - 8); using (var b = new SolidBrush(Col.Mix(wall, Color.Black, .25))) g.FillRectangle(b, 0, h - m - 6, w - 6, m + 1); int n = 0; for (int x = 5; x < w - 12; x += 8) for (int y = 0; y < (m > 11 ? 2 : 1); y++) { bool on = Rnd(e.X * 7 + e.Y * 3 + n++) < .1 + .85 * s.V[0]; using (var b = new SolidBrush(on ? lit : Color.FromArgb(22, 255, 255, 255))) g.FillRectangle(b, x, h - m - 2 + y * 6, 4, 3); }
            using (var b = new LinearGradientBrush(new RectangleF(0, -1, w, h), Col.Mix(roof, Color.White, .07), Col.Mix(roof, Color.Black, .2), 60f)) g.FillRectangle(b, r); using (var p = new Pen(Col.Mix(roof, glow, .55), 2)) g.DrawRectangle(p, 1, 1, r.Width - 2, r.Height - 2); using (var p = new Pen(Color.FromArgb(90, 0, 0, 0), 2)) g.DrawRectangle(p, 4, 4, r.Width - 8, r.Height - 8);
        }

        /// Ściana kamienicy: cegły, gzyms i światło ulicy od dołu.
        void Facade(Graphics g, Element e, CityState s)
        {
            int w = e.W, h = e.H; Color wall = Col.Parse(e.Color3), glow = Col.Parse(e.Color2), sky = Col.Parse(e.Color4); g.DrawImageUnscaled(Cached(s, e, "", k =>
            {
                Color c = Col.Mix(wall, sky, .42); using (var b = new SolidBrush(c)) k.FillRectangle(b, 0, 0, w, h); int n = 0; for (int y = 14, row = 0; y < h; y += 9, row++) for (int x = row % 2 * -10; x < w; x += 20) { double q = Rnd(n++ + 1300); using (var b = new SolidBrush(q < .5 ? Color.FromArgb((int)(34 * (1 - q * 2)), 0, 0, 0) : Color.FromArgb((int)(16 * (q * 2 - 1)), 255, 255, 255))) k.FillRectangle(b, x + 1, y + 1, 18, 7); }
                Glow(k, w / 2f, h, w * .7f, h * .7f, Color.FromArgb(80, glow)); using (var b = new SolidBrush(Col.Mix(c, Color.Black, .35))) k.FillRectangle(b, 0, 10, w, 4); using (var b = new SolidBrush(Col.Mix(c, Color.White, .12))) k.FillRectangle(b, 0, 0, w, 10); using (var b = new LinearGradientBrush(new Rectangle(0, 13, w, 16), Color.FromArgb(110, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), 90f)) k.FillRectangle(b, 0, 14, w, 14);
            }), 0, 0);
        }

        /// Powiadomienie jako neonowy szyld: gaśnie bez wiadomości, przy nowej mruga jak rozgrzewająca się rura.
        void NeonSign(Graphics g, Element e, Alert a, int count, string from, Image img, float dim, bool demo)
        {
            Color c = Col.Parse(e.Color3), ink = Main(e), card = Col.Parse(e.Color2); double age = (DateTime.UtcNow - a.Last).TotalSeconds; if (demo) age = 99; bool lit = count > 0, off = lit && Live && age < 1.6 && Rnd((int)(Millis() / 70)) < .42; if (lit && Live && age < 1.6) Next(70); if (off) lit = false; bool flat = e.W > e.H * 1.6f; var r = new RectangleF(e.X + 7, e.Y + 12, e.W - 14, e.H - 20); float rad = Math.Max(4, e.Radius); int A = (int)(255 * dim);
            using (var p = new Pen(Color.FromArgb(A, Col.Mix(card, Color.White, .25)), 2)) foreach (float q in new[] { .22f, .78f }) g.DrawLine(p, r.X + r.Width * q, e.Y, r.X + r.Width * q, r.Y); if (lit) Glow(g, r.X + r.Width / 2, r.Y + r.Height / 2, r.Width * .75f, r.Height * .72f, Color.FromArgb(A * 60 / 255, c));
            using (var pa = Round(r, rad)) { using (var b = new SolidBrush(Color.FromArgb(A * 238 / 255, card))) g.FillPath(b, pa); if (lit) for (int i = 4; i > 0; i--) using (var p = new Pen(Color.FromArgb(A * 34 / 255, c), 2 + i * 3)) g.DrawPath(p, pa); using (var p = new Pen(lit ? Color.FromArgb(A, Col.Mix(c, Color.White, .45)) : Color.FromArgb(A, Col.Mix(card, c, .28)), 2.4f)) g.DrawPath(p, pa); }
            float s = flat ? r.Height * .62f : Math.Min(r.Width * .5f, r.Height * .42f); var ic = flat ? new RectangleF(r.X + r.Height * .2f, r.Y + r.Height * .19f, s, s) : new RectangleF(r.X + (r.Width - s) / 2, r.Y + r.Height * .14f, s, s); if (lit) Glow(g, ic.X + s / 2, ic.Y + s / 2, s * .85f, s * .85f, Color.FromArgb(A * 90 / 255, c));
            if (img != null) using (var at = new ImageAttributes()) { at.SetColorMatrix(new ColorMatrix { Matrix33 = dim * (lit ? 1 : .3f) }); float k = Math.Min(s / img.Width, s / img.Height); g.DrawImage(img, Rectangle.Round(new RectangleF(ic.X + (s - img.Width * k) / 2, ic.Y + (s - img.Height * k) / 2, img.Width * k, img.Height * k)), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, at); } else Bubble(g, ic, Alerts.Label(e.Source), Color.FromArgb(lit ? A : A / 3, c), Color.White);
            string who = count == 0 ? L.T("Nic nowego") : from == "" ? L.T("Nowa wiadomość") : from, bold = e.Font == "Barlow" ? "Barlow Bold" : e.Font; float room = flat ? r.Right - ic.Right - r.Height * .4f : r.Width - 12, z1 = flat ? r.Height * .34f : Math.Min(r.Height * .16f, r.Width * .2f), z2 = Math.Max(12, z1 * .78f); z1 = Math.Max(12, (float)Math.Round(z1)); z2 = (float)Math.Round(z2); while (z1 > 12 && Measure(g, Alerts.Label(e.Source), Fonts.Get(bold, z1)) > room) z1--;
            float mx = flat ? ic.Right + r.Height * .18f + room / 2 : r.X + r.Width / 2, y1 = flat ? r.Y + r.Height * .34f : ic.Bottom + (r.Bottom - ic.Bottom) * .32f; var ls = Who(g, who, e.Font, ref z2, room, flat ? r.Height * .5f : r.Bottom - ic.Bottom - z1 * 1.2f - 5); y1 -= Lift(ls.Length, y1 + z1 * 1.25f + z2 * 1.05f, z2, r.Bottom - 7, flat ? y1 - z1 * .5f - r.Y - 5 : y1 - z1 * .5f - ic.Bottom - 1); var f1 = Fonts.Get(bold, z1); var f2 = Fonts.Get(e.Font, z2); Color t1 = lit ? Color.FromArgb(A, Col.Mix(c, Color.White, .72)) : Color.FromArgb(A, Col.Mix(card, ink, .35)), t2 = Color.FromArgb(lit ? A * 205 / 255 : A * 90 / 255, ink); string name = Fit(g, Alerts.Label(e.Source), f1, room);
            if (lit) foreach (var o in new[] { new PointF(-1.5f, 0), new PointF(1.5f, 0), new PointF(0, -1.5f), new PointF(0, 1.5f) }) Center(g, name, f1, Color.FromArgb(A * 60 / 255, c), mx + o.X, y1 + o.Y); Center(g, name, f1, t1, mx, y1); for (int k = 0; k < ls.Length; k++) Center(g, ls[k], f2, t2, mx, y1 + z1 * 1.25f + k * z2 * 1.05f);
            if (count > 0) { string n = count > 99 ? "99+" : count.ToString(); float bh = Math.Max(18, Math.Min(26, r.Height * .2f)); var f = Fonts.Get("Barlow Bold", (float)Math.Round(bh * .74f)); float bw = Math.Max(bh, Measure(g, n, f) + bh * .5f); var q = new RectangleF(r.Right - bw + 4, r.Y - 5, bw, bh); using (var pa = Round(q, bh / 2)) using (var b = new SolidBrush(Color.FromArgb(A, Col.Parse(e.WarnColor)))) g.FillPath(b, pa); Center(g, n, f, Color.FromArgb(A, Color.White), q.X + bw / 2, q.Y + bh / 2); }
        }
    }
}
