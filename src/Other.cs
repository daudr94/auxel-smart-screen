using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace Auxel
{
    /// Obsługa pozostałych ekranów na programie producenta. Zwykły 3,5" ma własną, dużo dokładniejszą pętlę w Link.cs.
    public partial class ScreenLink
    {
        volatile ScreenModel want; volatile string seen = ""; volatile int still; volatile bool hopping, other; volatile ScreenModel model = Screens.Usual; string wrong = "", asked = ""; ScreenModel told; bool met;
        /// Rozpoznany ekran, z którym jesteśmy albo ostatnio byliśmy połączeni.
        public ScreenModel Model { get { return model; } }
        /// Ekran inny niż zwykły Turing 3,5".
        public bool Other { get { return other; } }
        /// Wywoływane po rozpoznaniu ekranu, z wątku ekranu.
        public Action<ScreenModel> Met; public string Says = "";
        public void SetScreen(ScreenModel m, int how) { want = m; still = how; told = null; asked = ""; wrong = ""; hopping = drop = true; wake.Set(); }
        void Know(Settings s) { want = Screens.Chosen(s); seen = s.ScreenSeen; still = s.ScreenSend; model = Screens.Now(s); other = !model.Classic && (want != null || seen != ""); }

        void Run()
        {
            do
            {
                hopping = false; lock (gate) themeNew = true; bool there = want != null ? !want.Classic : other; other = there; if (there) Others(); else Loop();
            } while (hopping && !stop && !(leaving && (over || Late)));
        }

        /// Czy zamiast zwykłego 3,5" podłączony jest inny ekran. Wywoływane tylko wtedy, gdy nic nie jest połączone.
        bool Elsewhere(string cfg)
        {
            var w = want; if (w != null) return !w.Classic; if (cfg != "auto") return false; bool x; string name = Screens.Fake == null ? FindPort(out x) : null; var l = Screens.Look(null, seen); wrong = l.Where(h => h.Trouble != null).Select(h => h.Trouble).FirstOrDefault() ?? "";
            if (l.Any(h => h.Trouble == null && (name == null || h.M.Id == seen))) return true;
            if (name != null && Serial.IndexOf("USB35INCH", StringComparison.OrdinalIgnoreCase) < 0 && asked != name + Serial)
            {   // ten sam numer USB mają większe UsbPCMonitor; tylko one odpowiadają na pytanie o wielkość
                asked = name + Serial; try { using (var c = new ComWire(name)) { var m = PanelA.Ask(c); if (m != null) { told = m; seen = m.Id; return true; } } Thread.Sleep(200); } catch (Exception e) { asked = ""; Log.Add("Pytanie o wielkość: " + e.Message); }
            }
            return false;
        }
        bool Hop() { hopping = true; other = !other; State = LinkState.Searching; return true; }

        Slab OpenOther(string cfg)
        {
            var w = want; var l = Screens.Look(w, seen); var h = l.FirstOrDefault(x => x.Trouble == null); string bad = l.Where(x => x.Trouble != null).Select(x => x.Trouble).FirstOrDefault();
            if (h == null && w != null && w.P != Proto.Usb && cfg != "auto") h = new ScreenHit { M = w, Port = cfg };
            if (h == null)
            {
                if (w == null) { bool x; if (Screens.Fake == null && FindPort(out x) != null || seen == "") { Hop(); return null; } }
                State = bad == null ? LinkState.Searching : LinkState.Error; Detail = bad ?? (w == null || w.Id.StartsWith("own:") ? L.T("Nie widzę ekranu. Podłącz go kablem USB.") : L.T("Nie widzę ekranu ") + w.Name + L.T(". Podłącz go albo wybierz inny w Ustawieniach.")); return null;
            }
            if (cfg != "auto" && h.M.P != Proto.Usb && w != null) h.Port = cfg; if (h.M.P == Proto.C && h.Asleep)
            {   // samo otwarcie portu budzi ekran; po chwili wraca pod innym numerem
                State = LinkState.Searching; Detail = L.T("Ekran się budzi, to potrwa kilka sekund…"); seen = h.M.Id; if (h.Paths == null) try { using (new ComWire(h.Port)) { } } catch (Exception e) { Log.Add("Budzenie ekranu: " + e.Message); } return null;
            }
            Wire c = null; Slab p = null;
            try { c = MakeWire == null ? h.M.P == Proto.Usb ? (Wire)new UsbWire(h.Paths) : new ComWire(h.Port) : MakeWire(h); }
            catch (UnauthorizedAccessException) { State = LinkState.Busy; Detail = L.T("Ekran zajmuje inny program. Zamknij program producenta ekranu (także przy zegarze)."); return null; }
            catch (Exception e) { State = LinkState.Error; Detail = L.T("Nie mogę otworzyć ") + h.Port + ": " + e.Message; return null; }
            try
            {
                p = Slab.Make(h.M, c, still); p.Meet(); var q = p as PanelC; if (q != null) { if (w == null && q.Told != null) q.M = q.Told; q.Begin(); } Says = p.Says; model = p.M; if (w == null) seen = p.M.Id; met = true; Since = DateTime.UtcNow; Opens++; place = h.Serial; Detail = p.M.Name + (h.Port == "USB" ? "" : ", " + h.Port);
                Log.Add("Ekran " + p.M.Id + " " + p.M.L + "x" + p.M.S + ", " + h.Port + (p.Says == "" ? "" : ", przedstawia się: " + p.Says) + (w != null ? ", wybrany ręcznie" : "")); if (Met != null) Met(p.M); return p;
            }
            catch { if (p != null) p.Dispose(); else c.Dispose(); throw; }
        }
        /// Test podstawia tu własny przewód.
        public static Func<ScreenHit, Wire> MakeWire;

        void Others()
        {
            Renderer rend = null; Bitmap bmp = null; Graphics g = null; Slab p = null; int[] px = null; Theme t = null; int sentBright = -1; bool sentAsleep = false; string lastId = null; var sw = Stopwatch.StartNew(); long nextTry = 0, beat = 0, actFrom = 0, actEnd = 0, moves = 0, movesAt = 0; int actMs = 0; Own = Fast = false; ChipText = "";
            while (!stop && !hopping)
            {
                bool fresh, fl, again; int br; string cfg; long clock = sw.ElapsedMilliseconds;
                lock (gate)
                {
                    if (act != null && (actEnd > 0 ? clock >= actEnd : p == null && clock - actFrom > Patience)) { act = null; GreetClock.Stop(); over = leaving && !playNew; themeNew = true; }
                    fresh = playNew || themeNew && act == null; if (playNew) { act = t = play; actMs = playMs; actFrom = clock; actEnd = 0; GreetClock.Run(1 << 30); playNew = false; } else if (fresh) { t = theme; themeNew = false; }
                    if (t == null) t = act ?? theme; again = reset; reset = false; fl = flip; br = CureLeft > 0 ? Math.Min(bright, CureLight) : bright; cfg = portCfg;
                }
                if (leaving && (over || Late || p == null || asleep || dark)) break;
                try
                {
                    if (rend == null) rend = new Renderer(); if (t.Id != lastId) { lastId = t.Id; lock (Renderer.Gdi) rend.Hold(t); fresh = true; }
                    if (drop || again) { drop = false; if (p != null) { p.Dispose(); p = null; } State = LinkState.Searching; nextTry = 0; }
                    if (p == null)
                    {
                        if (clock < nextTry) { wake.WaitOne((int)Math.Min(400, nextTry - clock)); continue; } nextTry = clock + 2000; p = OpenOther(cfg); if (p == null) { if (!hopping) wake.WaitOne(600); continue; }
                        port = null; sentBright = -1; sentAsleep = false; Motion.Slow = !p.Quick; rend.Paced = !p.Quick; Unsure = false; nextTry = sw.ElapsedMilliseconds + 1500;
                    }
                    if (asleep || dark && CureLeft == 0) { if (!sentAsleep) { p.Off(); sentAsleep = true; } wake.WaitOne(1000); continue; }
                    if (sentAsleep) { p.On(); sentAsleep = false; sentBright = -1; }
                    if (sentBright != br) { p.Level = br; p.Bright(br); sentBright = br; } if (sw.ElapsedMilliseconds > beat) { p.Beat(); beat = sw.ElapsedMilliseconds + 5000; }

                    long t0 = sw.ElapsedMilliseconds; int W = t.Portrait ? p.M.S : p.M.L, H = t.Portrait ? p.M.L : p.M.S;
                    lock (Renderer.Gdi)
                    {
                        if (bmp == null || bmp.Width != W || bmp.Height != H) { if (g != null) { g.Dispose(); bmp.Dispose(); } bmp = new Bitmap(W, H, PixelFormat.Format32bppPArgb); g = Graphics.FromImage(bmp); px = new int[W * H]; }
                        Fit(g, rend, t, W, H, Sample ?? data); Pixels(bmp, px);
                    }
                    bool special = Cover(ref px, W, H); int q = p.Turn(t.Portrait, fl); var f = Areas.Turned(px, W, H, q); if (ReferenceEquals(f, px)) f = (int[])px.Clone(); long before = p.W.Sent; bool cut = false; bool whole = p.Fresh || fresh;
                    int n = p.Show(f, (q & 1) == 1 ? H : W, (q & 1) == 1 ? W : H, t.Portrait, fl, () => { if (stop || drop || hopping || asleep || Newer) cut = true; return cut; }); Interlocked.Add(ref Sent, p.W.Sent - before); if (cut) continue;
                    long used = sw.ElapsedMilliseconds - t0; double sec = used / 1000.0; if (n > 0 && whole) { LastWipe = sec; lock (Renderer.Gdi) rend.Go(t); } if (p.W.Sent - before > 20000 && sec > .01) Rate = Math.Max(10000, Rate * .7 + (p.W.Sent - before) / sec * .3);
                    if (State != LinkState.Connected) { Log.Add("Pierwszy obraz wysłany, " + used + " ms"); State = LinkState.Connected; } if (act != null && actEnd == 0) { actEnd = sw.ElapsedMilliseconds + actMs; GreetClock.Run(actMs); }
                    if (n > 0) { moves++; if (sw.ElapsedMilliseconds - movesAt > 3000) { Fps = moves * 1000.0 / Math.Max(1, sw.ElapsedMilliseconds - movesAt); moves = 0; movesAt = sw.ElapsedMilliseconds; } }

                    int next = rend.NextMs, wait = Renderer.NeedsAnimation(t) ? 50 : Math.Min(1010 - DateTime.Now.Millisecond, Math.Max(5, next)); int least = p.Quick ? 40 : 200; wait = Math.Max(Math.Max(5, least - (int)used), wait - (next < 1000 ? (int)used : 0)); if (special) wait = 200; if (act != null) wait = Math.Min(wait, Math.Max(5, (int)Math.Min(120, actEnd - sw.ElapsedMilliseconds))); wake.WaitOne(wait);
                }
                catch (Exception e)
                {
                    Log.Add("Połączenie z ekranem: " + e.Message.Trim()); if (p != null) p.Dispose(); p = null; State = LinkState.Searching; Detail = e is System.IO.IOException && e.Message.EndsWith(".") ? e.Message : L.T("Połączenie zerwane, łączę ponownie…"); nextTry = sw.ElapsedMilliseconds + 1500;
                }
            }
            if (p != null) { try { p.Off(); } catch { } p.Dispose(); } lock (Renderer.Gdi) if (g != null) { g.Dispose(); bmp.Dispose(); } if (rend != null) rend.Dispose(); lock (gate) { themeNew = true; if (act != null && hopping && !leaving) { play = act; playMs = actMs; playNew = true; } }
        }
        /// Klatek na sekundę wysłanych ostatnio do ekranu USB.
        public double Fps;

        /// Rysuje motyw na całej powierzchni ekranu. Motyw ułożony dla innych proporcji zostaje pośrodku, a tło wypełnia resztę.
        public static void Fit(Graphics g, Renderer r, Theme t, int W, int H, DataView d)
        {
            g.ResetTransform(); float kx = W / (float)t.Width, ky = H / (float)t.Height; if (Math.Abs(kx / ky - 1) > .02) { float k = Math.Min(kx, ky); g.Clear(Color.FromArgb(255, Col.Parse(t.Back, Color.Black))); g.TranslateTransform((float)Math.Round((W - t.Width * k) / 2), (float)Math.Round((H - t.Height * k) / 2)); kx = ky = k; g.SetClip(new RectangleF(0, 0, W, H)); g.ResetClip(); }
            r.K = Math.Min(kx, ky); g.ScaleTransform(kx, ky); r.Draw(g, t, d); g.Flush();
        }
        static int[] dyes; static ushort[] dyesOf;
        static void Pixels(Bitmap b, int[] f)
        {
            int w = b.Width, h = b.Height; var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); for (int y = 0; y < h; y++) Marshal.Copy(IntPtr.Add(d.Scan0, y * d.Stride), f, y * w, w); b.UnlockBits(d); var map = dye; if (map == null) return;
            if (dyesOf != map) { var full = new int[map.Length]; for (int i = 0; i < full.Length; i++) full[i] = Wide(map[i]); dyes = full; dyesOf = map; } var m = dyes; for (int i = 0; i < f.Length; i++) { int c = f[i]; f[i] = m[c >> 6 & 0x3F000 | c >> 4 & 0xFC0 | c >> 2 & 0x3F]; }
        }
        static int Wide(ushort v) { int r = v >> 11, g = v >> 5 & 63, b = v & 31; return (r << 3 | r >> 2) << 16 | (g << 2 | g >> 4) << 8 | (b << 3 | b >> 2); }
        /// Wzory do strojenia, odświeżanie matrycy i przesunięcie o piksel. Zwraca true, gdy zamiast motywu jest coś innego.
        bool Cover(ref int[] f, int w, int h)
        {
            if (CureLeft > 0 || chart != null) { var v = new ushort[f.Length]; if (Overlay(v, w, h)) { for (int i = 0; i < v.Length; i++) f[i] = Wide(v[i]); return true; } }
            int m = ShiftMin; if (m <= 0) return false; var p = Ring[(int)(DateTime.UtcNow.Ticks / TimeSpan.TicksPerMinute / m % Ring.Length)]; if (p.IsEmpty) return false; var o = new int[f.Length]; for (int y = 0; y < h; y++) { int sy = Math.Max(0, Math.Min(h - 1, y - p.Y)); for (int x = 0; x < w; x++) o[y * w + x] = f[sy * w + Math.Max(0, Math.Min(w - 1, x - p.X))]; } f = o; return false;
        }
    }
}
