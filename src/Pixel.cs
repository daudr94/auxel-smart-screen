using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;

namespace Auxel
{
    /// Małe płótno z dużych pikseli. Rysuje się na nim liczbami 1..4 (od ciemnego do jasnego), 5 = ostrzeżenie, 0 = nic.
    class Pix
    {
        public readonly int W, H; readonly int[] a; readonly int[] pal;
        public Pix(int w, int h, Color[] p) { W = Math.Max(1, w); H = Math.Max(1, h); a = new int[W * H]; pal = p.Select(c => c.ToArgb()).ToArray(); }
        public void Dot(int x, int y, int c) { if (x >= 0 && y >= 0 && x < W && y < H && c > 0) a[y * W + x] = pal[c]; }
        public void Rect(int x, int y, int w, int h, int c) { for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Dot(x + i, y + j, c); }
        /// Rysunek z liter: kropka = nic, cyfra = odcień. swap zamienia odcienie, flip odbija w lewo.
        public void Art(string[] s, int x, int y, bool flip = false, int[] swap = null)
        { for (int j = 0; j < s.Length; j++) for (int i = 0; i < s[j].Length; i++) { char ch = s[j][i]; if (ch == '.') continue; int c = ch - '0'; if (swap != null) c = swap[c]; Dot(flip ? x + s[j].Length - 1 - i : x + i, y + j, c); } }
        public void Show(Graphics g, Rectangle r, int cell)
        {
            using (var b = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            {
                var d = b.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); System.Runtime.InteropServices.Marshal.Copy(a, 0, d.Scan0, a.Length); b.UnlockBits(d); Big(g, b, r, cell);
            }
        }
        /// Powiększa bez rozmywania.
        public static void Big(Graphics g, Bitmap b, Rectangle r, int cell)
        {
            var st = g.Save(); g.SetClip(r, CombineMode.Intersect); g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.SmoothingMode = SmoothingMode.None;
            g.DrawImage(b, new Rectangle(r.X, r.Y, b.Width * cell, b.Height * cell), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel); g.Restore(st);
        }
    }

    public partial class Renderer
    {
        // ---------- stworek ----------

        static string[] A(string s) { return s.Split('/'); }
        /// Trzy pióra na głowie, jak trzy ścieżki w znaku programu. Tułów osobno, żeby pióra mogły falować.
        static readonly string[] Quill = A(".11...11...11......./1221.1221.1221....../.1221.1221.1221...../..1221.1221.1221..../...12211221122111..."), QuillUp = A("....11...11...11..../...1221.1221.1221.../...1221.1221.1221.../...1221.1221.1221.../...12211221122111..."), QuillLow = A("..................../111..111..111......./1222112221122211..../.11222112221122211../...11221122112211..."),
            Torso = A("..11333333333333311./.1333333333333333331/.1333333333333333331/.1333333333333333331/.1333333333333333331/.1333333333333333331/.1333333333333333331/.1233333333333333331/.1223344444444443321/..12344444444444321./...111111111111111..");
        static readonly string[] Open = A("411/111/111"), Shut = A(".../111/..."), Glad = A(".1./1.1/..."), Tired = A("111/.11/..."), Smile = A("11111/.111."), Flat = A("111"), Oh = A("11/11");
        static readonly string[] Foot = A("1331/1111"), ArmDown = A("11/31/31/1."), ArmUp = A(".11/131/131/31."), Bolt = A(".1/1."), Zed = A("111/.1./111"), ZedBig = A("1111/..1./.1../1111"), NoteArt = A("..11/..1./..1./111./111."), Drip = A("1/2"), Heart = A("11.11/12121/12221/.121./..1.."),
            Shade = A(".......111......./....111232111..../..11222323222 11../.1222232223222231./122222322232222221/1..11..111..11..1".Replace(" ", "")), Scarf = A("5555555555555/.5555555555../..55........./..55........."), Rock = A("..111../.13321./1332221/1111111"), Shroom = A("..1111../.133441./13344331/11111111/..1441../..1441../..1111.."), Bush = A("....11...../..11331.11./.133333133./13323333331/12333233321/11111111111"), Bloom = A(".1.1./14141/.131./..1../.11../..1.."), Tuft = A("1.1.1/.111."), Cloud = A(".....3333......./...33333333.33../.33333333333333./3333333333333333");

