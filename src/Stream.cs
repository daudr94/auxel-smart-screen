using System;
using System.Collections.Generic;
using System.Drawing;

namespace Auxel
{
    /// Strumień dla programu ekranu od wersji 5: wiele prostokątów w jednej wysyłce. Paczka ma 64 B: numer (bit 7 = ostatnia), rozkazy, zero.
    /// O czasie decyduje liczba paczek, bo Windows wysyła je w stałym rytmie, więc każdy bajt ma nieść jak najwięcej pikseli.
    public class PixelStream
    {
        const int Room = 62; public byte[] Data = new byte[65536]; public int Length; readonly byte[] map; int at, used, seq;
        readonly ushort[] pal = new ushort[16]; int palN; readonly sbyte[] where = new sbyte[65536]; ushort[] px = new ushort[0]; int[] run = new int[0];
        readonly int[] count = new int[65536]; readonly List<ushort> met = new List<ushort>();
        public PixelStream(byte[] map) { this.map = map; for (int i = 0; i < where.Length; i++) where[i] = -1; Start(); }
        public void Start() { Length = 0; seq = 0; at = 0; used = 0; Forget(); Open(); }
        void Forget() { for (int i = 0; i < palN; i++) where[pal[i]] = -1; palN = 0; }
        void Open() { if (Data.Length < at + 128) Array.Resize(ref Data, Data.Length * 2); Array.Clear(Data, at, 64); Data[at] = (byte)(seq++ & 0x7F); used = 0; }
        void Need(int n) { if (Room - used < n) { at += 64; Open(); } }
        void B(int v) { Data[at + 1 + used++] = (byte)v; }
        /// Domyka strumień. Zwraca liczbę bajtów do wysłania.
        public int Finish() { Data[at] |= 0x80; return Length = at + 64; }

        public void Add(ushort[] f, int w, Rectangle r)
        {
            Need(7); B(128); B(1); B(r.X >> 2); B((r.X & 3) << 6 | r.Y >> 4); int ex = r.Right - 1, ey = r.Bottom - 1; B((r.Y & 15) << 4 | ex >> 6); B((ex & 63) << 2 | ey >> 8); B(ey & 255);
            int n = r.Width * r.Height; if (px.Length < n) { px = new ushort[n]; run = new int[n]; }
            for (int y = 0, k = 0; y < r.Height; y++, k += r.Width) Array.Copy(f, (r.Y + y) * w + r.X, px, k, r.Width);
            for (int i = n - 1; i >= 0; i--) run[i] = i + 1 < n && px[i + 1] == px[i] ? run[i + 1] + 1 : 1;
            int p = 0, known = 0;
            while (p < n)
            {
                if (p >= known) known = Palette(p, n);
                if (where[px[p]] < 0 && run[p] < 3) Snap(p, Math.Min(known, p + 32));
                if (run[p] >= 17 || run[p] >= 3 && where[px[p]] < 0) { int k = Math.Min(127, run[p]); Need(3); B(128 | k); B(map[px[p] >> 8]); B(map[px[p] & 255]); p += k; continue; }
                if (where[px[p]] >= 0)
                {   // bajt: barwa z palety i 1-16 powtórzeń
                    Need(4); int head = at + 1 + used + 1, c = 0; B(128); B(0x40); while (p < n && c < 61 && used < Room && where[px[p]] >= 0 && run[p] < 81) { int k = Math.Min(16, run[p]); B(where[px[p]] << 4 | k - 1); p += k; c++; }
                    Data[head] = (byte)(0x40 | c); continue;
                }
                {   // wprost
                    Need(3); int head = at + 1 + used, c = 0; B(0); while (p < n && used + 2 <= Room && where[px[p]] < 0 && run[p] < 3) { B(map[px[p] >> 8]); B(map[px[p] & 255]); p++; c++; if (p >= known) break; }
                    Data[head] = (byte)c;
                }
            }
        }

        /// Wygładzone brzegi liter mają dziesiątki odcieni. Odcień różny od barwy z palety najwyżej o jeden stopień jest nie do odróżnienia, a mieści się w pół bajta.
        void Snap(int p, int end)
        {
            for (int i = p; i < end && where[px[i]] < 0 && run[i] < 3; i++)
            {
                ushort v = px[i]; int r = v >> 11, g = v >> 5 & 63, b = v & 31, best = 9; ushort to = v;
                for (int k = 0; k < palN; k++) { int q = pal[k], dr = Math.Abs((q >> 11) - r), dg = Math.Abs((q >> 5 & 63) - g), db = Math.Abs((q & 31) - b); if (dr > 1 || dg > 2 || db > 1) continue; int d = 2 * dr + dg + db; if (d < best) { best = d; to = pal[k]; } }
                if (to == v) continue; px[i] = to; run[i] = 1;
            }
        }

        /// Paleta dla najbliższego kawałka. Zmienia się tylko wtedy, gdy oszczędzi więcej, niż sama zajmuje.
        int Palette(int p, int n)
        {
            const int Ahead = 2000; int end = Math.Min(n, p + Ahead), i = p; met.Clear();
            while (i < end) { ushort v = px[i]; int k = run[i]; if (k < 81) { if (count[v] == 0) met.Add(v); count[v] += k >= 3 ? 4 : 2 * k + 1; } i += k; }
            met.Sort((a, b) => count[b] != count[a] ? count[b] - count[a] : a - b); int have = 0, best = 0; foreach (var v in met) if (where[v] >= 0) have += count[v] - 1; int m = Math.Min(16, met.Count); for (int k = 0; k < m; k++) best += count[met[k]] - 1;
            if (m > 0 && best - have > 5 + 2 * m)
            {
                Forget(); for (int k = 0; k < m; k++) { pal[k] = met[k]; where[met[k]] = (sbyte)k; } palN = m;
                Need(3 + 2 * m); B(128); B(2); B(2 * m); for (int k = 0; k < m; k++) { B(map[pal[k] >> 8]); B(map[pal[k] & 255]); }
            }
            foreach (var v in met) count[v] = 0; return end;
        }
    }
}
