using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Xml.Serialization;

namespace Auxel
{
    /// Układ motywu dla ekranu o innych proporcjach, odłożony na czas używania obecnego.
    public class Form0
    {
        [XmlAttribute] public int Wide; [XmlAttribute] public bool Portrait; public List<Element> Items = new List<Element>(), Alt; public bool ShouldSerializeAlt() { return Alt != null && Alt.Count > 0; }
        public Form0 Copy() { return new Form0 { Wide = Wide, Portrait = Portrait, Items = Items.Select(e => e.Copy()).ToList(), Alt = Alt == null ? null : Alt.Select(e => e.Copy()).ToList() }; }
    }

    /// Lista motywów programu. Każdy, który do niej trafia, dostaje układ dla podłączonego ekranu.
    public class ThemeList : List<Theme>
    {
        public ThemeList(IEnumerable<Theme> l) { foreach (var t in l) Add(t); }
        public new void Add(Theme t) { Arrange.Ready(t); base.Add(t); }
    }

    public partial class App
    {
        /// Ekran się przedstawił albo użytkownik wybrał inny: motywy układają się pod jego proporcje.
        public void Reshape()
        {
            var m = Screens.Now(Cfg); if (win != null) win.ScreenText(); if (!Screens.Use(m)) return; if (win != null) win.Reshaping(); foreach (var t in Themes) Arrange.Fit(t, Screens.Wide); Log.Add("Motywy ułożone dla ekranu " + m.Id + " (" + m.L + "x" + m.S + ")"); Link.SetTheme(isAway ? Home : Current); if (win != null) win.Reshaped();
        }
        void Met(ScreenModel m) { if (quitting) return; if (Cfg.Screen == "auto" && Cfg.ScreenSeen != (m.Classic ? "" : m.Id)) { Cfg.ScreenSeen = m.Classic ? "" : m.Id; Store.Save(Cfg); } Reshape(); }
        /// id: "auto", model z listy albo "own:…".
        public void ChooseScreen(string id) { Cfg.Screen = id; Store.Save(Cfg); Link.SetScreen(Screens.Chosen(Cfg), Cfg.ScreenSend); Reshape(); }
    }

    public static partial class Arrange
    {
        static int Zero(int wide) { return wide == 480 ? 0 : wide; }
        static Theme With(Theme t, int wide, bool tall) { return new Theme { Id = t.Id, BuiltIn = t.BuiltIn, Stock = t.Stock, Wide = Zero(wide), Portrait = tall }; }

        /// Układa motyw pod inne proporcje ekranu. Każdy układ zostaje w motywie, więc powrót do poprzedniego ekranu niczego nie psuje.
        public static void Fit(Theme t, int wide)
        {
            wide = Zero(wide); if (t.Wide == wide) return; var l = t.Forms ?? new List<Form0>(); l.RemoveAll(f => f.Wide == t.Wide); l.Add(new Form0 { Wide = t.Wide, Portrait = t.Portrait, Items = t.Items, Alt = t.Alt });
            var there = l.FirstOrDefault(f => f.Wide == wide); if (there != null) { l.Remove(there); t.Portrait = there.Portrait; t.Items = there.Items; t.Alt = there.Alt; }
            else
            {   // układ 3:2 jest tym, który ktoś projektował, więc to z niego powstają pozostałe
                var from = l.FirstOrDefault(f => f.Wide == 0) ?? l.Last(); var a = With(t, from.Wide, from.Portrait); var b = With(t, wide, from.Portrait); t.Portrait = from.Portrait; t.Items = Shaped(from.Items, a.Width, a.Height, b.Width, b.Height);
                a = With(t, from.Wide, !from.Portrait); b = With(t, wide, !from.Portrait); t.Alt = from.Alt == null || from.Alt.Count == 0 ? null : Shaped(from.Alt, a.Width, a.Height, b.Width, b.Height);
                if (from.Wide == 0) { var flat = Drawn(t, from, wide, false); var tall = Drawn(t, from, wide, true); if (from.Portrait) { t.Items = tall ?? t.Items; t.Alt = flat ?? t.Alt; } else { t.Items = flat ?? t.Items; t.Alt = tall ?? t.Alt; } }
            }
            t.Wide = wide; t.Forms = l;
        }
        /// Druga orientacja na innym ekranie: z drugiej orientacji układu 3:2, o ile obecny układ nie był zmieniany.
        static List<Element> TurnedFrom(Theme t, List<Element> now, bool tall)
        {
            var f = t.Forms == null ? null : t.Forms.FirstOrDefault(x => x.Wide == 0); if (f == null || f.Portrait == tall) return null; var a = With(t, 0, f.Portrait); var b = With(t, t.Wide, f.Portrait); var same = Shaped(f.Items, a.Width, a.Height, b.Width, b.Height);
            if (same.Count != now.Count || same.Where((e, i) => e.Rect != now[i].Rect).Any()) return null; a.Items = now.Select((e, i) => { var c = e.Copy(); var o = f.Items[i]; c.X = o.X; c.Y = o.Y; c.W = o.W; c.H = o.H; c.Size = o.Size; c.Thickness = o.Thickness; c.Radius = o.Radius; return c; }).ToList();
            Turn(a, tall); b = With(t, t.Wide, tall); return Shaped(a.Items, a.Width, a.Height, b.Width, b.Height);
        }