        class PetState { public double Way, Bob; public long At, WaveTo, Flip; public int Msgs = -1, Pose; public double Seen; public long Hop; public int High, Kind = 1, Till; public bool Peak; }
        readonly Dictionary<Element, PetState> pets = new Dictionary<Element, PetState>();
        static readonly string[] Apps = Chat.All.Select(c => c.Key).ToArray();
        /// Do czego stworek zagląda; Live zbiera te odczyty.
        public static IEnumerable<string> PetNeeds(Element e) { yield return e.Source ?? ""; if (e.Warn > 0) yield return e.Source2 ?? ""; if (e.Mood == 0 && (e.Does & 1) > 0) yield return "music.title"; if (e.Mood == 0 && (e.Does & 2) > 0) foreach (var a in Apps) yield return "alert." + a; if (e.Style == 2) yield return "weather.temp"; }

        static bool Between(int h, int a, int b) { return a == b ? false : a < b ? h >= a && h < b : h >= a || h < b; }

        void Pet(Graphics g, Element e, DataView d)
        {
            int cell = Math.Max(1, Math.Min(12, e.Pix > 0 ? e.Pix : 4)), w = Math.Max(1, e.W / cell), h = Math.Max(1, e.H / cell); long now = Millis(); PetState s; if (pets.Count > 60) pets.Clear(); if (!pets.TryGetValue(e, out s)) pets[e] = s = new PetState { At = now };
            var c = new[] { Color.Transparent, Main(e), Col.Parse(e.Color2), Col.Parse(e.Color3), Col.Parse(e.Color4 == "" ? "#FFFFFF" : e.Color4), Col.Parse(e.WarnColor) }; bool demo = d is DemoData, quiet = Still || !Motion.On, decor = !quiet && Motion.Decor; double dt = quiet ? 0 : Math.Min(.4, (now - s.At) / 1000.0); s.At = now;
            var px = new Pix(w, h, c); int feet = e.Style > 0 ? h - Math.Max(3, Math.Min(8, h / 6)) : h;

            // co teraz robi: 1 stoi, 2 biegnie, 3 tańczy, 4 macha, 5 śpi
            double part = string.IsNullOrEmpty(e.Source) ? 0 : Part(e.Source, d.Num(e.Source), d); s.Seen = quiet ? part : s.Seen + (part - s.Seen) * Math.Min(1, dt * 2.5); int msgs = 0; long fresh = 0;
            if (e.Mood == 0 && (e.Does & 2) > 0 && !demo) foreach (var app in Apps) { var al = d.AlertFor(app); msgs += al.Count; if ((DateTime.UtcNow - al.Last).TotalSeconds < 8) fresh = now + 1000; }
            if (s.Msgs >= 0 && msgs > s.Msgs || fresh > 0) s.WaveTo = Math.Max(s.WaveTo, fresh > 0 ? fresh : now + 8000); s.Msgs = msgs; bool plays = d.Playing && !(demo && e.Source != "");
            int mood = e.Mood; if (mood == 0) mood = now < s.WaveTo ? 4 : (e.Does & 1) > 0 && plays ? 3 : (e.Does & 4) > 0 && !demo && part < .4 && Between(d.Now.Hour, e.NightFrom, e.NightTo) ? 5 : part >= .04 ? 2 : 1;
            double hot = e.Warn > 0 ? d.Num(e.Source2) : double.NaN; bool heat = !double.IsNaN(hot) && hot >= e.Warn; int code = 0; bool night = false; if (e.Style == 2) code = d.WeatherCode(0, out night); if (e.Style == 2 && code < 0) code = 0;
            bool snow = code >= 71 && code <= 77 || code == 85 || code == 86, storm = code >= 95, rain = !snow && (storm || code >= 51);

            double pace = mood == 2 ? 5 + 24 * s.Seen : 0; if (Motion.Slow) pace = Math.Min(pace, 9); s.Way += pace * dt; long wait = 400;
            if (mood == 2) wait = Math.Min(400, (long)(1000 / Math.Max(1, decor && e.Style > 0 ? pace : pace / 3))); if (mood == 3) wait = 60; if (mood == 4) wait = 180;
            double beat = 0; int crouch = 0, tap = 0; if (mood == 3)
            {
                Groove r = quiet ? new Groove() : d.Rhythm(e.Hear); long t = now + 50 - e.HopLag; // obraz dociera na ekran z małym opóźnieniem, więc ruszamy chwilę wcześniej
                if (quiet) beat = .6;
                else if (r.Sure && r.NextHop > 0)
                {
                    bool all = e.HopRate == 2; long was = all ? r.Beat : r.Hop, soon = all ? r.NextBeat : r.NextHop, gap = (long)(all ? r.Period : Math.Max(r.Period, r.NextHop - r.Hop)); int no = all ? r.Count : r.Hops; bool half = e.HopRate == 1; if (t >= soon) { was = soon; soon += gap; no++; }
                    if (!(half && no % 2 != 0) && Math.Abs(was - s.Hop) > 200 && t - was < 160 && now - s.Flip > 330) { s.Hop = was; s.Pose++; s.Flip = now; s.Peak = r.Peak; // refren albo mocniejsze wejście: wyżej i z obiema łapkami w górze
                        if (e.Dance > 0) s.Kind = e.Dance; else if (--s.Till <= 0) { int k = r.Heavy ? 3 : gap > 560 && r.Bright < .15 ? 2 : 1; if (k != s.Kind) { s.Kind = k; s.Till = 8; } } s.High = s.Peak ? 5 : s.Kind == 2 ? 2 : r.Power > .3f ? 3 : 2; }
                    double fly = Math.Min(s.Peak ? 380 : 340, gap * .6), go2 = (now - s.Flip) / fly; beat = go2 < 1 ? (1 - go2 * go2) * s.High / 4.0 : 0; long left2 = soon - t; if (go2 >= 1 && left2 < 100 && !(half && (no + 1) % 2 != 0)) crouch = 1; // przykuca tuż przed skokiem
                    if (go2 >= 1 && !all && t - r.Beat < 130 && t >= r.Beat) tap = 1; wait = go2 < 1 ? 50 : left2 > 100 ? Math.Min(left2 - 100, tap == 1 ? 60 : r.NextBeat > t ? Math.Max(20, r.NextBeat - t) : 60) : Math.Max(10, left2); if (Motion.Slow && left2 > 250) wait = left2;
                }
                else { if (now - s.Flip > 1500) { s.Pose++; s.Flip = now; } beat = now - s.Flip < 700 ? .25 : 0; wait = 100; } // bez wyraźnego rytmu tylko się kołysze
            }
            if (rain || snow) wait = Math.Min(wait, decor ? 110 : 400); int step = quiet ? 1 : (int)(s.Way / 3) % 4;

            // krajobraz
            int go = decor || quiet ? (int)s.Way : 0; if (e.Style == 2) Land(px, w, h, feet, go, now, code, night, rain, snow, storm, decor); if (e.Style > 0) Ground(px, w, h, feet, go);

            // stworek
            int room = Math.Max(0, w - (mood == 3 ? 20 : 21)), x = e.Align == 0 ? Math.Min(room, Math.Max(1, w / 12)) : e.Align == 1 ? room / 2 : e.Align == 2 ? Math.Max(0, room - w / 12) : (int)Math.Round(room * part), y = feet - 18; bool left = e.MoveBack; int jump = 0;
            if (mood == 2 && e.Style > 0 && (decor || quiet)) { int n = Ahead(go, x, w); if (n > -14 && n < 16) { double q = (n + 14) / 30.0; jump = (int)Math.Round(Math.Sin(q * Math.PI) * 9); } }
            int bob = mood == 2 && jump == 0 ? step % 2 : mood == 3 ? s.Kind == 3 && !s.Peak && !quiet ? (beat > .3 ? 2 : crouch == 1 ? -1 : 0) : crouch - (int)Math.Round(beat * 4) : mood == 5 || mood == 1 ? (quiet || now / 1100 % 2 == 0 ? 0 : 1) : 0; y += bob - jump; int[] sw = null; if (c[1].GetBrightness() > c[4].GetBrightness()) sw = new[] { 0, 4, 2, 3, 1, 5 };
            Action<string[], int, int> P = (art, ax, ay) => { int fw = art[0].Length; px.Art(art, left ? x + 20 - ax - fw : x + ax, y + ay, left, sw); };

            int a1 = 5, a2 = 12, b1 = 0, b2 = 0; if (mood == 2) { if (jump > 0) { a1 = 3; a2 = 14; b1 = b2 = 0; } else { a1 = new[] { 3, 5, 7, 5 }[step]; a2 = new[] { 14, 12, 10, 12 }[step]; b1 = step == 1 ? -1 : 0; b2 = step == 3 ? -1 : 0; } } else if (mood == 3) { if (s.Pose % 2 == 0) { a1 = 4; b2 = -(int)Math.Round(beat * 2); } else { a2 = 13; b1 = -(int)Math.Round(beat * 2); } if (tap == 1) { if (s.Pose % 2 == 0) b2 = -1; else b1 = -1; } }
            int down = mood == 5 ? 2 : 0; if (mood != 5) { int fy = 16 - (mood == 2 && jump == 0 ? bob : 0) - (mood == 3 ? Math.Max(-1, bob) : 0); if (jump > 0) fy = 16; P(Foot, a1, fy + b1); P(Foot, a2, fy + b2); }
            bool bang = mood == 3 && s.Kind == 3 && !quiet; if (mood == 3 && s.Kind == 2 && !quiet && x > 0 && x < w - 21) x += s.Pose % 2 == 0 ? 1 : -1; // przy rapie buja się na boki
            P(mood == 5 || bang && !s.Peak && beat > .3 ? QuillLow : mood == 3 && beat > .35 || jump > 4 || mood == 4 ? QuillUp : Quill, 0, down); P(Torso, 0, down + 5);
            bool blink = !quiet && now % 4300 < 140; var eye = mood == 5 || blink || bang && !s.Peak && beat > .3 ? Shut : mood == 3 || mood == 4 && now / 700 % 3 == 0 ? Glad : heat ? Tired : Open; P(eye, 5, down + 8); P(eye, 13, down + 8);
            int blush = heat ? 5 : 2; foreach (int bx in new[] { 3, 16 }) for (int i = 0; i < (bx == 3 ? 3 : 2); i++) px.Dot(left ? x + 19 - bx - i : x + bx + i, y + down + 11, blush);
            P(mood == 3 && s.Peak && !quiet && beat > .3 ? Oh : mood == 3 || mood == 4 ? Smile : heat ? Oh : Flat, mood == 3 || mood == 4 ? 8 : 9, down + 11);
            if (mood == 4) { int up = quiet || now / 180 % 2 == 0 ? 0 : 1; P(ArmUp, 18 + up, 6); } else if (mood == 3) { bool two = !quiet && (s.Peak || s.Kind == 3); if (two || s.Pose % 2 == 0) P(ArmUp, 18, 7); if (two || s.Pose % 2 != 0) P(ArmUp, -1, 7); }
            if (heat && mood != 5) { long q = quiet ? 300 : now % 900; int fall = (int)(q / 180); px.Art(Drip, x + (left ? 21 : -1), y + 6 + fall, false, sw); px.Art(Drip, x + (left ? -1 : 20), y + 4 + (fall + 2) % 5, false, sw); wait = Math.Min(wait, 180); }
            if (mood == 5) { int q = quiet ? 1 : (int)(now / 900 % 3); int zx = Math.Min(x + 24, w - 4); px.Art(Zed, zx - 4, y + 3 - q); if (q > 0) px.Art(ZedBig, zx, y - 4 - q); }
            if (mood == 3)
            {
                // nutki wznoszą się na zmianę po obu stronach i zawsze mieszczą się w ramce; gdy z boku nie ma miejsca, lecą po drugiej stronie
                int lx = Math.Max(0, x - 7), rx = Math.Min(w - 5, x + 22), foot = feet - 18; bool canL = lx + 5 <= x - 1, canR = rx >= x + 20;
                for (int i = 0; i < 2; i++)
                {
                    double q = quiet ? (i == 0 ? .45 : .8) : (now / 1800.0 + i * .5) % 1; bool l = i == 0; if (l && !canL) l = false; else if (!l && !canR) l = true; if (l ? !canL : !canR) continue;
                    int up = Math.Max(0, foot + 8 - (int)(q * 15)), sway = (int)Math.Round(Math.Sin(q * 9 + i)); px.Art(NoteArt, Math.Max(0, Math.Min(w - 5, l ? Math.Min(x - 6, lx + Math.Max(0, sway)) : Math.Max(x + 21, rx - Math.Max(0, sway)))), up, false, sw);
                }
            }
            if (e.Style == 2 && mood != 5 && jump == 0) { if (snow) P(Scarf, 4, 14); if (rain) { for (int i = 0; i < 16; i++) px.Dot(left ? x : x + 20, y - 4 + i, 1); P(Shade, 5, -9); P(ArmDown, 18, 9); } }
            if (!quiet) { if (mood == 5 || mood == 1) wait = Math.Min(wait, blink ? 140 : 300); Next(Math.Max(Motion.Slow ? 250 : Motion.Frame, wait)); }
            px.Show(g, e.Rect, cell);
        }

