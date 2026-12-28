using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;

namespace Auxel
{
    /// Kosmos: kokpit, lot w nadświetlnej, scena w kantynie, stół z hologramem, ściana statku i start.
    /// Color = lampki, Color2 = planeta i blask, Color3 = kadłub, Color4 = kosmos, WarnColor = alarm.
    public partial class Renderer
    {
        public const int SpaceWeather = 2, SpaceHull = 4, SpaceTraffic = 8, SpaceKeys = 16;
        public static IEnumerable<string> SpaceNeeds(Element e) { yield return e.Source ?? ""; if (e.Warn > 0) yield return e.Source2 ?? ""; if ((e.Does & SpaceWeather) > 0 && (e.Style == 0 || e.Style == 3)) yield return "weather.temp"; if (e.Style == 2) yield return "music.title"; }

        void Space(Graphics g, Element e, DataView d)
        {
            long now = Millis(); CityState s; if (cities.Count > 40) CityForget(); if (!cities.TryGetValue(e, out s)) cities[e] = s = new CityState { At = now, V = new[] { -1.0, 0, 0 } };
            bool quiet = Still || !Motion.On; double dt = quiet ? 0 : Math.Min(1, (now - s.At) / 1000.0); s.At = now; double v = string.IsNullOrEmpty(e.Source) ? 0 : d.Num(e.Source), to = string.IsNullOrEmpty(e.Source) ? 0 : Part(e.Source, v, d);
            if (s.V[0] < 0 || quiet || e.Style == 5) s.V[0] = to; else s.V[0] += (to - s.V[0]) * Math.Min(1, dt * 1.6); double hot = e.Warn > 0 && !string.IsNullOrEmpty(e.Source2) ? d.Num(e.Source2) : double.NaN; bool alarm = !double.IsNaN(hot) && hot >= e.Warn;
            var st = g.Save(); g.SetClip(e.Rect, CombineMode.Intersect); g.TranslateTransform(e.X, e.Y); bool decor = !quiet && Motion.Decor;
            switch (e.Style) { case 1: Hyper(g, e, s, alarm, now, dt, quiet); break; case 2: Stage(g, e, d, s, now, quiet); break; case 3: Holo(g, e, d, s, now, decor); break; case 4: Bulkhead(g, e, s); break; case 5: Launch(g, e, s, now, quiet); break; default: Cockpit(g, e, d, s, alarm, now, decor, quiet); break; }
            g.Restore(st);
        }

        // ---------- wspólne ----------

