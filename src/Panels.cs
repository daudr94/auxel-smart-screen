using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.IO.Ports;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace Auxel
{
    /// Przewód do ekranu: port szeregowy, USB albo symulator w testach.
    public abstract class Wire : IDisposable
    {
        public long Sent; public abstract void Write(byte[] b, int off, int n);
        /// Czyta najwyżej n bajtów. Kończy wcześniej, gdy minie czas; zwraca liczbę przeczytanych.
        public abstract int Read(byte[] b, int n, int ms); public virtual void Drain() { } public abstract void Dispose();
    }

    public class ComWire : Wire
    {
        SerialPort p;
        public ComWire(string name)
        {
            p = new SerialPort(name, 115200) { WriteTimeout = 5000, ReadTimeout = 1000, WriteBufferSize = 65536, ReadBufferSize = 8192, Handshake = Handshake.RequestToSend, DtrEnable = true };
            try { p.Open(); GC.SuppressFinalize(p.BaseStream); } catch { p.Dispose(); throw; }
        }
        public override void Write(byte[] b, int off, int n) { for (int o = 0; o < n; o += 16000) { int k = Math.Min(16000, n - o); p.Write(b, off + o, k); Sent += k; } }
        public override int Read(byte[] b, int n, int ms)
        {
            int got = 0; var w = Stopwatch.StartNew(); while (got < n && w.ElapsedMilliseconds < ms) { p.ReadTimeout = Math.Max(1, ms - (int)w.ElapsedMilliseconds); try { got += p.Read(b, got, n - got); } catch (TimeoutException) { break; } } return got;
        }
        public override void Drain() { try { p.DiscardInBuffer(); } catch (InvalidOperationException) { } }
        /// Odłączony kabel potrafi zawiesić zamykanie portu, więc robi to osobny wątek.
        public override void Dispose() { var q = p; p = null; if (q == null) return; var th = new Thread(() => { try { q.Dispose(); } catch { } }) { IsBackground = true }; th.Start(); th.Join(1500); }
    }

    /// Ekran z własnym interfejsem USB. Windows sam dobiera mu sterownik WinUSB.
    public class UsbWire : Wire
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern SafeFileHandle CreateFileW(string n, uint access, uint share, IntPtr sec, uint how, uint flags, IntPtr t);
        [DllImport("winusb.dll", SetLastError = true)] static extern bool WinUsb_Initialize(SafeFileHandle f, out IntPtr h);
        [DllImport("winusb.dll")] static extern bool WinUsb_Free(IntPtr h);
        [DllImport("winusb.dll", SetLastError = true)] static extern bool WinUsb_WritePipe(IntPtr h, byte pipe, IntPtr b, uint n, out uint done, IntPtr ov);
        [DllImport("winusb.dll", SetLastError = true)] static extern bool WinUsb_ReadPipe(IntPtr h, byte pipe, byte[] b, uint n, out uint done, IntPtr ov);
        [DllImport("winusb.dll", SetLastError = true)] static extern bool WinUsb_SetPipePolicy(IntPtr h, byte pipe, uint what, uint len, ref uint v);
        [DllImport("winusb.dll")] static extern bool WinUsb_ResetPipe(IntPtr h, byte pipe);
        const byte Out = 0x01, In = 0x81; const uint Timeout = 3; SafeFileHandle file; IntPtr usb; int wait = -1;

        public UsbWire(IEnumerable<string> paths)
        {
            int code = 0; foreach (var p in paths)
            {
                var f = CreateFileW(p, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000080, IntPtr.Zero); if (f.IsInvalid) { int c = Marshal.GetLastWin32Error(); if (c == 5 || c == 32 || code == 0) code = c; f.Dispose(); continue; }
                if (!WinUsb_Initialize(f, out usb)) { int c = Marshal.GetLastWin32Error(); if (c == 5 || code == 0) code = c; f.Dispose(); usb = IntPtr.Zero; continue; }
                file = f; uint ms = 5000; WinUsb_SetPipePolicy(usb, Out, Timeout, 4, ref ms); return;
            }
            if (code == 5 || code == 32) throw new UnauthorizedAccessException(); throw new IOException("USB: " + new System.ComponentModel.Win32Exception(code).Message + " (" + code + ")");
        }
        public override void Write(byte[] b, int off, int n)
        {
            var h = GCHandle.Alloc(b, GCHandleType.Pinned); try { uint done; if (!WinUsb_WritePipe(usb, Out, IntPtr.Add(h.AddrOfPinnedObject(), off), (uint)n, out done, IntPtr.Zero)) { int c = Marshal.GetLastWin32Error(); WinUsb_ResetPipe(usb, Out); throw new IOException("USB: " + new System.ComponentModel.Win32Exception(c).Message + " (" + c + ")"); } Sent += done; } finally { h.Free(); }
        }
        public override int Read(byte[] b, int n, int ms)
        {
            if (wait != ms) { uint v = (uint)Math.Max(1, ms); WinUsb_SetPipePolicy(usb, In, Timeout, 4, ref v); wait = ms; } uint done; if (WinUsb_ReadPipe(usb, In, b, (uint)n, out done, IntPtr.Zero)) return (int)done; int c = Marshal.GetLastWin32Error(); if (c == 121 || c == 258) return -1; WinUsb_ResetPipe(usb, In); throw new IOException("USB: " + new System.ComponentModel.Win32Exception(c).Message + " (" + c + ")");
        }
        public override void Dispose() { if (usb != IntPtr.Zero) { WinUsb_Free(usb); usb = IntPtr.Zero; } if (file != null) { file.Dispose(); file = null; } }
    }

    /// Ekran z programem producenta. Dostaje cały obraz w układzie własnej pamięci i sam wybiera, co z niego wysłać.
    public abstract class Slab : IDisposable
    {
        public readonly Wire W; public ScreenModel M; public string Says = "";
        /// Kwadransy obrotu obrazu w prawo, zanim trafi do pamięci ekranu.
        public abstract int Turn(bool tall, bool flip);
        public virtual bool Quick { get { return false; } }
        /// Ekran przyjmuje kolory z dokładnością 16 bitów.
        public virtual bool Rough { get { return true; } }
        protected int[] was; protected int w, h; bool tall, flip, set;
        protected Slab(Wire wire, ScreenModel m) { W = wire; M = m; }

        public abstract void Meet(); public abstract void Bright(int percent); protected virtual void Pose(bool tall, bool flip, int w, int h) { }
        public virtual void Off() { Bright(0); } public virtual void On() { } /// Co kilka sekund, także gdy obraz stoi: tak wykrywamy odłączony kabel.
        public virtual void Beat() { Bright(Level); } public int Level;
        public void Again() { was = null; }
        public bool Fresh { get { return was == null; } }
        /// Zwraca liczbę zmienionych pikseli. enough: czy czeka coś ważniejszego i można przerwać.
        public int Show(int[] f, int fw, int fh, bool isTall, bool isFlip, Func<bool> enough)
        {
            if (!set || isTall != tall || isFlip != flip || fw != w || fh != h) { tall = isTall; flip = isFlip; w = fw; h = fh; Pose(tall, flip, w, h); set = true; was = null; }
            if (Rough) for (int i = 0; i < f.Length; i++) f[i] &= 0xF8FCF8; var l = was == null ? null : Areas.Find(f, was, w, h); if (l != null && l.Count == 0) return 0; int n = l == null ? w * h : l.Sum(r => r.Width * r.Height); Send(f, l, enough); return n;
        }
        protected abstract void Send(int[] f, List<Rectangle> l, Func<bool> enough);
        protected void Keep(int[] f, Rectangle r) { for (int y = r.Y; y < r.Bottom; y++) Array.Copy(f, y * w + r.X, was, y * w + r.X, r.Width); }
        /// Prostokąty jeden po drugim. Cały obraz idzie pasami od góry, żeby nowszy mógł go zastąpić.
        protected void Pieces(int[] f, List<Rectangle> l, Func<bool> enough, Action<int[], Rectangle> put)
        {
            if (l == null) { was = new int[f.Length]; for (int i = 0; i < was.Length; i++) was[i] = -1; l = new List<Rectangle> { new Rectangle(0, 0, w, h) }; }
            foreach (var r in l) for (int y = r.Y; y < r.Bottom; y += 40) { if (enough()) return; var q = new Rectangle(r.X, y, r.Width, Math.Min(40, r.Bottom - y)); put(f, q); Keep(f, q); }
        }
        protected static byte[] To565(int[] f, int w, Rectangle r, bool big)
        {
            var b = new byte[r.Width * r.Height * 2]; int k = 0; for (int y = r.Y; y < r.Bottom; y++) for (int x = r.X; x < r.Right; x++) { int c = f[y * w + x], v = c >> 8 & 0xF800 | c >> 5 & 0x7E0 | c >> 3 & 0x1F; if (big) { b[k++] = (byte)(v >> 8); b[k++] = (byte)v; } else { b[k++] = (byte)v; b[k++] = (byte)(v >> 8); } } return b;
        }
        protected void Put(byte[] b) { W.Write(b, 0, b.Length); }
        public virtual void Dispose() { W.Dispose(); }

        public static Slab Make(ScreenModel m, Wire w, int still) { switch (m.P) { case Proto.A: return new PanelA(w, m); case Proto.B: return new PanelB(w, m); case Proto.C: return new PanelC(w, m); case Proto.D: return new PanelD(w, m); case Proto.W: return new PanelW(w, m); default: return new PanelUsb(w, m, still); } }
    }

    /// Zmienione miejsca obrazu jako najwyżej kilka prostokątów.
    public static class Areas
    {
        const int T = 16;
        public static List<Rectangle> Find(int[] a, int[] b, int w, int h, int most = 6)
        {
            var res = new List<Rectangle>(); for (int y0 = 0; y0 < h; y0 += T)
            {
                int y1 = Math.Min(h, y0 + T), from = -1, last = 0; for (int x0 = 0; x0 <= w + T - 1; x0 += T)
                {
                    bool ch = false; if (x0 < w) { int x1 = Math.Min(w, x0 + T); for (int y = y0; y < y1 && !ch; y++) for (int i = y * w + x0, e = y * w + x1; i < e; i++) if (((a[i] ^ b[i]) & 0xFFFFFF) != 0) { ch = true; break; } }
                    if (ch) { if (from < 0) from = x0; last = Math.Min(w, x0 + T); } else if (from >= 0 && (x0 >= w || x0 - last >= 2 * T)) { res.Add(Rectangle.FromLTRB(from, y0, last, y1)); from = -1; }
                }
            }
            for (int i = 0; i < res.Count; i++) for (int j = i + 1; j < res.Count; j++) { var u = Rectangle.Union(res[i], res[j]); if (u.Width * u.Height <= (res[i].Width * res[i].Height + res[j].Width * res[j].Height) * 1.15) { res[i] = u; res.RemoveAt(j); i = -1; break; } }
            while (res.Count > most) { int bi = 0, bj = 1; long best = long.MaxValue; for (int i = 0; i < res.Count; i++) for (int j = i + 1; j < res.Count; j++) { var u = Rectangle.Union(res[i], res[j]); long c = (long)u.Width * u.Height - res[i].Width * res[i].Height - res[j].Width * res[j].Height; if (c < best) { best = c; bi = i; bj = j; } } res[bi] = Rectangle.Union(res[bi], res[bj]); res.RemoveAt(bj); }
            return res;
        }
        /// Obrót o kwadranse w prawo.
        public static int[] Turned(int[] f, int w, int h, int q)
        {
            q &= 3; if (q == 0) return f; var o = new int[f.Length]; if (q == 2) { for (int i = 0, n = f.Length - 1; i <= n; i++) o[n - i] = f[i]; return o; }
            if (q == 1) for (int y = 0; y < h; y++) { int i = y * w, x2 = h - 1 - y; for (int x = 0; x < w; x++) o[x * h + x2] = f[i + x]; } else for (int y = 0; y < h; y++) { int i = y * w; for (int x = 0; x < w; x++) o[(w - 1 - x) * h + y] = f[i + x]; } return o;
        }
    }

    // ---------- UsbPCMonitor 5" i 7" ----------

    public class PanelA : Slab
    {
        public PanelA(Wire w, ScreenModel m) : base(w, m) { }
        public override int Turn(bool tall, bool flip) { return 0; }
        static byte[] Head(byte cmd, int x, int y, int ex, int ey) { return new[] { (byte)(x >> 2), (byte)(((x & 3) << 6) + (y >> 4)), (byte)(((y & 15) << 4) + (ex >> 6)), (byte)(((ex & 63) << 2) + (ey >> 8)), (byte)(ey & 255), cmd }; }
        /// Pyta o wielkość. Zwykły Turing 3,5" nie odpowiada.
        public static ScreenModel Ask(Wire w) { w.Drain(); var q = new byte[] { 69, 69, 69, 69, 69, 69 }; w.Write(q, 0, 6); var a = new byte[6]; int n = w.Read(a, 6, 600); w.Drain(); return n < 6 || a.Any(x => x != a[0]) ? null : a[0] == 2 ? Screens.Of("usbmonitor-5") : a[0] == 3 ? Screens.Of("usbmonitor-7") : null; }
        public override void Meet() { var m = Ask(W); Says = m == null ? "" : m.Id; Put(Head(109, 0, 0, 0, 0)); }
        public override void Bright(int p) { Put(Head(110, 255 - p * 255 / 100, 0, 0, 0)); }
        public override void Off() { Put(Head(108, 0, 0, 0, 0)); } public override void On() { Put(Head(109, 0, 0, 0, 0)); }
        protected override void Pose(bool tall, bool flip, int w, int h) { var b = new byte[16]; b[5] = 121; b[6] = (byte)(100 + (tall ? 0 : 2) + (flip ? 1 : 0)); b[7] = (byte)(w >> 8); b[8] = (byte)w; b[9] = (byte)(h >> 8); b[10] = (byte)h; Put(b); }
        protected override void Send(int[] f, List<Rectangle> l, Func<bool> enough) { Pieces(f, l, enough, (a, r) => { Put(Head(197, r.X, r.Y, r.Right - 1, r.Bottom - 1)); Put(To565(a, w, r, false)); }); }
    }

    // ---------- XuanFang 3,5" ----------

    public class PanelB : Slab
    {
        bool range; public PanelB(Wire w, ScreenModel m) : base(w, m) { }
        public override int Turn(bool tall, bool flip) { return flip ? 2 : 0; }
        void Cmd(byte c, params int[] v) { var b = new byte[10]; b[0] = b[9] = c; for (int i = 0; i < v.Length; i++) b[1 + i] = (byte)v[i]; Put(b); }
        public override void Meet()
        {
            W.Drain(); Cmd(0xCA, 'H', 'E', 'L', 'L', 'O'); var a = new byte[10]; int n = W.Read(a, 10, 1000); W.Drain(); if (n == 10 && a[0] == 0xCA && a[6] == 0x0A) { range = a[7] >= 0x11; Says = "0A" + a[7].ToString("X2"); }
        }
        public override void Bright(int p) { Cmd(0xCE, range ? p * 255 / 100 : p == 0 ? 1 : 0); }
        protected override void Pose(bool tall, bool flip, int w, int h) { Cmd(0xCB, tall ? 0 : 1); }
        protected override void Send(int[] f, List<Rectangle> l, Func<bool> enough)
        {
            Pieces(f, l, enough, (a, r) => { int x = r.X, y = r.Y, ex = r.Right - 1, ey = r.Bottom - 1; Cmd(0xCC, x >> 8, x, y >> 8, y, ex >> 8, ex, ey >> 8, ey); Put(To565(a, w, r, true)); Thread.Sleep(50); /* bez przerwy gubi początek następnego obrazka */ });
        }
    }

    // ---------- Turing 2,1", 5", 8" i 8,8" z portem COM ----------

    public class PanelC : Slab
    {
        static readonly byte[] Hello = { 1, 0xEF, 0x69, 0, 0, 0, 1, 0, 0, 0, 0xC5, 0xD3 }, Light = { 0x7B, 0xEF, 0x69, 0, 0, 0, 1, 0, 0, 0 }, StopVideo = { 0x79, 0xEF, 0x69, 0, 0, 0, 1 }, StopMedia = { 0x96, 0xEF, 0x69, 0, 0, 0, 1 }, Query = { 0xCF, 0xEF, 0x69, 0, 0, 0, 1 }, Before = { 0x86, 0xEF, 0x69, 0, 0, 0, 1 }, Eighty = { 0x81, 0xEF, 0x69, 0, 0, 0, 1, 0, 0, 0, 2 };
        int rom = 87, count; byte level = 255; bool again; readonly byte[] ans = new byte[1024]; public PanelC(Wire w, ScreenModel m) : base(w, m) { }
        bool Long { get { return M.L >= 4 * M.S; } } bool Eight { get { return M.L == 1280 && M.S == 800; } } // 8,8" i 8" mają pamięć ułożoną pionowo
        public override bool Rough { get { return false; } }
        public override int Turn(bool tall, bool flip) { int q = Long ? tall ? 2 : 1 : Eight ? tall ? 0 : 3 : tall ? 3 : 0; return (q + (flip ? 2 : 0)) & 3; }
        /// Każda wiadomość ma długość podzielną przez 250.
        void Cmd(byte[] b, byte fill = 0) { int n = (b.Length + 249) / 250 * 250; var o = new byte[n]; Array.Copy(b, o, b.Length); if (fill != 0) for (int i = b.Length; i < n; i++) o[i] = fill; Put(o); }
        static byte[] Join(params byte[][] p) { var o = new byte[p.Sum(x => x.Length)]; int k = 0; foreach (var x in p) { Array.Copy(x, 0, o, k, x.Length); k += x.Length; } return o; }
        /// Po każdych 249 bajtach zero.
        static byte[] Cut(byte[] b) { if (b.Length == 0) return b; int parts = (b.Length + 248) / 249; var o = new byte[b.Length + parts - 1]; for (int i = 0, k = 0; i < b.Length; i += 249) { int n = Math.Min(249, b.Length - i); Array.Copy(b, i, o, k, n); k += n + 1; } return o; }
        void Hear() { int n = W.Read(ans, 1024, 1000); if (n > 0 && Encoding.ASCII.GetString(ans, 0, Math.Min(n, 200)).Contains("needReSend:1")) again = true; }
        public override void Meet()
        {
            for (int t = 0; t < 3 && Says == ""; t++) { W.Drain(); Cmd(Hello); int n = W.Read(ans, 23, 1000); string s = new string(Encoding.ASCII.GetString(ans, 0, Math.Max(0, n)).Where(c => c >= ' ' && c < 127).ToArray()); int i = s.IndexOf("chs_"); if (i >= 0) Says = s.Substring(i).Trim(); else Thread.Sleep(500); } W.Drain();
            if (Says == "") throw new IOException(L.T("Ekran nie odpowiada. Odłącz go i podłącz ponownie.")); var p = Says.Split('.'); int v; if (p.Length > 2 && int.TryParse(p[2].Trim(), out v) && v >= 80 && v <= 100) rom = v;
        }
        /// Ekran sam mówi, że ma 8 albo 8,8 cala. Mniejsze podają się wszystkie za 5 cali.
        public ScreenModel Told { get { return Says.StartsWith("chs_88inch") ? Screens.Of("turing-8.8") : Says.StartsWith("chs_8inch") ? Screens.Of("turing-8") : null; } }
        public void Begin() { Cmd(StopVideo); Cmd(StopMedia); Hear(); again = false; if (Eight) { Cmd(Eighty); level = 255; Cmd(Join(Light, new[] { level })); } }
        public override void Bright(int p) { level = (byte)(p * 255 / 100); Cmd(Join(Light, new[] { level })); }
        public override void Beat() { Cmd(Query); Hear(); if (again) { was = null; again = false; } }
        byte[] Pixels(int[] f, Rectangle r, bool four) { var b = new byte[r.Width * r.Height * (four ? 4 : 3)]; int k = 0; for (int y = r.Y; y < r.Bottom; y++) for (int x = r.X; x < r.Right; x++) { int c = f[y * w + x]; b[k++] = (byte)c; b[k++] = (byte)(c >> 8); b[k++] = (byte)(c >> 16); if (four) b[k++] = 255; } return b; }
        protected override void Send(int[] f, List<Rectangle> l, Func<bool> enough)
        {
            if (again || l == null || l.Sum(r => r.Width * r.Height) > w * h * .6) Whole(f); else foreach (var r in l) { Box(f, r); if (again) { Whole(f); break; } } if (was == null) was = new int[f.Length]; Array.Copy(f, was, f.Length);
        }
        void Whole(int[] f)
        {
            Cmd(Before); Cmd(new byte[] { 0x2C }, 0x2C); if (Eight) Cmd(Join(Light, new[] { level })); int bytes = w * h * 4 / 256; // liczba bajtów obrazu bez ostatnich ośmiu bitów
            var head = new byte[] { 0xC8, 0xEF, 0x69, 0, (byte)(bytes >> 8), (byte)bytes }; if (!Eight) { int q = M.S * M.S / 64; head = Join(head, new[] { (byte)(q >> 8), (byte)q }); }
            var px = Cut(Pixels(f, new Rectangle(0, 0, w, h), true)); for (int i = 0; i < (Eight ? 2 : 1); i++) { Cmd(head); Cmd(px); Hear(); } again = false; Cmd(Query); Hear(); count = 0;
        }
        void Box(int[] f, Rectangle r)
        {
            bool four = !(M.L == 480 && M.S == 480) && rom > 88, one = Eight && r.Width == 1; int line = r.Width * (four ? 4 : 3), head = one ? 3 : 5; var px = Pixels(f, r, four); var rows = new byte[r.Height * (line + head)];
            for (int y = 0, k = 0; y < r.Height; y++) { int at = (r.Y + y) * w + r.X; if (one) at |= 0x800000; rows[k++] = (byte)(at >> 16); rows[k++] = (byte)(at >> 8); rows[k++] = (byte)at; if (!one) { rows[k++] = (byte)(r.Width >> 8); rows[k++] = (byte)r.Width; } Array.Copy(px, y * line, rows, k, line); k += line; }
            var data = rows.Length > 250 ? Cut(rows) : rows; int end = data.Length % 250; if (end == 0 || end >= 248)
            {   // zakończenie wypadłoby na styku paczek i ekran by go nie zauważył
                if (r.Height > 1) { Box(f, new Rectangle(r.X, r.Y, r.Width, r.Height - 1)); Box(f, new Rectangle(r.X, r.Bottom - 1, r.Width, 1)); } else { int a = Math.Max(1, r.Width / 2); Box(f, new Rectangle(r.X, r.Y, a, 1)); if (r.Width > a) Box(f, new Rectangle(r.X + a, r.Y, r.Width - a, 1)); } return;
            }
            int size = rows.Length + 2; Cmd(new byte[] { 0xCC, 0xEF, 0x69, 0, (byte)(size >> 16), (byte)(size >> 8), (byte)size, 0, 0, 0, (byte)(count >> 24), (byte)(count >> 16), (byte)(count >> 8), (byte)count }); Cmd(Join(data, new byte[] { 0xEF, 0x69 })); Cmd(Query); Hear(); count++;
        }
    }

    // ---------- Kipye Qiye 3,5" ----------

    public class PanelD : Slab
    {
        public PanelD(Wire w, ScreenModel m) : base(w, m) { }
        public override int Turn(bool tall, bool flip) { return tall ? 0 : 1; } // obrót o 180° robi sam ekran
        void Cmd(params int[] v) { Put(v.Select(x => (byte)x).ToArray()); W.Drain(); }
        public override void Meet() { }
        public override void Bright(int p) { int v = p * 5; for (int i = 0; i < 2; i++) Cmd(67, 67, v >> 8, v); }
        protected override void Pose(bool tall, bool flip, int w, int h) { if (flip) Cmd(67, 71, 0, 0); else Cmd(67, 72, 0, 0); }
        protected override void Send(int[] f, List<Rectangle> l, Func<bool> enough)
        {
            Pieces(f, l, enough, (a, r) =>
            {
                int x = r.X, ex = r.Right - 1, y = r.Y, ey = r.Bottom - 1; Cmd(67, 65, x >> 8, x, ex >> 8, ex, y >> 8, y, ey >> 8, ey); Cmd(68, 0, 0, 0); var px = To565(a, w, r, true); int parts = (px.Length + 62) / 63; var o = new byte[px.Length + parts]; for (int i = 0, k = 0; i < px.Length; i += 63) { int n = Math.Min(63, px.Length - i); o[k++] = 0x50; Array.Copy(px, i, o, k, n); k += n; } Put(o); Cmd(65, 0, 0, 0);
            });
        }
    }

    // ---------- WeAct Studio FS V1 3,5" ----------

    public class PanelW : Slab
    {
        public PanelW(Wire w, ScreenModel m) : base(w, m) { }
        public override int Turn(bool tall, bool flip) { return 0; }
        public override void Meet() { W.Drain(); Put(new byte[] { 0xC2, 0x0A }); var a = new byte[19]; if (W.Read(a, 19, 1000) == 19) Says = Encoding.ASCII.GetString(a, 1, 8).Trim(' ', '\0'); W.Drain(); }
        public override void Bright(int p) { Put(new byte[] { 0x03, (byte)(p * 255 / 100), 0xF4, 1, 0x0A }); }
        protected override void Pose(bool tall, bool flip, int w, int h) { Put(new byte[] { 0x02, (byte)((tall ? 0 : 2) + (flip ? 1 : 0)), 0x0A }); }
        protected override void Send(int[] f, List<Rectangle> l, Func<bool> enough) { Pieces(f, l, enough, (a, r) => { int x = r.X, y = r.Y, ex = r.Right - 1, ey = r.Bottom - 1; Put(new byte[] { 0x05, (byte)x, (byte)(x >> 8), (byte)y, (byte)(y >> 8), (byte)ex, (byte)(ex >> 8), (byte)ey, (byte)(ey >> 8), 0x0A }); Put(To565(a, w, r, false)); }); }
    }

    // ---------- nowa rodzina TURZX z własnym USB ----------

    public class PanelUsb : Slab
    {
        const int Room = 1024 * 1024 - 1024; readonly bool jpeg; bool clear; readonly byte[] key = Encoding.ASCII.GetBytes("slv3tuzx"); readonly DES des = DES.Create(); static readonly ImageCodecInfo Codec = ImageCodecInfo.GetImageEncoders().FirstOrDefault(c => c.MimeType == "image/jpeg");
        /// still: 0 sam wybierz, 1 PNG, 2 JPEG.
        public PanelUsb(Wire w, ScreenModel m, int still) : base(w, m) { jpeg = still == 2 || still == 0 && m.Jpeg; des.Mode = CipherMode.CBC; des.Padding = PaddingMode.None; }
        public override bool Quick { get { return true; } } public override bool Rough { get { return false; } }
        public override int Turn(bool tall, bool flip) { return (tall ? 2 : 1) + (flip ? 2 : 0) & 3; }

        /// Polecenie to 500 bajtów zaszyfrowanych DES w paczce 512, a dane idą zaraz za nim w tej samej wysyłce.
        public byte[] Packet(byte cmd, byte[] arg, byte[] load)
        {
            var p = new byte[504]; p[0] = cmd; p[2] = 0x1A; p[3] = 0x6D; BitConverter.GetBytes((uint)DateTime.Now.TimeOfDay.TotalMilliseconds).CopyTo(p, 4); if (arg != null) arg.CopyTo(p, 8); var o = new byte[512 + (load == null ? 0 : load.Length)]; using (var e = des.CreateEncryptor(key, key)) e.TransformBlock(p, 0, 504, o, 0); o[510] = 0xA1; o[511] = 0x1A; if (load != null) load.CopyTo(o, 512); return o;
        }
        readonly byte[] ans = new byte[1024];
        /// Odpowiedź ma 512 bajtów, a po niej przychodzi pusta paczka, więc zero przeczytanych bajtów to jeszcze nie koniec.
        bool Reply(byte cmd, int ms) { var w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < ms) { int n = W.Read(ans, 512, Math.Max(20, ms - (int)w.ElapsedMilliseconds)); if (n < 0) return false; if (n > 8 && ans[0] == cmd) return ans[1] == 200 || ans[8] == 200 || n >= 512; } return false; }
        void Ask(byte cmd, byte[] arg = null, byte[] load = null) { Put(Packet(cmd, arg, load)); if (!Reply(cmd, 3000)) throw new IOException(L.T("Ekran nie odpowiada. Odłącz go i podłącz ponownie.")); }
        public override void Meet()
        {
            // po przerwanej pracy w kolejce mogą czekać stare odpowiedzi; pierwsza tuż po włączeniu bywa zgubiona
            for (int i = 0; i < 5 && W.Read(ans, 512, 60) >= 0; i++) { } for (int t = 0; ; t++) { try { Put(Packet(10, null, null)); if (Reply(10, 1200)) break; } catch (IOException) { if (t >= 3) throw; } if (t >= 3) throw new IOException(L.T("Ekran nie odpowiada. Odłącz go i podłącz ponownie.")); Thread.Sleep(150); }
            string s = new string(Encoding.ASCII.GetString(ans, 0, 64).Where(c => c >= ' ' && c < 127).ToArray()); int k = s.IndexOf("turzx"); if (k >= 0) Says = new string(s.Substring(k).TakeWhile(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
        }
        public override void Bright(int p) { Ask(14, new[] { (byte)(p * 102 / 100) }); }
        public override void Beat() { Ask(10); }
        static byte[] Big(int n) { return new[] { (byte)(n >> 24), (byte)(n >> 16), (byte)(n >> 8), (byte)n }; }

        protected override void Send(int[] f, List<Rectangle> l, Func<bool> enough)
        {
            int full = w + M.Pad; byte[] png = null; if (!jpeg) { png = Png(f, w, h, full, false, CompressionLevel.Fastest); if (png.Length > Room) png = Png(f, w, h, full, false, CompressionLevel.Optimal); if (png.Length > Room) png = null; }
            if (png != null) { Ask(102, Big(png.Length), png); clear = false; }
            else
            {   // warstwa PNG leży nad JPEG i pamięta ostatni obraz, więc musi stać się przezroczysta
                if (!clear) { Ask(111); var glass = Png(null, w, h, full, true, CompressionLevel.Optimal); Ask(102, Big(glass.Length), glass); clear = true; } var j = Jpg(f, w, h, (w + 15) / 16 * 16); Ask(101, Big(j.Length), j);
            }
            if (was == null) was = new int[f.Length]; Array.Copy(f, was, f.Length);
        }

        /// JPEG o szerokości podzielnej przez 16, bo tak liczy sprzętowy dekoder ekranu.
        static byte[] Jpg(int[] f, int w, int h, int full)
        {
            using (var b = new Bitmap(full, h, PixelFormat.Format24bppRgb))
            {
                var d = b.LockBits(new Rectangle(0, 0, full, h), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb); var row = new byte[full * 3]; for (int y = 0; y < h; y++) { for (int x = 0, k = 0; x < w; x++) { int c = f[y * w + x]; row[k++] = (byte)c; row[k++] = (byte)(c >> 8); row[k++] = (byte)(c >> 16); } Marshal.Copy(row, 0, IntPtr.Add(d.Scan0, y * d.Stride), row.Length); } b.UnlockBits(d);
                foreach (long q in new long[] { 92, 80, 65, 45, 25 }) using (var p = new EncoderParameters(1)) using (var m = new MemoryStream()) { p.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, q); lock (Renderer.Gdi) b.Save(m, Codec, p); if (m.Length <= Room || q == 25) return m.ToArray(); } return null;
            }
        }
        /// PNG z kanałem przezroczystości; innego rodzaju ekran nie czyta poprawnie.
        public static byte[] Png(int[] f, int w, int h, int full, bool glass, CompressionLevel how)
        {
            var o = new MemoryStream(); o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8); Chunk(o, "IHDR", Big(full).Concat(Big(h)).Concat(new byte[] { 8, 6, 0, 0, 0 }).ToArray(), 13);
            var z = new MemoryStream(); z.WriteByte(0x78); z.WriteByte(0x01); uint a = 1, b = 0; int n = full * 4 + 1; byte[] row = new byte[n], line = new byte[n], last = new byte[n];
            using (var q = new DeflateStream(z, how, true)) for (int y = 0; y < h; y++)
            {   // filtr „góra”: jednolite tła i pionowe krawędzie kurczą się prawie do zera
                if (!glass) for (int x = 0, k = 1, i = y * w; x < full; x++) { int c = x < w ? f[i + x] : 0; line[k++] = (byte)(c >> 16); line[k++] = (byte)(c >> 8); line[k++] = (byte)c; line[k++] = 255; } row[0] = 2; for (int k = 1; k < n; k++) row[k] = (byte)(line[k] - last[k]);
                for (int k = 0; k < n; ) { int e = Math.Min(n, k + 3800); for (; k < e; k++) { a += row[k]; b += a; } a %= 65521; b %= 65521; } q.Write(row, 0, n); var t = last; last = line; line = t;
            }
            z.Write(Big((int)(b << 16 | a)), 0, 4); Chunk(o, "IDAT", z.GetBuffer(), (int)z.Length); Chunk(o, "IEND", new byte[0], 0); return o.ToArray();
        }
        static readonly uint[] crc = Enumerable.Range(0, 256).Select(i => { uint c = (uint)i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ c >> 1 : c >> 1; return c; }).ToArray();
        static void Chunk(Stream o, string name, byte[] b, int n) { var t = Encoding.ASCII.GetBytes(name); uint c = 0xFFFFFFFF; foreach (var x in t) c = crc[(c ^ x) & 255] ^ c >> 8; for (int i = 0; i < n; i++) c = crc[(c ^ b[i]) & 255] ^ c >> 8; o.Write(Big(n), 0, 4); o.Write(t, 0, 4); o.Write(b, 0, n); o.Write(Big((int)~c), 0, 4); }
        public override void Dispose() { base.Dispose(); des.Dispose(); }
    }
}