        // Rzeczy przy drodze stoją w stałych odstępach, każda inna. Kamienie i grzyby stworek przeskakuje.
        const int Gap = 74; static int Mix(int n) { uint q = (uint)n * 2654435761u; return (int)(q >> 16 & 0x7fff); }
        static int Ahead(int go, int x, int w) { int k = (go + x + 40) / Gap; for (int i = k + 1; i >= k - 1; i--) { int at = i * Gap - go - (x + 10); if (at > -20 && at < 20 && i > 0 && Mix(i) % 5 < 2) return at + 3; } return 999; }
        static void Ground(Pix p, int w, int h, int y, int go)
        {
            for (int i = go / Gap; i <= (go + w) / Gap + 1; i++) { int x = i * Gap - go, k = Mix(i) % 5; if (i > 0) { var a = k == 0 ? Rock : k == 1 ? Shroom : k == 2 ? Bush : k == 3 ? Bloom : Tuft; p.Art(a, x, y - a.Length); } int t = x + 20 + Mix(i + 90) % 40; p.Art(Tuft, t, y - 2); }
            p.Rect(0, y, w, 1, 1); p.Rect(0, y + 1, w, 1, 2); p.Rect(0, y + 2, w, h - y - 2, 3); for (int i = 0; i < w; i++) { int q = Mix((i + go) * 7 + 3) % 23; if (q == 0) p.Rect(i, y + 3 + (i + go) % 3, 2, 1, 2); if ((i + go) % 11 == 0) p.Dot(i, y + 2, 2); }
        }
        static void Land(Pix p, int w, int h, int y, int go, long now, int code, bool night, bool rain, bool snow, bool storm, bool live)
        {
            if (night && code < 3) for (int i = 0; i < 16; i++) { int x = Mix(i * 31 + 5) % w, q = Mix(i * 17 + 9) % Math.Max(1, y - 20); bool on = !live || (now / 700 + i) % 7 != 0; if (on) p.Dot(x, q, 3); if (on && i % 5 == 0) { p.Dot(x - 1, q, 3); p.Dot(x + 1, q, 3); p.Dot(x, q - 1, 3); p.Dot(x, q + 1, 3); } }
            // dwa pasma wzgórz: dalsze w kratkę, jak na starych ekranach, bliższe pełne
            for (int x = 0; x < w; x++)
            {
                double a = (x + go / 8) / 19.0, b = (x + go / 3) / 13.0; int far = y - 9 - (int)Math.Round(5 * Math.Sin(a) + 3 * Math.Sin(a * 2.3 + 1)), near = y - 3 - (int)Math.Round(2.5 * Math.Sin(b) + 1.5 * Math.Sin(b * 1.9 + 2));
                for (int q = far; q < y; q++) if ((x + go / 8 + q) % 2 == 0 || q == far) p.Dot(x, q, 3); for (int q = near; q < y; q++) p.Dot(x, q, 3);
            }
            int many = code >= 3 ? 4 : code == 2 ? 2 : code == 1 ? 1 : 0; for (int i = 0; i < many; i++) { int span = w + 24, x = (Mix(i * 7 + 2) % span + i * span / Math.Max(1, many) - go / 16 - (live ? (int)(now / 900) : 0)) % span; if (x < 0) x += span; p.Art(Cloud, x - 18, y - 27 + i % 2 * 5 - i % 3); }
            if (rain) for (int i = 0; i < w / 4; i++) { int x = Mix(i * 13 + 1) % w, q = (int)((Mix(i * 29 + 4) + (live ? now / 28 : 0)) % y); p.Dot(x, q, 2); p.Dot(x, q + 1, 2); }
            if (snow) for (int i = 0; i < w / 5; i++) { long t = live ? now / 170 : 0; int q = (int)((Mix(i * 29 + 4) + t) % y), x = (Mix(i * 13 + 1) + (int)(t / 3 + i) % 3) % w; p.Dot(x, q, 2); }
            if (storm && (!live || now % 6100 < 220)) { int x = w * 3 / 4, q = 4; for (int i = 0; i < 6; i++) { p.Rect(x - i, q + i * 3, 2, 3, 1); if (i == 2) x += 4; } }
        }