        static Dictionary<string, Theme> stock;
        /// Gotowy motyw w układzie narysowanym ręcznie dla tego kształtu ekranu; null, gdy takiego nie ma albo ktoś przestawił w motywie elementy.
        static List<Element> Drawn(Theme t, Form0 from, int wide, bool tall)
        {
            string id = t.BuiltIn ? t.Id : t.Stock ?? "", key = id + (wide == 320 ? ":R" : tall ? ":T" : ":W"), table; if (id == "" || wide > 320 && wide < 800) return null; bool own = Builtin.Shaped(id); if (!own && (!Shapes.TryGetValue(key, out table) || wide > 320 && wide < (tall ? 800 : 1200))) return null;
            if (stock == null) stock = Builtin.All().Concat(Builtin.More()).ToDictionary(x => x.Id); Theme s; if (!stock.TryGetValue(id, out s)) return null; var flat = from.Portrait == s.Portrait ? from.Items : from.Alt; if (flat == null || s.Items.Count != flat.Count || s.Items.Where((e, i) => e.Kind != flat[i].Kind || e.Rect != flat[i].Rect).Any()) return null;
            if (own) { var d = Builtin.Shape(id, wide, tall); if (d == null) return null; Roles.Ready(d); Roles.Apply(d, Roles.Of(t)); return d.Items; } return ByShape(flat, Shapes[key], wide, tall, s.Portrait);
        }
        class Rule0 { public bool Lock, Mid, Tile, Row, Same, Gone; public RectangleF From, To; public double Size; public List<Element> Got = new List<Element>(); }
        /// Reguły opisuje uklady/uklady.py.
        static List<Element> ByShape(List<Element> flat, string table, int wide, bool tall, bool up)
        {
            var c = CultureInfo.InvariantCulture; float f = tall ? Math.Min(1, wide / 1280f) : 1, sx = wide == 320 || tall ? 1 : wide / 1280f, sy = wide == 320 || !tall ? 1 : wide / 1280f; int W = tall ? 320 : wide, H = tall ? wide : 320; bool bare = false; int w0 = up ? 320 : 480, h0 = up ? 480 : 320; var rules = new List<Rule0>();
            foreach (var x in table.Split(';'))
            {
                if (x == "D-") { bare = true; continue; } var r = new Rule0(); var q = x.Split('>'); r.Lock = q[0][0] == 'L'; var a = q[0].TrimStart('L').Split(',').Select(v => float.Parse(v, c)).ToArray(); r.From = new RectangleF(a[0], a[1], a[2], a[3]); string to = q[1]; if (to == "-") { r.Gone = true; rules.Add(r); continue; }
                for (; ; ) { char z = to[to.Length - 1]; if (z == '^') r.Mid = true; else if (z == '!') r.Tile = true; else if (z == '_') r.Row = true; else if (z == '#') r.Same = true; else break; to = to.Substring(0, to.Length - 1); } var p = to.Split('*'); if (p.Length > 1) r.Size = double.Parse(p[1], c);
                var b = p[0].Split(',').Select(v => float.Parse(v, c)).ToArray(); r.To = b.Length == 3 ? new RectangleF(b[0] * sx + (a[3] * b[2] > 60 ? a[2] * b[2] * (1 - f) / 2 : 0), b[1] * sy, a[2] * b[2] * f, a[3] * b[2] * f) : new RectangleF(b[0] * sx, b[1] * sy, b[2] * sx, b[3] * sy); rules.Add(r);
            }
            var l = flat.Select(e => e.Copy()).ToList(); foreach (var e in l.ToList())
            {
                var m = new PointF(e.X + e.W / 2f, e.Y + e.H / 2f); var r = rules.FirstOrDefault(q => q.Lock == e.Locked && q.From.Contains(m) && RectangleF.Inflate(q.From, 14, 14).Contains(e.Rect) && (!q.Same || e.Rect == Rectangle.Round(q.From))); if (r != null && r.Gone) { l.Remove(e); continue; } if (r != null) { r.Got.Add(e); continue; }
                if ((e.Locked || Decor(e, w0, h0)) && !(bare && Decor(e, w0, h0))) Move(e, new RectangleF(0, 0, w0, h0), new RectangleF(0, 0, W, H)); else l.Remove(e);
            }
            foreach (var r in rules.Where(x => !x.Gone))
            {
                var size = r.Got.Select(e => e.Size).ToList(); double kx = r.To.Width / r.From.Width, k = Math.Min(kx, r.To.Height / r.From.Height); Dials(r.Got, r.From, r.To, false);
                for (int i = 0; i < r.Got.Count; i++) { var e = r.Got[i]; if (r.Size > 0) e.Size = Math.Max(9, (int)Math.Round(size[i] * r.Size * Math.Min(1, f * 1.15))); if (r.Mid && (e.Kind == Kind.Text || e.Kind == Kind.Value || e.Kind == Kind.Space)) e.Align = 1; if (r.Tile) e.Style = 1; if (r.Row) e.Style = 0; if (e.Kind == Kind.Spectrum && e.Segments > 0) e.Segments = (int)Math.Max(12, Math.Min(64, e.Segments * kx / k)); }
            }
            return l;
        }

