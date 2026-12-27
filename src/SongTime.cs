using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Auxel
{
    /// Czas utworu w przeglądarce. YouTube Music przy przejściu do następnej piosenki nie zeruje licznika i podaje czas od początku kolejki,
    /// więc zapamiętujemy, przy jakim stanie licznika zmienił się utwór. Czego nie da się ustalić, tego nie pokazujemy.
    public class SongTime
    {
        string key; double raw, rawLen, line, start; DateTime at, last; bool ran, unsure, told;
        /// Miejsce w utworze i jego długość w sekundach. Pos -1 albo Len 0 = nie wiadomo.
        public double Pos, Len;
        /// Czy warto poszukać prawdziwej długości.
        public bool Ask { get { return unsure || double.IsNaN(start) || start > 0; } }
        /// known: długość z katalogu, 0 = nie wiadomo, -1 = szukaliśmy i nie ma.
        public void Feed(string song, double p, double len, DateTime when, bool playing, DateTime now, double known)
        {
            double gone = key == null ? 0 : Math.Max(0, (now - last).TotalSeconds), age = (now - when).TotalSeconds; bool other = song != key, fresh = key == null || p != raw || when != at, first = key == null || other && gone > 6;
            double step = ran && playing ? gone : ran || playing ? Math.Min(2, gone) / 2 : 0, r = p + (playing && age > 0 && age < 36000 ? age : 0), want = line + step; line = fresh || first ? r : want;
            if (first) { unsure = r > 15; start = unsure && len > 720 ? double.NaN : 0; told = false; }
            else if (other)
            {   // licznik biegnie dalej: tu zaczął się nowy utwór. Jeśli zaraz się wyzeruje, poprawi to warunek niżej
                unsure = told = false; start = fresh && (r < 12 || r < want - 10) ? 0 : Math.Max(0, line - Math.Min(2, gone) / 2);
                if (start > 15) Log.Add("Czas utworu: licznik przeglądarki nie wyzerowany, " + (int)r + " z " + (int)len + " s");
            }
            else if (fresh && (r < start - 3 || start < 15 && r < 15 || double.IsNaN(start) && r < 15)) { start = 0; unsure = false; }
            if (unsure || double.IsNaN(start)) { if (known > 0) { start = len > known + 30 ? double.NaN : 0; unsure = false; } else if (known < 0) { start = 0; unsure = false; } }
            if (!other && !first && len != rawLen) told = true; // przy zmianie utworu przeglądarka podaje długość starą albo szacowaną, dopiero następna jest o tym utworze
            if (!other && !first && len != rawLen && start > 15) Log.Add("Czas utworu: nowa długość z przeglądarki, " + (int)r + " z " + (int)len + " s, utwór od " + (int)start);
            Pos = double.IsNaN(start) ? -1 : Math.Max(0, line - start);
            Len = double.IsNaN(start) ? Math.Max(0, known) : start == 0 ? len : known > 0 ? known : told && len - start >= 45 ? len - start : 0; if (start != 0 && Pos > Len + 2) Len = 0;
            key = song; raw = p; rawLen = len; at = when; last = now; ran = playing;
        }
    }

    /// Długość utworu z katalogu iTunes. Tylko za zgodą użytkownika i tylko wtedy, gdy przeglądarka podaje czas, któremu nie można ufać.
    public static class SongLength
    {
        public static volatile bool On; public static Func<string, string> Web; static readonly Dictionary<string, double> known = new Dictionary<string, double>(); static bool busy; static DateTime next;
        public static double Of(string title, string artist, bool ask)
        {
            if (!On || string.IsNullOrEmpty(title) || string.IsNullOrEmpty(artist)) return 0; string k = title + "|" + artist; double v;
            lock (known) { if (known.TryGetValue(k, out v)) return v; if (!ask || busy || DateTime.UtcNow < next) return 0; busy = true; next = DateTime.UtcNow.AddSeconds(4); }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                double d = 0; try { d = Pick(Web("https://itunes.apple.com/search?media=music&entity=song&limit=15&term=" + Uri.EscapeDataString(Bare(artist) + " " + Bare(title))), title, artist); } catch (Exception e) { Log.Add("Długość utworu: " + e.Message); lock (known) next = DateTime.UtcNow.AddMinutes(2); }
                lock (known) { if (d != 0) { if (known.Count > 300) known.Clear(); known[k] = d; } busy = false; }
            }); return 0;
        }
        /// -1 = w katalogu nie ma tego utworu.
        public static double Pick(string json, string title, string artist)
        {
            var o = Json.Parse(json) as Dictionary<string, object>; object l; if (o == null || !o.TryGetValue("results", out l)) return 0; string t = Bare(title), a = Bare(artist);
            foreach (var x in ((System.Collections.IEnumerable)l).OfType<Dictionary<string, object>>())
            {
                object n, w, ms; if (!x.TryGetValue("trackName", out n) || !x.TryGetValue("artistName", out w) || !x.TryGetValue("trackTimeMillis", out ms)) continue; string b = Bare(w as string);
                if (Bare(n as string) == t && b != "" && a != "" && (a.Contains(b) || b.Contains(a))) return Convert.ToDouble(ms, CultureInfo.InvariantCulture) / 1000;
            }
            return -1;
        }
        /// Bez gości, wielkości liter, akcentów i znaków przestankowych.
        static string Bare(string s)
        {
            s = Regex.Replace(s ?? "", @"[\(\[](feat|ft|with|prod)\b[^\)\]]*[\)\]]|\s(feat|ft)\.?\s.*$", " ", RegexOptions.IgnoreCase).ToLowerInvariant().Replace('ł', 'l').Normalize(NormalizationForm.FormD);
            return Regex.Replace(new string(s.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray()), " +", " ").Trim();
        }
    }
}