        // ---------- piksele na innych elementach ----------

        class Tiny { public Bitmap B; public long Used; }
        readonly Dictionary<string, Tiny> tiny = new Dictionary<string, Tiny>(); static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Image, object> marks = new System.Runtime.CompilerServices.ConditionalWeakTable<Image, object>(); static int markNo;
        static int Mark(Image i) { return (int)marks.GetValue(i, q => (object)(++markNo)); }
        static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        /// Obraz z dużych pikseli, na życzenie w czterech kolorach elementu. Gotowy wynik zostaje w pamięci.
        void Mosaic(Graphics g, Image img, Rectangle r, Element e, float dim = 1, bool alive = false)
        {
            int cell = Math.Max(1, e.Pix), w = Math.Max(1, (r.Width + cell - 1) / cell), h = Math.Max(1, (r.Height + cell - 1) / cell); string key = Mark(img) + "|" + w + "x" + h + (e.Shades ? e.Color + e.Color2 + e.Color3 + e.Color4 : ""); Tiny t;
            if (alive || !tiny.TryGetValue(key, out t))
            {
                if (tiny.Count > 24) { foreach (var q in tiny.Values) q.B.Dispose(); tiny.Clear(); } var b = new Bitmap(w, h, PixelFormat.Format32bppArgb); using (var k = Graphics.FromImage(b)) { k.InterpolationMode = InterpolationMode.HighQualityBilinear; k.PixelOffsetMode = PixelOffsetMode.Half; Crop(k, img, new Rectangle(0, 0, w, h)); }
                var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb); var a = new int[w * h]; System.Runtime.InteropServices.Marshal.Copy(d.Scan0, a, 0, a.Length);
                if (e.Shades)
                {
                    var c = new[] { e.Color, e.Color2, e.Color3, e.Color4 == "" ? "#FFFFFF" : e.Color4 }.Select(Col.Parse).OrderBy(x => x.R * 3 + x.G * 6 + x.B).Select(x => x.ToArgb() | unchecked((int)0xFF000000)).ToArray(); var lum = a.Select(v => ((v >> 16 & 255) * 3 + (v >> 8 & 255) * 6 + (v & 255)) / 10).ToArray(); var srt = lum.OrderBy(v => v).ToArray(); int lo = srt[srt.Length / 25], hi = Math.Max(lo + 40, srt[srt.Length - 1 - srt.Length / 25]);
                    for (int i = 0; i < a.Length; i++) { if ((a[i] >> 24 & 255) < 128) { a[i] = 0; continue; } double v = Math.Max(0, Math.Min(1, (lum[i] - lo) / (double)(hi - lo))) * 3 + (Bayer[i / w % 4 * 4 + i % w % 4] / 16.0 - .47) * .8; a[i] = c[Math.Max(0, Math.Min(3, (int)Math.Round(v)))]; }
                }
                else for (int i = 0; i < a.Length; i++) a[i] = (a[i] >> 24 & 255) < 110 ? 0 : a[i] | unchecked((int)0xFF000000);
                System.Runtime.InteropServices.Marshal.Copy(a, 0, d.Scan0, a.Length); b.UnlockBits(d); t = new Tiny { B = b }; if (alive) { Big1(g, b, r, cell, dim); b.Dispose(); return; } tiny[key] = t;
            }
            Big1(g, t.B, r, cell, dim);
        }
        static void Big1(Graphics g, Bitmap b, Rectangle r, int cell, float dim)
        {
            if (dim >= 1) { Pix.Big(g, b, r, cell); return; } using (var at = new ImageAttributes()) { at.SetColorMatrix(new ColorMatrix { Matrix33 = dim }); var st = g.Save(); g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(b, new Rectangle(r.X, r.Y, b.Width * cell, b.Height * cell), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, at); g.Restore(st); }
        }