        /// Klocek, który ma własne tło albo ramkę na całość.
        static bool Card(Block b) { var r = b.Box; return b.Items.Any(e => e.Kind == Kind.Panel && e.W >= r.Width - 4 && e.H >= r.Height - 4); }
        /// Obrazy i logo zachowują proporcje, żeby nic nie zostało przycięte.
        static void Fair(Element e, RectangleF a, RectangleF b, bool near)
        {
            var o = e.Rect; Move(e, a, b); if (near || e.Kind != Kind.Picture) return; double k = Math.Min(b.Width / a.Width, b.Height / a.Height); int cx = e.X + e.W / 2, cy = e.Y + e.H / 2; e.W = Math.Max(4, (int)Math.Round(o.Width * k)); e.H = Math.Max(4, (int)Math.Round(o.Height * k)); e.X = cx - e.W / 2; e.Y = cy - e.H / 2;
        }
        /// Rozciąga układ, ale to, co leży na tarczy albo w pierścieniu, jedzie razem z nim.
        static void Dials(List<Element> l, RectangleF a, RectangleF b, bool near)
        {
            var dial = near ? new List<Element>() : l.Where(e => e.W >= 50 && (e.Kind == Kind.Ring || e.Kind == Kind.Gauge || e.Kind == Kind.Panel && Square(e))).OrderByDescending(e => e.W).ToList(); var was = dial.Select(e => (RectangleF)e.Rect).ToList(); var on = new Dictionary<Element, int>();
            foreach (var e in l) { var m = new PointF(e.X + e.W / 2f, e.Y + e.H / 2f); int i = dial.Contains(e) ? -1 : was.FindIndex(r => RectangleF.Inflate(r, r.Width * .04f, r.Height * .04f).Contains(m) && e.W <= r.Width * 1.1f); if (i >= 0) on[e] = i; } foreach (var e in l) if (!on.ContainsKey(e)) Fair(e, a, b, near); foreach (var p in on) Move(p.Key, was[p.Value], dial[p.Value].Rect);
        }
        /// Na szerokim ekranie temperatura zostaje tuż przy ikonie pogody.
        static void Pairs(List<Element> l, List<Rectangle> was)
        {
            for (int i = 0; i < l.Count; i++) if (l[i].Kind == Kind.WeatherIcon) for (int j = 0; j < l.Count; j++)
            {
                var e = l[j]; if (e.Kind != Kind.Value || e.Align == 2 || (e.Source ?? "") != "weather.temp") continue; int gap = was[j].X - was[i].Right; if (gap < -12 || gap > 24 || Math.Min(was[j].Bottom, was[i].Bottom) - Math.Max(was[j].Y, was[i].Y) < was[j].Height / 2) continue; e.X = l[i].X + l[i].W + gap; e.W = was[j].Width;
            }
        }
        static bool Grows(Element e) { return e.Kind == Kind.Chart || e.Kind == Kind.Spectrum || e.Kind == Kind.Notify; }
        /// Wysoki ekran: wiersze motywu zostają zwarte, a wolne miejsce trafia między nie i w wykresy. false, gdy motyw nie dzieli się na wiersze.
        static bool Bands(List<Element> rest, List<Element> back, int w, int h, int W, int H)
        {
            if (rest.Count < 2 || back.Any(e => e.W < w * .9 || e.H < h * .9) || rest.Any(e => e.Kind == Kind.Panel && e.H >= 40 && e.W >= w * .4)) return false; /* karty najlepiej wypełniają ekran, gdy po prostu urosną */ List<Rectangle> bs = null;
            foreach (int near in new[] { 16, 12, 9, 5, 2, 0 })
            {
                bs = new List<Rectangle>(); foreach (var r in rest.Select(e => e.Rect).OrderBy(r => r.Y)) { if (bs.Count > 0 && r.Y <= bs[bs.Count - 1].Bottom + near) bs[bs.Count - 1] = Rectangle.Union(bs[bs.Count - 1], r); else bs.Add(r); }
                if (bs.All(b => b.Height < h * .45)) break;
            }
            if (bs.Count < 3 || bs.Any(b => b.Height >= h * .5)) return false; var grow = bs.Select(b => rest.Any(e => Grows(e) && b.Contains(e.Rect))).ToList(); double free = H - h, take = 0; if (grow.Any(g => g)) take = Math.Min(free * .5, bs.Where((b, i) => grow[i]).Sum(b => b.Height) * 1.2);
            double tall = Math.Max(1, bs.Where((b, i) => grow[i]).Sum(b => b.Height)), k = 1 + take / tall; double left = free - take; var gap = new double[bs.Count + 1]; for (int i = 0; i <= bs.Count; i++) { double g = i == 0 ? bs[0].Y : i == bs.Count ? h - bs[i - 1].Bottom : bs[i].Y - bs[i - 1].Bottom; gap[i] = i == 0 || i == bs.Count ? .5 * Math.Max(8, g) : Math.Pow(Math.Max(8, g), 1.5) / 4; }
            double sum = gap.Sum(), y = 0; var todo = rest.ToList(); for (int i = 0; i < bs.Count; i++)
            {
                double g = i == 0 ? bs[0].Y : bs[i].Y - bs[i - 1].Bottom; y += g + left * gap[i] / sum; double nh = bs[i].Height * (grow[i] ? k : 1); var to = new RectangleF(0, (float)y, W, (float)nh); var from = new RectangleF(0, bs[i].Y, w, bs[i].Height); foreach (var e in todo.Where(e => bs[i].Contains(e.Rect)).ToList()) { todo.Remove(e); Move(e, from, to); } y += nh;
            }
            return true;
        }
        /// Przenosi elementy na kanwę o innych proporcjach.
        public static List<Element> Shaped(List<Element> from, int w, int h, int W, int H)
        {
            var l = from.Select(e => e.Copy()).ToList(); RectangleF a = new RectangleF(0, 0, w, h), b = new RectangleF(0, 0, W, H); double k = W / (double)H / (w / (double)h); if (h > w) k = 1 / k;
            var back = l.Where(e => Decor(e, w, h)).ToList(); foreach (var e in back) Move(e, a, b); var rest = l.Where(e => !back.Contains(e)).ToList();
            bool ring = W == H && Screens.Round, near = k > .95 && k < 1.3; var bs = near ? null : Blocks(rest);
            // Osobne karty można rozłożyć na nowo. Wszystko inne tylko się rozsuwa, bo podpisy, wartości i paski muszą zostać w swoich wierszach.
            if (!near && bs.Count > 1 && bs.Count < 9 && bs.All(Card)) Justify(bs, W, H, ring ? 44 : 10, ring ? 6 : 8); else if (near || h < w || !Bands(rest, back, w, h, W, H)) { var box = ring ? Around(rest) : a; var was = l.Select(e => e.Rect).ToList(); var to = ring ? new RectangleF(38, 52, W - 76, H - 104) : b; Dials(rest, box, to, near); if (!near && !ring && w > h && W > w) Pairs(l, was); } return l;
        }
        /// Układa ten układ od nowa ze zwykłego układu 3:2.
        public static bool Redo(Theme t)
        {
            if (t.Wide == 0 || t.Forms == null || !t.Forms.Any(f => f.Wide == 0)) return false; int w = t.Wide; bool tall = t.Portrait; Fit(t, 480); t.Forms.RemoveAll(f => f.Wide == w); Fit(t, w); Turn(t, tall); return true;
        }
        /// Nowy, pusty motyw od razu w proporcjach podłączonego ekranu.
        public static Theme Ready(Theme t) { Fit(t, Screens.Wide); if (t.Items.Count == 0) t.Forms = null; return t; }
    }
}
