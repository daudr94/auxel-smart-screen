using System;

namespace Auxel
{
    /// Rytm utworu w danej chwili: kiedy było i kiedy będzie następne uderzenie oraz skok. Czas w milisekundach programu.
    public class Groove { public long Beat, NextBeat, Hop, NextHop; public double Period; public bool Sure; public float Power; public int Count, Hops; }

    /// Wyczuwa rytm na bieżąco. Nie reaguje na pojedyncze głośne dźwięki: najpierw ustala, co ile sekund powtarza się puls,
    /// potem pilnuje, gdzie wypada, i przewiduje następne uderzenie. Dlatego pojedynczy ton z boku go nie zmyli.
    public class Tempo
    {
        const int Fps = 100, Keep = 1024, Slow = 100, Fast = 32, Bands = 24; int rate, size, hop, fill; float[] buf; double[] win, re, im; int[] edge; readonly double[,] past = new double[Hold + 4, Bands], raw = new double[Hold + 4, Bands]; const int Hold = 12;
        readonly double[] on = new double[Keep], low = new double[Keep], sum = new double[Keep], vol = new double[Keep], punch = new double[Keep]; long n; double mean, dev = 1e-3, loud = 1e-3, peak = 1e-3;
        double period = 50, conf; double[] lags = new double[Slow + 1]; long next = -1, beat = -1, hopAt = -1; int count, hops, div = 1, side, flips; bool sure; readonly double[] strong = new double[2]; readonly double[] spot = new double[4]; double top1 = 1e-4, top2 = 1e-4;
        double shift = double.NaN; long heard; readonly object gate = new object();

        void Setup(int r) { rate = r; hop = Math.Max(64, r / Fps); size = 1024; while (size < hop * 2) size *= 2; buf = new float[size]; win = new double[size]; for (int i = 0; i < size; i++) win[i] = .5 - .5 * Math.Cos(2 * Math.PI * i / (size - 1)); re = new double[size]; im = new double[size]; edge = new int[Bands + 1]; for (int b = 0; b <= Bands; b++) edge[b] = Math.Max(b + 1, (int)Math.Round(35 * Math.Pow(11000 / 35.0, b / (double)Bands) * size / r)); Clear(); }
        void Clear() { fill = 0; n = 0; next = beat = hopAt = -1; conf = 0; sure = false; count = 0; mean = 0; dev = 1e-3; shift = double.NaN; heard = 0; Array.Clear(on, 0, Keep); Array.Clear(low, 0, Keep); Array.Clear(sum, 0, Keep); Array.Clear(vol, 0, Keep); Array.Clear(punch, 0, Keep); Array.Clear(spot, 0, 4); wrong = 0; Array.Clear(lags, 0, lags.Length); Array.Clear(past, 0, past.Length); strong[0] = strong[1] = 0; flips = 0; }