        static readonly string[] Moon = A("....11111...../..11444331..../.1444331....../.144331......./14433331....../1443331......./1433331......./1433331......./14333331....../.133333311.111/.1333333333331/..11333333311./....1111111..."), Fluff = A(".....1111......./...11444411...../..1444444441.11./.114444444441441./1444444444444441/1444444444444331/1334444444333331/.11111111111111."), Zap = A("..111/.1331/13311/.1331/1331./111.."), Flake = A("1.1/.1./1.1");
        /// Słońce: krążek z jasnym brzegiem i osiem promieni na zmianę krótszych i dłuższych.
        static void SunPix(Pix p, int x, int y, int k)
        {
            for (int j = -5; j < 5; j++) for (int i = -5; i < 5; i++) { double q = (i + .5) * (i + .5) + (j + .5) * (j + .5); if (q < 22) p.Dot(x + i, y + j, q > 13 ? 1 : i < 0 && j < 0 && q > 3 && q < 9 ? 4 : 3); }
            foreach (int m in new[] { -1, 1 }) for (int n = 0; n < 2; n++) { int a = m < 0 ? -7 - n - k + 1 : 6 + n + k - 1; p.Dot(x - 1, y + a, 1); p.Dot(x, y + a, 1); p.Dot(x + a, y - 1, 1); p.Dot(x + a, y, 1); foreach (int m2 in new[] { -1, 1 }) p.Dot(x + (m < 0 ? -5 - n + k : 4 + n - k), y + (m2 < 0 ? -5 - n + k : 4 + n - k), 1); }
        }
        /// Pogoda z dużych pikseli: chmura w kolorze jasnym, słońce w głównym, kontur ciemny.
        void WeatherPix(Graphics g, Element e, int code, bool night, bool move)
        {
            const int N = 18; int cell = Math.Max(1, Math.Min(e.W, e.H) / N); var c = Main(e); var sun = Col.Parse(e.Color2); var wet = Col.Parse(e.Rain == "" ? e.Color2 : e.Rain); var soft = Col.Mix(sun, Color.White, .55); Color back = Col.Parse(e.Color3); var p = new Pix(N, N, new[] { Color.Transparent, c, wet, sun, soft, wet }); var q = new Pix(N, N, new[] { Color.Transparent, c, wet, Col.Mix(back, c, .22), back, wet });
            long now = Millis(); int k = move ? (int)(now / 450 % 2) : 0; bool snow = code >= 71 && code <= 77 || code == 85 || code == 86, storm = code >= 95, fog = code == 45 || code == 48, rain = !snow && !storm && code >= 51; var r = new Rectangle(e.X + (e.W - N * cell) / 2, e.Y + (e.H - N * cell) / 2, N * cell, N * cell);
            if (code <= 1) { if (night) p.Art(Moon, 2, 2); else SunPix(p, 9, 9, k); } else if (code == 2) { if (night) p.Art(Moon, 5, 0); else SunPix(p, 11, 7, 0); } p.Show(g, r, cell); if (code <= 1) { if (move) Next(450); return; }
            int y = code == 2 ? 9 : code == 3 ? 5 : fog ? 2 : 1; q.Art(Fluff, 1, y); int t = move ? (int)(now / 160) : 0;
            if (rain) for (int i = 0; i < 4; i++) { int f = (t + i * 3) % 7; for (int j = 0; j < 2; j++) if (f + j < 7) q.Dot(4 + i * 3 - (f + j) / 3, 10 + f + j, 2); if ((f + 4) % 7 < 6) { int f2 = (f + 4) % 7; q.Dot(5 + i * 3 - f2 / 3, 10 + f2, 2); } }
            if (snow) for (int i = 0; i < 3; i++) q.Art(Flake, 2 + i * 5, 10 + (i == 1 ? 4 : 1) + (move ? (t / 4 + i) % 2 : 0), false, new[] { 0, 2, 2, 2, 2, 2 });
            if (storm && (!move || now % 1600 < 1200)) q.Art(Zap, 7, 10); if (fog) for (int i = 0; i < 3; i++) q.Rect(1 + (i % 2) * 2 + k, 11 + i * 2, 13, 1, 2); q.Show(g, r, cell); if (move) Next(rain ? 160 : 450);
        }
    }
}