        static void Stars(Graphics k, int w, int h, int n, int seed, double bright) { for (int i = 0; i < n; i++) { double q = Rnd(i * 3 + seed); float z = q > .94 ? 2.2f : q > .75 ? 1.5f : 1; using (var b = new SolidBrush(Color.FromArgb((int)(bright * (70 + 185 * Rnd(i * 3 + seed + 1))), Col.Mix(Color.White, q > .85 ? Color.FromArgb(255, 210, 160) : Color.FromArgb(170, 205, 255), .4)))) k.FillEllipse(b, (float)(Rnd(i * 5 + seed + 2) * w), (float)(Rnd(i * 5 + seed + 3) * h), z, z); } }
        static double Noise(double x, double y, double z) { return (Math.Sin(x * 3.1 + 1.7 * Math.Sin(y * 2.3 + z) + 1) + Math.Sin(y * 5.3 + 1.3 * Math.Sin(x * 4.1 - z * 2)) * .7 + Math.Sin((x + y) * 9.7 + 2 * Math.Sin(z * 6.1 + y * 5)) * .35 + Math.Sin(x * 17 + z * 13) * .16) / 2.21; }
        /// Kula planety cieniowana punkt po punkcie. sun: skąd świeci, w radianach; 0 = wprost na nas, pi = zza planety.
        static Bitmap Planet(int r, Color land, Color sea, Color city, double sun, int code)
        {
            int n = r * 2 + 1; var b = new Bitmap(n, n, PixelFormat.Format32bppArgb); var a = new int[n * n]; double lx = Math.Sin(sun) * .95, lz = Math.Cos(sun), ly = -.3, ll = Math.Sqrt(lx * lx + ly * ly + lz * lz); lx /= ll; ly /= ll; lz /= ll; double cover = code >= 51 ? .9 : code == 3 || code == 45 || code == 48 ? .6 : code == 2 ? .25 : code == 1 ? 0 : -.35; bool snow = code >= 71 && code <= 77 || code == 85 || code == 86;
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
            {
                double x = (i - r) / (double)r, y = (j - r) / (double)r, q = x * x + y * y; if (q > 1) continue; double z = Math.Sqrt(1 - q), u = x * .94 + y * .34, w = y * .94 - x * .34, t = Noise(u * 1.3, w * 1.7, z), dot = x * lx + y * ly + z * lz, day = Math.Max(0, Math.Min(1, (dot + .06) / .34)), edge = Math.Min(1, (1 - Math.Sqrt(q)) * r);
                Color c = t > .08 ? Col.Mix(land, Color.White, Math.Min(.35, (t - .08) * .6)) : Col.Mix(sea, land, Math.Max(0, (t + .5) * .35)); if (Math.Abs(w) > (snow ? .45 : .86) + t * .1) c = Col.Mix(c, Color.White, .8); double m = Noise(u * 2.2 + 5, w * 4.6 + 2, z + 3); if (m > .55 - cover) c = Col.Mix(c, code >= 51 ? Color.FromArgb(205, 212, 226) : Color.White, Math.Min(.85, (m - .55 + cover) * 1.6));
                double lum = .075 + day * (.35 + .65 * Math.Max(0, dot)); c = Color.FromArgb((int)(c.R * lum), (int)(c.G * lum), (int)(c.B * lum)); double rim = Math.Pow(1 - z, 3) * day; c = Col.Mix(c, Col.Mix(land, Color.White, .55), rim * .7); if (day < .15 && t > .12 && Rnd(i * 977 + j * 13) > .955) c = Col.Mix(c, city, .85 * (1 - day / .15)); a[j * n + i] = (int)(255 * edge) << 24 | c.R << 16 | c.G << 8 | c.B;
            }
            var bd = b.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); System.Runtime.InteropServices.Marshal.Copy(a, 0, bd.Scan0, a.Length); b.UnlockBits(bd); return b;
        }
        /// Zużyta blacha: łączenia, nity, rysy i przetarcia.
        static void Plate(Graphics k, RectangleF r, Color c, int seed)
        {
            using (var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Col.Mix(c, Color.White, .13), Col.Mix(c, Color.Black, .3), 90f)) k.FillRectangle(b, r); using (var p = new Pen(Color.FromArgb(110, 0, 0, 0), 1)) k.DrawRectangle(p, r.X + .5f, r.Y + .5f, r.Width - 1, r.Height - 1); using (var p = new Pen(Color.FromArgb(34, 255, 255, 255), 1)) k.DrawLine(p, r.X + 1, r.Y + 1.5f, r.Right - 1, r.Y + 1.5f);
            for (int i = 0; i < r.Width * r.Height / 900; i++) { float x = r.X + 3 + (float)Rnd(seed + i * 4) * (r.Width - 8), y = r.Y + 3 + (float)Rnd(seed + i * 4 + 1) * (r.Height - 6), l = 3 + (float)Rnd(seed + i * 4 + 2) * 16; bool light = Rnd(seed + i * 4 + 3) > .45; using (var p = new Pen(Color.FromArgb(light ? 26 : 50, light ? Color.White : Color.Black), 1)) k.DrawLine(p, x, y, Math.Min(r.Right - 2, x + l), y + (float)(Rnd(seed + i) - .5) * 5); }
            using (var b = new SolidBrush(Color.FromArgb(120, 0, 0, 0))) using (var b2 = new SolidBrush(Color.FromArgb(46, 255, 255, 255))) if (r.Width > 26 && r.Height > 18) foreach (float x in new[] { r.X + 5, r.Right - 7 }) foreach (float y in new[] { r.Y + 5, r.Bottom - 7 }) { k.FillEllipse(b, x, y, 3, 3); k.FillEllipse(b2, x, y, 2, 1.4f); }
        }
        static void Lamp(Graphics g, float x, float y, float w, float h, Color c, bool on) { if (on) Glow(g, x + w / 2, y + h / 2, w * 1.5f, h * 1.8f, Color.FromArgb(120, c)); using (var b = new SolidBrush(on ? Col.Mix(c, Color.White, .25) : Col.Mix(c, Color.Black, .82))) g.FillRectangle(b, x, y, w, h); }
        static PointF[] Pts(params float[] v) { var p = new PointF[v.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new PointF(v[i * 2], v[i * 2 + 1]); return p; }

        /// Szyby kokpitu: środkowa i dwie boczne, skośne.
        static PointF[][] Panes(int w, int hw)
        {
            float a = w * .13f, b = w * .87f, t = hw * .05f, m = Math.Max(4, w * .014f), lo = hw - 8; return new[] { Pts(a + w * .045f + m, t, b - w * .045f - m, t, b - m, lo, a + m, lo), Pts(m, t + hw * .12f, a + w * .045f - m, t, a - m, lo, m, lo - hw * .1f), Pts(w - m, t + hw * .12f, b - w * .045f + m, t, b + m, lo, w - m, lo - hw * .1f) };
        }
        void Hull(Graphics k, Element e, int w, int h, int hw)
        {
            Color c = Col.Parse(e.Color3); var panes = Panes(w, hw); using (var p = new GraphicsPath(FillMode.Alternate))
            {
                p.AddRectangle(new Rectangle(0, 0, w, h)); foreach (var q in panes) p.AddPolygon(q); var st = k.Save(); k.SetClip(p, CombineMode.Intersect); Plate(k, new RectangleF(0, 0, w, hw + 2), Col.Mix(c, Color.White, .05), 40); k.Restore(st);
                foreach (var q in panes) { using (var pen = new Pen(Color.FromArgb(170, 0, 0, 0), 5) { LineJoin = LineJoin.Round }) k.DrawPolygon(pen, q); using (var pen = new Pen(Col.Mix(c, Color.White, .3), 1.4f) { LineJoin = LineJoin.Round }) k.DrawPolygon(pen, q); }
            }
            if (hw >= h - 4) return; int dh = h - hw, n = Math.Max(3, w / 96); using (var b = new SolidBrush(Col.Mix(c, Color.Black, .55))) k.FillRectangle(b, 0, hw, w, dh); Plate(k, new RectangleF(0, hw, w, 20), Col.Mix(c, Color.White, .12), 90); float x = 0; for (int i = 0; i < n; i++) { float pw = i == n - 1 ? w - x : w / (float)n + (float)(Rnd(i + 71) - .5) * 22; Plate(k, new RectangleF(x, hw + 20, pw, dh - 20), Col.Mix(c, Color.Black, .06 + .12 * Rnd(i + 77)), 120 + i * 50); x += pw; }
            if (e.Style == 0)
            {   // wygięty daszek pulpitu, a między konsolami rzędy przycisków
                float up = Bow(h, hw); using (var p = new GraphicsPath()) { var top = new PointF[21]; for (int i = 0; i < 21; i++) { float u = i / 10f - 1; top[i] = new PointF(w * i / 20f, hw - 1 - up * (1 - u * u)); } p.AddLines(top); for (int i = 0; i < 21; i++) top[i].Y += 21; Array.Reverse(top); p.AddLines(top); p.CloseFigure(); using (var b = new LinearGradientBrush(new RectangleF(0, hw - up - 2, w, up + 24), Col.Mix(c, Color.White, .26), Col.Mix(c, Color.Black, .3), 90f)) k.FillPath(b, p); using (var ln = new Pen(Color.FromArgb(150, 0, 0, 0), 1.4f)) k.DrawLines(ln, top); Array.Reverse(top); for (int i = 0; i < 21; i++) top[i].Y -= 20.5f; using (var ln = new Pen(Col.Mix(c, Color.White, .45), 1.2f)) k.DrawLines(ln, top); }
                if ((e.Does & SpaceKeys) > 0 && w > h) { Color a = Col.Parse(e.Color), z = Col.Parse(e.Color2), red = Col.Parse(e.WarnColor); var cs = new[] { a, Col.Mix(c, Color.White, .75), red, Col.Mix(c, Color.White, .3), z }; for (int s = 1; s < 3; s++) for (int i = 0; hw + 34 + i * 15 < h - 12; i++) { float bx = w * s / 3f - 4 + (s == 1 ? 1 : -1), by = hw + 34 + i * 15; using (var b = new SolidBrush(Col.Mix(c, Color.Black, .75))) k.FillRectangle(b, bx, by, 8, 8); Color lit = cs[(i * 2 + s * 3) % 5]; Glow(k, bx + 4, by + 4, 7, 7, Color.FromArgb(50, lit)); using (var b = new SolidBrush(lit)) k.FillRectangle(b, bx + 1.5f, by + 1.5f, 5, 5); } } return;
            }
            using (var b = new LinearGradientBrush(new Rectangle(0, hw - 1, w, 12), Color.FromArgb(130, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), 90f)) k.FillRectangle(b, 0, hw, w, 10);
        }
        /// Rząd lampek pod szybą: ile świeci, tyle wynosi odczyt.
        static float Bow(int h, int hw) { return h - hw > 40 ? 7 : 0; }
        static void Lamps(Graphics g, int w, int y, double v, Color c, Color red, bool alarm, bool blink, float bow = 0) { int n = w / 14, on = (int)Math.Round(v * n); float x0 = (w - n * 14 + 5) / 2f; for (int i = 0; i < n; i++) { bool hot = i > n * .85; float u = (x0 + i * 14 + 4) * 2 / w - 1; Lamp(g, x0 + i * 14, y - bow * (1 - u * u), 9, 5, alarm || hot ? red : c, alarm ? blink : i < on); } }
        void Alarm(Graphics g, int w, int h, Color red, long now) { double p = .5 - .5 * Math.Cos(now / 1100.0 * 2 * Math.PI); int a = (int)(40 + 120 * p); foreach (bool top in new[] { true, false }) using (var b = new LinearGradientBrush(new Rectangle(0, top ? -1 : h * 2 / 3 - 1, w, h / 3 + 2), Color.FromArgb(top ? a : 0, red), Color.FromArgb(top ? 0 : a, red), 90f)) g.FillRectangle(b, 0, top ? 0 : h * 2 / 3, w, h / 3 + 1); }

        // ---------- widoki ----------

        void Cockpit(Graphics g, Element e, DataView d, CityState s, bool alarm, long now, bool decor, bool quiet)
        {
            int w = e.W, h = e.H; bool hull = (e.Does & SpaceHull) > 0; int hw = hull ? (int)(h * .6) : h, code = 1; if ((e.Does & SpaceWeather) > 0) { bool nn; code = Math.Max(0, d.WeatherCode(0, out nn)); } var t = d.Now; double hour = e.Mood == 1 ? 7.2 : e.Mood == 2 ? 12 : e.Mood == 3 ? 23 : t.Hour + t.Minute / 10 / 6.0, sun = (hour - 12) / 12 * Math.PI; if (Math.Abs(sun) > 2.3) sun = 2.3 * Math.Sign(sun == 0 ? 1 : sun); Color lamp = Col.Parse(e.Color), pl = Col.Parse(e.Color2), sky = Col.Parse(e.Color4), red = Col.Parse(e.WarnColor);
            g.DrawImageUnscaled(Cached(s, e, sun.ToString("0.00") + "|" + code + "|" + e.Mood, k =>
            {
                using (var b = new LinearGradientBrush(new Rectangle(0, -1, w, h + 2), Col.Mix(sky, Color.Black, .72), Col.Mix(sky, Color.Black, .35), 60f)) k.FillRectangle(b, 0, 0, w, h); Glow(k, w * .28f, hw * .75f, w * .42f, hw * .55f, Color.FromArgb(70, Col.Mix(sky, pl, .4))); Glow(k, w * .55f, hw * .15f, w * .3f, hw * .4f, Color.FromArgb(46, pl)); Stars(k, w, h, w * hw / 620, 300, 1);
                int r = Math.Max(12, (int)(Math.Min(w, hw) * (w < h ? .3 : .4))); float cx = w * (w < h ? .72f : .76f), cy = hw * (w < h ? .76f : .62f); Glow(k, cx, cy, r * 1.35f, r * 1.35f, Color.FromArgb((int)(70 + 60 * Math.Max(0, Math.Cos(sun))), Col.Mix(pl, Color.White, .3))); using (var p = Planet(r, pl, Col.Mix(sky, pl, .25), lamp, sun, code)) k.DrawImage(p, cx - r, cy - r, r * 2 + 1, r * 2 + 1);
                int mr = Math.Max(4, r / 7); using (var p = Planet(mr, Color.FromArgb(190, 186, 180), Color.FromArgb(120, 118, 116), lamp, sun, 0)) k.DrawImage(p, cx - r * 1.42f, cy + r * .62f, mr * 2 + 1, mr * 2 + 1); if (hull) Hull(k, e, w, h, hw);
            }), 0, 0);
            if (decor && (e.Does & SpaceTraffic) > 0) { long q = now % 23000; if (q < 9000) { var st = g.Save(); if (hull) using (var p = new GraphicsPath()) { foreach (var z in Panes(w, hw)) p.AddPolygon(z); g.SetClip(p, CombineMode.Intersect); } float f = q / 9000f, x = w * (1.05f - f * 1.1f), y = hw * (.72f - f * .4f); using (var b = new LinearGradientBrush(new RectangleF(x - 1, y - 2, 42, 14), Color.FromArgb(200, lamp), Color.FromArgb(0, lamp), 0f)) using (var p = new Pen(b, 1.6f)) g.DrawLine(p, x, y, x + 38, y + 38 * .4f * hw / w); using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, x - 1.5f, y - 1.5f, 3, 3); g.Restore(st); Next(110); } else Next(Math.Min(1000, 23000 - q)); }
            if (hull) { bool blink = quiet || now % 700 < 380; Lamps(g, w, hw + 7, s.V[0], lamp, red, alarm, blink, h - hw >= 4 ? Bow(h, hw) : 0); if (alarm && !quiet) Next(Math.Max(20, now % 700 < 380 ? 380 - now % 700 : 700 - now % 700)); } if (alarm) { Alarm(g, w, hw, red, quiet ? 550 : now); if (!quiet) Next(120); }
        }

        void Hyper(Graphics g, Element e, CityState s, bool alarm, long now, double dt, bool quiet)
        {
            int w = e.W, h = e.H; bool hull = (e.Does & SpaceHull) > 0; float cx = w * (e.Align == 0 ? .3f : e.Align == 2 ? .7f : .5f), cy = h * .42f, R = (float)Math.Sqrt(w * w + h * h) * .62f; double v = s.V[0]; Color lamp = Col.Parse(e.Color), pl = Col.Parse(e.Color2), sky = Col.Parse(e.Color4), red = Col.Parse(e.WarnColor);
            int beat = Motion.Slow ? 350 : Motion.Saving ? 200 : 70; s.Wait += dt; if (s.Wait * 1000 >= beat - 5) { s.Road += (.05 + .75 * v * v + .15 * v) * s.Wait; s.Wait = 0; } double t = quiet ? 2.3 : s.Road, jump = Clamp01((v - .35) / .45);
            using (var b = new SolidBrush(Col.Mix(sky, Color.Black, .74))) g.FillRectangle(b, 0, 0, w, h); Glow(g, cx, cy, R * .9f, R * .8f, Color.FromArgb((int)(40 + 110 * jump), sky)); Glow(g, cx, cy, R * .34f, R * .3f, Color.FromArgb((int)(30 + 120 * jump), Col.Mix(sky, Color.White, .45)));
            for (int i = 0; i < 110; i++)
            {
                double q = (Rnd(i + 40) + t * (.6 + Rnd(i + 240) * .7)) % 1, a = Rnd(i + 440) * Math.PI * 2, r1 = Math.Pow(q, 2.2), len = .006 + (.02 + .34 * v * v) * Math.Pow(q, 1.3); float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a), x1 = cx + ca * R * (float)(.04 + r1), y1 = cy + sa * R * (float)(.04 + r1), x2 = cx + ca * R * (float)(.04 + r1 + len), y2 = cy + sa * R * (float)(.04 + r1 + len); if (x1 < -5 && x2 < -5 || x1 > w + 5 && x2 > w + 5 || y1 < -5 && y2 < -5 || y1 > h + 5 && y2 > h + 5) continue;
                Color c = Col.Mix(Rnd(i + 640) < .16 ? lamp : Col.Mix(sky, Color.White, .75), Color.White, .35); int al = (int)(255 * Math.Min(1, q * 2.6)); using (var p = new Pen(Color.FromArgb(al, c), .7f + (float)q * 2.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, x1, y1, x2, y2);
            }
            if (hull) { var k = Cached(s, e, "rama", q => { Color c = Col.Parse(e.Color3); { var z = Pts(w * .1f, h * .03f, w * .9f, h * .03f, w * .985f, h * .16f, w * .985f, h * .74f, w * .93f, h * .8f, w * .07f, h * .8f, w * .015f, h * .74f, w * .015f, h * .16f); Plate(q, new RectangleF(0, 0, w, h * .8f), c, 31); int n = Math.Max(3, w / 110); for (int i = 0; i < n; i++) Plate(q, new RectangleF(i * w / (float)n, h * .8f, w / (float)n, h * .2f), Col.Mix(c, Color.Black, .1 + .12 * Rnd(i + 5)), 300 + i * 40); q.CompositingMode = CompositingMode.SourceCopy; using (var b = new SolidBrush(Color.Transparent)) q.FillPolygon(b, z); q.CompositingMode = CompositingMode.SourceOver; using (var pen = new Pen(Color.FromArgb(180, 0, 0, 0), 5) { LineJoin = LineJoin.Round }) q.DrawPolygon(pen, z); using (var pen = new Pen(Col.Mix(c, Color.White, .3), 1.5f) { LineJoin = LineJoin.Round }) q.DrawPolygon(pen, z); } }); g.DrawImageUnscaled(k, 0, 0); Lamps(g, w, (int)(h * .8) + 7, v, lamp, red, alarm, quiet || now % 700 < 380); }
            if (alarm) Alarm(g, w, h, red, quiet ? 550 : now); if (!quiet) Next(beat);
        }

        void Stage(Graphics g, Element e, DataView d, CityState s, long now, bool quiet)
        {
            int w = e.W, h = e.H, fl = (int)(h * .8), n = Math.Max(4, Math.Min(32, e.Segments > 0 ? e.Segments : 12)); Color lamp = Col.Parse(e.Color), pl = Col.Parse(e.Color2), wall = Col.Parse(e.Color3), sky = Col.Parse(e.Color4); var v = d.Spectrum(n, e.Hear);
            g.DrawImageUnscaled(Cached(s, e, "scena", k =>
            {
                Color c = Col.Mix(wall, pl, .1); using (var b = new LinearGradientBrush(new Rectangle(0, -1, w, h + 2), Col.Mix(c, Color.Black, .35), Col.Mix(c, Color.White, .07), 90f)) k.FillRectangle(b, 0, 0, w, h); int arcs = Math.Max(2, w / 150); float aw = w / (float)arcs, ow = aw * .66f, top = h * .3f, sill = h * .62f; for (int i = 0; i < arcs; i++)
                {   // okna w łukach, za nimi pustynia o zmierzchu
                    float x = i * aw + (aw - ow) / 2; using (var p = new GraphicsPath()) { p.AddArc(x, top, ow, ow, 180, 180); p.AddLine(x + ow, sill, x, sill); p.CloseFigure(); var st = k.Save(); k.SetClip(p, CombineMode.Intersect); using (var b = new LinearGradientBrush(new RectangleF(x, top - 1, ow, sill - top + 2), Col.Mix(sky, Color.Black, .35), Col.Mix(pl, lamp, .45), 90f)) k.FillRectangle(b, x, top, ow, sill - top); if (i == arcs / 2) { Glow(k, x + ow * .6f, sill - 16, 34, 34, Color.FromArgb(150, lamp)); using (var b = new SolidBrush(Col.Mix(lamp, Color.White, .5))) k.FillEllipse(b, x + ow * .6f - 10, sill - 26, 20, 20); } using (var b = new SolidBrush(Col.Mix(pl, wall, .55))) k.FillClosedCurve(b, Pts(x - 20, sill + 20, x - 20, sill - 8, x + ow * .3f, sill - 15 - 5 * (i % 2), x + ow * .7f, sill - 6, x + ow + 20, sill - 14, x + ow + 20, sill + 20)); k.Restore(st); using (var pen = new Pen(Col.Mix(c, Color.White, .16), 5)) k.DrawPath(pen, p); using (var pen = new Pen(Color.FromArgb(150, 0, 0, 0), 1.5f)) k.DrawPath(pen, p); }
                }
                using (var b = new LinearGradientBrush(new Rectangle(0, fl - 1, w, h - fl + 2), Col.Mix(c, lamp, .16), Col.Mix(c, Color.Black, .5), 90f)) k.FillRectangle(b, 0, fl, w, h - fl); using (var pen = new Pen(Color.FromArgb(120, lamp), 1.5f)) k.DrawLine(pen, 0, fl, w, fl);
            }), 0, 0);
            float step = w / (float)n; for (int i = 0; i < n; i++)
            {   // słupy światła ze sceny
                double q = v == null || i >= v.Length || !d.Playing ? .05 : Clamp01(v[i] * (e.Gain > 0 ? e.Gain / 100.0 : 1)); float x = (i + .5f) * step, bh = Math.Max(5, (float)(q * fl * .86)), a = step * .2f, b2 = step * (.26f + .1f * (float)q); Color c = Col.Mix(i % 2 == 0 ? lamp : pl, Color.White, .12);
                using (var b = new LinearGradientBrush(new RectangleF(x - step, fl - bh - 1, step * 2, bh + 2), Color.FromArgb(0, c), Color.FromArgb((int)(120 + 110 * q), c), 90f)) g.FillPolygon(b, Pts(x - a, fl, x + a, fl, x + b2, fl - bh, x - b2, fl - bh)); using (var b = new LinearGradientBrush(new RectangleF(x - step, fl - bh * .8f - 1, step * 2, bh * .8f + 2), Color.FromArgb(0, 255, 255, 255), Color.FromArgb((int)(60 + 150 * q), 255, 255, 255), 90f)) g.FillRectangle(b, x - a * .35f, fl - bh * .8f, a * .7f, bh * .8f);
                Glow(g, x, fl + 3, step * .62f, 9, Color.FromArgb((int)(60 + 170 * q), c)); using (var b = new SolidBrush(Col.Mix(c, Color.White, .5))) g.FillEllipse(b, x - a, fl - 1.5f, a * 2, 4);
            }
            // goście pod sceną kiwają się w rytm
            Groove r = quiet || !d.Playing ? new Groove() : d.Rhythm(e.Hear); double hop = r.Sure ? Math.Max(0, 1 - Math.Abs(now + 50 - (now + 50 >= r.NextHop ? r.NextHop : r.Hop)) / 260.0) : 0; int m = w / 34; Color dark = Col.Mix(wall, Color.Black, .72); for (int i = 0; i < m; i++)
            {
                float u = Math.Min(w, h) / 200f, x = (i + .5f) * w / m + (float)(Rnd(i + 31) - .5) * 12, y = h - (float)(14 + 9 * Rnd(i + 37)) * u - (float)(i % 2 == 0 ? hop : hop * .5) * 4, z = (float)(8 + 3 * Rnd(i + 41)) * u; int kind = (int)(Rnd(i + 47) * 5); using (var b = new SolidBrush(dark)) using (var p = new Pen(dark, 2 * u))
                {
                    g.FillEllipse(b, x - z * 1.6f, y + z * .8f, z * 3.2f, z * 4); if (kind == 1) g.FillPolygon(b, Pts(x - z * 1.2f, y + z, x, y - z * 1.5f, x + z * 1.2f, y + z)); else g.FillEllipse(b, x - z * (kind == 3 ? 1.35f : 1), y - z, z * (kind == 3 ? 2.7f : 2), z * 2); if (kind == 0) foreach (int f in new[] { -1, 1 }) { g.DrawLine(p, x + f * z * .4f, y - z * .7f, x + f * z * .9f, y - z * 1.8f); g.FillEllipse(b, x + f * z * .9f - 2 * u, y - z * 1.8f - 2 * u, 4 * u, 4 * u); } if (kind == 2) foreach (int f in new[] { -1, 1 }) g.FillPolygon(b, Pts(x + f * z * .5f, y - z * .6f, x + f * z * 1.5f, y - z * 1.3f, x + f * z * .95f, y)); if (kind == 4) g.FillRectangle(b, x - z * .3f, y - z * 1.5f, z * .6f, z);
                }
            }
            if (Live && d.Playing) Next(Motion.Frame);
        }

        void Holo(Graphics g, Element e, DataView d, CityState s, long now, bool decor)
        {
            int w = e.W, h = e.H, code = 1; if ((e.Does & SpaceWeather) > 0) { bool nn; code = Math.Max(0, d.WeatherCode(0, out nn)); } Color lamp = Col.Parse(e.Color), c = Col.Parse(e.Color2), wall = Col.Parse(e.Color3), sky = Col.Parse(e.Color4); float cx = w * (e.Align == 0 ? .27f : e.Align == 2 ? .73f : .5f), ty = h * .83f, tr = Math.Min(w * .3f, h * .42f), r = Math.Min(w * .24f, h * .27f), cy = h * .4f;
            g.DrawImageUnscaled(Cached(s, e, "stol", k =>
            {
                using (var b = new LinearGradientBrush(new Rectangle(0, -1, w, h + 2), Col.Mix(wall, Color.Black, .55), Col.Mix(wall, Color.Black, .1), 90f)) k.FillRectangle(b, 0, 0, w, h); int n = Math.Max(3, w / 90); for (int i = 0; i < n; i++) using (var p = new Pen(Color.FromArgb(60, 0, 0, 0), 3)) k.DrawLine(p, i * w / (float)n, 0, i * w / (float)n + (i - n / 2f) * 7, h); Glow(k, cx, h * .5f, w * .5f, h * .6f, Color.FromArgb(56, c));
                using (var b = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) k.FillEllipse(b, cx - tr * 1.1f, ty - tr * .12f, tr * 2.2f, tr * .7f); using (var b = new LinearGradientBrush(new RectangleF(cx - tr, ty - tr * .26f, tr * 2, tr * .8f), Col.Mix(wall, Color.White, .2), Col.Mix(wall, Color.Black, .45), 90f)) { k.FillEllipse(b, cx - tr, ty - tr * .1f, tr * 2, tr * .56f); k.FillEllipse(b, cx - tr, ty - tr * .28f, tr * 2, tr * .56f); }
                using (var p = new Pen(Col.Mix(c, Color.White, .2), 2)) k.DrawEllipse(p, cx - tr * .74f, ty - tr * .21f, tr * 1.48f, tr * .42f); Glow(k, cx, ty, tr * .8f, tr * .24f, Color.FromArgb(190, c)); for (int i = 0; i < 14; i++) { double a = Math.PI * (i + .5) / 14; Lamp(k, cx + (float)Math.Cos(a) * tr * .96f - 2, ty + (float)Math.Sin(a) * tr * .27f + 5, 4, 3, lamp, i % 3 != 1); }
                using (var b = new LinearGradientBrush(new RectangleF(cx - r * 1.6f, cy - r * 1.2f, r * 3.2f, ty - cy + r * 1.2f), Color.FromArgb(0, c), Color.FromArgb(96, c), 90f)) k.FillPolygon(b, Pts(cx - tr * .3f, ty, cx + tr * .3f, ty, cx + r * 1.35f, cy - r * 1.15f, cx - r * 1.35f, cy - r * 1.15f));
            }), 0, 0);
            long tt = decor ? now / 120 * 120 : 2400; double rot = tt / 5200.0; Color li = Col.Mix(c, Color.White, .35); using (var b = new SolidBrush(Color.FromArgb(40, c))) g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2); Glow(g, cx, cy, r, r, Color.FromArgb(70, li));
            for (int i = 0; i < 6; i++) { double a = rot + i * Math.PI / 6; float rx = (float)Math.Abs(Math.Cos(a)) * r; using (var p = new Pen(Color.FromArgb(120, li), 1)) g.DrawEllipse(p, cx - rx, cy - r, rx * 2, r * 2); } foreach (double la in new[] { -.95, -.5, 0, .5, .95 }) { float rx = (float)Math.Cos(la) * r, y = cy + (float)Math.Sin(la) * r; using (var p = new Pen(Color.FromArgb(la == 0 ? 190 : 110, li), 1)) g.DrawEllipse(p, cx - rx, y - rx * .13f, rx * 2, rx * .26f); }
            using (var p = new Pen(Color.FromArgb(230, li), 1.6f)) g.DrawEllipse(p, cx - r, cy - r, r * 2, r * 2); using (var p = new Pen(Color.FromArgb(110, lamp), 1) { DashPattern = new[] { 4f, 4 } }) g.DrawEllipse(p, cx - r * 1.42f, cy - r * .36f, r * 2.84f, r * .72f);
            for (int i = 0; i < 3; i++) { double a = rot * .7 + i * Math.PI * 2 / 3; float x = cx + (float)Math.Cos(a) * r * 1.42f, y = cy + (float)Math.Sin(a) * r * .36f, z = r * .1f * (float)(1 + .3 * Math.Sin(a)); if (Math.Sin(a) < 0 && Math.Abs(x - cx) < r) continue; Glow(g, x, y, z * 2.4f, z * 2.4f, Color.FromArgb(130, lamp)); using (var b = new SolidBrush(Col.Mix(lamp, Color.White, .3))) g.FillEllipse(b, x - z, y - z, z * 2, z * 2); }
            bool snow = code >= 71 && code <= 77 || code == 85 || code == 86, storm = code >= 95, rain = !snow && code >= 51; if (code >= 2) for (int i = 0; i < (code >= 3 ? 5 : 3); i++) { double a = (Rnd(i + 5) + tt / 42000.0) % 1 * 2 - 1; float x = cx + (float)a * r * .78f, y = cy - r * .34f + (float)(Rnd(i + 9) - .5) * r * .34f, z = r * .23f; using (var b = new SolidBrush(Color.FromArgb(150, Col.Mix(li, Color.White, .4)))) { g.FillEllipse(b, x - z, y - z * .42f, z * 2, z * .84f); g.FillEllipse(b, x - z * .5f, y - z * .8f, z * 1.1f, z); } }
            if (rain || snow) for (int i = 0; i < 22; i++) { float x = cx + (float)(Rnd(i + 60) * 2 - 1) * r * .74f, y = cy - r * .2f + (float)((Rnd(i + 90) + tt / (snow ? 5200.0 : 900.0)) % 1) * r * .95f; using (var p = new Pen(Color.FromArgb(210, Color.White), snow ? 2 : 1.3f)) g.DrawLine(p, x, y, x - (snow ? 0 : 1), y + (snow ? 1.5f : 6)); } if (storm && (!decor || now % 2600 < 220)) using (var p = new Pen(lamp, 2.4f)) g.DrawLines(p, Pts(cx + 4, cy - r * .2f, cx - 7, cy + r * .16f, cx + 5, cy + r * .16f, cx - 6, cy + r * .55f));
            using (var p = new Pen(Color.FromArgb(44, 0, 0, 0), 1)) for (float y = cy - r * 1.1f; y < ty - tr * .2f; y += 4) g.DrawLine(p, cx - r * 1.55f, y, cx + r * 1.55f, y); if (decor) Next(120);
        }

        void Bulkhead(Graphics g, Element e, CityState s)
        {
            int w = e.W, h = e.H; Color c = Col.Parse(e.Color3), lamp = Col.Parse(e.Color), pl = Col.Parse(e.Color2); g.DrawImageUnscaled(Cached(s, e, "", k =>
            {
                int rows = Math.Max(2, h / 105), cols = Math.Max(2, w / 125); for (int j = 0; j < rows; j++) for (int i = 0; i <= cols; i++) { float cw = w / (float)cols, x = i * cw - (j % 2) * cw / 2; Plate(k, new RectangleF(x, j * h / (float)rows, cw, h / (float)rows), Col.Mix(c, i % 2 == 0 ? Color.White : Color.Black, .03 + .06 * Rnd(i + j * 9)), 60 + i * 70 + j * 333); }
                foreach (float y in new[] { h * .035f, h * .075f }) { using (var p = new Pen(Color.FromArgb(150, 0, 0, 0), 7)) k.DrawLine(p, 0, y + 2, w, y + 2); using (var p = new Pen(Col.Mix(c, Color.White, .22), 5)) k.DrawLine(p, 0, y, w, y); for (int i = 0; i < w / 120 + 1; i++) using (var b = new SolidBrush(Col.Mix(c, Color.Black, .3))) k.FillRectangle(b, i * 120 + 30, y - 4, 9, 8); }
                Glow(k, w / 2f, h, w * .75f, h * .75f, Color.FromArgb(74, pl)); Glow(k, w / 2f, 0, w * .6f, h * .4f, Color.FromArgb(36, lamp)); using (var b = new LinearGradientBrush(new Rectangle(0, h / 2, w, h / 2 + 1), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(120, 0, 0, 0), 90f)) k.FillRectangle(b, 0, h / 2 + 1, w, h / 2);
            }), 0, 0);
        }

        /// Start i lądowanie: 0 = statek stoi na płycie, 1 = zniknął wśród gwiazd.
        void Launch(Graphics g, Element e, CityState s, long now, bool quiet)
        {
            int w = e.W, h = e.H; double v = Clamp01(s.V[0]), heat = Clamp01(v / .28), up = Clamp01((v - .22) / .66); up = up * up * (3 - 2 * up); Color lamp = Col.Parse(e.Color), pl = Col.Parse(e.Color2), c = Col.Parse(e.Color3), sky = Col.Parse(e.Color4); int gr = (int)(h * .8);
            g.DrawImageUnscaled(Cached(s, e, "plyta", k =>
            {
                using (var b = new LinearGradientBrush(new Rectangle(0, -1, w, gr + 2), Color.Black, Color.Black, 90f)) { b.InterpolationColors = new ColorBlend { Colors = new[] { Col.Mix(sky, Color.Black, .75), Col.Mix(sky, Color.Black, .2), Col.Mix(pl, lamp, .35) }, Positions = new[] { 0, .55f, 1 } }; k.FillRectangle(b, 0, 0, w, gr); } Stars(k, w, (int)(gr * .7), w * h / 900, 800, .9); int r = Math.Min(w, h) / 9; using (var p = Planet(r, Col.Mix(pl, Color.White, .2), Col.Mix(sky, pl, .4), lamp, -.9, 1)) k.DrawImage(p, w * .8f - r, gr * (w < h ? .42f : .28f) - r, r * 2 + 1, r * 2 + 1);
                using (var b = new SolidBrush(Col.Mix(pl, c, .6))) k.FillClosedCurve(b, Pts(-20, h, -20, gr - h * .06f, w * .2f, gr - h * .1f, w * .42f, gr - h * .03f, w * .68f, gr - h * .08f, w + 20, gr - h * .05f, w + 20, h)); using (var b = new LinearGradientBrush(new Rectangle(0, gr - 1, w, h - gr + 2), Col.Mix(c, pl, .22), Col.Mix(c, Color.Black, .4), 90f)) k.FillRectangle(b, 0, gr, w, h - gr); using (var p = new Pen(Color.FromArgb(150, lamp), 2)) k.DrawEllipse(p, w * .5f - w * .24f, gr + (h - gr) * .28f, w * .48f, (h - gr) * .5f); for (int i = 0; i < 9; i++) Lamp(k, w * (.06f + i * .11f), gr + 3, 5, 3, lamp, true);
            }), 0, 0);
            float z = (float)(1 - .9 * up), cx = w * .5f + -(float)(up * up) * w * .33f, base0 = gr + (h - gr) * .5f, cy = base0 - (float)up * h * .72f - 20 * z, u = Math.Min(w, h) / 320f * z * 1.25f; if (!quiet && heat > .3 && up < .3) cx += (float)(Rnd((int)(now / 50)) - .5) * 2;
            if (heat > 0 && up < .6) { Glow(g, w * .5f, base0 + 2, w * .3f, (h - gr) * .5f, Color.FromArgb((int)(170 * heat * (1 - up / .6)), Col.Mix(lamp, Color.White, .3))); for (int i = 0; i < 9; i++) { double q = (Rnd(i + 3) + (quiet ? 0 : now / 1400.0)) % 1; float x = w * .5f + (float)((i % 2 == 0 ? -1 : 1) * (.05 + q * .3)) * w; Glow(g, x, base0 + 4 - (float)q * 14, 16 + (float)q * 26, 9 + (float)q * 13, Color.FromArgb((int)(95 * heat * (1 - q) * (1 - up / .6)), Color.FromArgb(230, 220, 210))); } }
            if (v < .985) Ship(g, cx, cy, u, c, lamp, heat); else if (!quiet) { using (var p = new Pen(Color.White, 1.6f)) { g.DrawLine(p, cx - 16, cy, cx + 16, cy); g.DrawLine(p, cx, cy - 16, cx, cy + 16); } Glow(g, cx, cy, 26, 26, Color.FromArgb(210, 255, 255, 255)); }
            if (!quiet) Next(50);
        }
        /// Nasz statek od rufy: trzy silniki, jak trzy ścieżki w znaku programu.
        static void Ship(Graphics g, float x, float y, float u, Color c, Color lamp, double heat)
        {
            Color a = Col.Mix(c, Color.White, .34), b0 = Col.Mix(c, Color.White, .12), dk = Col.Mix(c, Color.Black, .4); Func<float[], PointF[]> P = v => { var p = new PointF[v.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new PointF(x + v[i * 2] * u, y + v[i * 2 + 1] * u); return p; };
            using (var b = new SolidBrush(dk)) { g.FillPolygon(b, P(new[] { -74f, 6, -50, -8, -46, 10, -70, 26 })); g.FillPolygon(b, P(new[] { 74f, 6, 50, -8, 46, 10, 70, 26 })); if (heat < .95) foreach (float f in new[] { -34f, 34 }) g.FillRectangle(b, x + (f - 3) * u, y + 14 * u, 6 * u, 16 * u); }
            using (var b = new SolidBrush(a)) g.FillPolygon(b, P(new[] { -16f, -30, 16, -30, 24, -14, -24, -14 })); using (var b = new SolidBrush(Col.Mix(lamp, Color.Black, .25))) g.FillPolygon(b, P(new[] { -9f, -26, 9, -26, 13, -18, -13, -18 })); using (var b = new LinearGradientBrush(new RectangleF(x - 60 * u, y - 18 * u, 120 * u, 40 * u + 1), a, dk, 90f)) g.FillPolygon(b, P(new[] { -34f, -16, 34, -16, 58, -2, 54, 14, 30, 20, -30, 20, -54, 14, -58, -2 })); using (var p = new Pen(Color.FromArgb(150, 0, 0, 0), Math.Max(.6f, 1.4f * u))) { g.DrawLine(p, x - 56 * u, y - 1 * u, x + 56 * u, y - 1 * u); foreach (float f in new[] { -19f, 19 }) g.DrawLine(p, x + f * u, y - 15 * u, x + f * 1.15f * u, y + 19 * u); }
            foreach (float f in new[] { -36f, 0, 36 }) { float r = (f == 0 ? 11 : 9) * u, ey = y + 7 * u; using (var b = new SolidBrush(Col.Mix(c, Color.Black, .75))) g.FillEllipse(b, x + f * u - r, ey - r * .8f, r * 2, r * 1.6f); if (heat > 0) { Glow(g, x + f * u, ey, r * (1.6f + 1.6f * (float)heat), r * (1.4f + 1.5f * (float)heat), Color.FromArgb((int)(210 * heat), lamp)); using (var b = new SolidBrush(Color.FromArgb((int)(255 * heat), Col.Mix(lamp, Color.White, .55)))) g.FillEllipse(b, x + f * u - r * .72f, ey - r * .56f, r * 1.44f, r * 1.12f); } using (var p = new Pen(b0, Math.Max(.7f, 1.8f * u))) g.DrawEllipse(p, x + f * u - r, ey - r * .8f, r * 2, r * 1.6f); }
        }

        /// Powiadomienie jako hologram nad projektorem. Bez wiadomości projektor jest wyłączony, przy nowej obraz chwilę skacze.
        void HoloSign(Graphics g, Element e, Alert a, int count, string from, Image img, float dim, bool demo)
        {
            Color c = Col.Parse(e.Color3), ink = Main(e), card = Col.Parse(e.Color2); double age = demo ? 99 : (DateTime.UtcNow - a.Last).TotalSeconds; bool lit = count > 0, fresh = lit && Live && age < 2; int seed = (int)(Millis() / 80), A = (int)(255 * dim); float jx = fresh && Rnd(seed) < .4 ? (float)(Rnd(seed + 1) - .5) * 12 : 0; if (fresh) Next(80); bool flat = e.W > e.H * 1.6f; float cx = flat ? e.X + e.H * .62f : e.X + e.W / 2f, by = (e.Y + e.H) - 11, pw = flat ? e.H * .46f : Math.Min(e.W * .42f, 64), top = e.Y + (flat ? 2 : 8);
            using (var b = new LinearGradientBrush(new RectangleF(cx - pw, by - 9, pw * 2, 20), Color.FromArgb(A, Col.Mix(card, Color.White, .3)), Color.FromArgb(A, Col.Mix(card, Color.Black, .4)), 90f)) { g.FillEllipse(b, cx - pw, by - 3, pw * 2, 14); g.FillEllipse(b, cx - pw, by - 8, pw * 2, 14); } using (var p = new Pen(Color.FromArgb(lit ? A : A / 4, c), 2)) g.DrawEllipse(p, cx - pw * .66f, by - 5, pw * 1.32f, 8);
            if (lit) { Glow(g, cx, by - 1, pw * .8f, 8, Color.FromArgb(A * 200 / 255, c)); using (var b = new LinearGradientBrush(new RectangleF(cx - pw * 1.3f, top - 1, pw * 2.6f, by - top + 2), Color.FromArgb(A * 14 / 255, c), Color.FromArgb(A * 105 / 255, c), 90f)) g.FillPolygon(b, Pts(cx - pw * .5f, by - 1, cx + pw * .5f, by - 1, cx + pw * 1.12f, top, cx - pw * 1.12f, top)); }
            float s = flat ? e.H * .56f : Math.Min(e.W * .46f, e.H * .36f), iy = flat ? e.Y + e.H * .1f : e.Y + e.H * .13f; if (img != null) using (var at = new ImageAttributes())
            {   // obraz w jednym kolorze, półprzezroczysty; wyłączony projektor zostawia tylko cień
                float r = c.R / 255f, q = c.G / 255f, z = c.B / 255f, k = .3f; at.SetColorMatrix(new ColorMatrix(new[] { new[] { .3f * r + k * .5f, .3f * q, .3f * z, 0, 0 }, new[] { .4f * r, .4f * q + k * .5f, .4f * z, 0, 0 }, new[] { .2f * r, .2f * q, .2f * z + k * .5f, 0, 0 }, new[] { 0, 0, 0, dim * (lit ? .92f : .13f), 0 }, new[] { r * .28f, q * .28f, z * .28f, 0, 1 } })); float f = Math.Min(s / img.Width, s / img.Height); if (lit) Glow(g, cx + jx, iy + s / 2, s * .85f, s * .85f, Color.FromArgb(A * 80 / 255, c)); g.DrawImage(img, Rectangle.Round(new RectangleF(cx - img.Width * f / 2 + jx, iy + (s - img.Height * f) / 2, img.Width * f, img.Height * f)), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, at);
            } else Bubble(g, new RectangleF(cx - s / 2 + jx, iy, s, s), Alerts.Label(e.Source), Color.FromArgb(lit ? A : A / 5, c), Color.White);
            if (lit) using (var p = new Pen(Color.FromArgb(A * 70 / 255, card), 1)) for (float y = iy - 2; y < iy + s + 3; y += 3) g.DrawLine(p, cx - s * .62f, y, cx + s * .62f, y);
            string name = Alerts.Label(e.Source), who = count == 0 ? L.T("Nic nowego") : from == "" ? L.T("Nowa wiadomość") : from, bold = e.Font == "Chakra Petch" || e.Font == "Barlow" || e.Font == "Barlow Condensed" ? e.Font + " Bold" : e.Font; float room = flat ? e.W - e.H * 1.34f : e.W - 8, z1 = flat ? e.H * .27f : Math.Min(e.H * .13f, e.W * .17f), z2 = Math.Max(12, z1 * .82f); z1 = (float)Math.Round(Math.Max(12, z1)); z2 = (float)Math.Round(z2); while (z1 > 12 && Measure(g, name, Fonts.Get(bold, z1)) > room) z1--;
            float mx = flat ? e.X + e.H * 1.28f + room / 2 : cx, y1 = flat ? e.Y + e.H * .36f : iy + s + z1 * .95f; float floor = flat ? e.Y + e.H - 3 : by - 11; var ls = Who(g, who, e.Font, ref z2, room, flat ? e.H * .5f : floor - iy - s - z1 * 1.35f); y1 -= Lift(ls.Length, y1 + z1 * 1.2f + z2 * 1.05f, z2, floor, flat ? y1 - z1 * .5f - e.Y - 2 : y1 - z1 * .5f - iy - s - 1); var f1 = Fonts.Get(bold, z1); var f2 = Fonts.Get(e.Font, z2); Center(g, Fit(g, name, f1, room), f1, Color.FromArgb(lit ? A : A * 80 / 255, lit ? Col.Mix(c, Color.White, .55) : ink), mx, y1); for (int k = 0; k < ls.Length; k++) Center(g, ls[k], f2, Color.FromArgb(lit ? A * 230 / 255 : A * 90 / 255, ink), mx, y1 + z1 * 1.2f + k * z2 * 1.05f);
            if (count > 0) { string n = count > 99 ? "99+" : count.ToString(); float bh = flat ? 24 : 26; var f = Fonts.Get("Barlow Bold", 18); float bw = Math.Max(bh, Measure(g, n, f) + 12); var q = new RectangleF(flat ? cx + s * .32f : cx + s * .4f, iy - 4, bw, bh); using (var pa = Round(q, bh / 2)) using (var b = new SolidBrush(Color.FromArgb(A, Col.Parse(e.WarnColor)))) g.FillPath(b, pa); Center(g, n, f, Color.FromArgb(A, Color.White), q.X + bw / 2, q.Y + bh / 2); }
        }
    }
}