        /// Kolejne próbki (jeden kanał). ms: chwila, w której przyszła ta paczka.
        public void Feed(float[] s, int len, int r, long ms)
        {
            lock (gate)
            {
                if (r != rate) Setup(r); double due = double.IsNaN(shift) ? ms : shift + (heard + len) * 1000.0 / rate; if (!double.IsNaN(shift) && Math.Abs(ms - due) > 400) { Clear(); due = ms; } // przerwa w dźwięku
                heard += len; double off = ms - heard * 1000.0 / rate; shift = double.IsNaN(shift) ? off : shift + (off - shift) * (off < shift ? .2 : .01); // paczki się spóźniają, nigdy nie przychodzą za wcześnie
                for (int i = 0; i < len; i++) { buf[(int)((heard - len + i) % size)] = s[i]; if (++fill >= hop) { fill = 0; Frame(heard - len + i + 1); } }
            }
        }
        void Frame(long end)
        {
            double pow = 0; for (int i = 0; i < size; i++) { double v = buf[(int)((end + i) % size)]; re[i] = v * win[i]; im[i] = 0; pow += v * v; } Sound.Fft(re, im); pow = Math.Sqrt(pow / size); loud = Math.Max(1e-4, pow > loud ? loud + (pow - loud) * .02 : loud * .9995); const int H = Hold + 4; int c = (int)(n % H), p2 = (int)((n + H - 2) % H), k = (int)(n % Keep), h0 = (int)((n + H - Hold) % H), h2 = (int)((n + H - Hold - 2) % H); double all = 0, bass = 0, a0 = 0, a2 = 0, a1 = 0, b0 = 0, b2 = 0, b1 = 0;
            for (int b = 0; b < Bands; b++) { double m = 0; for (int i = edge[b]; i < Math.Max(edge[b] + 1, edge[b + 1]) && i < size / 2; i++) m += re[i] * re[i] + im[i] * im[i]; double l = Math.Log(1 + 40 * Math.Sqrt(m) * 4 / size / loud), up = Math.Max(0, l - past[p2, b]); past[c, b] = l; double amp = Math.Sqrt(m) * 4 / size; raw[c, b] = amp; if (n < 3) up = 0; double hz = edge[b] * (double)rate / size; if (hz >= 1800 && hz < 5500) { a0 += raw[h0, b]; a2 += raw[h2, b]; a1 += amp; } else if (hz >= 110 && hz < 260) { b0 += raw[h0, b]; b2 += raw[h2, b]; b1 += amp; } if (hz < 150) { bass += up; up *= 1.6; } all += up; }
            if (n > 3) { double dr = 0, tr = 0; int q2 = p2; double c2 = 0, t2 = 0, c1 = 0, t1 = 0; for (int b = 0; b < Bands; b++) { double hz = edge[b] * (double)rate / size; if (hz >= 1800 && hz < 5500) { c1 += raw[c, b]; c2 += raw[q2, b]; } else if (hz >= 110 && hz < 260) { t1 += raw[c, b]; t2 += raw[q2, b]; } } dr = Math.Max(0, c1 - c2) / top1; tr = Math.Max(0, t1 - t2) / top2; all += Q1 * (Math.Min(1, dr) + .5 * Math.Min(1, tr)); }
            mean += (all - mean) * .012; double o = Math.Max(0, all - mean); dev += (o * o - dev) * .004; o = Math.Min(6, o / Math.Sqrt(dev + 1e-6)); on[k] = o; low[k] = bass; punch[k] = 0;
            // trzask werbla i stopy (2-5 kHz) i ich uderzenie w dole: krótki skok, po którym zaraz robi się ciszej. Dźwięki basu i melodii brzmią dłużej
            double crack = Math.Max(0, Math.Min(a0 - a2, a0 - a1)), thump = Math.Max(0, Math.Min(b0 - b2, b0 - b1)); top1 = Math.Max(crack, Math.Max(1e-4, top1 * .999)); top2 = Math.Max(thump, Math.Max(1e-4, top2 * .999)); if (n > H) punch[(int)((n - Hold) % Keep)] = crack / top1 + Q2 * thump / top2; vol[k] = pow; peak = Math.Max(pow, peak * .9998);

            // suma, która rośnie tylko wtedy, gdy uderzenia wypadają w równych odstępach
            double best = 0; int from = (int)Math.Round(period / 2), to = (int)Math.Round(period * 2); for (int d = from; d <= to && d < n && d < Keep; d++) { double q = Math.Log(d / period) * 6, v = sum[(int)((n - d) % Keep)] * Math.Exp(-.5 * q * q); if (v > best) best = v; } sum[k] = .12 * o + .88 * best;
            n++; if (n > 250 && n % 40 == 0) Pulse(); if (n < 300) return; if (next < 0) { Foresee(); return; }
            if (n >= next) { beat = next; count++; Hit(); next = -1; Foresee(); } else if (n == beat + (int)(period / 2)) Foresee();
        }
        double Acf(int lag, int span) { double s = 0; int m = 0; for (int i = 1; i + lag < span && i + lag < n; i++) { s += on[(int)((n - i) % Keep)] * on[(int)((n - i - lag) % Keep)]; m++; } return m == 0 ? 0 : s / m; }
        /// Co ile klatek powtarza się puls: porównanie ostatnich ośmiu sekund z nimi samymi, przesuniętymi.
        void Pulse()
        {
            int span = (int)Math.Min(n - 1, 800); double avg = 0; for (int i = 1; i <= span; i++) avg += on[(int)((n - i) % Keep)]; avg /= span; double zero = Math.Max(1e-6, Acf(0, span) - avg * avg); var a = new double[Slow * 4 + 6]; for (int l = Fast - 2; l < a.Length; l++) a[l] = (Acf(l, span) - avg * avg) / zero;
            int top = 0; for (int l = Fast; l <= Slow; l++) { double s = 0, least = 1; for (int k = 1; k <= 4; k++) { double m = -1; int w = k - 1; for (int j = -w; j <= w; j++) m = Math.Max(m, a[k * l + j]); s += m * (k == 1 ? 1 : k == 2 ? .9 : k == 3 ? .5 : .8); if (k != 3) least = Math.Min(least, m); } double q = Math.Log(l / 50.0) / Math.Log(2) / Q6; s = Math.Max(0, s / 3.2 * (1 - Q5) + Q5 * Math.Max(0, least)) * Math.Exp(-.5 * q * q); lags[l] += (s - lags[l]) * (n < 700 ? .5 : .22); }
            Func<int, double> hold = l => lags[l] * (sure && Math.Abs(l - period) < period * .05 ? 1.3 : 1); for (int l = Fast; l <= Slow; l++) if (top == 0 || hold(l) > hold(top)) top = l;
            int c4 = top * 4; double v4 = -9; int at = c4; for (int j = -5; j <= 5; j++) if (c4 + j < a.Length && a[c4 + j] > v4) { v4 = a[c4 + j]; at = c4 + j; } double fine = v4 > .05 ? at / 4.0 : top; if (Math.Abs(fine - period) < period * .06) period += (fine - period) * .4; else { period = fine; strong[0] = strong[1] = 0; }
            conf = lags[top]; sure = sure ? conf > Off : conf > On;
        }
        public static double On = .13, Off = .08; public double Conf { get { return conf; } } public double Bpm { get { return 60.0 * Fps / period; } }
        /// Gdzie wypadnie następne uderzenie: przedłużamy sumę o jeden okres do przodu i bierzemy jej szczyt.
        void Foresee()
        {
            int p = (int)Math.Round(period); long lastB = beat < 0 ? n - p : beat; double best = -1; long pick = lastB + p; int from = (int)Math.Round(period / 2), to = (int)Math.Round(period * 2); long lo = Math.Max(n + 1, lastB + (int)(period * .6)), hi = Math.Max(n + p, lastB + (int)(period * 1.4));
            for (long f = lo; f <= hi; f++) { double m = 0; for (int d = from; d <= to; d++) { long j = f - d; if (j >= n || j < 0 || n - j >= Keep) continue; double q = Math.Log(d / period) * 6, v = sum[(int)(j % Keep)] * Math.Exp(-.5 * q * q); if (v > m) m = v; } double z = beat < 0 ? 0 : (f - lastB - period) / (period * .28); m *= Math.Exp(-.5 * z * z); if (m > best) { best = m; pick = f; } }
            next = pick;
        }
        public static double Q1 = 12, Q2 = .3, Q3 = 1.3, Q4 = .2, Q5 = .8, Q6 = 1.3; // dobrane na nagraniach testowych public string Dump { get { return string.Join("/", System.Linq.Enumerable.Select(spot, x => x.ToString("0.00"))); } }
        int wrong; double Punch(double at) { double m = 0; long c = (long)Math.Round(at); for (long j = c - 3; j <= c + 4; j++) if (j >= 0 && j < n - Hold && n - j < Keep) m = Math.Max(m, punch[(int)(j % Keep)]); return m; }
        /// Przy szybkich utworach skok wypada co drugie uderzenie, na tym mocniejszym.
        void Hit()
        {
            double ms = period * 1000 / Fps; div = div == 1 ? ms < 480 ? 2 : 1 : ms > 530 ? 1 : 2; // bębny odzywają się krótko i mocno. Sprawdzamy cztery miejsca w obrębie uderzenia; jeśli uparcie wypadają w innym niż nasze, przesuwamy się tam
            int better = 0; for (int q = 0; q < 4; q++) { spot[q] += (Punch(beat - period * (1 + q / 4.0)) - spot[q]) * Q4; if (spot[q] > spot[better]) better = q; } double s = Punch(beat - period);
            if (count > 3 && better > 0 && spot[better] > spot[0] * Q3) { if (++wrong > (count < 24 ? 1 : 3)) { beat += (long)Math.Round(period * (1 - better / 4.0)); var c = (double[])spot.Clone(); for (int q = 0; q < 4; q++) spot[q] = c[(q + better) % 4]; wrong = 0; strong[0] = strong[1] = 0;
                for (int d = 0; d < Math.Min(n - 1, Math.Min(Keep - 1, (long)(period * 2.2))); d++) { double off = Math.Abs(((n - d - beat) / period % 1 + 1.5) % 1 - .5); sum[(int)((n - d) % Keep)] *= .1 + .9 * Math.Exp(-.5 * off * off / .0049); } } } else wrong = 0; // zapominamy stare miejsce, żeby nie wciągnęło z powrotem
            int was = (count - 1) & 1; strong[was] += (s - strong[was]) * .15; if (div == 2 && strong[1 - side] > strong[side] * 1.2) { if (++flips > 6) { side = 1 - side; flips = 0; } } else flips = 0; if (div == 1 || (count & 1) == side) { hopAt = beat; hops++; }
        }
        long Ms(double frame) { return (long)(shift + frame * hop * 1000.0 / rate) - (long)(size * 250.0 / rate); } // atak widać najlepiej w środku nowszej połowy okna

        public Groove Now(long ms)
        {
            lock (gate)
            {
                if (rate == 0 || double.IsNaN(shift) || beat < 0 || next < 0 || ms - Ms(n) > 700) return new Groove(); bool now = div == 1 || ((count + 1) & 1) == side; double v = 0; int w = (int)Math.Min(n, 60); for (int i = 1; i <= w; i++) v = Math.Max(v, vol[(int)((n - i) % Keep)]);
                return new Groove { Beat = Ms(beat), NextBeat = Ms(next), Hop = hopAt < 0 ? 0 : Ms(hopAt), NextHop = Ms(next + (now ? 0 : period)), Period = period * 1000 / Fps, Sure = sure, Power = (float)Math.Min(1, v / peak), Count = count, Hops = hops };
            }
        }
    }
}
